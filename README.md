# autopress-backend

This folder is the AutoPress backend foundation. It keeps the content-generation
console app under `src/iprompt-backend`, and adds the layered
AutoPress CMS API plus WordPress import flow.

This project is a .NET Console application that generates prompts, articles, and
images from a content calendar and manages the WordPress / Pinterest / X /
Instagram publishing flow.

In addition to the existing console application, the repo now also includes the
new CMS API infrastructure aligned with the `template.backend` layering model.
See [ARCHITECTURE.md](ARCHITECTURE.md) for details.

## CMS API Quick Start

```bash
cd "$HOME/httpdocs/autopress/autopress-backend"
psql -d postgres -c "create role autopress with login password 'autopress';"
psql -d postgres -c "create database autopress owner autopress;"
psql 'postgresql://autopress:autopress@localhost/autopress' -f artifacts/local-schema.sql
dotnet tool restore
dotnet run --project src/AutoPress.Api.Server/AutoPress.Api.Server.csproj --urls http://127.0.0.1:5088
```

API health check: `GET /healthz`

Core endpoints:

- `GET /api/posts`
- `GET /api/posts/{slug}`
- `POST /api/posts`
- `PUT /api/posts/{id}`
- `DELETE /api/posts/{id}`
- `POST /api/media`
- `GET /api/taxonomy/categories`
- `GET /api/taxonomy/tags`
- `POST /api/import/wordpress`

Files are stored in `src/uploads` instead of WebDAV.
The API does not apply migrations automatically on startup by default.

## Requirements

- .NET SDK `10.0` (`net10.0`)

## Working Directory and Files

For practical use, run commands from the `autopress` root:

- `$HOME/httpdocs/autopress/promt_special.csv`
- `$HOME/httpdocs/autopress/prompt.txt`
- output folder: `$HOME/httpdocs/autopress/files`
- publish list: `$HOME/httpdocs/autopress/prompts_publish_list.csv`

## Setup

Create the `.env` file from `autopress-backend/.env.example`.

```bash
cd "$HOME/httpdocs/autopress/autopress-backend"
cp .env.example .env
```

## Main Flow

### 1) Prompt generation

```bash
cd "$HOME/httpdocs/autopress"
dotnet run --project autopress-backend/src/iprompt-backend/iprompt-backend.csproj -- \
  promt_special.csv \
  files \
  "$(pwd)/prompts_publish_list.csv" \
  prompt.txt
```

### 2) Article generation (Gemini)

```bash
dotnet run --project autopress-backend/src/iprompt-backend/iprompt-backend.csproj -- \
  generate-articles \
  prompts_publish_list.csv \
  files
```

Options:
- `--date 2026-03-10`
- `--max 5`
- `--api-key ...`
- `--model gemini-flash-latest`

### 3) Image generation

```bash
dotnet run --project autopress-backend/src/iprompt-backend/iprompt-backend.csproj -- \
  generate-images \
  prompts_publish_list.csv \
  files
```

Options:
- `--date 2026-03-10`
- `--max 5`
- `--image-provider gemini|bfl|huggingface|cloudflare|aihorde`
- `--image-model ...`
- `--aspect-ratio 1:1|16:9|9:16|4:3|3:4`
- `--api-key ...` (varies by provider)
- `--bfl-api-key ...`
- `--hf-token ...`
- `--cf-api-token ...`
- `--cf-account-id ...`
- `--aihorde-api-key ...`

Notes:
- Image prompt source: `# 13 - GÖRSEL PROMPT` inside the article
- `--aspect-ratio` is not supported for Cloudflare.

### 4) Live AutoPress publishing

The new Eski Pano flow publishes directly to the live AutoPress API. It reads a
`PromptInput`, resolves the active prompt, generates the article with OpenAI,
creates the image with Cloudflare, uploads media, creates the post, marks the
prompt input as `Published`, and links `prompt_posts`.

Required local environment values:

```bash
cp scripts/publish-live.env.example .env.local
# then fill OPENAI_API_KEY if it is not already in .env
```

Publish one prompt input:

```bash
bun scripts/publish-live-prompt-input.mjs 687
```

Publish all planned prompt inputs for a date:

```bash
bun scripts/publish-live-date.mjs 2026-07-24
```

Useful options:
- `--dry-run` generates and prints the planned article payload without publishing.
- `--force` allows already published prompt inputs to be republished.

Shell wrappers are also available:

```bash
./scripts/publish_live_prompt_input.sh 687
./scripts/publish_live_date.sh 2026-07-24
```

### Prompt Cron

In the portal, open **Admin → Prompt Cron** to see the first due prompt on a
day without a published article. **Generate and publish one article** queues
exactly one prompt. The page shows progress and links to the public article
after verification. A failed run can be retried from its last saved stage.

Configure the API server environment with `PromptCron__Enabled=true`,
`PromptCron__EvrenApiKey`, `PromptCron__CloudflareAccountId`, and
`PromptCron__CloudflareApiToken`. The default start date is `2026-10-26`
and the default public origin is `https://eskipano.com`. Override these with
`PromptCron__StartDate` and `PromptCron__PublicBaseUrl` for another installation.
Dates use Europe/Istanbul. The worker is disabled by default and runs only jobs
explicitly queued by an administrator.

### 5) WordPress publishing

```bash
dotnet run --project autopress-backend/src/iprompt-backend/iprompt-backend.csproj -- \
  publish-wordpress \
  prompts_publish_list.csv \
  files \
  --status future
```

Options:
- `--date 2026-03-10`
- `--max 5`
- `--dry-run`
- `--republish`
- `--article-file files/2026-03-10/article-1.txt`
- `--author-id 1`
- `--category-mode match-only|match-or-create`

With script:

```bash
bash autopress-backend/scripts/publish_wordpress.sh 2026-03-10 future --dry-run
```

### 6) Pinterest publishing

```bash
dotnet run --project autopress-backend/src/iprompt-backend/iprompt-backend.csproj -- \
  publish-pinterest \
  prompts_publish_list.csv \
  files
```

Options:
- `--date 2026-03-10`
- `--max 5`
- `--dry-run`
- `--republish`
- `--article-file files/2026-03-10/article-1.txt`
- `--required-daily-count 5`
- `--daily-batch-check off`

### 7) Pinterest manual export

```bash
dotnet run --project autopress-backend/src/iprompt-backend/iprompt-backend.csproj -- \
  publish-pinterest-manual \
  prompts_publish_list.csv \
  files \
  --date 2026-03-10
```

Shortcut:

```bash
cd "$HOME/httpdocs/autopress/autopress-backend"
./scripts/create_pinterest_csv.sh 2026-04-02
```

### 8) X (Twitter) publishing

```bash
dotnet run --project autopress-backend/src/iprompt-backend/iprompt-backend.csproj -- \
  publish-twitter \
  prompts_publish_list.csv \
  files
```

Options:
- `--date 2026-03-10`
- `--max 5`
- `--dry-run`
- `--republish`
- `--article-file files/2026-03-10/article-1.txt`
- `--append-link none|first|last`

### 9) Instagram publishing

```bash
dotnet run --project autopress-backend/src/iprompt-backend/iprompt-backend.csproj -- \
  publish-instagram \
  prompts_publish_list.csv \
  files
```

Options:
- `--date 2026-03-10`
- `--max 5`
- `--dry-run`
- `--republish`
- `--article-file files/2026-03-10/article-1.txt`
- `--image-base-url ...`

## Script Shortcuts

Scripts work from both the `autopress` root and the `autopress-backend` folder. In
scripts that accept a date, if the first parameter is `YYYY-MM-DD`, it is passed
as `--date`; CLI options can be added after it.

```bash
./autopress-backend/scripts/generate_prompts.sh
./autopress-backend/scripts/generate_articles.sh 2026-03-10 --max 5
./autopress-backend/scripts/generate_images.sh 2026-03-10 --image-provider gemini
./autopress-backend/scripts/publish_wordpress.sh 2026-03-10 future --dry-run
./autopress-backend/scripts/publish_pinterest.sh 2026-03-10 --dry-run
./autopress-backend/scripts/create_pinterest_csv.sh 2026-03-10
./autopress-backend/scripts/publish_twitter.sh 2026-03-10 --dry-run
./autopress-backend/scripts/publish_instagram.sh 2026-03-10 --dry-run
```

## Important Environment Variables

### Gemini / image providers

- `GEMINI_API_KEY`
- `BFL_API_KEY`
- `HF_TOKEN` (or `HUGGINGFACE_API_KEY`)
- `CLOUDFLARE_API_TOKEN`
- `CLOUDFLARE_ACCOUNT_ID`
- `AI_HORDE_API_KEY` (or `AIHORDE_API_KEY`)

### WordPress

- `WP_BASE_URL`
- `WP_USERNAME`
- `WP_APP_PASSWORD`
- `WP_DEFAULT_STATUS`
- `WP_AUTHOR_ID`
- `WP_CATEGORY_MAP` (`Category=slug|Category2=slug2`)

### Pinterest

- `PINTEREST_ACCESS_TOKEN`
- `PINTEREST_DEFAULT_BOARD_ID` or `PINTEREST_BOARD_MAP`
- `PINTEREST_USERNAME`
- `PINTEREST_LINK_BASE_URL`
- `PINTEREST_BOARD_SECTION_MAP`
- `PINTEREST_REQUIRED_DAILY_COUNT`
- `PINTEREST_MANUAL_BOARD_MAP`

### X (Twitter)

- `X_BEARER_TOKEN`
- `X_API_KEY`
- `X_API_SECRET`
- `X_ACCESS_TOKEN`
- `X_ACCESS_TOKEN_SECRET`
- `X_USERNAME`
- `X_LINK_BASE_URL`
- `X_APPEND_LINK_MODE`

### Instagram

- `INSTAGRAM_USER_ID`
- `INSTAGRAM_ACCESS_TOKEN`
- `INSTAGRAM_USERNAME`
- `INSTAGRAM_LINK_BASE_URL`
- `INSTAGRAM_IMAGE_BASE_URL`

## Input Format

Expected headers for `promt_special.csv`:
- `Yayin_Tarihi;Kategori;Konu_Basligi`
- optional: `publish_time`

Example:
- `2026-03-08;Zamanın İzinde;Kadınların Tarihte Bıraktığı Sessiz İzler`
- `2026-03-08;14:30;Zamanın İzinde;Kadınların Tarihte Bıraktığı Sessiz İzler`

`prompt.txt` placeholders:
- `{KATEGORİ}`
- `{MAKALE KONUSU}`
- `{MAKALE_KONUSU}`
- `{TARIH}`
- `{TARiH}`

## Outputs

- `files/YYYY-MM-DD/prompt-N.txt`
- `files/YYYY-MM-DD/article-N.txt`
- `files/YYYY-MM-DD/image-N.(png|jpg|jpeg|webp)`
- `files/YYYY-MM-DD/pinterest-N.txt`
- `files/YYYY-MM-DD/pinterest.csv`
- `prompts_publish_list.csv` (main working list)
- `prompts_publish_wp.csv` (records successfully published to WordPress)
- `prompts_publish_social.csv` (Pinterest / X / Instagram results)
