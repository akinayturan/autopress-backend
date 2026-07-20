#!/usr/bin/env python3
from __future__ import annotations

import csv
import os
import shutil
import subprocess
import tempfile
from pathlib import Path


WORKSPACE_ROOT = Path(__file__).resolve().parents[2]
FILES_ROOT = WORKSPACE_ROOT / "files"
UPLOADS_ROOT = Path(os.environ.get(
    "TARGET_UPLOADS_DIR",
    WORKSPACE_ROOT / "autopress-backend/src/AutoPress.Api.Server/uploads",
)).resolve()
UPLOADS_PREFIX = os.environ.get("PROMPT_UPLOADS_PREFIX", "uploads/prompt-files").strip("/")


def run_psql(sql: str) -> str:
    env = os.environ.copy()
    env.setdefault("PGPASSWORD", "autopress")
    command = [
        "psql",
        "-h", env.get("AUTOPRESS_DB_HOST", "127.0.0.1"),
        "-p", env.get("AUTOPRESS_DB_PORT", "5432"),
        "-U", env.get("AUTOPRESS_DB_USER", "autopress"),
        "-d", env.get("AUTOPRESS_DB_NAME", "autopress"),
        "-t",
        "-A",
        "-F", "\t",
        "-c", sql,
    ]
    return subprocess.check_output(command, env=env, text=True)


def sql(value: str) -> str:
    return "'" + value.replace("'", "''") + "'"


def resolve_source(raw_path: str) -> Path | None:
    if not raw_path or not raw_path.startswith("files/"):
        return None
    return WORKSPACE_ROOT / raw_path


def target_relative_path(raw_path: str) -> str:
    return f"{UPLOADS_PREFIX}/{raw_path.removeprefix('files/')}"


def copy_file(raw_path: str) -> tuple[str, bool, bool]:
    source = resolve_source(raw_path)
    target_relative = target_relative_path(raw_path)
    target = UPLOADS_ROOT / target_relative.removeprefix("uploads/")

    if source is None or not source.exists():
        return target_relative, False, False

    target.parent.mkdir(parents=True, exist_ok=True)
    existed = target.exists()
    if not existed or source.stat().st_size != target.stat().st_size:
        shutil.copy2(source, target)
        return target_relative, True, existed

    return target_relative, False, True


def main() -> int:
    rows = run_psql(
        """
        select "Id",
               coalesce("ArticleFilePath", '') as article_file_path,
               coalesce("ImageFilePath", '') as image_file_path
        from prompt_inputs
        where coalesce("ArticleFilePath", '') like 'files/%'
           or coalesce("ImageFilePath", '') like 'files/%'
        order by "Id";
        """
    )

    updates: list[dict[str, str]] = []
    copied = 0
    skipped_existing = 0
    missing: list[str] = []

    for line in rows.splitlines():
        if not line.strip():
            continue

        prompt_id, article_path, image_path = line.split("\t")
        update = {"id": prompt_id, "article": "", "image": ""}

        for field, raw_path in (("article", article_path), ("image", image_path)):
            if not raw_path.startswith("files/"):
                continue

            new_path, did_copy, existed = copy_file(raw_path)
            update[field] = new_path
            if did_copy:
                copied += 1
            elif existed:
                skipped_existing += 1
            else:
                missing.append(raw_path)

        updates.append(update)

    with tempfile.TemporaryDirectory() as tmpdir:
        update_csv = Path(tmpdir) / "prompt_file_updates.csv"
        with update_csv.open("w", newline="") as file:
            writer = csv.DictWriter(file, fieldnames=["id", "article", "image"])
            writer.writeheader()
            writer.writerows(updates)

        migration_sql = f"""
        create temp table prompt_file_updates (
            id bigint,
            article text,
            image text
        );

        \\copy prompt_file_updates from '{update_csv.as_posix()}' with (format csv, header true)

        update prompt_inputs pi
        set "ArticleFilePath" = case when u.article <> '' then u.article else pi."ArticleFilePath" end,
            "ImageFilePath" = case when u.image <> '' then u.image else pi."ImageFilePath" end,
            "TemplateFilePath" = case
                when pi."TemplateFilePath" = 'files/other/prompt.txt' then 'db:prompts/article-default'
                else pi."TemplateFilePath"
            end,
            "UpdatedAt" = now()
        from prompt_file_updates u
        where pi."Id" = u.id;

        update prompt_inputs
        set "TemplateFilePath" = 'db:prompts/article-default',
            "UpdatedAt" = now()
        where "TemplateFilePath" = 'files/other/prompt.txt';
        """
        migration_sql_path = Path(tmpdir) / "migrate_prompt_files.sql"
        migration_sql_path.write_text(migration_sql)

        env = os.environ.copy()
        env.setdefault("PGPASSWORD", "autopress")
        subprocess.check_call([
            "psql",
            "-h", env.get("AUTOPRESS_DB_HOST", "127.0.0.1"),
            "-p", env.get("AUTOPRESS_DB_PORT", "5432"),
            "-U", env.get("AUTOPRESS_DB_USER", "autopress"),
            "-d", env.get("AUTOPRESS_DB_NAME", "autopress"),
            "-v", "ON_ERROR_STOP=1",
            "-f", migration_sql_path.as_posix(),
        ], env=env)

    print(f"copied={copied}")
    print(f"skipped_existing={skipped_existing}")
    print(f"updated_rows={len(updates)}")
    print(f"missing={len(missing)}")
    for path in missing[:20]:
        print(f"missing_file={path}")

    return 1 if missing else 0


if __name__ == "__main__":
    raise SystemExit(main())
