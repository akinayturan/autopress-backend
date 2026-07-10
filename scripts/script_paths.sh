#!/usr/bin/env bash

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

cd "$PROJECT_ROOT"

if [[ -f "../prompts_publish_list.csv" ]]; then
  PUBLISH_LIST_PATH="$PROJECT_ROOT/../prompts_publish_list.csv"
elif [[ -f "prompts_publish_list.csv" ]]; then
  PUBLISH_LIST_PATH="$PROJECT_ROOT/prompts_publish_list.csv"
else
  PUBLISH_LIST_PATH="$PROJECT_ROOT/../prompts_publish_list.csv"
fi

PUBLISH_LIST_DIR="$(cd "$(dirname "$PUBLISH_LIST_PATH")" && pwd)"

if [[ -d "$PUBLISH_LIST_DIR/files" ]]; then
  FILES_DIR="$PUBLISH_LIST_DIR/files"
elif [[ -d "files" ]]; then
  FILES_DIR="$PROJECT_ROOT/files"
else
  FILES_DIR="$PUBLISH_LIST_DIR/files"
fi

if [[ -f "../promt_special.csv" ]]; then
  SOURCE_CSV_PATH="$PROJECT_ROOT/../promt_special.csv"
elif [[ -f "promt_special.csv" ]]; then
  SOURCE_CSV_PATH="$PROJECT_ROOT/promt_special.csv"
else
  SOURCE_CSV_PATH="$PROJECT_ROOT/../promt_special.csv"
fi

if [[ -f "../prompt.txt" ]]; then
  PROMPT_TEMPLATE_PATH="$PROJECT_ROOT/../prompt.txt"
elif [[ -f "prompt.txt" ]]; then
  PROMPT_TEMPLATE_PATH="$PROJECT_ROOT/prompt.txt"
else
  PROMPT_TEMPLATE_PATH="$PROJECT_ROOT/../prompt.txt"
fi
