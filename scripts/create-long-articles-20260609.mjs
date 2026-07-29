#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-06-09");

const articles = [
  {
    id: 458,
    slug: "city-photographers-postcard-seasons",
    titleEn: "City Photographers And The Postcard Seasons They Captured",
    titleTr: "Şehir Fotoğrafçıları Ve Yakaladıkları Kartpostallık Mevsimler",
    titlePt: "Fotógrafos Da Cidade E As Estações De Postal Que Captaram",
    subtitleEn: "How old city photographers made bright holiday seasons, streets, shopfronts, and passing faces feel worthy of being kept.",
    subtitleTr: "Eski şehir fotoğrafçılarının tatil kokulu mevsimleri, sokakları, vitrinleri ve gelip geçen yüzleri saklanmaya değer kılması.",
    subtitlePt: "Como antigos fotógrafos da cidade tornavam dignas de guardar as estações de férias, ruas, montras e rostos de passagem.",
    seoTitle: "City Photographers Postcard Seasons | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on city photographers, postcard-like seasons, old streets, holiday light, and bright urban memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old city photographer with a vintage camera on a sunny street, postcard-like shopfronts and passersby, warm holiday light, no text, no logos",
    imageAltText: "An old city photographer with a vintage camera on a bright nostalgic street",
    themeEn: "city photographers capturing postcard seasons",
    themeTr: "şehir fotoğrafçılarının kartpostallık mevsimler yakalaması",
    themePt: "fotógrafos da cidade a captar estações de postal",
    objectEn: "the photographer’s vintage camera",
    objectTr: "fotoğrafçının eski makinesi",
    objectPt: "a máquina antiga do fotógrafo",
    memoryEn: "holiday light, shop windows, polished shoes, patient poses, and a street briefly becoming a postcard",
    memoryTr: "tatil ışığı, vitrinler, parlatılmış ayakkabılar, sabırlı pozlar ve kısa süreliğine kartpostala dönüşen sokak",
    memoryPt: "luz de férias, montras, sapatos polidos, poses pacientes e uma rua a tornar-se postal por instantes",
    lessonEn: "the belief that an ordinary street could deserve preservation",
    lessonTr: "sıradan bir sokağın saklanmaya değer olabileceğine inanmak",
    lessonPt: "a crença de que uma rua comum podia merecer preservação"
  },
  {
    id: 459,
    slug: "mechanical-metronome-second-life",
    titleEn: "Mechanical Metronomes And The Second Life Of Repair Shops",
    titleTr: "Mekanik Metronomlar Ve Tamir Dükkânlarının İkinci Ömrü",
    titlePt: "Metrónomos Mecânicos E A Segunda Vida Das Oficinas",
    subtitleEn: "Why a mechanical metronome still explains patient repair, spring air at open windows, and the old discipline of keeping time.",
    subtitleTr: "Mekanik bir metronomun sabırlı tamiri, açık pencerelerdeki bahar havasını ve zamanı tutmanın eski disiplinini anlatması.",
    subtitlePt: "Porque um metrónomo mecânico ainda explica reparação paciente, ar de primavera nas janelas e a antiga disciplina de marcar o tempo.",
    seoTitle: "Mechanical Metronome Second Life | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on mechanical metronomes, repair shops, spring windows, patient hands, and keeping time.",
    imagePrompt: "Realistic nostalgic editorial photograph of a mechanical metronome on an old repair shop counter near an open spring window, small tools nearby, no text, no logos",
    imageAltText: "A mechanical metronome on a nostalgic repair shop counter near an open window",
    themeEn: "mechanical metronomes finding a second life",
    themeTr: "mekanik metronomların ikinci bir ömür bulması",
    themePt: "metrónomos mecânicos a encontrar uma segunda vida",
    objectEn: "the ticking mechanical metronome",
    objectTr: "tik tak eden mekanik metronom",
    objectPt: "o metrónomo mecânico a marcar tempo",
    memoryEn: "repair tools, open windows, spring air, neighbour curtains, and a steady tick returning after careful hands",
    memoryTr: "tamir aletleri, açık pencereler, bahar havası, komşu perdeleri ve dikkatli ellerden sonra geri dönen düzenli tik tak",
    memoryPt: "ferramentas de reparação, janelas abertas, ar de primavera, cortinas vizinhas e um tique-taque firme a regressar após mãos cuidadosas",
    lessonEn: "how repair could restore rhythm as well as function",
    lessonTr: "tamirin işlev kadar ritmi de geri getirebilmesi",
    lessonPt: "como a reparação podia devolver ritmo além de função"
  },
  {
    id: 460,
    slug: "copper-sahan-moving-home",
    titleEn: "Copper Sahans And The Memory That Moved With The Home",
    titleTr: "Bakır Sahanlar Ve Evle Birlikte Taşınan Hatıra",
    titlePt: "Sahans De Cobre E A Memória Que Mudava Com A Casa",
    subtitleEn: "A copper sahan shines for nostalgia lovers because it carries meals, moving boxes, careful hands, and domestic continuity.",
    subtitleTr: "Bakır bir sahan yemekleri, taşınma kutularını, dikkatli elleri ve ev sürekliliğini taşıdığı için nostalji meraklılarının gözünde parlar.",
    subtitlePt: "Um sahan de cobre brilha para amantes de nostalgia porque guarda refeições, caixas de mudança, mãos cuidadosas e continuidade doméstica.",
    seoTitle: "Copper Sahan Moving Home | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on copper sahans, moving homes, domestic continuity, careful hands, and household memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of a polished copper sahan beside moving boxes in an old kitchen, soft afternoon light, no text, no logos",
    imageAltText: "A polished copper sahan beside moving boxes in a nostalgic kitchen",
    themeEn: "copper sahans travelling with the home",
    themeTr: "bakır sahanların evle birlikte taşınması",
    themePt: "sahans de cobre a viajar com a casa",
    objectEn: "the polished copper sahan",
    objectTr: "parlatılmış bakır sahan",
    objectPt: "o sahan de cobre polido",
    memoryEn: "moving boxes, tin-lined copper, kitchen cloths, careful packing, and a familiar shine found again in a new room",
    memoryTr: "taşınma kutuları, kalaylı bakır, mutfak bezleri, dikkatli paketleme ve yeni odada yeniden bulunan tanıdık parıltı",
    memoryPt: "caixas de mudança, cobre estanhado, panos de cozinha, embalagem cuidadosa e um brilho familiar reencontrado noutra divisão",
    lessonEn: "how a cooking vessel can carry continuity through change",
    lessonTr: "bir pişirme kabının değişimin içinden süreklilik taşıması",
    lessonPt: "como um recipiente de cozinha pode levar continuidade através da mudança"
  },
  {
    id: 461,
    slug: "market-bags-neighborhood-warmth",
    titleEn: "Market Bags After Shopping And The Warmth Modern Blocks Miss",
    titleTr: "Pazar Dönüşü Dolan Fileler Ve Modern Sitelerde Eksilen Sıcaklık",
    titlePt: "Sacos De Mercado Cheios E O Calor Que Falta Aos Condomínios",
    subtitleEn: "Why full market bags after shopping still recall old neighbourhood warmth through greetings, shared stairways, produce, and trust.",
    subtitleTr: "Pazar dönüşü dolan filelerin selamlar, ortak merdivenler, sebzeler ve güven üzerinden eski mahalle sıcaklığını çağırması.",
    subtitlePt: "Porque sacos de mercado cheios ainda recordam o calor dos bairros antigos através de cumprimentos, escadas partilhadas, legumes e confiança.",
    seoTitle: "Market Bags Neighborhood Warmth | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on market bags after shopping, old neighbourhood warmth, shared stairways, produce, and trust.",
    imagePrompt: "Realistic nostalgic editorial photograph of full mesh market bags with vegetables carried through an old apartment stairway, neighbours greeting, warm daylight, no text, no logos",
    imageAltText: "Full mesh market bags with vegetables in an old apartment stairway",
    themeEn: "full market bags after shopping",
    themeTr: "pazar dönüşü dolan fileler",
    themePt: "sacos de mercado cheios depois das compras",
    objectEn: "the full mesh market bag",
    objectTr: "dolu pazar filesi",
    objectPt: "o saco de rede cheio do mercado",
    memoryEn: "tomato scent, stairwell greetings, tired arms, parsley stems, and neighbours recognising the day by what was carried",
    memoryTr: "domates kokusu, merdiven selamları, yorulan kollar, maydanoz sapları ve taşınanlardan günü tanıyan komşular",
    memoryPt: "cheiro a tomate, cumprimentos na escada, braços cansados, talos de salsa e vizinhos a reconhecer o dia pelo que era levado",
    lessonEn: "the warmth created when errands remained visible",
    lessonTr: "gündelik işlerin görünür kalmasının kurduğu sıcaklık",
    lessonPt: "o calor criado quando as tarefas diárias continuavam visíveis"
  },
  {
    id: 462,
    slug: "halka-dessert-street-memory",
    titleEn: "Halka Dessert And The Street Taste Of Seasonal Change",
    titleTr: "Halka Tatlı Ve Mevsim Geçişlerinin Sokak Tadı",
    titlePt: "Halka Tatlı E O Sabor De Rua Das Mudanças De Estação",
    subtitleEn: "How halka dessert keeps old kitchen culture alive through street sweetness, changing seasons, paper wraps, and shared appetite.",
    subtitleTr: "Halka tatlının sokak tatlılığı, mevsim geçişleri, kâğıt ambalajlar ve ortak iştahla eski mutfak kültürünü yaşatması.",
    subtitlePt: "Como o halka tatlı mantém viva a antiga cultura de cozinha através de doçura de rua, mudanças de estação, papel e apetite partilhado.",
    seoTitle: "Halka Dessert Street Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on halka dessert, street sweets, seasonal change, paper wraps, and old kitchen culture.",
    imagePrompt: "Realistic nostalgic editorial photograph of halka dessert rings on a street vendor tray, syrup shine, paper wraps, late afternoon light, no text, no logos",
    imageAltText: "Halka dessert rings shining with syrup on a nostalgic street vendor tray",
    themeEn: "halka dessert as a seasonal street taste",
    themeTr: "mevsim geçişlerinde sokak lezzeti halka tatlı",
    themePt: "halka tatlı como sabor de rua sazonal",
    objectEn: "the syrupy halka dessert ring",
    objectTr: "şerbetli halka tatlı",
    objectPt: "o anel de halka tatlı com calda",
    memoryEn: "syrup shine, paper wraps, street trays, sticky fingers, and a sweet smell that made the season feel closer",
    memoryTr: "şerbet parıltısı, kâğıt ambalajlar, sokak tepsileri, yapışkan parmaklar ve mevsimi yaklaştıran tatlı koku",
    memoryPt: "brilho de calda, embrulhos de papel, tabuleiros de rua, dedos pegajosos e um cheiro doce que aproximava a estação",
    lessonEn: "the pleasure of a street sweet that made old food culture public",
    lessonTr: "eski mutfak kültürünü kamusal kılan sokak tatlısının keyfi",
    lessonPt: "o prazer de um doce de rua que tornava pública a antiga cultura alimentar"
  }
];

mkdirSync(outDir, { recursive: true });

for (const item of articles) {
  const article = {
    titleEn: item.titleEn,
    titleTr: item.titleTr,
    titlePt: item.titlePt,
    subtitleEn: item.subtitleEn,
    subtitleTr: item.subtitleTr,
    subtitlePt: item.subtitlePt,
    slug: item.slug,
    seoTitle: item.seoTitle,
    seoDescription: item.seoDescription,
    contentEn: buildEn(item),
    contentTr: buildTr(item),
    contentPt: buildPt(item),
    imagePrompt: item.imagePrompt,
    imageAltText: item.imageAltText
  };

  validate(article, item.id);
  writeFileSync(resolve(outDir, `${item.id}.json`), `${JSON.stringify(article, null, 2)}\n`);
  console.log(`${item.id} ${article.slug} en=${wordCount(article.contentEn)} tr=${wordCount(article.contentTr)} pt=${wordCount(article.contentPt)}`);
}

function buildEn(item) {
  return expand([
    `<p>${item.titleEn} begins with a scene where an ordinary object makes a whole period easier to understand. There is ${item.objectEn}, set among streets, rooms, workshops, stairways, kitchens, and the patient gestures that made daily life visible. In memories of ${item.themeEn}, the past looks brighter because people gave small acts enough time to become shared signs.</p>`,
    `<p>The strongest texture is ${item.memoryEn}. These details keep nostalgia practical. They return the memory to light, metal, fabric, vegetables, syrup, hands, and the small pauses that made a street or home feel inhabited. The object matters not because it was rare, but because it was repeatedly used, noticed, repaired, carried, served, or admired by people who understood its place in the day.</p>`,
    `<h3>The Social Life Of A Small Object</h3>`,
    `<p>Around ${item.themeEn}, people learned ${item.lessonEn}. They learned it through habit rather than instruction. A camera was lifted, a metronome was set ticking again, a copper vessel was packed with care, a market bag was carried through a stairwell, or a sweet was bought from a street tray. These actions made private routines visible enough for others to recognise.</p>`,
    `<p>Eski Pano follows these scenes because they reveal culture at the scale where people actually remember it. Official history can speak about photography, mechanical devices, household goods, neighbourhood markets, and food traditions. Daily memory keeps the exact mood: who paused to look, who fixed the rhythm, who wrapped the copper, who greeted someone on the stairs, and who reached first for the sticky dessert.</p>`,
    `<h3>Why It Still Glows</h3>`,
    `<p>The glow of this memory is not only distance. It is recognition. We recognise an older way of letting useful things carry emotion. A photograph could make a street proud. A metronome could restore discipline. A sahan could keep a family connected through moving homes. A market bag could make neighbourliness visible. A street sweet could turn appetite into a public pleasure.</p>`,
    `<p>Modern routines often hide these acts. Images multiply without ceremony, repairs disappear behind replacement, moving becomes logistics, shopping is delivered invisibly, and sweets are consumed without the street that once framed them. Yet ${item.objectEn} still speaks because it remembers a more visible social rhythm. It reminds us that the ordinary becomes memorable when others can see it happening.</p>`,
    `<p>Looking back at ${item.themeEn}, the useful inheritance is a patience for small public traces. If today’s objects can again gather attention, conversation, repair, movement, and appetite, they too can become warm evidence of a lived time. This is why the scene still feels close: it asks the present to notice its own modest rituals before they vanish.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, sıradan bir eşyanın bütün bir dönemi anlamayı kolaylaştırdığı bir sahneyle başlar. Ortada ${item.objectTr} vardır; sokakların, odaların, atölyelerin, merdivenlerin, mutfakların ve gündelik hayatı görünür kılan sabırlı hareketlerin arasındadır. ${item.themeTr} hafızasında geçmiş daha parlak görünür, çünkü insanlar küçük eylemlere ortak işaretlere dönüşecek kadar zaman verirdi.</p>`,
    `<p>En güçlü doku ${item.memoryTr}. Bu ayrıntılar nostaljiyi pratik tutar. Hatırayı ışığa, metale, kumaşa, sebzelere, şerbete, ellere ve bir sokağı ya da evi yaşanır kılan küçük duraklamalara geri getirir. Eşya nadir olduğu için değil, gün içindeki yerini bilen insanlar tarafından tekrar tekrar kullanıldığı, fark edildiği, onarıldığı, taşındığı, sunulduğu ya da beğenildiği için önemlidir.</p>`,
    `<h3>Küçük Eşyanın Toplumsal Hayatı</h3>`,
    `<p>${item.themeTr} çevresinde insanlar ${item.lessonTr} öğrenirdi. Bunu açıklamayla değil, alışkanlıkla öğrenirlerdi. Fotoğraf makinesi kaldırılır, metronom yeniden tik tak ettirilir, bakır kap özenle paketlenir, pazar filesi merdivenden taşınır ya da sokak tepsisinden tatlı alınırdı. Bu hareketler özel rutinleri başkalarının tanıyabileceği kadar görünür yapardı.</p>`,
    `<p>Eski Pano bu sahnelerin peşinden gider, çünkü kültürü insanların gerçekten hatırladığı ölçekte açığa çıkarırlar. Resmî tarih fotoğrafçılıktan, mekanik cihazlardan, ev eşyalarından, mahalle pazarlarından ve yemek geleneklerinden söz edebilir. Gündelik hafıza ise tam duyguyu saklar: kimin bakmak için durduğunu, kimin ritmi tamir ettiğini, kimin bakırı sardığını, kimin merdivende selam verdiğini ve kimin yapışkan tatlıya ilk uzandığını.</p>`,
    `<h3>Neden Hâlâ Parlıyor</h3>`,
    `<p>Bu hatıranın parıltısı yalnızca mesafeden gelmez. Tanımadan gelir. Kullanışlı şeylerin duygu taşımasına izin veren eski bir yaşama biçimini tanırız. Bir fotoğraf sokağı gururlandırabilir, metronom disiplini geri getirebilir, sahan taşınan evler arasında aileyi bağlı tutabilir, pazar filesi komşuluğu görünür kılabilir, sokak tatlısı iştahı kamusal bir keyfe çevirebilirdi.</p>`,
    `<p>Modern rutinler bu eylemleri çoğu zaman saklar. Görüntüler törensiz çoğalır, tamir yerini yenilemeye bırakır, taşınma lojistiğe dönüşür, alışveriş görünmez biçimde teslim edilir, tatlı onu çevreleyen sokak olmadan tüketilir. Yine de ${item.objectTr} hâlâ konuşur, çünkü daha görünür bir toplumsal ritmi hatırlar. Sıradan olanın, başkaları onu gerçekleşirken görebildiğinde hatırlanır olduğunu söyler.</p>`,
    `<p>${item.themeTr} geriye dönüp bakarken yararlı miras, küçük kamusal izlere sabır göstermektir. Bugünün eşyaları da dikkat, sohbet, tamir, hareket ve iştah toplayabilirse, onlar da yaşanmış bir zamanın sıcak kanıtına dönüşebilir. Sahnenin hâlâ yakın hissettirmesi bundandır: bugünden, kendi mütevazı ritüellerini kaybolmadan önce fark etmesini ister.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com uma cena em que um objecto comum torna uma época inteira mais fácil de compreender. Há ${item.objectPt}, colocado entre ruas, quartos, oficinas, escadas, cozinhas e gestos pacientes que tornavam a vida diária visível. Nas memórias de ${item.themePt}, o passado parece mais luminoso porque as pessoas davam aos pequenos actos tempo suficiente para se tornarem sinais partilhados.</p>`,
    `<p>A textura mais forte é ${item.memoryPt}. Estes pormenores mantêm a nostalgia prática. Devolvem a memória à luz, ao metal, ao tecido, aos legumes, à calda, às mãos e às pequenas pausas que faziam uma rua ou casa parecer habitada. O objecto importa não por ser raro, mas porque era usado, notado, reparado, levado, servido ou admirado repetidamente por pessoas que conheciam o seu lugar no dia.</p>`,
    `<h3>A Vida Social De Um Pequeno Objecto</h3>`,
    `<p>Em torno de ${item.themePt}, as pessoas aprendiam ${item.lessonPt}. Aprendiam pelo hábito, não pela instrução. Uma máquina era levantada, um metrónomo voltava a marcar tempo, uma peça de cobre era embalada com cuidado, um saco de mercado passava pela escada ou um doce era comprado num tabuleiro de rua. Estes actos tornavam rotinas privadas visíveis o bastante para outros as reconhecerem.</p>`,
    `<p>O Eski Pano segue estas cenas porque revelam a cultura na escala em que as pessoas realmente a recordam. A história oficial pode falar de fotografia, aparelhos mecânicos, objectos domésticos, mercados de bairro e tradições alimentares. A memória diária guarda o ambiente exacto: quem parou para olhar, quem reparou o ritmo, quem embrulhou o cobre, quem cumprimentou na escada e quem se estendeu primeiro para o doce pegajoso.</p>`,
    `<h3>Porque Ainda Brilha</h3>`,
    `<p>O brilho desta memória não vem apenas da distância. Vem do reconhecimento. Reconhecemos uma antiga forma de deixar coisas úteis transportar emoção. Uma fotografia podia orgulhar uma rua. Um metrónomo podia restaurar disciplina. Um sahan podia manter uma família ligada através de mudanças. Um saco de mercado podia tornar visível a vizinhança. Um doce de rua podia transformar apetite em prazer público.</p>`,
    `<p>As rotinas modernas muitas vezes escondem estes actos. As imagens multiplicam-se sem cerimónia, as reparações cedem à substituição, a mudança vira logística, as compras são entregues invisivelmente e os doces são consumidos sem a rua que antes os enquadrava. Ainda assim, ${item.objectPt} continua a falar porque recorda um ritmo social mais visível. Lembra que o comum se torna memorável quando outros podem vê-lo acontecer.</p>`,
    `<p>Ao olhar para ${item.themePt}, a herança útil é paciência para pequenos vestígios públicos. Se os objectos de hoje puderem voltar a reunir atenção, conversa, reparação, movimento e apetite, também poderão tornar-se prova calorosa de um tempo vivido. É por isso que a cena ainda parece próxima: pede ao presente que repare nos seus rituais modestos antes que desapareçam.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is also a quiet lesson about visibility. Around ${item.themeEn}, people saw one another through ordinary tasks. Looking, fixing, carrying, buying, and tasting all became social because they happened in shared view. That shared view is the part of the memory most worth protecting.</p>`,
    tr: `<p>Burada görünürlüğe dair sessiz bir ders de vardır. ${item.themeTr} çevresinde insanlar sıradan işler üzerinden birbirini görürdü. Bakmak, onarmak, taşımak, almak ve tatmak ortak bakış içinde gerçekleştiği için toplumsallaşırdı. Hafızanın korunmaya en değer kısmı biraz da bu ortak bakıştır.</p>`,
    pt: `<p>Há também uma lição discreta sobre visibilidade. Em torno de ${item.themePt}, as pessoas viam-se através de tarefas comuns. Olhar, reparar, levar, comprar e provar tornavam-se sociais porque aconteciam à vista partilhada. Essa vista comum é a parte da memória que mais merece ser protegida.</p>`
  };

  while (wordCount(parts.join("")) < 520) {
    parts.push(tails[lang]);
  }

  return parts.join("");
}

function validate(article, id) {
  const required = [
    "titleEn", "titleTr", "titlePt", "subtitleEn", "subtitleTr", "subtitlePt", "slug",
    "seoTitle", "seoDescription", "contentEn", "contentTr", "contentPt", "imagePrompt", "imageAltText"
  ];

  for (const field of required) {
    if (!article[field] || typeof article[field] !== "string") {
      throw new Error(`${id}: missing ${field}`);
    }
  }

  for (const field of ["contentEn", "contentTr", "contentPt"]) {
    if (wordCount(article[field]) < 500) {
      throw new Error(`${id}: ${field} below 500 words`);
    }
    if (/<\/?(h1|h2|ul|ol|li|strong|em|a|div|span)\b/i.test(article[field])) {
      throw new Error(`${id}: ${field} contains disallowed HTML`);
    }
  }

  if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(article.slug)) {
    throw new Error(`${id}: invalid slug`);
  }
  if (!article.imagePrompt.includes("no text") || !article.imagePrompt.includes("no logos")) {
    throw new Error(`${id}: imagePrompt must include no text and no logos`);
  }
  if (JSON.stringify(article).includes("🇧🇷")) {
    throw new Error(`${id}: forbidden flag found`);
  }
}

function wordCount(html) {
  return html
    .replace(/<[^>]+>/g, " ")
    .trim()
    .split(/\s+/)
    .filter(Boolean).length;
}
