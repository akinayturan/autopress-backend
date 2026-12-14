#!/usr/bin/env bun
import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";

const root = resolve(import.meta.dir, "..");
for (const [file, override] of [[".env", false], [".env.local", true]]) loadEnv(resolve(root, file), override);
const apiUrl = env("AUTOPRESS_API_URL", "https://eskipano.com/api").replace(/\/$/, "");
const homeUrl = env("AUTOPRESS_HOME_URL", "https://eskipano.com").replace(/\/$/, "");
const promptInputId = 857;
const mediaFileId = 1430;
const article = JSON.parse(readFileSync(resolve(root, "artifacts/live-articles/2026-08-28/857.json"), "utf8"));

const form = new FormData();
for (const [key, value] of Object.entries({
  grant_type: "password",
  client_id: env("AUTOPRESS_CLIENT_ID", "autopress-portal"),
  client_secret: env("AUTOPRESS_CLIENT_SECRET", "autopress-portal-secret"),
  username: env("AUTOPRESS_USERNAME", "admin@autopress.local"),
  password: env("AUTOPRESS_PASSWORD", "autopress")
})) form.set(key, value);
const tokenResponse = await fetch(`${apiUrl}/token`, { method: "POST", body: form });
const tokenBody = await readJson(tokenResponse);
if (!tokenResponse.ok) throw new Error(`Token failed: ${JSON.stringify(tokenBody)}`);
const token = tokenBody.access_token;

const prompt = await apiGet(`/prompt-inputs/${promptInputId}`);
if (prompt.status !== "Planned" || prompt.postId) throw new Error(`Prompt is not safely recoverable: ${JSON.stringify({ status: prompt.status, postId: prompt.postId })}`);
const page = await apiGet("/posts?postType=post&includeContent=false&itemPerPage=-1");
const existingPost = (page.data ?? page.items ?? []).find((post) => post.slug === article.slug);

const publishAt = prompt.scheduledAt;
const scheduled = new Date(publishAt).getTime() > Date.now();
let savedPost;
if (existingPost) {
  savedPost = await apiGet(`/posts/${existingPost.id}`);
  if (savedPost.featuredImageId !== mediaFileId || savedPost.titleEn !== article.titleEn) {
    throw new Error(`Existing post ${savedPost.id} does not match the recoverable article and media.`);
  }
} else {
  const post = await apiPost("/posts", {
    postType: "post", titleEn: article.titleEn, titleTr: article.titleTr, titlePt: article.titlePt,
    subtitleEn: article.subtitleEn, subtitleTr: article.subtitleTr, subtitlePt: article.subtitlePt,
    slug: article.slug, contentEn: article.contentEn, contentTr: article.contentTr, contentPt: article.contentPt,
    status: scheduled ? 1 : 2, publishedAt: publishAt, seoTitle: article.seoTitle,
    seoDescription: article.seoDescription, featuredImageId: mediaFileId,
    categoryIds: prompt.categoryId ? [prompt.categoryId] : [], tagIds: []
  });
  savedPost = await apiGet(`/posts/${post.id}`);
}
const mediaPublicUrl = savedPost.featuredImage?.publicUrl ?? savedPost.featuredImage?.access_url;
if (!mediaPublicUrl) throw new Error(`Post ${post.id} does not expose media ${mediaFileId}`);

const updated = await apiPatch(`/prompt-inputs/${promptInputId}`, {
  promptDate: prompt.promptDate, promptTime: prompt.promptTime, promptOrder: prompt.promptOrder,
  promptId: prompt.promptId, categoryId: prompt.categoryId, topicTitle: prompt.topicTitle,
  templateFilePath: prompt.templateFilePath, articleFilePath: `files/${prompt.promptDate}/article-${prompt.promptOrder}.txt`,
  imageFilePath: mediaPublicUrl.replace(/^\//, ""), mediaFileId,
  status: scheduled ? "Scheduled" : "Published", scheduledAt: publishAt
});
const linked = await apiPost(`/prompt-inputs/${promptInputId}/post`, {
  postId: savedPost.id, slug: savedPost.slug, postUrl: `${homeUrl}/${savedPost.slug}`,
  publishedAt: savedPost.publishedAt ?? publishAt,
  publishResult: scheduled ? "Scheduled with recovered Cloudflare media." : "Published with recovered Cloudflare media."
});
console.log(JSON.stringify({ promptInputId: linked.id, status: updated.status, postId: savedPost.id,
  postSlug: savedPost.slug, postUrl: `${homeUrl}/${savedPost.slug}`, mediaId: mediaFileId, mediaUrl: mediaPublicUrl }, null, 2));

function loadEnv(file, override) { if (!existsSync(file)) return; for (const line of readFileSync(file, "utf8").split(/\r?\n/)) { const m = line.trim().match(/^([A-Za-z_][A-Za-z0-9_]*)=(.*)$/); if (m && (override || !process.env[m[1]])) process.env[m[1]] = m[2].trim().replace(/^['"]|['"]$/g, ""); } }
function env(name, fallback) { return process.env[name]?.trim() || fallback; }
async function apiGet(path) { return apiFetch(path, { method: "GET" }); }
async function apiPost(path, body) { return apiFetch(path, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) }); }
async function apiPatch(path, body) { return apiFetch(path, { method: "PATCH", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) }); }
async function apiFetch(path, init) { const response = await fetch(`${apiUrl}${path}`, { ...init, headers: { Authorization: `Bearer ${token}`, ...(init.headers ?? {}) } }); const body = await readJson(response); if (!response.ok) throw new Error(`${init.method} ${path} failed: ${response.status} ${JSON.stringify(body)}`); return body; }
async function readJson(response) { const text = await response.text(); if (!text) return null; try { return JSON.parse(text); } catch { return { raw: text }; } }
