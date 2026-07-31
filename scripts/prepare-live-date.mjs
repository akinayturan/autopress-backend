#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const date = process.argv[2];
const ids = process.argv.slice(3);

if (!/^\d{4}-\d{2}-\d{2}$/.test(date ?? "") || !ids.length || !ids.every((id) => /^\d+$/.test(id))) {
  throw new Error("Usage: bun scripts/prepare-live-date.mjs YYYY-MM-DD <promptInputId>...");
}

const repoRoot = resolve(import.meta.dir, "..");
const outputDir = resolve(repoRoot, `artifacts/live-articles/${date}`);
mkdirSync(outputDir, { recursive: true });

for (const id of ids) {
  const child = Bun.spawn([
    "bun", "scripts/publish-live-prompt-input.mjs", id, "--dry-run"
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

  if (exitCode !== 0) {
    throw new Error(`Generation failed for ${id}:\n${stderr}\n${stdout.slice(-3000)}`);
  }

  const marker = stdout.lastIndexOf('\n{\n  "slug"');
  if (marker < 0) throw new Error(`Could not parse dry-run output for ${id}:\n${stdout.slice(-3000)}`);
  const result = JSON.parse(stdout.slice(marker + 1));
  const article = result.article;
  const outputPath = resolve(outputDir, `${id}.json`);
  writeFileSync(outputPath, `${JSON.stringify(article, null, 2)}\n`);

  console.log(JSON.stringify({
    id: Number(id),
    slug: article.slug,
    contentEnWords: words(article.contentEn),
    contentTrWords: words(article.contentTr),
    contentPtWords: words(article.contentPt),
    enBlocks: signature(article.contentEn),
    trBlocks: signature(article.contentTr),
    ptBlocks: signature(article.contentPt),
    outputPath
  }));
}

function words(html) {
  return html.replace(/<[^>]+>/g, " ").trim().split(/\s+/u).filter(Boolean).length;
}

function signature(html) {
  return [...html.matchAll(/<(p|h3)>/g)].map((match) => match[1]).join(",");
}
