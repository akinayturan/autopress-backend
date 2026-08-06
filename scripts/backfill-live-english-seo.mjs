#!/usr/bin/env bun

import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";

const inputPath = process.argv[2];
if (!inputPath) throw new Error("Usage: bun scripts/backfill-live-english-seo.mjs <records.json>");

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

const records = JSON.parse(readFileSync(resolve(repoRoot, inputPath), "utf8"));
validateRecords(records);

const token = await getToken();
const languagePage = await apiGet("/language?itemPerPage=-1");
const languages = languagePage.data ?? languagePage.items ?? [];
const english = languages.find((language) =>
  (language.language_code ?? language.languageCode ?? language.code)?.toLowerCase() === "en"
  || language.name?.toLowerCase() === "english"
);
if (!english) throw new Error("English language record was not found.");

const report = [];
for (const record of records) {
  const post = await apiGet(`/posts/${record.postId}`);
  const metadataPage = await apiGet(`/seo-metadata?entityType=post&entityId=${post.id}&languageCode=en&itemPerPage=-1`);
  const existing = (metadataPage.data ?? metadataPage.items ?? [])[0];
  if (existing) {
    throw new Error(`Post ${post.id} already has English SEO metadata ${existing.id}; refusing to overwrite it.`);
  }

  const created = await apiPost("/seo-metadata", {
    websiteId: post.websiteId,
    entityType: "post",
    entityId: post.id,
    languageId: english.id,
    title: record.title,
    description: record.description,
    canonicalPath: `/${post.slug}`,
    robots: "index,follow",
    imageMediaFileId: post.featuredImageId
  });

  const verificationPage = await apiGet(`/seo-metadata?entityType=post&entityId=${post.id}&languageCode=en&itemPerPage=-1`);
  const verified = (verificationPage.data ?? verificationPage.items ?? []).find((item) => item.id === created.id);
  if (!verified) throw new Error(`English SEO metadata verification failed for post ${post.id}.`);
  if (verified.title !== record.title || verified.description !== record.description) {
    throw new Error(`English SEO metadata values differ after creation for post ${post.id}.`);
  }

  const item = {
    postId: post.id,
    slug: post.slug,
    status: post.status,
    seoMetadataId: verified.id,
    titleCharacters: verified.title.length,
    descriptionCharacters: verified.description.length,
    canonicalPath: verified.canonicalPath,
    imageMediaFileId: verified.imageMediaFileId
  };
  report.push(item);
  console.log(JSON.stringify(item));
}

console.log(JSON.stringify({ created: report.length, postIds: report.map((item) => item.postId) }));

function validateRecords(items) {
  if (!Array.isArray(items) || !items.length) throw new Error("Input must be a non-empty JSON array.");
  const ids = new Set();
  const titles = new Set();
  const descriptions = new Set();
  for (const item of items) {
    if (!Number.isInteger(item.postId) || item.postId <= 0) throw new Error("Every postId must be a positive integer.");
    if (ids.has(item.postId)) throw new Error(`Duplicate postId: ${item.postId}`);
    if (typeof item.title !== "string" || !item.title.trim()) throw new Error(`Missing title for post ${item.postId}`);
    if (typeof item.description !== "string" || item.description.length < 140 || item.description.length > 160) {
      throw new Error(`Description for post ${item.postId} must be 140–160 characters; received ${item.description?.length ?? 0}.`);
    }
    if (titles.has(item.title)) throw new Error(`Duplicate SEO title: ${item.title}`);
    if (descriptions.has(item.description)) throw new Error(`Duplicate SEO description for post ${item.postId}`);
    ids.add(item.postId);
    titles.add(item.title);
    descriptions.add(item.description);
  }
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
  return apiFetch(path, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });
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
  try {
    return JSON.parse(text);
  } catch {
    return { raw: text };
  }
}
