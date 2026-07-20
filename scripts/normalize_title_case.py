#!/usr/bin/env python3
import csv
import os
import re
import subprocess
import tempfile
from pathlib import Path
from urllib.parse import urlparse


DATABASE_URL = os.environ.get("DATABASE_URL", "postgresql://autopress:autopress@localhost/autopress")
EN_SMALL_WORDS = {"a", "an", "and", "as", "at", "but", "by", "for", "from", "in", "into", "nor", "of", "on", "or", "the", "to", "with"}
PT_SMALL_WORDS = {"a", "as", "e", "em", "o", "os", "um", "uma", "de", "da", "das", "do", "dos", "na", "nas", "no", "nos", "por", "que"}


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
        "-h",
        parsed.hostname or "127.0.0.1",
        "-p",
        str(parsed.port or 5432),
        "-U",
        parsed.username or "",
        "-d",
        parsed.path.lstrip("/"),
    ], env


def psql(query):
    args, env = psql_args()
    return subprocess.run(args + ["-c", query], check=True, text=True, capture_output=True, env=env).stdout


def run_psql(query):
    args, env = psql_args()
    subprocess.run(args, input=query, check=True, text=True, env=env)


def strip_html(value):
    value = re.sub(r"<.*?>", " ", value or "")
    return re.sub(r"\s+", " ", value).strip()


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
    normalized = strip_html(value)
    if not normalized:
        return ""
    small_words = EN_SMALL_WORDS if locale == "en" else PT_SMALL_WORDS if locale == "pt" else set()
    tokens = re.split(r"(\s+)", normalized)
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

    return "".join(result)[:1000].rstrip()


def fetch_rows(table, columns):
    column_sql = ", ".join(f'"{column}"' for column in columns)
    output = psql(f'copy (select "Id", {column_sql} from {table} order by "Id") to stdout with csv header')
    return list(csv.DictReader(output.splitlines()))


def normalize_table(table, columns):
    locales = {"TitleTr": "tr", "TitleEn": "en", "TitlePt": "pt", "SubtitleTr": "tr", "SubtitleEn": "en", "SubtitlePt": "pt"}
    rows = []
    for row in fetch_rows(table, columns):
        updated = {"Id": row["Id"]}
        changed = False
        for column in columns:
            current = row.get(column) or ""
            normalized = title_case(current, locales[column]) if current else ""
            updated[column] = normalized
            changed = changed or current != normalized
        if changed:
            rows.append(updated)

    if not rows:
        print(f"{table}: 0 updated")
        return

    with tempfile.TemporaryDirectory(prefix="autopress-title-case-") as temp:
        path = Path(temp) / f"{table}.csv"
        with path.open("w", encoding="utf-8", newline="") as handle:
            writer = csv.DictWriter(handle, fieldnames=["Id", *columns])
            writer.writeheader()
            writer.writerows(rows)

        set_sql = ", ".join(f'"{column}" = nullif(u."{column}", \'\')' for column in columns)
        column_defs = ", ".join(f'"{column}" text' for column in columns)
        run_psql(
            f"""
create temporary table title_case_updates("Id" bigint primary key, {column_defs});
\\copy title_case_updates from '{path}' with (format csv, header true)
update {table} t
set {set_sql}
from title_case_updates u
where t."Id" = u."Id";
"""
        )

    print(f"{table}: {len(rows)} updated")


def main():
    normalize_table("posts", ["TitleTr", "TitleEn", "TitlePt", "SubtitleTr", "SubtitleEn", "SubtitlePt"])
    normalize_table("pages", ["TitleTr", "TitleEn", "TitlePt"])


if __name__ == "__main__":
    main()
