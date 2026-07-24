#!/usr/bin/env bun

import { existsSync, readFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = dirname(fileURLToPath(import.meta.url));
const repoRoot = resolve(__dirname, "..");
const args = process.argv.slice(2);
const date = args.find((arg) => !arg.startsWith("--")) ?? new Date().toISOString().slice(0, 10);
const force = args.includes("--force");
const dryRun = args.includes("--dry-run");

if (!/^\d{4}-\d{2}-\d{2}$/.test(date)) {
  fail("Usage: bun scripts/publish-live-date.mjs [YYYY-MM-DD] [--force] [--dry-run]");
}

loadEnv(resolve(repoRoot, ".env"));
loadEnv(resolve(repoRoot, ".env.local"), true);

const apiUrl = env("AUTOPRESS_API_URL", "https://eskipano.com/api").replace(/\/$/, "");
const token = await getToken();
const status = force ? undefined : "Planned";
const query = new URLSearchParams({ promptDate: date, itemPerPage: "-1" });
if (status) {
  query.set("status", status);
}

const response = await fetch(`${apiUrl}/prompt-inputs?${query}`, {
  headers: { Authorization: `Bearer ${token}` }
});
const body = await readJson(response);
if (!response.ok) {
  fail(`Prompt input list failed: ${response.status} ${JSON.stringify(body)}`);
}

const records = (Array.isArray(body) ? body : body.data ?? body.items ?? [])
  .filter((item) => force || item.status === "Planned")
  .sort((a, b) => (a.promptOrder ?? 0) - (b.promptOrder ?? 0));

if (!records.length) {
  console.log(`No ${force ? "" : "Planned "}prompt inputs found for ${date}.`);
  process.exit(0);
}

console.log(`Publishing ${records.length} prompt input(s) for ${date}: ${records.map((x) => x.id).join(", ")}`);

for (const record of records) {
  const command = ["bun", "scripts/publish-live-prompt-input.mjs", String(record.id)];
  if (force) {
    command.push("--force");
  }
  if (dryRun) {
    command.push("--dry-run");
  }

  const proc = Bun.spawn(command, {
    cwd: repoRoot,
    stdout: "inherit",
    stderr: "inherit",
    env: process.env
  });
  const exitCode = await proc.exited;
  if (exitCode !== 0) {
    fail(`Publishing PromptInput ${record.id} failed with exit code ${exitCode}.`);
  }
}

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

async function getToken() {
  const form = new FormData();
  form.set("grant_type", "password");
  form.set("client_id", env("AUTOPRESS_CLIENT_ID", "autopress-portal"));
  form.set("client_secret", env("AUTOPRESS_CLIENT_SECRET", "autopress-portal-secret"));
  form.set("username", env("AUTOPRESS_USERNAME", "admin@autopress.local"));
  form.set("password", env("AUTOPRESS_PASSWORD", "autopress"));

  const response = await fetch(`${apiUrl}/token`, {
    method: "POST",
    body: form
  });
  const body = await readJson(response);
  if (!response.ok) {
    fail(`Token request failed: ${response.status} ${JSON.stringify(body)}`);
  }

  return body.access_token;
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

function fail(message) {
  console.error(message);
  process.exit(1);
}
