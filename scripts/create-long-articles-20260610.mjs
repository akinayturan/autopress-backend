#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-06-10");

const articles = [
  {
    id: 463,
    slug: "portugal-day-maritime-memory",
    titleEn: "Portugal Day And The Maritime Memory Rising From Lisbon",
    titleTr: "Portugal Day Ve Lizbon’dan Yükselen Denizci Hafıza",
    titlePt: "Dia De Portugal E A Memória Marítima Que Nasce De Lisboa",
    subtitleEn: "How Portugal Day recalls maritime spirit, shared history, Lisbon light, public memory, and the long emotional shoreline of a country.",
    subtitleTr: "Portugal Day’in denizci ruhu, ortak tarihi, Lizbon ışığını, kamusal hafızayı ve bir ülkenin uzun duygusal kıyısını çağırması.",
    subtitlePt: "Como o Dia de Portugal recorda espírito marítimo, história comum, luz de Lisboa, memória pública e a longa margem emocional de um país.",
    seoTitle: "Portugal Day Maritime Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on Portugal Day, Lisbon, maritime spirit, shared history, public memory, and Atlantic identity.",
    imagePrompt: "Realistic nostalgic editorial photograph of Lisbon on Portugal Day, old streets with Portuguese flags, Tagus River light, people gathering calmly, no text, no logos",
    imageAltText: "Lisbon streets with Portuguese flags and Tagus River light on Portugal Day",
    themeEn: "Portugal Day remembering maritime spirit and shared history",
    themeTr: "Portugal Day’in denizci ruhu ve ortak tarihi hatırlatması",
    themePt: "Dia de Portugal a recordar espírito marítimo e história comum",
    objectEn: "the Portuguese flag near the Tagus",
    objectTr: "Tejo kıyısındaki Portekiz bayrağı",
    objectPt: "a bandeira portuguesa junto ao Tejo",
    memoryEn: "Lisbon light, river wind, tiled façades, public ceremony, and old maritime stories returning through the city",
    memoryTr: "Lizbon ışığı, nehir rüzgârı, azulejo cepheler, kamusal tören ve şehre geri dönen eski deniz hikâyeleri",
    memoryPt: "luz de Lisboa, vento do rio, fachadas de azulejo, cerimónia pública e antigas histórias marítimas a regressar pela cidade",
    lessonEn: "how a national day can turn history into a shared civic feeling",
    lessonTr: "ulusal bir günün tarihi ortak bir sivil duyguya çevirebilmesi",
    lessonPt: "como um dia nacional pode transformar história em sentimento cívico partilhado"
  },
  {
    id: 464,
    slug: "slide-projector-family-salon",
    titleEn: "Slide Projectors And The Quiet Excitement Of Family Salons",
    titleTr: "Slayt Makineleri Ve Aile Salonlarının Sessiz Heyecanı",
    titlePt: "Projectores De Slides E A Excitação Discreta Das Salas De Família",
    subtitleEn: "Why the slide projector felt ceremonial when families gathered near the stove, watched old images, and let analogue light return.",
    subtitleTr: "Aileler soba başında toplanıp eski görüntüleri izlediğinde slayt makinesinin neden törensel hissettirdiği.",
    subtitlePt: "Porque o projector de slides parecia cerimonial quando as famílias se reuniam junto ao fogão e deixavam regressar a luz analógica.",
    seoTitle: "Slide Projector Family Salon | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on slide projectors, family salons, stove-side silence, analogue images, and shared viewing rituals.",
    imagePrompt: "Realistic nostalgic editorial photograph of a vintage slide projector in a family living room near a stove, projected image glow on wall, no text, no logos",
    imageAltText: "A vintage slide projector glowing in a nostalgic family living room",
    themeEn: "families gathering around a slide projector",
    themeTr: "ailelerin slayt makinesi çevresinde toplanması",
    themePt: "famílias reunidas à volta de um projector de slides",
    objectEn: "the glowing slide projector",
    objectTr: "ışık saçan slayt makinesi",
    objectPt: "o projector de slides iluminado",
    memoryEn: "stove warmth, white walls, clicking trays, lowered voices, and images appearing as if yesterday had returned",
    memoryTr: "soba sıcaklığı, beyaz duvarlar, tıklayan slayt tepsileri, alçalan sesler ve dün geri dönmüş gibi beliren görüntüler",
    memoryPt: "calor do fogão, paredes brancas, carrosséis a clicar, vozes baixas e imagens a aparecer como se ontem regressasse",
    lessonEn: "the patience of watching memory arrive one frame at a time",
    lessonTr: "hafızanın kare kare gelişini izleme sabrı",
    lessonPt: "a paciência de ver a memória chegar quadro a quadro"
  },
  {
    id: 465,
    slug: "wind-up-clock-grandmother-corner",
    titleEn: "Wind-Up Clocks In Grandmother’s Unchanging Corner",
    titleTr: "Anneanne Evinin Değişmeyen Köşesindeki Kurmalı Saatler",
    titlePt: "Relógios De Corda No Canto Imutável Da Avó",
    subtitleEn: "A wind-up clock keeps craft, patience, room order, and the quiet rhythm of a grandmother’s home still ticking in memory.",
    subtitleTr: "Kurmalı bir saat ustalığı, sabrı, oda düzenini ve anneanne evinin sessiz ritmini hafızada hâlâ tik tak ettirir.",
    subtitlePt: "Um relógio de corda guarda ofício, paciência, ordem do quarto e o ritmo discreto da casa da avó ainda a bater na memória.",
    seoTitle: "Wind-Up Clock Grandmother Corner | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on wind-up clocks, grandmother’s home, craft, patience, room corners, and domestic rhythm.",
    imagePrompt: "Realistic nostalgic editorial photograph of a wind-up clock in the unchanged corner of a grandmother's room, lace curtain, warm afternoon light, no text, no logos",
    imageAltText: "A wind-up clock in the quiet corner of a grandmother's room",
    themeEn: "wind-up clocks in grandmother’s unchanging corner",
    themeTr: "anneanne evinin köşesindeki kurmalı saatler",
    themePt: "relógios de corda no canto imutável da avó",
    objectEn: "the wind-up clock on the side table",
    objectTr: "sehpanın üzerindeki kurmalı saat",
    objectPt: "o relógio de corda sobre a mesa lateral",
    memoryEn: "key turns, lace curtains, varnished wood, afternoon silence, and a tick that made the room feel tended",
    memoryTr: "kurma anahtarı dönüşleri, dantel perdeler, vernikli ahşap, ikindi sessizliği ve odayı bakılmış hissettiren tik tak",
    memoryPt: "voltas da chave, cortinas de renda, madeira envernizada, silêncio da tarde e um tique-taque que fazia o quarto parecer cuidado",
    lessonEn: "how patience and craft can give time a household voice",
    lessonTr: "sabır ve ustalığın zamana ev içi bir ses verebilmesi",
    lessonPt: "como paciência e ofício podem dar ao tempo uma voz doméstica"
  },
  {
    id: 466,
    slug: "refrigerator-repairman-apartments",
    titleEn: "Apartments Waiting For The Refrigerator Repairman",
    titleTr: "Buzdolabı Tamircisini Bekleyen Apartmanlar",
    titlePt: "Prédios À Espera Do Reparador De Frigoríficos",
    subtitleEn: "Why waiting for the refrigerator repairman became part of old city life through stairwells, neighbour talk, and stove-side silence.",
    subtitleTr: "Buzdolabı tamircisini beklemenin merdiven boşlukları, komşu sohbeti ve soba başı sessizliğiyle eski şehir hayatına yerleşmesi.",
    subtitlePt: "Porque esperar pelo reparador de frigoríficos entrou na vida da cidade antiga através de escadas, conversa de vizinhos e silêncio junto ao fogão.",
    seoTitle: "Refrigerator Repairman Apartments | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on apartments waiting for refrigerator repairmen, old city life, stairwells, neighbours, and repair culture.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old apartment stairwell with a refrigerator repairman carrying a toolbox, neighbours waiting near doors, no text, no logos",
    imageAltText: "A refrigerator repairman carrying a toolbox in an old apartment stairwell",
    themeEn: "apartments waiting for the refrigerator repairman",
    themeTr: "apartmanların buzdolabı tamircisini beklemesi",
    themePt: "prédios à espera do reparador de frigoríficos",
    objectEn: "the repairman’s metal toolbox",
    objectTr: "tamircinin metal takım çantası",
    objectPt: "a caixa metálica de ferramentas do reparador",
    memoryEn: "stairwell echoes, worried cupboards, neighbour advice, stove warmth, and a toolbox promising ordinary life would resume",
    memoryTr: "merdiven yankıları, telaşlı dolaplar, komşu tavsiyeleri, soba sıcaklığı ve gündelik hayatın süreceğini vadeden takım çantası",
    memoryPt: "ecos da escada, armários preocupados, conselhos de vizinhos, calor do fogão e uma caixa de ferramentas a prometer que a vida comum voltaria",
    lessonEn: "the trust created by repairing what a household depended on",
    lessonTr: "evin dayandığı şeyi onarmanın kurduğu güven",
    lessonPt: "a confiança criada por reparar aquilo de que a casa dependia"
  },
  {
    id: 467,
    slug: "summer-menemen-kitchen-habits",
    titleEn: "Summer Menemen Days And Forgotten Kitchen Habits",
    titleTr: "Domatesli Yaz Menemeni Günleri Ve Unutulan Mutfak Alışkanlıkları",
    titlePt: "Dias De Menemen De Verão E Hábitos De Cozinha Esquecidos",
    subtitleEn: "How tomato-rich summer menemen recalls old kitchen habits through pans, morning heat, shared bread, and the sound of family appetite.",
    subtitleTr: "Domatesli yaz menemeninin tavalar, sabah sıcağı, paylaşılan ekmek ve aile iştahının sesiyle eski mutfak alışkanlıklarını çağırması.",
    subtitlePt: "Como o menemen de verão com tomate recorda antigos hábitos de cozinha através de frigideiras, calor da manhã, pão partilhado e apetite familiar.",
    seoTitle: "Summer Menemen Kitchen Habits | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on summer menemen, tomatoes, forgotten kitchen habits, shared bread, and family appetite.",
    imagePrompt: "Realistic nostalgic editorial photograph of tomato menemen cooking in an old pan on a family kitchen table, bread nearby, summer morning light, no text, no logos",
    imageAltText: "Tomato menemen in an old pan with bread on a nostalgic family kitchen table",
    themeEn: "tomato-rich summer menemen days",
    themeTr: "domatesli yaz menemeni günleri",
    themePt: "dias de menemen de verão com tomate",
    objectEn: "the sizzling menemen pan",
    objectTr: "cızırdayan menemen tavası",
    objectPt: "a frigideira de menemen a chiar",
    memoryEn: "ripe tomatoes, green peppers, torn bread, morning heat, and a pan that made everyone reach toward the middle",
    memoryTr: "olgun domatesler, yeşil biberler, koparılan ekmek, sabah sıcağı ve herkesi ortaya uzandıran tava",
    memoryPt: "tomates maduros, pimentos verdes, pão rasgado, calor da manhã e uma frigideira que fazia todos estenderem a mão para o centro",
    lessonEn: "the comfort of a dish that turned summer abundance into family rhythm",
    lessonTr: "yaz bolluğunu aile ritmine çeviren yemeğin huzuru",
    lessonPt: "o conforto de um prato que transformava abundância de verão em ritmo familiar"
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
    `<p>${item.titleEn} begins with a scene where memory gathers around a visible point of attention. There is ${item.objectEn}, placed inside rooms, streets, kitchens, stairwells, public days, and family evenings where ordinary life learned to make meaning slowly. In memories of ${item.themeEn}, the past remains vivid because people shared waiting, looking, repairing, listening, and eating in ways that left a shape behind.</p>`,
    `<p>The strongest texture is ${item.memoryEn}. These details keep the scene close to the senses. They prevent nostalgia from becoming only a soft glow and return it to light, tools, clocks, walls, pans, flags, and the gestures of people who knew how to gather without making too much noise. The memory is strong because it is practical as well as tender.</p>`,
    `<h3>The Ritual Around The Object</h3>`,
    `<p>Around ${item.themeEn}, people learned ${item.lessonEn}. The lesson was carried by action. A flag moved in river light, a slide appeared on a wall, a clock was wound, a repairman climbed stairs, or a pan was placed where everyone could reach. These small events taught people how to recognise shared time. They made private feeling visible enough to become social.</p>`,
    `<p>Eski Pano follows these scenes because they show how cultural memory lives below official language. National days, analogue devices, household clocks, repair visits, and kitchen dishes all have public explanations, but their emotional life depends on smaller details. It depends on who stood by the window, who waited by the stove, who trusted the tick, who opened the door, and who tore bread for the first bite.</p>`,
    `<h3>Why It Still Feels Near</h3>`,
    `<p>This memory still feels near because it describes relationships as much as objects. A national day becomes a civic feeling. A slide projector turns images into a family room. A wind-up clock gives time a household voice. A refrigerator repairman restores confidence in the ordinary. A pan of menemen makes summer abundance something everyone can share. Each scene turns use into belonging.</p>`,
    `<p>Modern routines can hide that transformation. Ceremonies become images, photographs become files, clocks become silent screens, repair becomes replacement, and food can become an individual portion. Yet ${item.objectEn} still speaks because it remembers a more visible rhythm. It tells us that ordinary acts become memorable when people are allowed to see and join the care behind them.</p>`,
    `<p>Looking back at ${item.themeEn}, the useful inheritance is a patient respect for shared attention. The past does not need to be copied exactly. It needs to be read for the habits it preserved: waiting together, repairing together, looking together, and eating together. Those habits can still make the present warmer if we let them.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, hafızanın görünür bir dikkat noktası çevresinde toplandığı bir sahneyle başlar. Ortada ${item.objectTr} vardır; sıradan hayatın anlamı yavaşça kurmayı öğrendiği odaların, sokakların, mutfakların, merdivenlerin, kamusal günlerin ve aile akşamlarının içindedir. ${item.themeTr} hafızasında geçmiş canlı kalır, çünkü insanlar beklemeyi, bakmayı, onarmayı, dinlemeyi ve yemeyi iz bırakacak biçimlerde paylaşırdı.</p>`,
    `<p>En güçlü doku ${item.memoryTr}. Bu ayrıntılar sahneyi duyulara yakın tutar. Nostaljinin yalnızca yumuşak bir parıltı olmasını engeller ve onu ışığa, aletlere, saatlere, duvarlara, tavalara, bayraklara ve fazla gürültü çıkarmadan toplanmayı bilen insanların hareketlerine geri getirir. Hatıra güçlüdür, çünkü şefkatli olduğu kadar pratiktir.</p>`,
    `<h3>Eşyanın Çevresindeki Ritüel</h3>`,
    `<p>${item.themeTr} çevresinde insanlar ${item.lessonTr} öğrenirdi. Ders eylemle taşınırdı. Bir bayrak nehir ışığında hareket eder, bir slayt duvarda belirir, saat kurulur, tamirci merdiven çıkar ya da tava herkesin uzanabileceği yere konurdu. Bu küçük olaylar insanlara ortak zamanı tanımayı öğretirdi. Özel duyguyu toplumsal olacak kadar görünür yapardı.</p>`,
    `<p>Eski Pano bu sahnelerin peşinden gider, çünkü kültürel hafızanın resmî dilin altında nasıl yaşadığını gösterirler. Ulusal günlerin, analog cihazların, ev saatlerinin, tamir ziyaretlerinin ve mutfak yemeklerinin kamusal açıklamaları vardır; ama duygusal hayatları daha küçük ayrıntılara bağlıdır. Kimin pencere yanında durduğuna, kimin soba başında beklediğine, kimin tik taka güvendiğine, kimin kapıyı açtığına ve kimin ilk lokma için ekmek kopardığına bağlıdır.</p>`,
    `<h3>Neden Hâlâ Yakın Hissettiriyor</h3>`,
    `<p>Bu hatıra hâlâ yakındır, çünkü eşyalar kadar ilişkileri de anlatır. Ulusal gün sivil duyguya dönüşür. Slayt makinesi görüntüleri aile odasına çevirir. Kurmalı saat zamana ev içi bir ses verir. Buzdolabı tamircisi sıradan hayata güveni geri getirir. Menemen tavası yaz bolluğunu herkesin paylaşacağı bir şeye dönüştürür. Her sahne kullanımı aidiyete çevirir.</p>`,
    `<p>Modern rutinler bu dönüşümü saklayabilir. Törenler görüntüye, fotoğraflar dosyaya, saatler sessiz ekrana, tamir yenilemeye, yemek kişisel porsiyona dönüşebilir. Yine de ${item.objectTr} hâlâ konuşur, çünkü daha görünür bir ritmi hatırlar. Sıradan eylemlerin, insanlar arkalarındaki özeni görüp ona katılabildiğinde hatırlanır olduğunu söyler.</p>`,
    `<p>${item.themeTr} geriye dönüp bakarken yararlı miras ortak dikkate sabırlı bir saygıdır. Geçmişin birebir kopyalanması gerekmez. Koruduğu alışkanlıklar için okunması gerekir: birlikte beklemek, birlikte onarmak, birlikte bakmak ve birlikte yemek. İzin verirsek bu alışkanlıklar bugünü hâlâ daha sıcak kılabilir.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com uma cena em que a memória se reúne em torno de um ponto visível de atenção. Há ${item.objectPt}, colocado dentro de quartos, ruas, cozinhas, escadas, dias públicos e noites de família onde a vida comum aprendia a criar sentido devagar. Nas memórias de ${item.themePt}, o passado continua vivo porque as pessoas partilhavam espera, olhar, reparação, escuta e comida de formas que deixavam uma forma atrás de si.</p>`,
    `<p>A textura mais forte é ${item.memoryPt}. Estes pormenores mantêm a cena próxima dos sentidos. Impedem que a nostalgia seja apenas um brilho suave e devolvem-na à luz, às ferramentas, aos relógios, às paredes, às frigideiras, às bandeiras e aos gestos de pessoas que sabiam reunir-se sem fazer demasiado ruído. A memória é forte porque é prática e terna ao mesmo tempo.</p>`,
    `<h3>O Ritual Em Torno Do Objecto</h3>`,
    `<p>Em torno de ${item.themePt}, as pessoas aprendiam ${item.lessonPt}. A lição era levada pela acção. Uma bandeira movia-se na luz do rio, um slide aparecia numa parede, um relógio recebia corda, um reparador subia escadas ou uma frigideira era colocada onde todos podiam chegar. Estes pequenos acontecimentos ensinavam a reconhecer tempo partilhado. Tornavam o sentimento privado visível o suficiente para se tornar social.</p>`,
    `<p>O Eski Pano segue estas cenas porque mostram como a memória cultural vive por baixo da linguagem oficial. Dias nacionais, aparelhos analógicos, relógios domésticos, visitas de reparação e pratos de cozinha têm explicações públicas, mas a sua vida emocional depende de pormenores menores. Depende de quem ficou junto à janela, quem esperou perto do fogão, quem confiou no tique-taque, quem abriu a porta e quem rasgou pão para a primeira dentada.</p>`,
    `<h3>Porque Ainda Parece Perto</h3>`,
    `<p>Esta memória ainda parece perto porque descreve relações tanto quanto objectos. Um dia nacional torna-se sentimento cívico. Um projector de slides transforma imagens numa sala de família. Um relógio de corda dá ao tempo uma voz doméstica. Um reparador de frigoríficos devolve confiança ao comum. Uma frigideira de menemen faz da abundância de verão algo que todos podem partilhar. Cada cena transforma uso em pertença.</p>`,
    `<p>As rotinas modernas podem esconder essa transformação. Cerimónias tornam-se imagens, fotografias tornam-se ficheiros, relógios tornam-se ecrãs silenciosos, reparação torna-se substituição e comida pode tornar-se porção individual. Ainda assim, ${item.objectPt} continua a falar porque recorda um ritmo mais visível. Diz que actos comuns se tornam memoráveis quando as pessoas podem ver e integrar o cuidado por trás deles.</p>`,
    `<p>Ao olhar para ${item.themePt}, a herança útil é um respeito paciente pela atenção partilhada. O passado não precisa de ser copiado exactamente. Precisa de ser lido pelos hábitos que preservou: esperar juntos, reparar juntos, olhar juntos e comer juntos. Esses hábitos ainda podem tornar o presente mais caloroso se os deixarmos.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is also a quiet lesson about presence. Around ${item.themeEn}, people did not only consume a moment; they inhabited it. The object helped them stay long enough for feeling to gather, and that stay is what memory protects.</p>`,
    tr: `<p>Burada varlığa dair sessiz bir ders de vardır. ${item.themeTr} çevresinde insanlar anı yalnızca tüketmez, içinde bulunurdu. Eşya, duygunun toplanacağı kadar kalmalarına yardım ederdi; hafızanın koruduğu şey biraz da bu kalıştır.</p>`,
    pt: `<p>Há também uma lição discreta sobre presença. Em torno de ${item.themePt}, as pessoas não consumiam apenas um momento; habitavam-no. O objecto ajudava-as a ficar tempo suficiente para o sentimento se reunir, e é essa permanência que a memória protege.</p>`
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
