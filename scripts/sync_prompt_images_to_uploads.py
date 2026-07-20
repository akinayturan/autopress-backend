#!/usr/bin/env python3
import os
import shutil
import subprocess
from datetime import datetime
from pathlib import Path
from urllib.parse import urlparse


DATABASE_URL = os.environ.get("DATABASE_URL", "postgresql://autopress:autopress@localhost/autopress")
WORKSPACE_ROOT = Path(os.environ.get("WORKSPACE_ROOT", "..")).resolve()
FILES_ROOT = Path(os.environ.get("FILES_ROOT", WORKSPACE_ROOT / "files")).resolve()
TARGET_DIR = Path(os.environ.get("TARGET_UPLOADS_DIR", "src/AutoPress.Api.Server/uploads")).resolve()
PUBLIC_PREFIX = os.environ.get("PUBLIC_UPLOADS_PREFIX", "/uploads").rstrip("/")


def psql_args():
    parsed = urlparse(DATABASE_URL)
    env = os.environ.copy()
    if parsed.password:
        env["PGPASSWORD"] = parsed.password
    return [
        "psql",
        "-v",
        "ON_ERROR_STOP=1",
        "-At",
        "-F",
        "\t",
        "-h",
        parsed.hostname or "127.0.0.1",
        "-p",
        str(parsed.port or 5432),
        "-U",
        parsed.username or "",
        "-d",
        parsed.path.lstrip("/"),
    ], env


def psql_rows(query):
    args, env = psql_args()
    result = subprocess.run(args + ["-c", query], check=True, text=True, capture_output=True, env=env)
    return [line.split("\t") for line in result.stdout.splitlines() if line.strip()]


def run_psql(query):
    args, env = psql_args()
    subprocess.run(args, input=query, check=True, text=True, env=env)


def sql(value):
    if value is None or value == "":
        return "null"
    if isinstance(value, int):
        return str(value)
    return "'" + str(value).replace("'", "''") + "'"


def source_path(value):
    raw = (value or "").strip()
    if not raw:
        return None

    candidates = []
    path = Path(raw)
    if path.is_absolute():
        candidates.append(path)
    candidates.extend(
        [
            WORKSPACE_ROOT / raw,
            FILES_ROOT / raw.removeprefix("files/"),
            FILES_ROOT / raw.removeprefix("../"),
            Path.cwd() / raw,
        ]
    )

    for candidate in candidates:
        resolved = candidate.resolve()
        if resolved.exists() and resolved.is_file():
            return resolved
    return None


def target_relative(published_at, slug, source):
    parsed = datetime.fromisoformat(published_at.replace("Z", "+00:00"))
    year = f"{parsed.year:04d}"
    month = f"{parsed.month:02d}"
    suffix = source.suffix.lower() or ".jpg"
    return f"{year}/{month}/{slug}{suffix}"


def content_type(path):
    return {
        ".jpg": "image/jpeg",
        ".jpeg": "image/jpeg",
        ".png": "image/png",
        ".webp": "image/webp",
    }.get(path.suffix.lower(), "application/octet-stream")


def copy_file(source, relative_target):
    target = TARGET_DIR / relative_target
    target.parent.mkdir(parents=True, exist_ok=True)
    if not target.exists() or target.stat().st_size != source.stat().st_size:
        shutil.copy2(source, target)
        return target, True
    return target, False


def upsert_media(relative, public_url, filename, mime, size, alt_text):
    return psql_rows(
        f"""
insert into media_files ("FileName", "StoragePath", "PublicUrl", "ContentType", "Size", "AltText", "CreatedAt")
values ({sql(filename)}, {sql(relative)}, {sql(public_url)}, {sql(mime)}, {size}, {sql(alt_text)}, now())
on conflict ("StoragePath") do update set
    "PublicUrl" = excluded."PublicUrl",
    "ContentType" = excluded."ContentType",
    "Size" = excluded."Size",
    "AltText" = coalesce(media_files."AltText", excluded."AltText")
returning "Id";
"""
    )[0][0]


def delete_orphan_media(media_id):
    run_psql(
        f"""
delete from media_files m
where m."Id" = {int(media_id)}
  and not exists (select 1 from posts p where p."FeaturedImageId" = m."Id")
  and not exists (select 1 from prompt_inputs pi where pi."MediaFileId" = m."Id");
"""
    )


def main():
    rows = psql_rows(
        """
select
  p."Id",
  p."Slug",
  coalesce(p."PublishedAt", p."CreatedAt")::text,
  coalesce(p."TitleEn", p."TitleTr", p."TitlePt", p."Title") as title,
  coalesce(pi."ImageFilePath", '') as image_file_path,
  coalesce(p."FeaturedImageId"::text, '') as featured_image_id
from posts p
join prompt_posts pp on pp."PostId" = p."Id"
join prompt_inputs pi on pi."Id" = pp."PromptInputId"
where coalesce(pi."ImageFilePath", '') <> ''
order by coalesce(p."PublishedAt", p."CreatedAt"), p."Id";
"""
    )

    copied = 0
    updated = 0
    inserted = 0
    missing = []

    for post_id, slug, published_at, title, image_path, featured_image_id in rows:
        source = source_path(image_path)
        if source is None:
            missing.append(f"{post_id}\t{image_path}")
            continue

        relative = target_relative(published_at, slug, source)
        target, did_copy = copy_file(source, relative)
        copied += 1 if did_copy else 0
        public_url = f"{PUBLIC_PREFIX}/{relative}"
        size = target.stat().st_size
        filename = target.name
        mime = content_type(target)
        alt_text = (title or slug)[:500]

        media_id = upsert_media(relative, public_url, filename, mime, size, alt_text)

        if featured_image_id:
            if int(featured_image_id) != int(media_id):
                run_psql(f'update posts set "FeaturedImageId" = {int(media_id)} where "Id" = {int(post_id)};')
                delete_orphan_media(featured_image_id)
                updated += 1
                continue

            run_psql(
                f"""
update media_files
set "FileName" = {sql(filename)},
    "StoragePath" = {sql(relative)},
    "PublicUrl" = {sql(public_url)},
    "ContentType" = {sql(mime)},
    "Size" = {size},
    "AltText" = coalesce("AltText", {sql(alt_text)})
where "Id" = {int(featured_image_id)};
"""
            )
            updated += 1
            continue

        run_psql(f'update posts set "FeaturedImageId" = {int(media_id)} where "Id" = {int(post_id)};')
        inserted += 1

    print(f"rows={len(rows)}")
    print(f"copied={copied}")
    print(f"media_updated={updated}")
    print(f"media_inserted={inserted}")
    print(f"missing={len(missing)}")
    for item in missing[:30]:
        print(f"missing: {item}")


if __name__ == "__main__":
    main()
