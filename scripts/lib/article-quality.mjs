const REQUIRED_FIELDS = [
  "titleEn", "titleTr", "titlePt", "subtitleEn", "subtitleTr", "subtitlePt", "slug",
  "seoTitle", "seoDescription", "contentEn", "contentTr", "contentPt", "imagePrompt", "imageAltText"
];

const STOCK_PASSAGES = [
  "small details deserve attention because they reveal how a community made time together",
  "looking carefully at such traces also makes room for gratitude",
  "küçük ayrıntılar dikkati hak eder çünkü bir topluluğun zamanı birlikte nasıl kurduğunu gösterir",
  "bu izlere dikkatle bakmak tekrarlanan işleri özen ve arkadaşlık vesilesine dönüştüren insanlara şükran",
  "os pequenos pormenores merecem atenção porque revelam como uma comunidade fazia o tempo em conjunto",
  "olhar com cuidado para estes vestígios abre também espaço para gratidão"
];

const GENERIC_HEADINGS = new Set([
  "why it still matters",
  "why the memory endures",
  "what the detail still teaches",
  "a ritual at human scale",
  "the meaning of memory"
]);

export function validateArticleQuality(article, recentPosts = [], options = {}) {
  const errors = [];
  const warnings = [];

  for (const field of REQUIRED_FIELDS) {
    if (typeof article?.[field] !== "string" || !article[field].trim()) {
      errors.push(`Missing required field: ${field}.`);
    }
  }

  if (errors.length) return { ok: false, errors, warnings, metrics: {} };

  const englishWords = wordCount(article.contentEn);
  if (englishWords < 500) errors.push(`contentEn has ${englishWords} words; minimum is 500.`);

  for (const field of ["contentEn", "contentTr", "contentPt"]) {
    const invalidTags = [...article[field].matchAll(/<\/?([a-z0-9]+)\b[^>]*>/gi)]
      .map((match) => match[1].toLowerCase())
      .filter((tag) => tag !== "p" && tag !== "h3");
    if (invalidTags.length) errors.push(`${field} contains unsupported HTML tags: ${[...new Set(invalidTags)].join(", ")}.`);

    const paragraphs = extractParagraphs(article[field]);
    const seen = new Set();
    for (const paragraph of paragraphs) {
      const normalized = normalize(paragraph);
      if (normalized.length < 60) continue;
      if (seen.has(normalized)) errors.push(`${field} contains a duplicated paragraph: "${paragraph.slice(0, 100)}…"`);
      seen.add(normalized);
    }
  }

  const allText = normalize(`${article.contentEn} ${article.contentTr} ${article.contentPt}`);
  for (const passage of STOCK_PASSAGES) {
    if (allText.includes(normalize(passage))) errors.push(`Known stock filler passage detected: "${passage}".`);
  }

  for (const heading of extractHeadings(article.contentEn)) {
    if (GENERIC_HEADINGS.has(normalize(heading))) errors.push(`Generic reusable h3 heading detected: "${heading}".`);
  }

  if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(article.slug)) errors.push("Slug must be lowercase, English-style, and hyphenated.");
  if (article.seoDescription.length < 140 || article.seoDescription.length > 160) {
    errors.push(`seoDescription has ${article.seoDescription.length} characters; required range is 140–160.`);
  }
  if (!/no text/i.test(article.imagePrompt) || !/no logos/i.test(article.imagePrompt)) {
    errors.push('imagePrompt must contain "no text" and "no logos".');
  }
  if (/🇧🇷/.test(JSON.stringify(article))) errors.push("Brazilian flag marker is not allowed.");

  const currentEnglish = plainText(article.contentEn);
  const currentParagraphs = extractParagraphs(article.contentEn).map(normalize).filter((p) => p.length >= 80);
  const currentOpening = currentParagraphs[0] ?? "";
  const currentClosing = currentParagraphs.at(-1) ?? "";
  let maxArticleSimilarity = 0;
  let closestSlug = null;

  const ignoredSlugs = new Set([article.slug, ...(options.ignoreSlugs ?? [])].filter(Boolean));

  for (const post of recentPosts) {
    const postSlug = post.slug ?? post.Slug;
    if (!postSlug || ignoredSlugs.has(postSlug)) continue;
    const previousHtml = post.contentEn ?? post.ContentEn ?? post.content ?? post.Content ?? "";
    if (!previousHtml.trim()) continue;

    const previousParagraphs = extractParagraphs(previousHtml).map(normalize).filter((p) => p.length >= 80);
    const previousSet = new Set(previousParagraphs);
    const exact = currentParagraphs.find((paragraph) => previousSet.has(paragraph));
    if (exact) errors.push(`Exact English paragraph already exists in recent post "${postSlug}": "${exact.slice(0, 100)}…"`);

    const articleSimilarity = ngramJaccard(currentEnglish, plainText(previousHtml), 8);
    if (articleSimilarity > maxArticleSimilarity) {
      maxArticleSimilarity = articleSimilarity;
      closestSlug = postSlug;
    }
    if (articleSimilarity >= 0.28) {
      errors.push(`English content is too similar to recent post "${postSlug}" (8-gram Jaccard ${articleSimilarity.toFixed(3)}).`);
    }

    const previousOpening = previousParagraphs[0] ?? "";
    const previousClosing = previousParagraphs.at(-1) ?? "";
    if (currentOpening && tokenJaccard(currentOpening, previousOpening) >= 0.72) {
      errors.push(`Opening paragraph is too similar to recent post "${postSlug}".`);
    }
    if (currentClosing && tokenJaccard(currentClosing, previousClosing) >= 0.72) {
      errors.push(`Closing paragraph is too similar to recent post "${postSlug}".`);
    }

    const titleSimilarity = tokenJaccard(article.titleEn, post.titleEn ?? post.TitleEn ?? post.title ?? post.Title ?? "");
    if (titleSimilarity >= 0.82) errors.push(`Title/search intent is too similar to recent post "${postSlug}".`);
  }

  return {
    ok: errors.length === 0,
    errors: [...new Set(errors)],
    warnings,
    metrics: {
      contentEnWords: englishWords,
      contentTrWords: wordCount(article.contentTr),
      contentPtWords: wordCount(article.contentPt),
      recentPostsChecked: recentPosts.length,
      maxArticleSimilarity: Number(maxArticleSimilarity.toFixed(3)),
      closestSlug
    }
  };
}

function extractParagraphs(html) {
  return [...html.matchAll(/<p\b[^>]*>([\s\S]*?)<\/p>/gi)]
    .map((match) => plainText(match[1]).trim())
    .filter(Boolean);
}

function extractHeadings(html) {
  return [...html.matchAll(/<h3\b[^>]*>([\s\S]*?)<\/h3>/gi)]
    .map((match) => plainText(match[1]).trim())
    .filter(Boolean);
}

function plainText(value) {
  return value
    .replace(/<[^>]+>/g, " ")
    .replace(/&nbsp;/gi, " ")
    .replace(/&amp;/gi, "&")
    .replace(/&quot;/gi, '"')
    .replace(/&#39;|&apos;/gi, "'")
    .replace(/\s+/g, " ")
    .trim();
}

function normalize(value) {
  return plainText(value)
    .toLocaleLowerCase("en-US")
    .normalize("NFKD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/[^\p{L}\p{N}\s]/gu, " ")
    .replace(/\s+/g, " ")
    .trim();
}

function wordCount(value) {
  const text = plainText(value);
  return text ? text.split(/\s+/u).filter(Boolean).length : 0;
}

function tokenJaccard(left, right) {
  const a = new Set(normalize(left).split(" ").filter(Boolean));
  const b = new Set(normalize(right).split(" ").filter(Boolean));
  if (!a.size || !b.size) return 0;
  let intersection = 0;
  for (const token of a) if (b.has(token)) intersection += 1;
  return intersection / (a.size + b.size - intersection);
}

function ngramJaccard(left, right, size) {
  const a = ngrams(normalize(left), size);
  const b = ngrams(normalize(right), size);
  if (!a.size || !b.size) return 0;
  let intersection = 0;
  for (const gram of a) if (b.has(gram)) intersection += 1;
  return intersection / (a.size + b.size - intersection);
}

function ngrams(value, size) {
  const tokens = value.split(" ").filter(Boolean);
  const result = new Set();
  for (let index = 0; index <= tokens.length - size; index += 1) {
    result.add(tokens.slice(index, index + size).join(" "));
  }
  return result;
}
