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
  password: env("AUTOPRESS_PASSWORD", "autopress"),
  cloudflareAccountId: env("CLOUDFLARE_ACCOUNT_ID", ""),
  cloudflareApiToken: env("CLOUDFLARE_API_TOKEN", ""),
  cloudflareTextModel: env("CLOUDFLARE_TEXT_MODEL", "@cf/meta/llama-3.3-70b-instruct-fp8-fast")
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
    if (process.env.OPENAI_API_KEY?.trim()) {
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
    } else {
      const resolvedPrompt = await apiGet(`/prompt-inputs/${id}/resolved-prompt`);
      article = await generateCloudflareArticle(resolvedPrompt.content, recentPosts, currentPost.slug);
    }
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

async function generateCloudflareArticle(resolvedPrompt, recentPosts, currentSlug) {
  if (!config.cloudflareAccountId || !config.cloudflareApiToken) {
    throw new Error("Neither OPENAI_API_KEY nor Cloudflare Workers AI credentials are available.");
  }

  let rejection = "";
  for (let attempt = 1; attempt <= 4; attempt += 1) {
    const response = await fetch(
      `https://api.cloudflare.com/client/v4/accounts/${config.cloudflareAccountId}/ai/run/${config.cloudflareTextModel}`,
      {
        method: "POST",
        headers: {
          Authorization: `Bearer ${config.cloudflareApiToken}`,
          "Content-Type": "application/json"
        },
        body: JSON.stringify({
          messages: [
            {
              role: "system",
              content: "Follow the supplied Eski Pano editorial prompt exactly. Return one valid JSON object only, without Markdown fences or commentary. Write the English source first, then create complete natural Turkish and European Portuguese localisations from it. HARD LENGTH OVERRIDE: contentEn must contain 750 to 900 visible English words; do not stop near 500. seoDescription must contain 145 to 155 characters. Count both before returning. Use only p and h3 in all content fields and preserve the same block structure across all three languages."
            },
            {
              role: "user",
              content: `${resolvedPrompt}\n\nMANDATORY OUTPUT CHECK\nWrite contentEn at 750–900 visible words with subject-specific detail and no filler. Make seoDescription 145–155 characters. Verify these requirements before returning the JSON.${rejection}`
            }
          ],
          temperature: 0.35,
          max_tokens: 8000
        })
      }
    );
    const body = await readJson(response);
    if (!response.ok || body?.success === false) {
      throw new Error(`Cloudflare article generation failed: ${response.status} ${JSON.stringify(body).slice(0, 1500)}`);
    }

    const raw = body?.result?.response
      ?? body?.result?.choices?.[0]?.message?.content
      ?? body?.result?.result?.response
      ?? "";
    let generated;
    try {
      const cleaned = String(raw).replace(/^\s*```(?:json)?\s*/i, "").replace(/\s*```\s*$/i, "").trim();
      generated = JSON.parse(cleaned.slice(cleaned.indexOf("{"), cleaned.lastIndexOf("}") + 1));
    } catch (error) {
      rejection = `\n\nTHE PREVIOUS RESPONSE WAS NOT VALID JSON (${error.message}). Return only the complete JSON object.`;
      console.warn(`Cloudflare attempt ${attempt} returned invalid JSON; retrying.`);
      continue;
    }

    generated.slug = currentSlug;
    generated.seoDescription = fitSeoDescription(generated.seoDescription, generated.contentEn);
    const quality = validateArticleQuality(generated, recentPosts, { ignoreSlugs: [currentSlug] });
    const structureErrors = translationStructureErrors(generated);
    if (quality.ok && !structureErrors.length) {
      console.log(`Cloudflare article quality passed on attempt ${attempt}: ${JSON.stringify(quality.metrics)}`);
      return generated;
    }

    const errors = [...quality.errors, ...structureErrors];
    rejection = `\n\nQUALITY REJECTION FROM THE PREVIOUS ATTEMPT\nRewrite the article completely and correct every issue below. Do not reuse rejected wording:\n- ${errors.join("\n- ")}`;
    console.warn(`Cloudflare attempt ${attempt} rejected: ${errors.join(" | ")}`);
  }

  throw new Error("Cloudflare article generation did not pass validation after four attempts.");
}

function fitSeoDescription(description, contentEn) {
  const current = String(description ?? "").replace(/\s+/g, " ").trim();
  if (current.length >= 140 && current.length <= 160) return current;

  const source = String(contentEn ?? "")
    .replace(/<[^>]+>/g, " ")
    .replace(/&nbsp;/gi, " ")
    .replace(/&amp;/gi, "&")
    .replace(/&quot;/gi, '"')
    .replace(/&#39;|&apos;/gi, "'")
    .replace(/\s+/g, " ")
    .trim();
  const candidate = source.slice(0, 158);
  const boundary = candidate.lastIndexOf(" ");
  const trimmed = (boundary >= 139 ? candidate.slice(0, boundary) : candidate).replace(/[,:;\s]+$/g, "");
  return `${trimmed}.`;
}

function translationStructureErrors(article) {
  const signature = (html) => [...String(html ?? "").matchAll(/<\/?(p|h3)\b[^>]*>/gi)]
    .map((match) => `${match[0][1] === "/" ? "/" : ""}${match[1].toLowerCase()}`)
    .join(",");
  const english = signature(article.contentEn);
  const errors = [];
  if (signature(article.contentTr) !== english) errors.push("contentTr HTML structure does not match contentEn.");
  if (signature(article.contentPt) !== english) errors.push("contentPt HTML structure does not match contentEn.");
  return errors;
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
