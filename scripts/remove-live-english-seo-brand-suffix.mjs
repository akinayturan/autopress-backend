#!/usr/bin/env bun

import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";

const repoRoot = resolve(import.meta.dir, "..");
loadEnv(resolve(repoRoot, ".env"));
loadEnv(resolve(repoRoot, ".env.local"), true);

const apiUrl = (process.env.AUTOPRESS_API_URL?.trim() || "https://eskipano.com/api").replace(/\/$/, "");
const token = await getToken();
const page = await apiGet("/seo-metadata?entityType=post&languageCode=en&itemPerPage=-1");
const metadata = page.data ?? page.items ?? [];
const targets = metadata.filter((item) => /\s*\|\s*Eski Pano\s*$/iu.test(item.title ?? ""));

let completed = 0;
await runPool(targets, 5, async (item) => {
  const title = item.title.replace(/\s*\|\s*Eski Pano\s*$/iu, "").trim();
  const updated = await apiPatch(`/seo-metadata/${item.id}`, {
    websiteId: item.websiteId,
    entityType: item.entityType,
    entityId: item.entityId,
    languageId: item.languageId,
    title,
    description: item.description,
    canonicalPath: item.canonicalPath,
    robots: item.robots,
    imageMediaFileId: item.imageMediaFileId
  });
  if (updated.title !== title) throw new Error(`Title verification failed for post ${item.entityId}.`);
  completed += 1;
  if (completed % 25 === 0 || completed === targets.length) {
    console.log(JSON.stringify({ completed, total: targets.length }));
  }
});

const verificationPage = await apiGet("/seo-metadata?entityType=post&languageCode=en&itemPerPage=-1");
const remaining = (verificationPage.data ?? verificationPage.items ?? [])
  .filter((item) => /\s*\|\s*Eski Pano\s*$/iu.test(item.title ?? ""));
console.log(JSON.stringify({ updated: completed, remainingBrandSuffixIds: remaining.map((item) => item.entityId) }));
if (remaining.length) process.exit(1);

async function runPool(items, concurrency, worker) {
  let next = 0;
  async function run() {
    while (next < items.length) {
      const index = next++;
      await worker(items[index]);
    }
  }
  await Promise.all(Array.from({ length: concurrency }, run));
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

async function getToken() {
  const form = new FormData();
  form.set("grant_type", "password");
  form.set("client_id", process.env.AUTOPRESS_CLIENT_ID?.trim() || "autopress-portal");
  form.set("client_secret", process.env.AUTOPRESS_CLIENT_SECRET?.trim() || "autopress-portal-secret");
  form.set("username", process.env.AUTOPRESS_USERNAME?.trim() || "admin@autopress.local");
  form.set("password", process.env.AUTOPRESS_PASSWORD?.trim() || "autopress");
  const response = await fetch(`${apiUrl}/token`, { method: "POST", body: form });
  const body = await response.json();
  if (!response.ok) throw new Error(`Token request failed: ${response.status}`);
  return body.access_token;
}

async function apiGet(path) {
  return apiFetch(path, { method: "GET" });
}

async function apiPatch(path, body) {
  return apiFetch(path, {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });
}

async function apiFetch(path, init) {
  const response = await fetch(`${apiUrl}${path}`, {
    ...init,
    headers: { Authorization: `Bearer ${token}`, ...(init.headers ?? {}) }
  });
  const text = await response.text();
  const body = text ? JSON.parse(text) : null;
  if (!response.ok) throw new Error(`${init.method} ${path} failed: ${response.status} ${text}`);
  return body;
}
