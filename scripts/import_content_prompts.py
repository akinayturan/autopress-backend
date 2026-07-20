#!/usr/bin/env python3
import argparse
import csv
import os
import re
import subprocess
import tempfile
from datetime import datetime, timezone, timedelta
from pathlib import Path
from urllib.parse import urlparse


PROMPT_RE = re.compile(r"files/(\d{4}-\d{2}-\d{2})/prompt-(\d+)\.txt$")
LOCAL_TZ = timezone(timedelta(hours=3))
DEFAULT_PROMPT_TIMES = {
    1: "09:05:00",
    2: "11:20:00",
    3: "13:55:00",
    4: "16:48:00",
    5: "19:35:00",
}


def clean(value, limit=None):
    value = (value or "").strip()
    if limit is not None and len(value) > limit:
        return value[:limit].rstrip()
    return value


def relative_to_workspace(path, workspace_root):
    return path.resolve().relative_to(workspace_root.resolve()).as_posix()


def read_csv(path):
    if not path.exists():
        return []
    with path.open("r", newline="", encoding="utf-8-sig") as handle:
        return list(csv.DictReader(handle))


def parse_prompt_file(value):
    match = PROMPT_RE.search(clean(value))
    if match is None:
        return None
    return match.group(1), int(match.group(2))


def parse_scheduled_at(value):
    value = clean(value)
    if not value:
        return ""
    for fmt in ("%Y-%m-%d %H:%M:%S", "%Y-%m-%d %H:%M"):
        try:
            return datetime.strptime(value, fmt).replace(tzinfo=LOCAL_TZ).isoformat()
        except ValueError:
            pass
    return value


def parse_prompt_time(value):
    value = clean(value)
    if not value:
        return ""
    for fmt in ("%H:%M:%S", "%H:%M"):
        try:
            return datetime.strptime(value, fmt).time().isoformat()
        except ValueError:
            pass
    return value


def prompt_time_from_scheduled_at(value):
    value = clean(value)
    if not value:
        return ""
    try:
        return datetime.fromisoformat(value).timetz().replace(tzinfo=None).isoformat()
    except ValueError:
        return ""


def default_prompt_time(prompt_order):
    return DEFAULT_PROMPT_TIMES.get(int(prompt_order or 0), "")


def row_key(row):
    parsed = parse_prompt_file(row.get("Prompt_File"))
    if parsed is None:
        return None
    return parsed


def prompt_status(record):
    if record.get("wp_post_id") or record.get("slug") or record.get("post_url"):
        return "Published"
    if record.get("article_text") or record.get("article_file_path"):
        return "Generated"
    return "Planned"


def collect_prompt_records(files_root, workspace_root):
    records = {}
    template_path = workspace_root / "files/other/prompt.txt"
    template_file_path = relative_to_workspace(template_path, workspace_root) if template_path.exists() else "files/other/prompt.txt"

    for prompt_path in sorted(files_root.glob("20??-??-??/prompt-*.txt")):
        rel_path = relative_to_workspace(prompt_path, workspace_root)
        parsed = parse_prompt_file(rel_path)
        if parsed is None:
            continue
        prompt_date, prompt_order = parsed
        article_path = prompt_path.with_name(f"article-{prompt_order}.txt")
        image_path = next(
            (
                prompt_path.with_name(f"image-{prompt_order}{extension}")
                for extension in (".jpg", ".jpeg", ".png", ".webp")
                if prompt_path.with_name(f"image-{prompt_order}{extension}").exists()
            ),
            None,
        )
        records[(prompt_date, prompt_order)] = {
            "prompt_date": prompt_date,
            "prompt_time": "",
            "prompt_order": prompt_order,
            "category_name": "",
            "topic_title": "",
            "template_file_path": template_file_path,
            "article_file_path": relative_to_workspace(article_path, workspace_root) if article_path.exists() else "",
            "image_file_path": relative_to_workspace(image_path, workspace_root) if image_path else "",
            "scheduled_at": "",
            "status": "Planned",
            "wp_post_id": "",
            "post_url": "",
            "slug": "",
            "publish_result": "",
            "social": {},
        }

    return records


def overlay_publish_rows(records, rows, workspace_root, include_social=False):
    for row in rows:
        key = row_key(row)
        if key is None:
            continue
        prompt_date, prompt_order = key
        record = records.setdefault(
            key,
            {
                "prompt_date": prompt_date,
                "prompt_time": "",
                "prompt_order": prompt_order,
                "category_name": "",
                "topic_title": "",
                "template_file_path": "files/other/prompt.txt",
                "article_file_path": "",
                "image_file_path": "",
                "scheduled_at": "",
                "status": "Planned",
                "wp_post_id": "",
                "post_url": "",
                "slug": "",
                "publish_result": "",
                "social": {},
            },
        )

        record["category_name"] = clean(row.get("Kategori")) or record["category_name"]
        record["topic_title"] = clean(row.get("Konu_Basligi"), 1000) or record["topic_title"]
        record["scheduled_at"] = parse_scheduled_at(row.get("Yayin_Tarihi")) or record["scheduled_at"]
        record["prompt_time"] = prompt_time_from_scheduled_at(record["scheduled_at"]) or record["prompt_time"]
        record["article_file_path"] = clean(row.get("Article_File")) or record["article_file_path"]
        record["image_file_path"] = clean(row.get("Image_File")) or record["image_file_path"]
        record["wp_post_id"] = clean(row.get("Wp_Post_Id")) or record["wp_post_id"]
        record["post_url"] = clean(row.get("Wp_Post_Url")) or record["post_url"]
        record["slug"] = clean(row.get("Slug")) or record["slug"]
        record["publish_result"] = clean(row.get("Publish_Result"), 1000) or record["publish_result"]

        if include_social:
            social = record["social"].setdefault("Pinterest", {})
            social["platform"] = "Pinterest"
            social["title"] = clean(row.get("Pin_Title"), 500) or social.get("title", "")
            social["description"] = clean(row.get("Pin_Description"), 1000) or social.get("description", "")
            social["alt_text"] = clean(row.get("Alt_Text"), 500) or social.get("alt_text", "")
            social["hashtags"] = clean(row.get("Hashtags"), 1000) or social.get("hashtags", "")
            social["board_id"] = clean(row.get("Pinterest_Board_Id"), 255) or social.get("board_id", "")
            social["board_section_id"] = clean(row.get("Pinterest_Board_Section_Id"), 255) or social.get("board_section_id", "")
            social["external_id"] = clean(row.get("Pinterest_Pin_Id"), 255) or social.get("external_id", "")
            social["external_url"] = clean(row.get("Pinterest_Pin_Url"), 2000) or social.get("external_url", "")
            social["social_link"] = clean(row.get("Social_Link"), 2000) or social.get("social_link", "")
            social["publish_result"] = clean(row.get("Publish_Result"), 1000) or social.get("publish_result", "")


def overlay_special_rows(records, rows):
    date_counters = {}
    for row in rows:
        prompt_date = clean(row.get("Tarih"))
        if not prompt_date:
            continue

        prompt_order = date_counters.get(prompt_date, 0) + 1
        date_counters[prompt_date] = prompt_order
        key = (prompt_date, prompt_order)
        record = records.setdefault(
            key,
            {
                "prompt_date": prompt_date,
                "prompt_time": "",
                "prompt_order": prompt_order,
                "category_name": "",
                "topic_title": "",
                "template_file_path": "files/other/prompt.txt",
                "article_file_path": "",
                "image_file_path": "",
                "scheduled_at": "",
                "status": "Planned",
                "wp_post_id": "",
                "post_url": "",
                "slug": "",
                "publish_result": "",
                "social": {},
            },
        )

        publish_time = clean(row.get("publish_time"))
        record["category_name"] = clean(row.get("Kategori")) or record["category_name"]
        record["topic_title"] = clean(row.get("Konu_Basligi"), 1000) or record["topic_title"]
        if publish_time:
            record["prompt_time"] = parse_prompt_time(publish_time) or record["prompt_time"]
            record["scheduled_at"] = parse_scheduled_at(f"{prompt_date} {publish_time}:00") or record["scheduled_at"]


def overlay_daily_pinterest(records, files_root):
    for csv_path in sorted(files_root.glob("20??-??-??/pinterest.csv")):
        prompt_date = csv_path.parent.name
        for index, row in enumerate(read_csv(csv_path), start=1):
            key = (prompt_date, index)
            if key not in records:
                continue
            social = records[key]["social"].setdefault("Pinterest", {})
            social["platform"] = "Pinterest"
            social["title"] = clean(row.get("Title"), 500) or social.get("title", "")
            social["description"] = clean(row.get("Description"), 1000) or social.get("description", "")
            social["hashtags"] = clean(row.get("Keywords"), 1000) or social.get("hashtags", "")
            social["social_link"] = clean(row.get("Link"), 2000) or social.get("social_link", "")


def write_csv(path, rows, fieldnames):
    with path.open("w", newline="", encoding="utf-8") as handle:
        writer = csv.DictWriter(handle, fieldnames=fieldnames, extrasaction="ignore")
        writer.writeheader()
        writer.writerows(rows)


def psql_args(database_url):
    parsed = urlparse(database_url)
    if parsed.scheme not in {"postgres", "postgresql"}:
        raise RuntimeError("database-url must start with postgres:// or postgresql://")
    env = os.environ.copy()
    if parsed.password:
        env["PGPASSWORD"] = parsed.password
    args = [
        "psql",
        "-v",
        "ON_ERROR_STOP=1",
        "-h",
        parsed.hostname or "127.0.0.1",
        "-p",
        str(parsed.port or 5432),
        "-U",
        parsed.username or "",
        "-d",
        parsed.path.lstrip("/"),
    ]
    return args, env


def import_records(database_url, input_rows, post_rows, social_rows):
    with tempfile.TemporaryDirectory() as tmp:
        tmp_path = Path(tmp)
        input_csv = tmp_path / "prompt_inputs.csv"
        post_csv = tmp_path / "prompt_posts.csv"
        social_csv = tmp_path / "social_publications.csv"
        write_csv(
            input_csv,
            input_rows,
            [
                "prompt_date",
                "prompt_time",
                "prompt_order",
                "category_name",
                "topic_title",
                "template_file_path",
                "article_file_path",
                "image_file_path",
                "status",
                "scheduled_at",
            ],
        )
        write_csv(
            post_csv,
            post_rows,
            ["prompt_date", "prompt_order", "wp_post_id", "slug", "post_url", "published_at", "publish_result"],
        )
        write_csv(
            social_csv,
            social_rows,
            [
                "prompt_date",
                "prompt_order",
                "platform",
                "title",
                "description",
                "alt_text",
                "hashtags",
                "board_id",
                "board_section_id",
                "external_id",
                "external_url",
                "social_link",
                "publish_result",
            ],
        )

        sql = f"""
create temp table import_prompt_inputs (
    prompt_date date,
    prompt_time time,
    prompt_order integer,
    category_name text,
    topic_title text,
    template_file_path text,
    article_file_path text,
    image_file_path text,
    status text,
    scheduled_at timestamptz
);
create temp table import_prompt_posts (
    prompt_date date,
    prompt_order integer,
    wp_post_id bigint,
    slug text,
    post_url text,
    published_at timestamptz,
    publish_result text
);
create temp table import_social_publications (
    prompt_date date,
    prompt_order integer,
    platform text,
    title text,
    description text,
    alt_text text,
    hashtags text,
    board_id text,
    board_section_id text,
    external_id text,
    external_url text,
    social_link text,
    publish_result text
);
\\copy import_prompt_inputs from '{input_csv.as_posix()}' with (format csv, header true)
\\copy import_prompt_posts from '{post_csv.as_posix()}' with (format csv, header true)
\\copy import_social_publications from '{social_csv.as_posix()}' with (format csv, header true)

insert into prompt_inputs (
    "PromptDate",
    "PromptTime",
    "PromptOrder",
    "PromptId",
    "CategoryId",
    "TopicTitle",
    "TemplateFilePath",
    "ArticleFilePath",
    "ImageFilePath",
    "Status",
    "ScheduledAt",
    "CreatedAt",
    "UpdatedAt"
)
select
    i.prompt_date,
    i.prompt_time,
    i.prompt_order,
    p."Id",
    c."Id",
    nullif(i.topic_title, ''),
    i.template_file_path,
    nullif(i.article_file_path, ''),
    nullif(i.image_file_path, ''),
    i.status,
    i.scheduled_at,
    now(),
    now()
from import_prompt_inputs i
left join lateral (
    select "Id"
    from categories
    where "Name" = i.category_name
       or split_part("Name", ' / ', 1) = i.category_name
    order by "Id"
    limit 1
) c on true
left join prompts p on p."Key" = 'article-default'
where i.prompt_date is not null and i.prompt_order is not null
on conflict ("PromptDate", "PromptOrder") do update set
    "PromptDate" = excluded."PromptDate",
    "PromptTime" = coalesce(excluded."PromptTime", prompt_inputs."PromptTime"),
    "PromptOrder" = excluded."PromptOrder",
    "PromptId" = coalesce(excluded."PromptId", prompt_inputs."PromptId"),
    "CategoryId" = coalesce(excluded."CategoryId", prompt_inputs."CategoryId"),
    "TopicTitle" = coalesce(excluded."TopicTitle", prompt_inputs."TopicTitle"),
    "TemplateFilePath" = excluded."TemplateFilePath",
    "ArticleFilePath" = coalesce(excluded."ArticleFilePath", prompt_inputs."ArticleFilePath"),
    "ImageFilePath" = coalesce(excluded."ImageFilePath", prompt_inputs."ImageFilePath"),
    "Status" = excluded."Status",
    "ScheduledAt" = coalesce(excluded."ScheduledAt", prompt_inputs."ScheduledAt"),
    "UpdatedAt" = now();

insert into prompt_posts (
    "PromptInputId",
    "PostId",
    "WordPressPostId",
    "Slug",
    "PostUrl",
    "PublishedAt",
    "PublishResult",
    "CreatedAt",
    "UpdatedAt"
)
select
    pi."Id",
    p."Id",
    i.wp_post_id,
    nullif(i.slug, ''),
    nullif(i.post_url, ''),
    coalesce(i.published_at, pi."ScheduledAt"),
    nullif(i.publish_result, ''),
    now(),
    now()
from import_prompt_posts i
join prompt_inputs pi on pi."PromptDate" = i.prompt_date and pi."PromptOrder" = i.prompt_order
left join lateral (
    select "Id"
    from posts
    where ("Slug" = i.slug and i.slug is not null and i.slug <> '')
       or ("WordPressId" = i.wp_post_id and i.wp_post_id is not null)
    order by "Id"
    limit 1
) p on true
where (i.wp_post_id is not null or nullif(i.slug, '') is not null or nullif(i.post_url, '') is not null or nullif(i.publish_result, '') is not null)
on conflict ("PromptInputId") do update set
    "PostId" = coalesce(excluded."PostId", prompt_posts."PostId"),
    "WordPressPostId" = coalesce(excluded."WordPressPostId", prompt_posts."WordPressPostId"),
    "Slug" = coalesce(excluded."Slug", prompt_posts."Slug"),
    "PostUrl" = coalesce(excluded."PostUrl", prompt_posts."PostUrl"),
    "PublishedAt" = coalesce(excluded."PublishedAt", prompt_posts."PublishedAt"),
    "PublishResult" = coalesce(excluded."PublishResult", prompt_posts."PublishResult"),
    "UpdatedAt" = now();

insert into social_publications (
    "PromptInputId",
    "Platform",
    "Title",
    "Description",
    "AltText",
    "Hashtags",
    "BoardId",
    "BoardSectionId",
    "ExternalId",
    "ExternalUrl",
    "SocialLink",
    "PublishResult",
    "CreatedAt",
    "UpdatedAt"
)
select
    pi."Id",
    i.platform,
    nullif(i.title, ''),
    nullif(i.description, ''),
    nullif(i.alt_text, ''),
    nullif(i.hashtags, ''),
    nullif(i.board_id, ''),
    nullif(i.board_section_id, ''),
    nullif(i.external_id, ''),
    nullif(i.external_url, ''),
    nullif(i.social_link, ''),
    nullif(i.publish_result, ''),
    now(),
    now()
from import_social_publications i
join prompt_inputs pi on pi."PromptDate" = i.prompt_date and pi."PromptOrder" = i.prompt_order
where nullif(i.platform, '') is not null
on conflict ("PromptInputId", "Platform") do update set
    "Title" = coalesce(excluded."Title", social_publications."Title"),
    "Description" = coalesce(excluded."Description", social_publications."Description"),
    "AltText" = coalesce(excluded."AltText", social_publications."AltText"),
    "Hashtags" = coalesce(excluded."Hashtags", social_publications."Hashtags"),
    "BoardId" = coalesce(excluded."BoardId", social_publications."BoardId"),
    "BoardSectionId" = coalesce(excluded."BoardSectionId", social_publications."BoardSectionId"),
    "ExternalId" = coalesce(excluded."ExternalId", social_publications."ExternalId"),
    "ExternalUrl" = coalesce(excluded."ExternalUrl", social_publications."ExternalUrl"),
    "SocialLink" = coalesce(excluded."SocialLink", social_publications."SocialLink"),
    "PublishResult" = coalesce(excluded."PublishResult", social_publications."PublishResult"),
    "UpdatedAt" = now();
"""
        args, env = psql_args(database_url)
        subprocess.run(args, input=sql, text=True, check=True, env=env)


def main():
    parser = argparse.ArgumentParser(description="Import AutoPress prompt archive files into PostgreSQL.")
    parser.add_argument("files_root", nargs="?", default="../files")
    parser.add_argument(
        "--database-url",
        default=os.environ.get("DATABASE_URL", "postgresql://autopress:autopress@localhost/autopress"),
    )
    parser.add_argument("--dry-run", action="store_true")
    args = parser.parse_args()

    backend_root = Path(__file__).resolve().parents[1]
    workspace_root = backend_root.parent
    files_root = Path(args.files_root).resolve()
    records = collect_prompt_records(files_root, workspace_root)

    other = files_root / "other"
    overlay_special_rows(records, read_csv(other / "promt_special.csv"))
    overlay_publish_rows(records, read_csv(other / "prompts_publish_list.csv"), workspace_root)
    overlay_publish_rows(records, read_csv(other / "prompts_publish_wp.csv"), workspace_root)
    overlay_publish_rows(records, read_csv(other / "prompts_publish_social.csv"), workspace_root, include_social=True)
    overlay_daily_pinterest(records, files_root)

    input_rows = []
    post_rows = []
    social_rows = []

    for record in sorted(records.values(), key=lambda item: (item["prompt_date"], item["prompt_order"])):
        record["status"] = prompt_status(record)
        input_rows.append(
            {
                "prompt_date": record["prompt_date"],
                "prompt_time": record["prompt_time"] or prompt_time_from_scheduled_at(record["scheduled_at"]) or default_prompt_time(record["prompt_order"]),
                "prompt_order": record["prompt_order"],
                "category_name": record["category_name"],
                "topic_title": record["topic_title"],
                "template_file_path": record["template_file_path"],
                "article_file_path": record["article_file_path"],
                "image_file_path": record["image_file_path"],
                "status": record["status"],
                "scheduled_at": record["scheduled_at"],
            }
        )
        post_rows.append(
            {
                "prompt_date": record["prompt_date"],
                "prompt_order": record["prompt_order"],
                "wp_post_id": record["wp_post_id"],
                "slug": record["slug"],
                "post_url": record["post_url"],
                "published_at": record["scheduled_at"],
                "publish_result": record["publish_result"],
            }
        )
        for social in record["social"].values():
            social_rows.append({"prompt_date": record["prompt_date"], "prompt_order": record["prompt_order"], **social})

    print(f"prompt_inputs: {len(input_rows)}")
    print(f"prompt_posts candidates: {sum(1 for row in post_rows if row['wp_post_id'] or row['slug'] or row['post_url'] or row['publish_result'])}")
    print(f"social_publications candidates: {len(social_rows)}")

    if args.dry_run:
        return

    import_records(args.database_url, input_rows, post_rows, social_rows)


if __name__ == "__main__":
    main()
