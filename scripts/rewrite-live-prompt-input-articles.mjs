#!/usr/bin/env bun

import { existsSync, mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { validateArticleQuality } from "./lib/article-quality.mjs";

const useArticleJson = process.argv.includes("--article-json");
const ids = process.argv.slice(2).filter((arg) => !arg.startsWith("--"));
if (!ids.length || !ids.every((id) => /^\d+$/.test(id))) {
  throw new Error("Usage: bun scripts/rewrite-live-prompt-input-articles.mjs <promptInputId>...");
}

const repoRoot = resolve(import.meta.dir, "..");
loadEnv(resolve(repoRoot, ".env"));
loadEnv(resolve(repoRoot, ".env.local"), true);

const config = {
  apiUrl: env("AUTOPRESS_API_URL", "https://eskipano.com/api").replace(/\/$/, ""),
  clientId: env("AUTOPRESS_CLIENT_ID", "autopress-portal"),
  clientSecret: env("AUTOPRESS_CLIENT_SECRET", "autopress-portal-secret"),
  username: env("AUTOPRESS_USERNAME", "admin@autopress.local"),
  password: env("AUTOPRESS_PASSWORD", "autopress")
};

const token = await getToken();
const languagesPage = await apiGet("/language?itemPerPage=-1");
const languages = languagesPage.data ?? languagesPage.items ?? [];
const english = languages.find((language) =>
  (language.language_code ?? language.languageCode ?? language.code)?.toLowerCase() === "en"
  || language.name?.toLowerCase() === "english"
);
const recentPage = await apiGet("/posts?postType=post&includeContent=true&take=100&itemPerPage=-1&sort=createdAt&desc=true");
const recentPosts = recentPage.data ?? recentPage.items ?? [];

for (const id of ids) {
  const promptInput = await apiGet(`/prompt-inputs/${id}`);
  if (!promptInput.postId || !promptInput.postSlug || !promptInput.mediaFileId) {
    throw new Error(`PromptInput ${id} is not linked to a post and media.`);
  }

  const currentPost = await apiGet(`/posts/${promptInput.postId}`);
  console.log(`Rewriting PromptInput ${id} in place: post ${currentPost.id}, slug ${currentPost.slug}`);

  const artifactDir = resolve(repoRoot, `artifacts/live-articles/${promptInput.promptDate}`);
  const artifactPath = resolve(artifactDir, `${id}.json`);
  let article;

  if (useArticleJson) {
    if (!existsSync(artifactPath)) throw new Error(`Article JSON not found: ${artifactPath}`);
    article = JSON.parse(readFileSync(artifactPath, "utf8"));
    const quality = validateArticleQuality(article, recentPosts, { ignoreSlugs: [currentPost.slug] });
    if (!quality.ok) throw new Error(`Quality validation failed for PromptInput ${id}:\n- ${quality.errors.join("\n- ")}`);
    console.log(`Article quality passed: ${JSON.stringify(quality.metrics)}`);
  } else {
    const child = Bun.spawn([
      "bun", "scripts/publish-live-prompt-input.mjs", id, "--force", "--dry-run"
    ], {
      cwd: repoRoot,
      env: process.env,
      stdout: "pipe",
      stderr: "pipe"
    });

    const [stdout, stderr, exitCode] = await Promise.all([
      new Response(child.stdout).text(),
      new Response(child.stderr).text(),
      child.exited
    ]);

    if (stderr.trim()) console.warn(stderr.trim());
    if (exitCode !== 0) throw new Error(`Generation failed for PromptInput ${id}:\n${stdout}\n${stderr}`);

    const marker = stdout.lastIndexOf('\n{\n  "slug"');
    if (marker < 0) throw new Error(`Could not parse dry-run output for PromptInput ${id}:\n${stdout.slice(-2000)}`);
    article = JSON.parse(stdout.slice(marker + 1)).article;
  }

  // Preserve public identity and media while replacing all editorial fields.
  article.slug = currentPost.slug;

  mkdirSync(artifactDir, { recursive: true });
  writeFileSync(artifactPath, `${JSON.stringify(article, null, 2)}\n`);

  const updatedPost = await apiPatch(`/posts/${currentPost.id}`, {
    websiteId: currentPost.websiteId,
    postType: currentPost.postType ?? "post",
    title: article.titleEn,
    titleEn: article.titleEn,
    titleTr: article.titleTr,
    titlePt: article.titlePt,
    subtitleEn: article.subtitleEn,
    subtitleTr: article.subtitleTr,
    subtitlePt: article.subtitlePt,
    slug: currentPost.slug,
    content: article.contentEn,
    contentEn: article.contentEn,
    contentTr: article.contentTr,
    contentPt: article.contentPt,
    status: promptInput.status === "Scheduled" ? 1 : 2,
    publishedAt: currentPost.publishedAt ?? promptInput.scheduledAt,
    featuredImageId: promptInput.mediaFileId,
    categoryIds: promptInput.categoryId ? [promptInput.categoryId] : [],
    tagIds: (currentPost.tags ?? []).map((tag) => tag.id)
  });

  if (english) {
    const metadataPage = await apiGet(`/seo-metadata?entityType=post&entityId=${currentPost.id}&languageCode=en&itemPerPage=-1`);
    const metadata = (metadataPage.data ?? metadataPage.items ?? [])[0];
    const seoRequest = {
      websiteId: currentPost.websiteId,
      entityType: "post",
      entityId: currentPost.id,
      languageId: english.id,
      title: article.seoTitle,
      description: article.seoDescription,
      canonicalPath: `/${currentPost.slug}`,
      robots: "index,follow",
      imageMediaFileId: promptInput.mediaFileId
    };
    if (metadata) await apiPatch(`/seo-metadata/${metadata.id}`, seoRequest);
    else await apiPost("/seo-metadata", seoRequest);
  }

  console.log(JSON.stringify({
    promptInputId: promptInput.id,
    postId: updatedPost.id,
    slug: updatedPost.slug,
    contentEnWords: wordCount(article.contentEn),
    contentTrWords: wordCount(article.contentTr),
    contentPtWords: wordCount(article.contentPt),
    seoDescriptionCharacters: article.seoDescription.length,
    artifactPath
  }));
}

function wordCount(html) {
  return html.replace(/<[^>]+>/g, " ").trim().split(/\s+/u).filter(Boolean).length;
}

function loadEnv(path, override = false) {
  if (!existsSync(path)) return;
  for (const line of readFileSync(path, "utf8").split(/\r?\n/)) {
    const match = line.trim().match(/^([A-Za-z_][A-Za-z0-9_]*)=(.*)$/);
    if (match && (override || !process.env[match[1]])) {
      process.env[match[1]] = match[2].trim().replace(/^['"]|['"]$/g, "");
    }
  }
}

function env(name, fallback) {
  return process.env[name]?.trim() || fallback;
}

async function getToken() {
  const form = new FormData();
  form.set("grant_type", "password");
  form.set("client_id", config.clientId);
  form.set("client_secret", config.clientSecret);
  form.set("username", config.username);
  form.set("password", config.password);
  const response = await fetch(`${config.apiUrl}/token`, { method: "POST", body: form });
  const body = await readJson(response);
  if (!response.ok) throw new Error(`Token request failed: ${response.status} ${JSON.stringify(body)}`);
  return body.access_token;
}

async function apiGet(path) {
  return apiFetch(path, { method: "GET" });
}

async function apiPost(path, body) {
  return apiFetch(path, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
}

async function apiPatch(path, body) {
  return apiFetch(path, { method: "PATCH", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
}

async function apiFetch(path, init) {
  const response = await fetch(`${config.apiUrl}${path}`, {
    ...init,
    headers: { Authorization: `Bearer ${token}`, ...(init.headers ?? {}) }
  });
  const body = await readJson(response);
  if (!response.ok) throw new Error(`${init.method} ${path} failed: ${response.status} ${JSON.stringify(body)}`);
  return body;
}

async function readJson(response) {
  const text = await response.text();
  if (!text) return null;
  try { return JSON.parse(text); } catch { return text; }
}
