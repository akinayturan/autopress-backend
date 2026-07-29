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
const articleJsonArg = args.find((arg) => arg.startsWith("--article-json="));
const imageArg = args.find((arg) => arg.startsWith("--image="));
const articleJsonPath = articleJsonArg ? articleJsonArg.split("=", 2)[1] : null;
const imagePath = imageArg ? imageArg.split("=", 2)[1] : resolve(repoRoot, "..", "images", `${promptInputId}.jpg`);

if (!promptInputId || !/^\d+$/.test(promptInputId) || !articleJsonPath) {
  fail("Usage: bun scripts/publish-live-prompt-input-local-image.mjs <promptInputId> --article-json=<path> [--image=<path>] [--force]");
}

loadEnv(resolve(repoRoot, ".env"));
loadEnv(resolve(repoRoot, ".env.local"), true);

const config = {
  apiUrl: env("AUTOPRESS_API_URL", "https://eskipano.com/api").replace(/\/$/, ""),
  homeUrl: env("AUTOPRESS_HOME_URL", "https://eskipano.com").replace(/\/$/, ""),
  clientId: env("AUTOPRESS_CLIENT_ID", "autopress-portal"),
  clientSecret: env("AUTOPRESS_CLIENT_SECRET", "autopress-portal-secret"),
  username: env("AUTOPRESS_USERNAME", "admin@autopress.local"),
  password: env("AUTOPRESS_PASSWORD", "autopress")
};

const token = await getToken();
const promptInput = await apiGet(`/prompt-inputs/${promptInputId}`);
if (promptInput.status === "Published" && promptInput.postId && !force) {
  console.log(`PromptInput ${promptInput.id} is already published as post ${promptInput.postId}. Use --force to republish.`);
  process.exit(0);
}

const article = loadArticleJson(articleJsonPath);
const recentPage = await apiGet("/posts?postType=post&includeContent=true&take=100&itemPerPage=-1&sort=createdAt&desc=true");
const qualityReport = validateArticleQuality(article, recentPage.data ?? recentPage.items ?? [], { ignoreSlugs: [promptInput.postSlug] });
if (!qualityReport.ok) {
  fail(`Article quality validation failed:\n- ${qualityReport.errors.join("\n- ")}`);
}
console.log(`Article quality passed: ${JSON.stringify(qualityReport.metrics)}`);

const fullImagePath = resolve(imagePath);
if (!existsSync(fullImagePath)) {
  fail(`Image file not found: ${fullImagePath}`);
}

const publishAt = promptInput.scheduledAt ?? new Date().toISOString();
const isScheduled = new Date(publishAt).getTime() > Date.now();
const slug = normalizeSlug(article.slug || article.titleEn);
const articlePath = `files/${promptInput.promptDate}/article-${promptInput.promptOrder}.txt`;
const imageFileName = `${slug}.jpg`;

console.log(`Uploading local image for PromptInput ${promptInput.id}: ${fullImagePath}`);
const imageBytes = new Uint8Array(readFileSync(fullImagePath));
const media = await uploadMedia(imageBytes, imageFileName, article.imageAltText || article.titleEn, publishAt);

console.log("Creating post...");
const post = await apiPost("/posts", {
  postType: "post",
  title: article.titleEn,
  titleEn: article.titleEn,
  titleTr: article.titleTr,
  titlePt: article.titlePt,
  subtitleEn: article.subtitleEn,
  subtitleTr: article.subtitleTr,
  subtitlePt: article.subtitlePt,
  slug,
  content: article.contentEn,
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
    ? "Scheduled with local AutoPress live publisher and local image."
    : "Published with local AutoPress live publisher and local image."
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

async function uploadMedia(bytes, fileName, altText, folderDate) {
  const form = new FormData();
  form.set("file", new File([bytes], fileName, { type: "image/jpeg" }));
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
