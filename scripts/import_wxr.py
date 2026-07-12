#!/usr/bin/env python3
import argparse
import csv
import os
import re
import subprocess
import tempfile
import xml.etree.ElementTree as ET
from concurrent.futures import ThreadPoolExecutor, as_completed
from datetime import datetime, timezone
from pathlib import Path
from urllib.parse import urlparse
from urllib.request import Request, urlopen

NS = {
    "content": "http://purl.org/rss/1.0/modules/content/",
    "excerpt": "http://wordpress.org/export/1.2/excerpt/",
    "wp": "http://wordpress.org/export/1.2/",
}


def text(node, path, default=""):
    found = node.find(path, NS)
    return found.text if found is not None and found.text is not None else default


def clean(value, limit=None):
    value = value or ""
    if limit is not None and len(value) > limit:
        return value[:limit].rstrip()
    return value


def strip_html(value, limit=None):
    value = re.sub(r"<.*?>", " ", value or "")
    value = re.sub(r"\s+", " ", value).strip()
    return clean(value, limit)


EN_SMALL_WORDS = {"a", "an", "and", "as", "at", "but", "by", "for", "from", "in", "into", "nor", "of", "on", "or", "the", "to", "with"}
PT_SMALL_WORDS = {"a", "as", "e", "em", "o", "os", "um", "uma", "de", "da", "das", "do", "dos", "na", "nas", "no", "nos", "por", "que"}


def capitalize_word(word, locale):
    if not word:
        return word
    if locale == "tr":
        lowered = word.replace("I", "ı").replace("İ", "i").lower()
        first = lowered[0].replace("i", "İ").replace("ı", "I").upper()
        return first + lowered[1:]
    lowered = word.lower()
    return lowered[:1].upper() + lowered[1:]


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


def split_subtitle(value, locale):
    content = (value or "").strip()
    if not content:
        return "", ""
    parts = re.split(r"\n\s*\n", content, maxsplit=1)
    first = parts[0].strip()
    rest = parts[1].strip() if len(parts) > 1 else ""
    if len(strip_html(first)) > 260:
        return "", content
    return title_case(first, locale), rest


def split_title(value):
    parts = [part.strip() for part in (value or "").split("|")]
    parts = [part for part in parts if part]
    return {
        "title_tr": clean(parts[0], 1000) if len(parts) > 0 else "",
        "title_en": clean(parts[1], 1000) if len(parts) > 1 else "",
        "title_pt": clean(parts[2], 1000) if len(parts) > 2 else "",
    }


def split_content(value):
    content = value or ""
    marker_re = re.compile(
        r"(?:<p>\s*)?(🇹🇷\s*Türkçe\s*\||🇬🇧\s*English\s*\||🇧🇷\s*Português\s*\(Brasil\)\s*\|)(?:\s*</p>)?",
        re.IGNORECASE,
    )
    matches = list(marker_re.finditer(content))
    result = {
        "content_tr": "",
        "content_en": "",
        "content_pt": "",
        "subtitle_tr": "",
        "subtitle_en": "",
        "subtitle_pt": "",
    }
    if not matches:
        return result

    marker_to_key = {
        "🇹🇷": "content_tr",
        "🇬🇧": "content_en",
        "🇧🇷": "content_pt",
    }

    for index, match in enumerate(matches):
        key = next((value for flag, value in marker_to_key.items() if match.group(1).startswith(flag)), None)
        if key is None:
            continue
        start = match.end()
        end = matches[index + 1].start() if index + 1 < len(matches) else len(content)
        result[key] = content[start:end].strip()

    result["subtitle_tr"], result["content_tr"] = split_subtitle(result["content_tr"], "tr")
    result["subtitle_en"], result["content_en"] = split_subtitle(result["content_en"], "en")
    result["subtitle_pt"], result["content_pt"] = split_subtitle(result["content_pt"], "pt")

    return result


def dt(value):
    value = (value or "").strip()
    if not value or value == "0000-00-00 00:00:00":
        return ""
    parsed = datetime.strptime(value, "%Y-%m-%d %H:%M:%S")
    return parsed.replace(tzinfo=timezone.utc).isoformat()


def filename_from_url(url):
    parsed = urlparse(url or "")
    name = Path(parsed.path).name
    return name or "wordpress-media"


def meta_values(item):
    values = {}
    for meta in item.findall("wp:postmeta", NS):
        key = text(meta, "wp:meta_key")
        value = text(meta, "wp:meta_value")
        values[key] = value
    return values


def write_csv(path, rows, fieldnames):
    with open(path, "w", newline="", encoding="utf-8") as handle:
        writer = csv.DictWriter(handle, fieldnames=fieldnames, extrasaction="ignore")
        writer.writeheader()
        writer.writerows(rows)


def media_relative_path(url):
    parsed = urlparse(url or "")
    marker = "/wp-content/uploads/"
    if marker in parsed.path:
        return parsed.path.split(marker, 1)[1].lstrip("/")
    return filename_from_url(url)


def download_media(url, uploads_dir, relative_path):
    target = Path(uploads_dir) / relative_path
    target.parent.mkdir(parents=True, exist_ok=True)
    if target.exists() and target.stat().st_size > 0:
        return target.stat().st_size

    request = Request(url, headers={"User-Agent": "AutoPressImporter/1.0"})
    with urlopen(request, timeout=45) as response:
        data = response.read()
    target.write_bytes(data)
    return len(data)


def parse_wxr(path, uploads_dir=None, public_prefix="/uploads"):
    root = ET.parse(path).getroot()
    channel = root.find("channel")
    if channel is None:
        raise RuntimeError("Invalid WXR: missing channel")

    categories = []
    tags = []
    attachments = []
    posts = []
    post_categories = []
    post_tags = []

    for category in channel.findall("wp:category", NS):
        categories.append({
            "wp_id": text(category, "wp:term_id"),
            "slug": text(category, "wp:category_nicename"),
            "name": clean(text(category, "wp:cat_name"), 255),
            "description": clean(strip_html(text(category, "wp:category_description")), 1000),
        })

    for tag in channel.findall("wp:tag", NS):
        tags.append({
            "wp_id": text(tag, "wp:term_id"),
            "slug": text(tag, "wp:tag_slug"),
            "name": clean(text(tag, "wp:tag_name"), 255),
            "description": clean(strip_html(text(tag, "wp:tag_description")), 1000),
        })

    for item in channel.findall("item"):
        post_type = text(item, "wp:post_type")
        status = text(item, "wp:status")
        wp_id = text(item, "wp:post_id")
        meta = meta_values(item)

        if post_type == "attachment":
            url = text(item, "wp:attachment_url")
            if not url:
                continue
            relative_path = media_relative_path(url)
            size = 0
            public_url = url
            storage_path = url
            if uploads_dir:
                public_url = f"{public_prefix.rstrip('/')}/{relative_path}"
                storage_path = relative_path
            attachments.append({
                "wp_id": wp_id,
                "source_url": url,
                "file_name": clean(filename_from_url(url), 255),
                "storage_path": clean(storage_path, 1000),
                "public_url": clean(public_url, 2000),
                "content_type": clean(text(item, "wp:post_mime_type") or "application/octet-stream", 255),
                "size": size,
                "alt_text": clean(meta.get("_wp_attachment_image_alt") or text(item, "title"), 500),
                "created_at": dt(text(item, "wp:post_date_gmt")) or datetime.now(timezone.utc).isoformat(),
            })
            continue

        if post_type not in {"post", "page"}:
            continue

        slug = text(item, "wp:post_name") or re.sub(r"[^a-z0-9-]+", "-", text(item, "title").lower()).strip("-")
        link = text(item, "link")
        content = text(item, "content:encoded")
        excerpt = strip_html(text(item, "excerpt:encoded") or text(item, "description"), 500)
        title = clean(text(item, "title"), 1000)
        title_parts = split_title(title)
        content_parts = split_content(content)

        posts.append({
            "wp_id": wp_id,
            "post_type": post_type,
            "title": title,
            **title_parts,
            "slug": clean(slug, 300),
            "content": content,
            **content_parts,
            "excerpt": excerpt,
            "status": "Published" if status == "publish" else "Draft",
            "published_at": dt(text(item, "wp:post_date_gmt")),
            "seo_title": clean(title_parts["title_tr"] or title, 300),
            "seo_description": excerpt,
            "canonical_url": clean(link, 2000),
            "featured_wp_id": meta.get("_thumbnail_id", ""),
            "created_at": dt(text(item, "wp:post_date_gmt")) or datetime.now(timezone.utc).isoformat(),
            "updated_at": dt(text(item, "wp:post_modified_gmt")),
        })

        for term in item.findall("category"):
            domain = term.attrib.get("domain")
            slug = term.attrib.get("nicename", "")
            if domain == "category":
                post_categories.append({"post_wp_id": wp_id, "slug": slug})
            elif domain == "post_tag":
                post_tags.append({"post_wp_id": wp_id, "slug": slug})

    if uploads_dir:
        with ThreadPoolExecutor(max_workers=16) as executor:
            futures = {
                executor.submit(download_media, row["source_url"], uploads_dir, row["storage_path"]): row
                for row in attachments
            }
            completed = 0
            total = len(futures)
            for future in as_completed(futures):
                row = futures[future]
                try:
                    row["size"] = future.result()
                except Exception as exc:
                    print(f"warning: failed to download {row['source_url']}: {exc}")
                completed += 1
                if completed % 25 == 0 or completed == total:
                    print(f"downloaded media {completed}/{total}")

    return categories, tags, attachments, posts, post_categories, post_tags


def run_psql(database_url, temp_dir):
    sql = f"""
create temporary table wxr_categories(wp_id bigint, slug text, name text, description text);
create temporary table wxr_tags(wp_id bigint, slug text, name text, description text);
create temporary table wxr_media(wp_id bigint, file_name text, storage_path text, public_url text, content_type text, size bigint, alt_text text, created_at timestamptz);
create temporary table wxr_posts(
  wp_id bigint, post_type text, title text, title_tr text, title_en text, title_pt text,
  subtitle_tr text, subtitle_en text, subtitle_pt text,
  slug text, content text, content_tr text, content_en text, content_pt text, excerpt text, status text,
  published_at timestamptz, seo_title text, seo_description text, canonical_url text,
  featured_wp_id bigint, created_at timestamptz, updated_at timestamptz
);
create temporary table wxr_post_categories(post_wp_id bigint, slug text);
create temporary table wxr_post_tags(post_wp_id bigint, slug text);

\\copy wxr_categories from '{temp_dir}/categories.csv' with (format csv, header true)
\\copy wxr_tags from '{temp_dir}/tags.csv' with (format csv, header true)
\\copy wxr_media from '{temp_dir}/media.csv' with (format csv, header true)
\\copy wxr_posts from '{temp_dir}/posts.csv' with (format csv, header true)
\\copy wxr_post_categories from '{temp_dir}/post_categories.csv' with (format csv, header true)
\\copy wxr_post_tags from '{temp_dir}/post_tags.csv' with (format csv, header true)

insert into categories ("WordPressId", "Name", "Slug", "Description")
select wp_id, left(name, 255), left(slug, 255), left(description, 1000)
from wxr_categories
on conflict ("WordPressId") do update
set "Name" = excluded."Name", "Slug" = excluded."Slug", "Description" = excluded."Description";

insert into tags ("WordPressId", "Name", "Slug", "Description")
select wp_id, left(name, 255), left(slug, 255), left(description, 1000)
from wxr_tags
on conflict ("WordPressId") do update
set "Name" = excluded."Name", "Slug" = excluded."Slug", "Description" = excluded."Description";

insert into media_files ("WordPressId", "FileName", "StoragePath", "PublicUrl", "ContentType", "Size", "AltText", "CreatedAt")
select wp_id, left(file_name, 255), left(storage_path, 1000), left(public_url, 2000), left(content_type, 255), coalesce(size, 0), left(alt_text, 500), created_at
from wxr_media
on conflict ("WordPressId") do update
set "FileName" = excluded."FileName",
    "StoragePath" = excluded."StoragePath",
    "PublicUrl" = excluded."PublicUrl",
    "ContentType" = excluded."ContentType",
    "AltText" = excluded."AltText";

insert into posts (
  "WordPressId", "PostType", "Title", "TitleTr", "TitleEn", "TitlePt", "SubtitleTr", "SubtitleEn", "SubtitlePt", "Slug",
  "Content", "ContentTr", "ContentEn", "ContentPt", "Excerpt", "Status", "PublishedAt",
  "SeoTitle", "SeoDescription", "CanonicalUrl", "NoIndex", "FeaturedImageId", "CreatedAt", "UpdatedAt"
)
select p.wp_id, left(p.post_type, 32), left(p.title, 1000),
       nullif(left(p.title_tr, 1000), ''), nullif(left(p.title_en, 1000), ''), nullif(left(p.title_pt, 1000), ''),
       nullif(left(p.subtitle_tr, 1000), ''), nullif(left(p.subtitle_en, 1000), ''), nullif(left(p.subtitle_pt, 1000), ''),
       left(p.slug, 300), p.content,
       nullif(p.content_tr, ''), nullif(p.content_en, ''), nullif(p.content_pt, ''), left(p.excerpt, 500),
       p.status, p.published_at, left(p.seo_title, 300), left(p.seo_description, 500), left(p.canonical_url, 2000),
       false, m."Id", p.created_at, p.updated_at
from wxr_posts p
left join media_files m on m."WordPressId" = p.featured_wp_id
where p.post_type = 'post'
on conflict ("WordPressId") do update
set "PostType" = excluded."PostType",
    "Title" = excluded."Title",
    "TitleTr" = excluded."TitleTr",
    "TitleEn" = excluded."TitleEn",
    "TitlePt" = excluded."TitlePt",
    "SubtitleTr" = excluded."SubtitleTr",
    "SubtitleEn" = excluded."SubtitleEn",
    "SubtitlePt" = excluded."SubtitlePt",
    "Slug" = excluded."Slug",
    "Content" = excluded."Content",
    "ContentTr" = excluded."ContentTr",
    "ContentEn" = excluded."ContentEn",
    "ContentPt" = excluded."ContentPt",
    "Excerpt" = excluded."Excerpt",
    "Status" = excluded."Status",
    "PublishedAt" = excluded."PublishedAt",
    "SeoTitle" = excluded."SeoTitle",
    "SeoDescription" = excluded."SeoDescription",
    "CanonicalUrl" = excluded."CanonicalUrl",
    "FeaturedImageId" = excluded."FeaturedImageId",
    "UpdatedAt" = excluded."UpdatedAt";

insert into pages (
  "WordPressId", "Title", "TitleTr", "TitleEn", "TitlePt", "Slug",
  "Content", "ContentTr", "ContentEn", "ContentPt", "Excerpt", "Status", "PublishedAt",
  "SeoTitle", "SeoDescription", "CanonicalUrl", "NoIndex", "FeaturedImageId", "CreatedAt", "UpdatedAt"
)
select p.wp_id, left(p.title, 1000),
       nullif(left(p.title_tr, 1000), ''), nullif(left(p.title_en, 1000), ''), nullif(left(p.title_pt, 1000), ''),
       left(p.slug, 300), p.content,
       nullif(p.content_tr, ''), nullif(p.content_en, ''), nullif(p.content_pt, ''), left(p.excerpt, 500),
       p.status, p.published_at, left(p.seo_title, 300), left(p.seo_description, 500), left(p.canonical_url, 2000),
       false, m."Id", p.created_at, p.updated_at
from wxr_posts p
left join media_files m on m."WordPressId" = p.featured_wp_id
where p.post_type = 'page'
on conflict ("WordPressId") do update
set "Title" = excluded."Title",
    "TitleTr" = excluded."TitleTr",
    "TitleEn" = excluded."TitleEn",
    "TitlePt" = excluded."TitlePt",
    "Slug" = excluded."Slug",
    "Content" = excluded."Content",
    "ContentTr" = excluded."ContentTr",
    "ContentEn" = excluded."ContentEn",
    "ContentPt" = excluded."ContentPt",
    "Excerpt" = excluded."Excerpt",
    "Status" = excluded."Status",
    "PublishedAt" = excluded."PublishedAt",
    "SeoTitle" = excluded."SeoTitle",
    "SeoDescription" = excluded."SeoDescription",
    "CanonicalUrl" = excluded."CanonicalUrl",
    "FeaturedImageId" = excluded."FeaturedImageId",
    "UpdatedAt" = excluded."UpdatedAt";

delete from post_categories pc
using posts p
join wxr_posts wp on wp.wp_id = p."WordPressId"
where pc."PostId" = p."Id" and wp.post_type = 'post';

insert into post_categories ("PostId", "CategoryId")
select distinct p."Id", c."Id"
from wxr_post_categories x
join posts p on p."WordPressId" = x.post_wp_id
join wxr_posts wp on wp.wp_id = x.post_wp_id and wp.post_type = 'post'
join categories c on c."Slug" = x.slug
on conflict do nothing;

delete from post_tags pt
using posts p
join wxr_posts wp on wp.wp_id = p."WordPressId"
where pt."PostId" = p."Id" and wp.post_type = 'post';

insert into post_tags ("PostId", "TagId")
select distinct p."Id", t."Id"
from wxr_post_tags x
join posts p on p."WordPressId" = x.post_wp_id
join wxr_posts wp on wp.wp_id = x.post_wp_id and wp.post_type = 'post'
join tags t on t."Slug" = x.slug
on conflict do nothing;

select
  (select count(*) from wxr_posts where post_type = 'post') as imported_posts,
  (select count(*) from wxr_posts where post_type = 'page') as imported_pages,
  (select count(*) from wxr_categories) as imported_categories,
  (select count(*) from wxr_tags) as imported_tags,
  (select count(*) from wxr_media) as imported_media;
"""
    subprocess.run(["psql", database_url, "-v", "ON_ERROR_STOP=1"], input=sql, text=True, check=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("xml_path")
    parser.add_argument("--database-url", default=os.environ.get("DATABASE_URL", "postgresql://autopress:autopress@localhost/autopress"))
    parser.add_argument("--download-media", action="store_true")
    parser.add_argument("--uploads-dir", default="src/AutoPress.Api.Server/uploads")
    parser.add_argument("--public-prefix", default="/uploads")
    args = parser.parse_args()

    uploads_dir = args.uploads_dir if args.download_media else None
    parsed = parse_wxr(args.xml_path, uploads_dir=uploads_dir, public_prefix=args.public_prefix)
    with tempfile.TemporaryDirectory(prefix="autopress-wxr-") as temp:
        temp_path = Path(temp)
        write_csv(temp_path / "categories.csv", parsed[0], ["wp_id", "slug", "name", "description"])
        write_csv(temp_path / "tags.csv", parsed[1], ["wp_id", "slug", "name", "description"])
        write_csv(temp_path / "media.csv", parsed[2], ["wp_id", "file_name", "storage_path", "public_url", "content_type", "size", "alt_text", "created_at"])
        write_csv(temp_path / "posts.csv", parsed[3], ["wp_id", "post_type", "title", "title_tr", "title_en", "title_pt", "subtitle_tr", "subtitle_en", "subtitle_pt", "slug", "content", "content_tr", "content_en", "content_pt", "excerpt", "status", "published_at", "seo_title", "seo_description", "canonical_url", "featured_wp_id", "created_at", "updated_at"])
        write_csv(temp_path / "post_categories.csv", parsed[4], ["post_wp_id", "slug"])
        write_csv(temp_path / "post_tags.csv", parsed[5], ["post_wp_id", "slug"])
        run_psql(args.database_url, temp_path)


if __name__ == "__main__":
    main()
