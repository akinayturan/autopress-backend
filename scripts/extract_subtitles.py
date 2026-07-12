#!/usr/bin/env python3
import csv
import json
import os
import re
import subprocess
import tempfile
from pathlib import Path


DATABASE_URL = os.environ.get("DATABASE_URL", "postgresql://autopress:autopress@localhost/autopress")

EN_SMALL_WORDS = {"a", "an", "and", "as", "at", "but", "by", "for", "from", "in", "into", "nor", "of", "on", "or", "the", "to", "with"}
PT_SMALL_WORDS = {"a", "as", "e", "em", "o", "os", "um", "uma", "de", "da", "das", "do", "dos", "na", "nas", "no", "nos", "por", "que"}


def psql(sql):
    return subprocess.run(
        ["psql", DATABASE_URL, "-At", "-v", "ON_ERROR_STOP=1", "-c", sql],
        check=True,
        text=True,
        capture_output=True,
    ).stdout


def run_psql(sql):
    subprocess.run(["psql", DATABASE_URL, "-v", "ON_ERROR_STOP=1"], input=sql, text=True, check=True)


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

    return "".join(result)[:1000].rstrip()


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


def main():
    run_psql(
        """
alter table posts add column if not exists "SubtitleTr" varchar(1000);
alter table posts add column if not exists "SubtitleEn" varchar(1000);
alter table posts add column if not exists "SubtitlePt" varchar(1000);
"""
    )
    payload = psql(
        """
select coalesce(json_agg(row_to_json(t))::text, '[]')
from (
  select "Id", "SubtitleTr", "SubtitleEn", "SubtitlePt", "ContentTr", "ContentEn", "ContentPt"
  from posts
  order by "Id"
) t;
"""
    )
    rows = json.loads(payload)
    updated = []

    for row in rows:
        subtitle_tr = row.get("SubtitleTr") or ""
        subtitle_en = row.get("SubtitleEn") or ""
        subtitle_pt = row.get("SubtitlePt") or ""
        content_tr = row.get("ContentTr") or ""
        content_en = row.get("ContentEn") or ""
        content_pt = row.get("ContentPt") or ""

        if not subtitle_tr:
            subtitle_tr, content_tr = split_subtitle(content_tr, "tr")
        if not subtitle_en:
            subtitle_en, content_en = split_subtitle(content_en, "en")
        if not subtitle_pt:
            subtitle_pt, content_pt = split_subtitle(content_pt, "pt")

        updated.append({
            "id": row["Id"],
            "subtitle_tr": subtitle_tr,
            "subtitle_en": subtitle_en,
            "subtitle_pt": subtitle_pt,
            "content_tr": content_tr,
            "content_en": content_en,
            "content_pt": content_pt,
        })

    with tempfile.TemporaryDirectory(prefix="autopress-subtitles-") as temp:
        csv_path = Path(temp) / "posts.csv"
        with csv_path.open("w", newline="", encoding="utf-8") as handle:
            writer = csv.DictWriter(handle, fieldnames=["id", "subtitle_tr", "subtitle_en", "subtitle_pt", "content_tr", "content_en", "content_pt"])
            writer.writeheader()
            writer.writerows(updated)

        run_psql(
            f"""
create temporary table subtitle_updates(
  id bigint,
  subtitle_tr text,
  subtitle_en text,
  subtitle_pt text,
  content_tr text,
  content_en text,
  content_pt text
);
\\copy subtitle_updates from '{csv_path}' with (format csv, header true)
update posts p
set "SubtitleTr" = nullif(left(u.subtitle_tr, 1000), ''),
    "SubtitleEn" = nullif(left(u.subtitle_en, 1000), ''),
    "SubtitlePt" = nullif(left(u.subtitle_pt, 1000), ''),
    "ContentTr" = nullif(u.content_tr, ''),
    "ContentEn" = nullif(u.content_en, ''),
    "ContentPt" = nullif(u.content_pt, '')
from subtitle_updates u
where p."Id" = u.id;
"""
        )

    print(f"processed={len(updated)}")
    print(f"subtitle_tr={sum(1 for row in updated if row['subtitle_tr'])}")
    print(f"subtitle_en={sum(1 for row in updated if row['subtitle_en'])}")
    print(f"subtitle_pt={sum(1 for row in updated if row['subtitle_pt'])}")


if __name__ == "__main__":
    main()
