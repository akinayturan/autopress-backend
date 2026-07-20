#!/usr/bin/env python3
import argparse
import csv
import html
import os
import re
import shutil
import subprocess
from datetime import datetime, timezone, timedelta
from pathlib import Path
from urllib.parse import urlparse


LOCAL_TZ = timezone(timedelta(hours=3))
EN_SMALL_WORDS = {"a", "an", "and", "as", "at", "but", "by", "for", "from", "in", "into", "nor", "of", "on", "or", "the", "to", "with"}
PT_SMALL_WORDS = {"a", "as", "e", "em", "o", "os", "um", "uma", "de", "da", "das", "do", "dos", "na", "nas", "no", "nos", "por", "que"}


def clean(value, limit=None):
    value = (value or "").strip()
    if limit is not None and len(value) > limit:
        return value[:limit].rstrip()
    return value


def capitalize_word(word, locale):
    if not word:
        return word
    if locale == "tr":
        lowered = word.replace("I", "ı").replace("İ", "i").lower()
        first = lowered[0].replace("i", "İ").replace("ı", "I").upper()
        return first + lowered[1:]
    lowered = word.lower()
    return lowered[:1].upper() + lowered[1:]


def strip_html(value):
    value = re.sub(r"<.*?>", " ", value or "")
    return re.sub(r"\s+", " ", value).strip()


def title_case(value, locale):
    small_words = EN_SMALL_WORDS if locale == "en" else PT_SMALL_WORDS if locale == "pt" else set()
    tokens = re.split(r"(\s+)", strip_html(value))
    result = []
    force_cap = True
    word_index = 0
    word_count = len([token for token in tokens if token.strip()])

    for token in tokens:
        if not token.strip():
            result.append(token)
            continue
        segments = token.split("-")
        converted_segments = []
        for segment_index, segment in enumerate(segments):
            bare = re.sub(r"^[^\wÀ-ÿÇçĞğİıÖöŞşÜü]+|[^\wÀ-ÿÇçĞğİıÖöŞşÜü]+$", "", segment)
            lower_bare = bare.lower()
            should_small = (
                locale in {"en", "pt"}
                and lower_bare in small_words
                and not force_cap
                and word_index < word_count - 1
                and segment_index == 0
            )
            converted = lower_bare if should_small else capitalize_word(bare, locale)
            converted_segments.append(segment.replace(bare, converted, 1) if bare else segment)
        converted_token = "-".join(converted_segments)
        result.append(converted_token)
        force_cap = converted_token.endswith(":")
        word_index += 1

    return clean("".join(result), 1000)


def sql(value):
    if value is None or value == "":
        return "null"
    if isinstance(value, bool):
        return "true" if value else "false"
    if isinstance(value, int):
        return str(value)
    return "'" + str(value).replace("'", "''") + "'"


def psql_args(database_url):
    parsed = urlparse(database_url)
    env = os.environ.copy()
    if parsed.password:
        env["PGPASSWORD"] = parsed.password
    return [
        "psql",
        "-v",
        "ON_ERROR_STOP=1",
        "-At",
        "-h",
        parsed.hostname or "127.0.0.1",
        "-p",
        str(parsed.port or 5432),
        "-U",
        parsed.username or "",
        "-d",
        parsed.path.lstrip("/"),
    ], env


def psql_scalar(database_url, query):
    args, env = psql_args(database_url)
    result = subprocess.run(args + ["-c", query], check=True, text=True, capture_output=True, env=env)
    lines = [line.strip() for line in result.stdout.splitlines() if line.strip()]
    for line in reversed(lines):
        if re.fullmatch(r"\d+", line):
            return line
    return lines[-1] if lines else ""


def psql_exec(database_url, query):
    args, env = psql_args(database_url)
    subprocess.run(args + ["-c", query], check=True, text=True, env=env)


def parse_datetime(value):
    return datetime.strptime(value, "%Y-%m-%d %H:%M:%S").replace(tzinfo=LOCAL_TZ)


def parse_article(path):
    content = path.read_text(encoding="utf-8-sig", errors="replace").strip()
    lines = content.splitlines()
    h1 = next((line[2:].strip() for line in lines if line.startswith("# ")), "")
    titles = [part.strip() for part in h1.split("|")]
    while len(titles) < 3:
        titles.append("")

    slug = extract_section(content, "14 - SEO SLUG", "SEO SLUG").splitlines()[0].strip()
    image_prompt = extract_section(content, "13 - GÖRSEL PROMPT", "GÖRSEL PROMPT", "Image Prompt")
    sections = {}
    subtitles = {}
    markers = [
        ("en", "🇬🇧 English"),
        ("tr", "🇹🇷 Türkçe"),
        ("pt", "🇵🇹 Português (Brasil)"),
    ]

    for index, (key, marker) in enumerate(markers):
        start = next((i for i, line in enumerate(lines) if line.strip().startswith(marker)), None)
        if start is None:
            sections[key] = ""
            subtitles[key] = ""
            continue
        heading = lines[start].strip()
        subtitles[key] = title_case(heading.split("|", 1)[1] if "|" in heading else "", key)
        next_starts = [
            i for next_key, next_marker in markers[index + 1:]
            for i, line in enumerate(lines)
            if i > start and line.strip().startswith(next_marker)
        ]
        section_stop = min(next_starts) if next_starts else len(lines)
        for i in range(start + 1, len(lines)):
            if i > start and lines[i].strip().startswith("# 13"):
                section_stop = min(section_stop, i)
                break
        body_lines = [line for line in lines[start + 1:section_stop] if line.strip() != "---"]
        sections[key] = markdown_to_html("\n".join(body_lines).strip())

    return {
        "title": h1,
        "title_tr": title_case(titles[0], "tr"),
        "title_en": title_case(titles[1], "en"),
        "title_pt": title_case(titles[2], "pt"),
        "subtitle_en": subtitles["en"],
        "subtitle_tr": subtitles["tr"],
        "subtitle_pt": subtitles["pt"],
        "content_en": sections["en"],
        "content_tr": sections["tr"],
        "content_pt": sections["pt"],
        "slug": slug,
        "image_prompt": image_prompt,
    }


def extract_section(content, *names):
    normalized_names = {normalize_heading(name) for name in names}
    lines = content.splitlines()
    for index, line in enumerate(lines):
        if not line.startswith("# "):
            continue
        if normalize_heading(line[2:]) not in normalized_names:
            continue
        body = []
        for candidate in lines[index + 1:]:
            if candidate.startswith("# "):
                break
            if candidate.strip() == "---" and not body:
                continue
            body.append(candidate)
        return "\n".join(body).strip()
    return ""


def normalize_heading(value):
    return "".join(ch.lower() for ch in value if ch.isalnum())


def markdown_to_html(value):
    blocks = []
    paragraph = []
    for raw in value.splitlines():
        line = raw.strip()
        if not line:
            if paragraph:
                blocks.append("<p>" + html.escape(" ".join(paragraph)) + "</p>")
                paragraph = []
            continue
        if line.startswith("## "):
            if paragraph:
                blocks.append("<p>" + html.escape(" ".join(paragraph)) + "</p>")
                paragraph = []
            blocks.append("<h3>" + html.escape(line[3:].strip()) + "</h3>")
            continue
        paragraph.append(re.sub(r"\*\*(.*?)\*\*", r"\1", line))
    if paragraph:
        blocks.append("<p>" + html.escape(" ".join(paragraph)) + "</p>")
    return "\n".join(blocks)


def plain_text(html_value):
    return re.sub(r"\s+", " ", re.sub(r"<[^>]+>", " ", html_value)).strip()


def read_rows(path, date_filter):
    with path.open("r", newline="", encoding="utf-8-sig") as handle:
        return [
            row for row in csv.DictReader(handle)
            if row.get("Yayin_Tarihi", "").startswith(date_filter)
        ]


def prompt_order(row):
    match = re.search(r"prompt-(\d+)\.txt$", row.get("Prompt_File", ""))
    return int(match.group(1)) if match else 0


def copy_image(source, uploads_dir, publish_date, slug):
    extension = source.suffix.lower() or ".jpg"
    relative = Path(str(publish_date.year)) / f"{publish_date.month:02d}" / f"{slug}{extension}"
    target = uploads_dir / relative
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source, target)
    return relative.as_posix(), target.stat().st_size, extension


def mime_type(extension):
    return {
        ".jpg": "image/jpeg",
        ".jpeg": "image/jpeg",
        ".png": "image/png",
        ".webp": "image/webp",
    }.get(extension.lower(), "application/octet-stream")


def category_id(database_url, category_name):
    return psql_scalar(database_url, f"""
select "Id"
from categories
where "Name" = {sql(category_name)} or split_part("Name", ' / ', 1) = {sql(category_name)}
order by "Id"
limit 1;
""")


def upsert_media(database_url, storage_path, public_url, filename, content_type, size, alt_text):
    return psql_scalar(database_url, f"""
insert into media_files ("FileName", "StoragePath", "PublicUrl", "ContentType", "Size", "AltText", "CreatedAt")
values ({sql(filename)}, {sql(storage_path)}, {sql(public_url)}, {sql(content_type)}, {size}, {sql(clean(alt_text, 500))}, now())
on conflict ("StoragePath") do update set
    "PublicUrl" = excluded."PublicUrl",
    "ContentType" = excluded."ContentType",
    "Size" = excluded."Size",
    "AltText" = excluded."AltText"
returning "Id";
""")


def upsert_post(database_url, row, article, media_id, category, now):
    publish_at = parse_datetime(row["Yayin_Tarihi"])
    status = "Published" if publish_at <= now else "Scheduled"
    seo_title = clean(article["title_en"] or article["title_tr"], 300)
    seo_description = clean(plain_text(article["content_en"] or article["content_tr"]), 500)
    post_id = psql_scalar(database_url, f"""
insert into posts (
    "PostType", "Title", "TitleTr", "TitleEn", "TitlePt",
    "SubtitleTr", "SubtitleEn", "SubtitlePt",
    "Slug", "Content", "ContentTr", "ContentEn", "ContentPt",
    "Status", "PublishedAt", "SeoTitle", "SeoDescription",
    "FeaturedImageId", "CreatedAt", "UpdatedAt"
)
values (
    'post', {sql(article["title"])}, {sql(article["title_tr"])}, {sql(article["title_en"])}, {sql(article["title_pt"])},
    {sql(article["subtitle_tr"])}, {sql(article["subtitle_en"])}, {sql(article["subtitle_pt"])},
    {sql(article["slug"])}, {sql(article["content_en"] or article["content_tr"])},
    {sql(article["content_tr"])}, {sql(article["content_en"])}, {sql(article["content_pt"])},
    {sql(status)}, {sql(publish_at.astimezone(timezone.utc).isoformat())},
    {sql(seo_title)}, {sql(seo_description)}, {media_id}, now(), now()
)
on conflict ("Slug") do update set
    "Title" = excluded."Title",
    "TitleTr" = excluded."TitleTr",
    "TitleEn" = excluded."TitleEn",
    "TitlePt" = excluded."TitlePt",
    "SubtitleTr" = excluded."SubtitleTr",
    "SubtitleEn" = excluded."SubtitleEn",
    "SubtitlePt" = excluded."SubtitlePt",
    "Content" = excluded."Content",
    "ContentTr" = excluded."ContentTr",
    "ContentEn" = excluded."ContentEn",
    "ContentPt" = excluded."ContentPt",
    "Status" = excluded."Status",
    "PublishedAt" = excluded."PublishedAt",
    "SeoTitle" = excluded."SeoTitle",
    "SeoDescription" = excluded."SeoDescription",
    "FeaturedImageId" = excluded."FeaturedImageId",
    "UpdatedAt" = now()
returning "Id";
""")

    if category:
        psql_exec(database_url, f"""
insert into post_categories ("PostId", "CategoryId")
values ({post_id}, {category})
on conflict do nothing;
""")

    order_value = prompt_order(row)
    psql_exec(database_url, f"""
update prompt_inputs
set "Status" = {sql(status)},
    "PromptTime" = {sql(publish_at.strftime("%H:%M:%S"))}::time,
    "ArticleFilePath" = {sql(f"files/{row['Yayin_Tarihi'][:10]}/article-{order_value}.txt")},
    "ImageFilePath" = {sql(f"files/{row['Yayin_Tarihi'][:10]}/image-{order_value}.jpg")},
    "UpdatedAt" = now()
where "PromptDate" = {sql(row['Yayin_Tarihi'][:10])}::date and "PromptOrder" = {order_value};

insert into prompt_posts ("PromptInputId", "PostId", "Slug", "PostUrl", "PublishedAt", "PublishResult", "CreatedAt", "UpdatedAt")
select "Id", {post_id}, {sql(article["slug"])}, {sql('/' + article["slug"])}, {sql(publish_at.astimezone(timezone.utc).isoformat())}, 'LOCAL_PUBLISHED', now(), now()
from prompt_inputs
where "PromptDate" = {sql(row['Yayin_Tarihi'][:10])}::date and "PromptOrder" = {order_value}
on conflict ("PromptInputId") do update set
    "PostId" = excluded."PostId",
    "Slug" = excluded."Slug",
    "PostUrl" = excluded."PostUrl",
    "PublishedAt" = excluded."PublishedAt",
    "PublishResult" = excluded."PublishResult",
    "UpdatedAt" = now();
""")

    return post_id, status


def main():
    parser = argparse.ArgumentParser(description="Publish generated prompt articles to local AutoPress tables.")
    parser.add_argument("--date", required=True)
    parser.add_argument("--csv", default="../files/other/prompts_publish_list.csv")
    parser.add_argument("--files-root", default="../files")
    parser.add_argument("--uploads-dir", default="src/AutoPress.Api.Server/uploads")
    parser.add_argument("--database-url", default=os.environ.get("DATABASE_URL", "postgresql://autopress:autopress@localhost/autopress"))
    args = parser.parse_args()

    files_root = Path(args.files_root).resolve()
    uploads_dir = Path(args.uploads_dir).resolve()
    rows = read_rows(Path(args.csv), args.date)
    now = datetime.now(LOCAL_TZ)
    published = []

    for row in sorted(rows, key=prompt_order):
        order_value = prompt_order(row)
        article_path = files_root / args.date / f"article-{order_value}.txt"
        image_path = files_root / args.date / f"image-{order_value}.jpg"
        article = parse_article(article_path)
        storage_path, size, extension = copy_image(image_path, uploads_dir, parse_datetime(row["Yayin_Tarihi"]), article["slug"])
        media_id = upsert_media(
            args.database_url,
            storage_path,
            f"/uploads/{storage_path}",
            Path(storage_path).name,
            mime_type(extension),
            size,
            article["title_en"] or article["title_tr"],
        )
        cat_id = category_id(args.database_url, row["Kategori"])
        post_id, status = upsert_post(args.database_url, row, article, media_id, cat_id, now)
        published.append((post_id, status, article["slug"]))
        print(f"{status}: post_id={post_id} slug={article['slug']}")

    print(f"processed={len(published)}")


if __name__ == "__main__":
    main()
