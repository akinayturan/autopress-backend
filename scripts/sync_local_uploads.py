#!/usr/bin/env python3
import os
import re
import shutil
import subprocess
from pathlib import Path
from urllib.parse import urlparse


DATABASE_URL = os.environ.get("DATABASE_URL", "postgresql://autopress:autopress@localhost/autopress")
SOURCE_DIR = Path(os.environ.get("SOURCE_UPLOADS_DIR", "../files/other/uploads"))
TARGET_DIR = Path(os.environ.get("TARGET_UPLOADS_DIR", "src/AutoPress.Api.Server/uploads"))
PUBLIC_PREFIX = os.environ.get("PUBLIC_UPLOADS_PREFIX", "/uploads")
YEAR = os.environ.get("UPLOADS_YEAR", "2026")


SIZE_SUFFIX_RE = re.compile(r"-(\d{2,5})x(\d{2,5})(?=\.[^.]+$)")


def psql_tsv(sql):
    result = subprocess.run(
        ["psql", DATABASE_URL, "-At", "-F", "\t", "-v", "ON_ERROR_STOP=1", "-c", sql],
        check=True,
        text=True,
        capture_output=True,
    )
    return [line.split("\t") for line in result.stdout.splitlines() if line.strip()]


def sql_literal(value):
    return "'" + value.replace("'", "''") + "'"


def relative_from_url(value):
    parsed = urlparse(value or "")
    marker = "/wp-content/uploads/"
    if marker in parsed.path:
        return parsed.path.split(marker, 1)[1].lstrip("/")
    if parsed.path.startswith("/uploads/"):
        return parsed.path.split("/uploads/", 1)[1].lstrip("/")
    return parsed.path.lstrip("/")


def source_path_for(relative_path):
    parts = Path(relative_path).parts
    if len(parts) >= 3 and parts[0] == YEAR:
        month = parts[1]
        filename = parts[-1]
    elif len(parts) >= 2:
        month = parts[-2]
        filename = parts[-1]
    else:
        month = ""
        filename = parts[-1] if parts else ""

    exact = SOURCE_DIR / month / filename
    if exact.exists():
        return exact, f"{YEAR}/{month}/{filename}"

    stem = SIZE_SUFFIX_RE.sub("", Path(filename).stem)
    suffix = Path(filename).suffix.lower()
    candidates = [
        item for item in (SOURCE_DIR / month).glob(f"{stem}*{suffix}")
        if item.is_file()
    ]
    originals = [item for item in candidates if SIZE_SUFFIX_RE.search(item.name) is None]
    pool = originals or candidates
    if not pool:
        return None, f"{YEAR}/{month}/{filename}"

    chosen = max(pool, key=lambda item: item.stat().st_size)
    return chosen, f"{YEAR}/{month}/{chosen.name}"


def copy_file(source, relative_target):
    target = TARGET_DIR / relative_target
    target.parent.mkdir(parents=True, exist_ok=True)
    if not target.exists() or target.stat().st_size != source.stat().st_size:
        shutil.copy2(source, target)
    return target


def main():
    rows = psql_tsv('select "Id", "StoragePath", "PublicUrl" from media_files order by "Id";')
    updates = []
    copied = 0
    missing = []

    for media_id, storage_path, public_url in rows:
        relative = relative_from_url(storage_path or public_url)
        source, target_relative = source_path_for(relative)
        if source is None:
            missing.append(relative)
            continue

        target = copy_file(source, target_relative)
        copied += 1
        updates.append((media_id, target_relative, f"{PUBLIC_PREFIX.rstrip('/')}/{target_relative}", target.stat().st_size, target.name))

    if updates:
        values = ",\n".join(
            f"({media_id}::bigint, {sql_literal(storage)}::text, {sql_literal(public)}::text, {size}::bigint, {sql_literal(filename)}::text)"
            for media_id, storage, public, size, filename in updates
        )
        sql = f"""
with updated("Id", "StoragePath", "PublicUrl", "Size", "FileName") as (
  values
  {values}
)
update media_files m
set "StoragePath" = updated."StoragePath",
    "PublicUrl" = updated."PublicUrl",
    "Size" = updated."Size",
    "FileName" = updated."FileName"
from updated
where m."Id" = updated."Id";

update posts
set "Content" = replace(replace("Content", 'https://eskipano.com/wp-content/uploads/2026/', '/uploads/2026/'), 'http://eskipano.com/wp-content/uploads/2026/', '/uploads/2026/'),
    "ContentTr" = case when "ContentTr" is null then null else replace(replace("ContentTr", 'https://eskipano.com/wp-content/uploads/2026/', '/uploads/2026/'), 'http://eskipano.com/wp-content/uploads/2026/', '/uploads/2026/') end,
    "ContentEn" = case when "ContentEn" is null then null else replace(replace("ContentEn", 'https://eskipano.com/wp-content/uploads/2026/', '/uploads/2026/'), 'http://eskipano.com/wp-content/uploads/2026/', '/uploads/2026/') end,
    "ContentPt" = case when "ContentPt" is null then null else replace(replace("ContentPt", 'https://eskipano.com/wp-content/uploads/2026/', '/uploads/2026/'), 'http://eskipano.com/wp-content/uploads/2026/', '/uploads/2026/') end;
"""
        subprocess.run(["psql", DATABASE_URL, "-v", "ON_ERROR_STOP=1"], input=sql, text=True, check=True)

    print(f"copied={copied}")
    print(f"updated={len(updates)}")
    print(f"missing={len(missing)}")
    for item in missing[:30]:
        print(f"missing: {item}")


if __name__ == "__main__":
    main()
