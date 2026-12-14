#!/usr/bin/env bun

import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { validateArticleQuality } from "./lib/article-quality.mjs";

const __dirname = dirname(fileURLToPath(import.meta.url));
const repoRoot = resolve(__dirname, "..");

const args = process.argv.slice(2);
const promptInputId = args.find((arg) => !arg.startsWith("--"));
const force = args.includes("--force");
const dryRun = args.includes("--dry-run");
const articleJsonArg = args.find((arg) => arg.startsWith("--article-json="));
const articleJsonPath = articleJsonArg ? articleJsonArg.split("=", 2)[1] : null;

if (!promptInputId || !/^\d+$/.test(promptInputId)) {
  fail("Usage: bun scripts/publish-live-prompt-input.mjs <promptInputId> [--force] [--dry-run]");
}

loadEnv(resolve(repoRoot, ".env"));
loadEnv(resolve(repoRoot, ".env.local"), true);

const config = {
  apiUrl: env("AUTOPRESS_API_URL", "https://eskipano.com/api").replace(/\/$/, ""),
  homeUrl: env("AUTOPRESS_HOME_URL", "https://eskipano.com").replace(/\/$/, ""),
  clientId: env("AUTOPRESS_CLIENT_ID", "autopress-portal"),
  clientSecret: env("AUTOPRESS_CLIENT_SECRET", "autopress-portal-secret"),
  username: env("AUTOPRESS_USERNAME", "admin@autopress.local"),
  password: env("AUTOPRESS_PASSWORD", "autopress"),
  openaiBaseUrl: env("OPENAI_BASE_URL", "https://api.openai.com/v1").replace(/\/$/, ""),
  openaiApiKey: articleJsonPath ? env("OPENAI_API_KEY", "") : requiredEnv("OPENAI_API_KEY"),
  openaiModel: env("OPENAI_MODEL", "gpt-6-luna"),
  openaiReasoningEffort: env("OPENAI_REASONING_EFFORT", ""),
  cloudflareAccountId: requiredEnv("CLOUDFLARE_ACCOUNT_ID"),
  cloudflareApiToken: requiredEnv("CLOUDFLARE_API_TOKEN")
};

const token = await getToken();
const promptInput = await apiGet(`/prompt-inputs/${promptInputId}`);
if (promptInput.status === "Published" && promptInput.postId && !force) {
  console.log(`PromptInput ${promptInput.id} is already published as post ${promptInput.postId}. Use --force to republish.`);
  process.exit(0);
}

const resolvedPrompt = await apiGet(`/prompt-inputs/${promptInputId}/resolved-prompt`);
console.log(`${articleJsonPath ? "Loading" : "Generating"} article for PromptInput ${promptInput.id}: ${promptInput.topicTitle}`);
const recentPage = await apiGet("/posts?postType=post&includeContent=true&take=100&itemPerPage=-1&sort=createdAt&desc=true");
const recentPosts = recentPage.data ?? recentPage.items ?? [];
let article = articleJsonPath ? loadArticleJson(articleJsonPath) : await generateArticle(resolvedPrompt.content);
let qualityReport;

for (let attempt = 1; attempt <= 3; attempt += 1) {
  qualityReport = validateArticleQuality(article, recentPosts, { ignoreSlugs: [promptInput.postSlug] });
  if (qualityReport.ok) break;

  if (articleJsonPath || attempt === 3) {
    fail(`Article quality validation failed:\n- ${qualityReport.errors.join("\n- ")}`);
  }

  console.warn(`Article quality attempt ${attempt} rejected; regenerating before any media or post operation.`);
  article = await generateArticle(`${resolvedPrompt.content}\n\nQUALITY REJECTION FROM THE PREVIOUS ATTEMPT\nRewrite the article completely. Correct every issue below and do not reuse the rejected wording:\n- ${qualityReport.errors.join("\n- ")}`);
}

console.log(`Article quality passed: ${JSON.stringify(qualityReport.metrics)}`);

const publishAt = promptInput.scheduledAt ?? new Date().toISOString();
const isScheduled = new Date(publishAt).getTime() > Date.now();
const slug = normalizeSlug(article.slug || article.titleEn);
const articlePath = `files/${promptInput.promptDate}/article-${promptInput.promptOrder}.txt`;

if (dryRun) {
  console.log(JSON.stringify({ slug, publishAt, articlePath, article }, null, 2));
  process.exit(0);
}

console.log("Generating Cloudflare image...");
const image = await generateCloudflareImage(article.imagePrompt);

console.log("Uploading media...");
const media = await uploadMedia(image, slug, article.imageAltText || article.titleEn, publishAt);

console.log("Creating post...");
const post = await apiPost("/posts", {
  postType: "post",
  titleEn: article.titleEn,
  titleTr: article.titleTr,
  titlePt: article.titlePt,
  subtitleEn: article.subtitleEn,
  subtitleTr: article.subtitleTr,
  subtitlePt: article.subtitlePt,
  slug,
  contentEn: article.contentEn,
  contentTr: article.contentTr,
  contentPt: article.contentPt,
  status: isScheduled ? 1 : 2,
  publishedAt: publishAt,
  seoTitle: article.seoTitle || article.titleEn,
  seoDescription: article.seoDescription,
  featuredImageId: media.id,
  categoryIds: promptInput.categoryId ? [promptInput.categoryId] : [],
  tagIds: []
});

console.log("Marking prompt input as published...");
const updatedPromptInput = await apiPatch(`/prompt-inputs/${promptInput.id}`, {
  promptDate: promptInput.promptDate,
  promptTime: promptInput.promptTime,
  promptOrder: promptInput.promptOrder,
  promptId: promptInput.promptId,
  categoryId: promptInput.categoryId,
  topicTitle: promptInput.topicTitle,
  templateFilePath: promptInput.templateFilePath,
  articleFilePath: articlePath,
  imageFilePath: media.publicUrl.replace(/^\//, ""),
  mediaFileId: media.id,
  status: isScheduled ? "Scheduled" : "Published",
  scheduledAt: publishAt
});

console.log("Linking prompt input to post...");
const linkedPromptInput = await apiPost(`/prompt-inputs/${promptInput.id}/post`, {
  postId: post.id,
  slug: post.slug,
  postUrl: `${config.homeUrl}/${post.slug}`,
  publishedAt: post.publishedAt ?? publishAt,
  publishResult: isScheduled
    ? "Scheduled with local AutoPress live publisher."
    : "Published with local AutoPress live publisher."
});

const articleSnapshotPath = resolve("/tmp", `autopress-prompt-input-${promptInput.id}-article.json`);
writeFileSync(articleSnapshotPath, JSON.stringify(article, null, 2));

console.log(JSON.stringify({
  promptInputId: linkedPromptInput.id,
  status: updatedPromptInput.status,
  postId: post.id,
  postSlug: post.slug,
  postUrl: `${config.homeUrl}/${post.slug}`,
  mediaId: media.id,
  mediaUrl: media.publicUrl,
  articleSnapshotPath
}, null, 2));

function loadEnv(path, override = false) {
  if (!existsSync(path)) {
    return;
  }

  for (const line of readFileSync(path, "utf8").split(/\r?\n/)) {
    const trimmed = line.trim();
    if (!trimmed || trimmed.startsWith("#")) {
      continue;
    }

    const match = trimmed.match(/^([A-Za-z_][A-Za-z0-9_]*)=(.*)$/);
    if (!match || (!override && process.env[match[1]])) {
      continue;
    }

    process.env[match[1]] = match[2].trim().replace(/^['"]|['"]$/g, "");
  }
}

function env(name, fallback) {
  const value = process.env[name]?.trim();
  return value || fallback;
}

function requiredEnv(name) {
  const value = process.env[name]?.trim();
  if (!value) {
    fail(`${name} is required. Add it to autopress-backend/.env or export it in your shell.`);
  }

  return value;
}

function loadArticleJson(path) {
  const fullPath = resolve(path);
  if (!existsSync(fullPath)) {
    fail(`Article JSON file not found: ${fullPath}`);
  }

  try {
    return JSON.parse(readFileSync(fullPath, "utf8"));
  } catch (error) {
    fail(`Article JSON file could not be parsed: ${error.message}`);
  }
}

async function getToken() {
  const form = new FormData();
  form.set("grant_type", "password");
  form.set("client_id", config.clientId);
  form.set("client_secret", config.clientSecret);
  form.set("username", config.username);
  form.set("password", config.password);

  const response = await fetch(`${config.apiUrl}/token`, {
    method: "POST",
    body: form
  });
  const body = await readJson(response);
  if (!response.ok) {
    fail(`Token request failed: ${response.status} ${JSON.stringify(body)}`);
  }

  return body.access_token;
}

async function apiGet(path) {
  return apiFetch(path, { method: "GET" });
}

async function apiPost(path, body) {
  return apiFetch(path, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });
}

async function apiPatch(path, body) {
  return apiFetch(path, {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });
}

async function apiFetch(path, init) {
  const response = await fetch(`${config.apiUrl}${path}`, {
    ...init,
    headers: {
      Authorization: `Bearer ${token}`,
      ...(init.headers ?? {})
    }
  });
  const body = await readJson(response);
  if (!response.ok) {
    fail(`${init.method} ${path} failed: ${response.status} ${JSON.stringify(body)}`);
  }

  return body;
}

async function readJson(response) {
  const text = await response.text();
  if (!text) {
    return null;
  }

  try {
    return JSON.parse(text);
  } catch {
    return text;
  }
}

async function generateArticle(resolvedPrompt) {
  const systemPrompt = "You are the Eski Pano production writer. Write the original article in English, then translate it into natural Turkish and European Portuguese. Translate the title and subtitle as well. Preserve the facts, tone, and HTML structure of the English original. Return only valid JSON matching the requested schema. Content fields must use only paragraphs and h3 headings.";
  const userPrompt = `${resolvedPrompt}\n\nReturn the final article as structured JSON for the AutoPress CMS. Titles and subtitles must be Capitalized Case according to each language. Use 🇵🇹 conventions for Portuguese, not 🇧🇷.`;

  if (config.openaiBaseUrl !== "https://api.openai.com/v1") {
    return generateArticleViaChatCompletions(systemPrompt, userPrompt);
  }

  const schema = {
    type: "object",
    additionalProperties: false,
    required: [
      "titleEn", "titleTr", "titlePt",
      "subtitleEn", "subtitleTr", "subtitlePt",
      "slug", "seoTitle", "seoDescription",
      "contentEn", "contentTr", "contentPt",
      "imagePrompt", "imageAltText"
    ],
    properties: {
      titleEn: { type: "string" },
      titleTr: { type: "string" },
      titlePt: { type: "string" },
      subtitleEn: { type: "string" },
      subtitleTr: { type: "string" },
      subtitlePt: { type: "string" },
      slug: { type: "string" },
      seoTitle: { type: "string" },
      seoDescription: { type: "string" },
      contentEn: { type: "string" },
      contentTr: { type: "string" },
      contentPt: { type: "string" },
      imagePrompt: { type: "string" },
      imageAltText: { type: "string" }
    }
  };

  const response = await fetch(`${config.openaiBaseUrl}/responses`, {
    method: "POST",
    headers: {
      Authorization: `Bearer ${config.openaiApiKey}`,
      "Content-Type": "application/json"
    },
    body: JSON.stringify({
      model: config.openaiModel,
      input: [
        { role: "system", content: systemPrompt },
        { role: "user", content: userPrompt }
      ],
      text: {
        format: {
          type: "json_schema",
          name: "autopress_article",
          strict: true,
          schema
        }
      }
    })
  });

  const body = await readJson(response);
  if (!response.ok) {
    fail(`OpenAI article generation failed: ${response.status} ${JSON.stringify(body)}`);
  }
  if (body.status !== "completed") {
    fail(`OpenAI did not complete the article: ${body.incomplete_details?.reason ?? body.status}`);
  }

  const text = body.output_text
    ?? body.output?.flatMap((item) => item.content ?? []).find((content) => content.type === "output_text")?.text;

  if (!text) {
    fail(`OpenAI response did not include output_text: ${JSON.stringify(body).slice(0, 1000)}`);
  }

  try {
    return JSON.parse(text);
  } catch (error) {
    fail(`OpenAI response was not parseable JSON: ${error.message}\n${text.slice(0, 1000)}`);
  }
}

async function generateArticleViaChatCompletions(systemPrompt, userPrompt) {
  const schemaInstruction = `Return ONLY a single valid JSON object with these exact string keys:
titleEn, titleTr, titlePt, subtitleEn, subtitleTr, subtitlePt, slug, seoTitle, seoDescription, contentEn, contentTr, contentPt, imagePrompt, imageAltText.
Do not wrap the JSON in markdown fences.`;

  const effort = config.openaiReasoningEffort || "low";
  const payload = {
    model: config.openaiModel,
    stream: true,
    stream_options: { include_usage: true },
    max_tokens: 16384,
    response_format: { type: "json_object" },
    messages: [
      { role: "system", content: `${systemPrompt}\n\n${schemaInstruction}` },
      { role: "user", content: userPrompt }
    ]
  };
  if (effort !== "none") {
    payload.reasoning_effort = effort;
  }

  const response = await fetch(`${config.openaiBaseUrl}/chat/completions`, {
    method: "POST",
    headers: {
      Authorization: `Bearer ${config.openaiApiKey}`,
      "Content-Type": "application/json"
    },
    body: JSON.stringify(payload)
  });

  if (!response.ok) {
    const errorBody = await readJson(response);
    fail(`LLM article generation failed: ${response.status} ${JSON.stringify(errorBody)}`);
  }

  const text = await readChatCompletionStream(response);
  if (!text) {
    fail("LLM stream completed without returning any content.");
  }

  const cleaned = text.trim().replace(/^```json\s*/i, "").replace(/```$/i, "").trim();
  try {
    return JSON.parse(cleaned);
  } catch (error) {
    fail(`LLM response was not parseable JSON: ${error.message}\n${cleaned.slice(0, 1000)}`);
  }
}

async function readChatCompletionStream(response) {
  const reader = response.body.getReader();
  const decoder = new TextDecoder();
  let buffer = "";
  let content = "";

  while (true) {
    const { done, value } = await reader.read();
    if (done) break;
    buffer += decoder.decode(value, { stream: true });
    const lines = buffer.split("\n");
    buffer = lines.pop() ?? "";
    for (const line of lines) {
      const trimmed = line.trim();
      if (!trimmed.startsWith("data: ")) continue;
      const data = trimmed.slice(6);
      if (data === "[DONE]") continue;
      try {
        const parsed = JSON.parse(data);
        const delta = parsed.choices?.[0]?.delta;
        if (delta?.content) {
          content += delta.content;
        }
      } catch {
        // Ignore partial SSE keepalive or non-JSON frames.
      }
    }
  }

  return content;
}

async function generateCloudflareImage(prompt) {
  const form = new FormData();
  form.set("prompt", prompt);
  form.set("width", "1024");
  form.set("height", "768");

  const response = await fetch(
    `https://api.cloudflare.com/client/v4/accounts/${config.cloudflareAccountId}/ai/run/@cf/black-forest-labs/flux-2-klein-4b`,
    {
      method: "POST",
      headers: { Authorization: `Bearer ${config.cloudflareApiToken}` },
      body: form
    }
  );

  const contentType = response.headers.get("content-type") ?? "";
  const bytes = new Uint8Array(await response.arrayBuffer());
  if (!response.ok) {
    fail(`Cloudflare image generation failed: ${response.status} ${new TextDecoder().decode(bytes)}`);
  }

  let imageBytes = bytes;
  if (!contentType.startsWith("image/")) {
    const json = JSON.parse(new TextDecoder().decode(bytes));
    const imageBase64 = json.result?.image ?? json.image;
    if (!imageBase64) {
      fail(`Cloudflare image response did not include an image: ${JSON.stringify(json).slice(0, 1000)}`);
    }
    imageBytes = new Uint8Array(Buffer.from(imageBase64, "base64"));
  }

  const signature = Buffer.from(imageBytes.subarray(0, 12));
  if (signature.subarray(0, 3).toString("hex") === "ffd8ff") {
    return { bytes: imageBytes, extension: "jpg", mimeType: "image/jpeg" };
  }
  if (signature.subarray(0, 8).toString("hex") === "89504e470d0a1a0a") {
    return { bytes: imageBytes, extension: "png", mimeType: "image/png" };
  }
  if (signature.toString("ascii", 0, 4) === "RIFF" && signature.toString("ascii", 8, 12) === "WEBP") {
    return { bytes: imageBytes, extension: "webp", mimeType: "image/webp" };
  }
  fail("Cloudflare returned an unsupported image format.");
}

async function uploadMedia(image, slug, altText, folderDate) {
  const form = new FormData();
  form.set("file", new File([image.bytes], `${slug}.${image.extension}`, { type: image.mimeType }));
  form.set("altText", altText);
  form.set("folderDate", folderDate);

  const response = await fetch(`${config.apiUrl}/media`, {
    method: "POST",
    headers: { Authorization: `Bearer ${token}` },
    body: form
  });
  const body = await readJson(response);
  if (!response.ok) {
    fail(`Media upload failed: ${response.status} ${JSON.stringify(body)}`);
  }

  return body;
}

function normalizeSlug(value) {
  return value
    .toString()
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/ı/g, "i")
    .replace(/ğ/g, "g")
    .replace(/ü/g, "u")
    .replace(/ş/g, "s")
    .replace(/ö/g, "o")
    .replace(/ç/g, "c")
    .replace(/[^a-zA-Z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "")
    .toLowerCase()
    .slice(0, 120);
}

function fail(message) {
  console.error(message);
  process.exit(1);
}
