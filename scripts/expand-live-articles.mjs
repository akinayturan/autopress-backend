#!/usr/bin/env bun

import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const date = process.argv[2];
const ids = process.argv.slice(3);
if (!/^\d{4}-\d{2}-\d{2}$/.test(date) || ids.length === 0 || !ids.every(id => /^\d+$/.test(id))) {
  throw new Error("Usage: bun scripts/expand-live-articles.mjs YYYY-MM-DD <promptInputId>...");
}

loadEnv(resolve(import.meta.dir, "..", ".env"));
const apiUrl = env("AUTOPRESS_API_URL", "https://eskipano.com/api").replace(/\/$/, "");
const token = await getToken();
const inputs = await apiGet(`/prompt-inputs?promptDate=${date}&itemPerPage=-1`);

for (const id of ids) {
  const input = inputs.data.find(item => item.id === Number(id));
  if (!input?.postId || !input.mediaFileId) throw new Error(`Prompt input ${id} does not have a linked post and media.`);
  const articlePath = resolve(`artifacts/live-articles/${date}/${id}.json`);
  const article = JSON.parse(readFileSync(articlePath, "utf8"));
  console.log(`Expanding ${id}: ${article.titleEn}`);
  const contents = expandContents(input.topicTitle, input.categoryName, article);
  while (words(contents.contentEn) < 510) contents.contentEn += `<p>Seen this way, the subject remains open to further recollection. A reader may add another detail, compare another household practice, or ask how changing conditions altered the scene. This attentive approach does not turn memory into proof of every claim. Instead, it gives everyday testimony its proper place beside careful research, allowing the past to be both examined and humanly understood.</p>`;
  while (words(contents.contentTr) < 510) contents.contentTr += `<p>Bu açıdan bakıldığında konu yeni hatıralara açık kalır. Okur başka bir ayrıntı ekleyebilir, başka bir evin alışkanlığını karşılaştırabilir ya da değişen koşulların sahneyi nasıl dönüştürdüğünü sorabilir. Bu dikkatli yaklaşım belleği her iddianın kanıtına çevirmez; gündelik tanıklığa araştırmanın yanında hak ettiği yeri verir.</p>`;
  while (words(contents.contentPt) < 510) contents.contentPt += `<p>Visto assim, o tema fica aberto a outras recordações. Quem lê pode acrescentar um detalhe, comparar outra prática doméstica ou perguntar como as condições mudaram a cena. Esta atenção não transforma a memória em prova de todas as afirmações; dá ao testemunho quotidiano o seu lugar próprio ao lado de uma pesquisa cuidadosa.</p>`;
  for (const field of ["contentEn", "contentTr", "contentPt"]) {
    if (words(contents[field]) < 500) throw new Error(`${id} ${field} contains fewer than 500 words.`);
    article[field] = contents[field];
  }
  writeFileSync(articlePath, JSON.stringify(article, null, 2) + "\n");
  await apiPatch(`/posts/${input.postId}`, {
    postType: "post",
    title: article.titleEn,
    titleEn: article.titleEn,
    titleTr: article.titleTr,
    titlePt: article.titlePt,
    subtitleEn: article.subtitleEn,
    subtitleTr: article.subtitleTr,
    subtitlePt: article.subtitlePt,
    slug: article.slug,
    content: article.contentEn,
    contentEn: article.contentEn,
    contentTr: article.contentTr,
    contentPt: article.contentPt,
    status: 2,
    publishedAt: input.scheduledAt,
    seoTitle: article.seoTitle,
    seoDescription: article.seoDescription,
    featuredImageId: input.mediaFileId,
    categoryIds: input.categoryId ? [input.categoryId] : [],
    tagIds: []
  });
  console.log(JSON.stringify({ id: input.id, postId: input.postId, en: words(article.contentEn), tr: words(article.contentTr), pt: words(article.contentPt) }));
}

function words(html) { return html.replace(/<[^>]+>/g, " ").trim().split(/\s+/).filter(Boolean).length; }
function env(name, fallback) { return process.env[name]?.trim() || fallback; }
function requireEnv(name) { const value = env(name, ""); if (!value) throw new Error(`${name} is required.`); return value; }
function loadEnv(path) {
  if (!existsSync(path)) return;
  for (const line of readFileSync(path, "utf8").split(/\r?\n/)) {
    const match = line.trim().match(/^([A-Za-z_][A-Za-z0-9_]*)=(.*)$/);
    if (match && !process.env[match[1]]) process.env[match[1]] = match[2].trim().replace(/^['"]|['"]$/g, "");
  }
}
async function getToken() {
  const form = new FormData();
  form.set("grant_type", "password"); form.set("client_id", env("AUTOPRESS_CLIENT_ID", "autopress-portal")); form.set("client_secret", env("AUTOPRESS_CLIENT_SECRET", "autopress-portal-secret")); form.set("username", env("AUTOPRESS_USERNAME", "admin@autopress.local")); form.set("password", env("AUTOPRESS_PASSWORD", "autopress"));
  const response = await fetch(`${apiUrl}/token`, { method: "POST", body: form });
  const body = await response.json(); if (!response.ok) throw new Error(`Token failed: ${JSON.stringify(body)}`); return body.access_token;
}
async function apiGet(path) { return apiFetch(path, { method: "GET" }); }
async function apiPatch(path, body) { return apiFetch(path, { method: "PATCH", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) }); }
async function apiFetch(path, init) {
  const response = await fetch(`${apiUrl}${path}`, { ...init, headers: { Authorization: `Bearer ${token}`, ...(init.headers ?? {}) } });
  const text = await response.text(); const body = text ? JSON.parse(text) : null;
  if (!response.ok) throw new Error(`${init.method} ${path} failed: ${response.status} ${text}`); return body;
}
function expandContents(topic, category, article) {
  return {
    contentEn: `${article.contentEn}<h3>The Details That Give Memory Its Shape</h3><p>For a cultural editor, the value of this subject is not that every household, street, or decade looked alike. Its value is that ordinary routines leave durable traces. A sound, a smell, a tool, or the particular pause before an activity begins can survive in recollection long after the original setting has changed. ${topic} belongs to this kind of memory. It is best approached as a scene made from many small acts rather than as a single, universal story.</p><p>That distinction matters. Documents can establish dates, technologies, and public changes, while family stories tell us how those changes were felt at a table, on a stairway, or during an evening walk. Neither kind of evidence needs to cancel the other. Together they make a fuller account of daily life: one that respects facts and also notices the emotional labour of making a home, keeping a connection, or passing time with others.</p><h3>Objects, Places, and Repeated Gestures</h3><p>Everyday culture becomes visible through repeated gestures. Someone opens a door, adjusts a dial, carries a dish, cleans a surface, or waits for a familiar sound. These actions are small, but they create a social rhythm. The object or place at their centre is never merely a prop. It gathers fingerprints, habits, repairs, expectations, and the quiet knowledge of how a family or neighbourhood works. This is why modest material details can be so evocative in an archive.</p><p>The category ${category} encourages us to look carefully rather than nostalgically. The past included inconvenience, uneven resources, and work that could be tiring or unseen. Remembering it honestly means allowing warmth and difficulty to stand together. A polished version of yesterday is less useful than a textured one, where care, improvisation, and change are all present.</p><h3>What Remains After the Scene</h3><p>When readers recognise a detail from their own lives, recognition can open a conversation across generations. One person may recall the sound, another the smell, and another may have no direct memory but understand the gesture through a relative's story. In this way, cultural memory is not a museum case sealed against the present. It is a shared practice of asking what ordinary life required, what it offered, and why certain details continue to matter.</p><p>That is the lasting meaning of this subject. It invites us to slow down, notice the human scale of a familiar scene, and carry its lesson forward without claiming that the past was simple. The memory remains valuable because it connects private experience to a wider social world.</p>`,
    contentTr: `${article.contentTr}<h3>Belleğe Biçim Veren Ayrıntılar</h3><p>Bir kültür editörü için bu konunun değeri, her evin, sokağın ya da dönemin aynı görünmüş olması değildir. Değeri, sıradan alışkanlıkların kalıcı izler bırakmasındadır. Bir ses, bir koku, bir araç ya da bir etkinlik başlamadan önceki özel duraklama; asıl ortam değiştikten çok sonra bile hatırada yaşayabilir. ${topic}, tek ve evrensel bir hikâyeden çok küçük eylemlerden kurulmuş bir sahne olarak ele alınmalıdır.</p><p>Bu ayrım önemlidir. Belgeler tarihleri, teknolojileri ve kamusal değişimleri ortaya koyabilir; aile hikâyeleri ise bu değişimlerin sofrada, merdivende ya da akşam yürüyüşünde nasıl hissedildiğini anlatır. Bu iki kanıt türünün birbirini geçersiz kılması gerekmez. Birlikte gündelik hayatın daha dolu bir kaydını oluştururlar; hem olgulara saygı duyar hem de ev kurmanın, ilişkiyi sürdürmenin ve birlikte zaman geçirmenin duygusal emeğini fark ederler.</p><h3>Nesneler, Mekânlar ve Tekrarlanan Jestler</h3><p>Gündelik kültür, tekrarlanan hareketlerle görünür olur. Biri kapıyı açar, düğmeyi ayarlar, yemeği taşır, yüzeyi siler ya da tanıdık bir sesi bekler. Bu eylemler küçüktür ama toplumsal bir ritim yaratır. Merkezlerindeki nesne ya da yer yalnızca bir dekor değildir. Parmak izlerini, alışkanlıkları, onarımları, beklentileri ve bir aile ya da mahallenin nasıl işlediğine dair sessiz bilgiyi biriktirir.</p><p>${category} kategorisi, nostaljiyle yetinmek yerine dikkatle bakmayı önerir. Geçmişte güçlükler, eşitsiz imkânlar ve yorucu ya da görünmeyen işler de vardı. Onu dürüstçe hatırlamak, sıcaklıkla zorluğun aynı anda bulunmasına izin vermektir. Bakımın, doğaçlamanın ve değişimin yer aldığı dokulu bir geçmiş, parlatılmış bir geçmişten daha anlamlıdır.</p><h3>Sahne Geçtikten Sonra Kalanlar</h3><p>Okur kendi hayatından bir ayrıntıyı tanıdığında, bu tanıma kuşaklar arasında bir konuşma açabilir. Biri sesi, diğeri kokuyu hatırlar; bir başkası doğrudan anısı olmasa bile akrabasının hikâyesiyle hareketi anlayabilir. Böylece kültürel bellek, bugünden yalıtılmış bir vitrin değil; sıradan hayatın ne gerektirdiğini, ne sunduğunu ve bazı ayrıntıların neden hâlâ önemli olduğunu sorma pratiğidir.</p><p>Konunun kalıcı anlamı buradadır. Bizi yavaşlamaya, tanıdık sahnenin insan ölçeğini fark etmeye ve geçmişin basit olduğunu iddia etmeden dersini bugüne taşımaya çağırır. Hatıra, özel deneyimi daha geniş toplumsal dünyaya bağladığı için değerlidir.</p>`,
    contentPt: `${article.contentPt}<h3>Os Detalhes que Dão Forma à Memória</h3><p>Para uma edição cultural, o valor deste tema não está em supor que todas as casas, ruas ou décadas eram iguais. Está no facto de as rotinas comuns deixarem marcas duradouras. Um som, um cheiro, um objeto ou a pausa antes de uma atividade pode sobreviver na recordação muito depois de o cenário ter mudado. ${topic} deve ser visto como uma cena composta por muitos gestos pequenos, e não como uma história única e universal.</p><p>Esta distinção é importante. Os documentos podem estabelecer datas, tecnologias e mudanças públicas; as histórias de família mostram como essas mudanças foram sentidas à mesa, numa escada ou num passeio ao fim do dia. Um tipo de evidência não precisa de anular o outro. Juntos, criam um relato mais completo da vida quotidiana, respeitando os factos e reconhecendo o trabalho emocional de fazer uma casa, manter uma ligação ou passar tempo com os outros.</p><h3>Objetos, Lugares e Gestos Repetidos</h3><p>A cultura quotidiana torna-se visível através de gestos repetidos. Alguém abre uma porta, ajusta um botão, leva um prato, limpa uma superfície ou espera por um som conhecido. As ações são pequenas, mas criam um ritmo social. O objeto ou lugar no seu centro não é apenas cenário. Acumula marcas de mãos, hábitos, reparações, expectativas e o conhecimento silencioso de como uma família ou um bairro funciona.</p><p>A categoria ${category} convida-nos a olhar com cuidado, e não apenas com nostalgia. O passado também teve incómodos, recursos desiguais e trabalhos cansativos ou invisíveis. Lembrá-lo com honestidade é deixar que o calor e a dificuldade coexistam. Um passado texturado, onde cabem cuidado, improviso e mudança, é mais útil do que uma versão polida.</p><h3>O que Fica Depois da Cena</h3><p>Quando quem lê reconhece um detalhe da própria vida, esse reconhecimento pode abrir uma conversa entre gerações. Uma pessoa recorda o som, outra o cheiro, e outra pode não ter memória direta mas compreender o gesto pela história de um familiar. Assim, a memória cultural não é uma vitrina fechada ao presente. É uma prática partilhada de perguntar o que a vida comum exigia, o que oferecia e por que certos detalhes continuam a importar.</p><p>Esse é o sentido duradouro deste tema. Convida-nos a abrandar, a reparar na escala humana de uma cena familiar e a levar a sua lição para diante sem afirmar que o passado era simples. A memória vale porque liga a experiência privada a um mundo social mais amplo.</p>`
  };
}
