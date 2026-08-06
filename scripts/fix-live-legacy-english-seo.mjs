#!/usr/bin/env bun

import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";

const applyChanges = process.argv.includes("--apply");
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
const [postsPage, metadataPage] = await Promise.all([
  apiGet("/posts?postType=post&includeContent=true&itemPerPage=-1"),
  apiGet("/seo-metadata?entityType=post&languageCode=en&itemPerPage=-1")
]);

const posts = postsPage.data ?? postsPage.items ?? [];
const metadata = metadataPage.data ?? metadataPage.items ?? [];
const postsById = new Map(posts.map((post) => [post.id, post]));
const targets = metadata
  .map((seo) => ({ seo, post: postsById.get(seo.entityId) }))
  .filter(({ seo, post }) =>
    post
    && !normalize(seo.description)
    && normalize(post.titleEn)
    && normalize(post.contentEn)
  )
  .map(({ seo, post }) => ({
    post,
    seo,
    title: buildSeoTitle(post),
    description: buildSeoDescription(post.contentEn, post.subtitleEn)
  }))
  .sort((a, b) => a.post.id - b.post.id);

makeTitlesUnique(targets);
makeDescriptionsUnique(targets);
validateTargets(targets);

const summary = {
  mode: applyChanges ? "apply" : "dry-run",
  posts: posts.length,
  englishSeoRecords: metadata.length,
  targets: targets.length,
  postIdRange: targets.length ? [targets[0].post.id, targets.at(-1).post.id] : [],
  descriptionLengthRange: targets.length
    ? [Math.min(...targets.map((item) => item.description.length)), Math.max(...targets.map((item) => item.description.length))]
    : [],
  titlesOver70Characters: targets.filter((item) => item.title.length > 70).map((item) => item.post.id),
  duplicateTitles: duplicates(targets.map((item) => item.title)),
  duplicateDescriptions: duplicates(targets.map((item) => item.description))
};
console.log(JSON.stringify(summary));

for (const item of sample(targets, 20)) {
  console.log(JSON.stringify({
    postId: item.post.id,
    slug: item.post.slug,
    oldTitle: item.seo.title,
    title: item.title,
    description: item.description,
    descriptionCharacters: item.description.length
  }));
}

if (!applyChanges) process.exit(0);
if (targets.length !== 440) {
  throw new Error(`Safety check failed: expected exactly 440 untouched legacy records, found ${targets.length}.`);
}

let completed = 0;
await runPool(targets, 5, async (item) => {
  const updated = await apiPatch(`/seo-metadata/${item.seo.id}`, {
    websiteId: item.seo.websiteId,
    entityType: item.seo.entityType,
    entityId: item.seo.entityId,
    languageId: item.seo.languageId,
    title: item.title,
    description: item.description,
    canonicalPath: item.seo.canonicalPath || `/${item.post.slug}`,
    robots: item.seo.robots || "index,follow",
    imageMediaFileId: item.seo.imageMediaFileId ?? item.post.featuredImageId
  });
  if (updated.title !== item.title || updated.description !== item.description) {
    throw new Error(`Verification failed in PATCH response for SEO metadata ${item.seo.id}.`);
  }
  completed += 1;
  console.log(JSON.stringify({ completed, postId: item.post.id, seoMetadataId: updated.id, slug: item.post.slug }));
});

const verificationPage = await apiGet("/seo-metadata?entityType=post&languageCode=en&itemPerPage=-1");
const verifiedMetadata = verificationPage.data ?? verificationPage.items ?? [];
const verifiedById = new Map(verifiedMetadata.map((item) => [item.id, item]));
const failures = targets.filter((item) => {
  const verified = verifiedById.get(item.seo.id);
  return !verified
    || verified.title !== item.title
    || verified.description !== item.description
    || verified.canonicalPath !== (item.seo.canonicalPath || `/${item.post.slug}`)
    || verified.imageMediaFileId !== (item.seo.imageMediaFileId ?? item.post.featuredImageId);
});
const remainingLegacy = verifiedMetadata.filter((seo) => {
  const post = postsById.get(seo.entityId);
  return post && !normalize(seo.description);
});

console.log(JSON.stringify({
  updated: completed,
  verificationFailures: failures.map((item) => item.post.id),
  remainingLegacy: remainingLegacy.map((item) => item.entityId)
}));
if (failures.length || remainingLegacy.length) process.exit(1);

function buildSeoTitle(post) {
  const overrides = new Map([
    [24, "Handmade Ice Cream and Fruit Syrups | Eski Pano"],
    [80, "Summer Ice Cream and Childhood Memory | Eski Pano"],
    [73, "The Travel-Worn Leather Suitcase | Eski Pano"],
    [89, "Vintage Leather Suitcases and Design | Eski Pano"],
    [75, "Ramadan Sherbet at Old Iftar Tables | Eski Pano"],
    [87, "Ottoman Sherbet and Iftar Hospitality | Eski Pano"],
    [411, "Old Amusement Park Lights and City Memory | Eski Pano"],
    [431, "The Quiet Habits of Old Amusement Parks | Eski Pano"]
  ]);
  if (overrides.has(post.id)) return overrides.get(post.id);

  const title = capitalizeFirst(normalize(post.titleEn));
  const branded = `${title} | Eski Pano`;
  if (branded.length <= 65) return branded;

  const firstClause = title.split(":", 1)[0].trim();
  const brandedClause = `${firstClause} | Eski Pano`;
  if (firstClause.length >= 12 && brandedClause.length <= 65) return brandedClause;

  return title;
}

function buildSeoDescription(html, subtitleEn) {
  const text = stripHtml(html);
  const subtitle = normalize(subtitleEn).replace(/[.!?]+$/u, "");
  if (subtitle.length >= 70 && subtitle.length <= 155) {
    return buildSeoDescriptionFromText(`${subtitle}. ${text}`);
  }
  return buildSeoDescriptionFromText(text, subtitle);
}

function buildSeoDescriptionFromText(text, fallbackText = "") {
  const sentences = segmentSentences(text);
  let candidate = "";
  for (const sentence of sentences) {
    const next = normalize(`${candidate} ${sentence}`);
    if (next.length <= 160) {
      candidate = next;
      if (candidate.length >= 140) break;
      continue;
    }
    if (candidate.length < 140) candidate = truncate(next, 160);
    break;
  }
  if (candidate.length < 140) {
    candidate = truncate(normalize(`${fallbackText}. ${text}`), 160);
  }
  if (candidate.length < 140) throw new Error(`Unable to build a 140-character description from: ${text.slice(0, 120)}`);
  return candidate;
}

function makeDescriptionsUnique(items) {
  const used = new Set();
  for (const item of items) {
    if (used.has(item.description)) {
      const editorialLead = normalize(`${item.post.titleEn}. ${item.post.subtitleEn ?? ""}. ${stripHtml(item.post.contentEn)}`);
      item.description = buildSeoDescriptionFromText(editorialLead);
    }
    if (used.has(item.description)) {
      throw new Error(`Could not create a unique description for post ${item.post.id}.`);
    }
    used.add(item.description);
  }
}

function makeTitlesUnique(items) {
  const used = new Set();
  for (const item of items) {
    if (used.has(item.title)) item.title = capitalizeFirst(normalize(item.post.titleEn));
    if (used.has(item.title)) {
      throw new Error(`Could not create a unique SEO title for post ${item.post.id}.`);
    }
    used.add(item.title);
  }
}

function segmentSentences(text) {
  if (typeof Intl.Segmenter === "function") {
    const segmenter = new Intl.Segmenter("en", { granularity: "sentence" });
    return [...segmenter.segment(text)].map((item) => normalize(item.segment)).filter(Boolean);
  }
  return text.split(/(?<=[.!?])\s+/u).map(normalize).filter(Boolean);
}

function truncate(text, maxLength) {
  if (text.length <= maxLength) return text;
  const slice = text.slice(0, maxLength - 1);
  const boundary = slice.lastIndexOf(" ");
  return `${slice.slice(0, boundary > 120 ? boundary : slice.length).replace(/[,:;.!?\s]+$/u, "")}…`;
}

function stripHtml(html) {
  return decodeEntities(String(html))
    .replace(/<[^>]+>/gu, " ")
    .replace(/\s+/gu, " ")
    .trim();
}

function decodeEntities(value) {
  return value
    .replace(/&nbsp;/giu, " ")
    .replace(/&amp;/giu, "&")
    .replace(/&quot;/giu, "\"")
    .replace(/&#39;|&apos;/giu, "'")
    .replace(/&lt;/giu, "<")
    .replace(/&gt;/giu, ">");
}

function normalize(value) {
  return String(value ?? "").replace(/\s+/gu, " ").trim();
}

function capitalizeFirst(value) {
  if (!value) return value;
  return `${value[0].toLocaleUpperCase("en-US")}${value.slice(1)}`;
}

function validateTargets(items) {
  const descriptions = new Set();
  const titles = new Set();
  for (const item of items) {
    if (!item.title) throw new Error(`Missing English SEO title for post ${item.post.id}.`);
    if (item.description.length < 140 || item.description.length > 160) {
      throw new Error(`Description length for post ${item.post.id}: ${item.description.length}`);
    }
    if (descriptions.has(item.description)) throw new Error(`Duplicate description detected for post ${item.post.id}.`);
    if (titles.has(item.title)) throw new Error(`Duplicate SEO title detected for post ${item.post.id}: ${item.title}`);
    descriptions.add(item.description);
    titles.add(item.title);
  }
}

function duplicates(values) {
  const seen = new Set();
  const repeated = new Set();
  for (const value of values) {
    if (seen.has(value)) repeated.add(value);
    seen.add(value);
  }
  return [...repeated];
}

function sample(items, count) {
  if (items.length <= count) return items;
  const result = [];
  for (let index = 0; index < count; index += 1) {
    result.push(items[Math.round(index * (items.length - 1) / (count - 1))]);
  }
  return result;
}

async function runPool(items, concurrency, worker) {
  let nextIndex = 0;
  async function run() {
    while (nextIndex < items.length) {
      const index = nextIndex;
      nextIndex += 1;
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
