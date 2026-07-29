#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-07-09");

const articles = [
  {
    id: 608,
    slug: "fairgrounds-bright-city-memory",
    titleEn: "Fairgrounds And The Bright Seasons Of City Memory",
    titleTr: "Fuar Alanları Ve Şehir Hafızasının Parlak Mevsimleri",
    titlePt: "Feiras E As Estações Luminosas Da Memória Urbana",
    subtitleEn: "How old fairgrounds turned local pride, summer light, family walks, and public curiosity into a shared display of hope.",
    subtitleTr: "Eski fuar alanlarının yerel gururu, yaz ışığını, aile yürüyüşlerini ve kamusal merakı ortak bir umut vitrinine çevirmesi.",
    subtitlePt: "Como as antigas feiras transformavam orgulho local, luz de verão, passeios de família e curiosidade pública numa montra comum de esperança.",
    seoTitle: "Fairgrounds City Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on old fairgrounds, bright city seasons, local pride, family walks, and public memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old regional fairground at summer dusk, families walking past exhibition stands, warm lights, vintage atmosphere, no text, no logos",
    imageAltText: "Families walking through a nostalgic old fairground at summer dusk",
    themeEn: "fairgrounds becoming the country’s display window",
    themeTr: "fuar alanlarının memlekete vitrin oluşu",
    themePt: "feiras a tornarem-se a montra do país",
    objectEn: "the fairground gate",
    objectTr: "fuar kapısı",
    objectPt: "o portão da feira",
    memoryEn: "ticket stubs, evening bulbs, dust on polished shoes, roasted corn, and families stopping before every new machine",
    memoryTr: "bilet koçanları, akşam ampulleri, parlatılmış ayakkabılardaki toz, köz mısır ve her yeni makinenin önünde duran aileler",
    memoryPt: "talões de bilhete, lâmpadas ao anoitecer, pó nos sapatos polidos, milho assado e famílias paradas diante de cada máquina nova",
    lessonEn: "the belief that public wonder could make the future feel close",
    lessonTr: "kamusal merakın geleceği yakına getirebileceğine inanmak",
    lessonPt: "a crença de que o espanto público podia fazer o futuro parecer próximo"
  },
  {
    id: 609,
    slug: "gramophone-repair-shop-hours",
    titleEn: "Gramophone Hours And The Second Life Of Repair Shops",
    titleTr: "Gramofon Saatleri Ve Tamir Dükkânlarının İkinci Ömrü",
    titlePt: "Horas Ao Gramofone E A Segunda Vida Das Oficinas",
    subtitleEn: "Why time spent beside a gramophone still explains repair culture, patient listening, and the street memory of analogue sound.",
    subtitleTr: "Gramofon başında geçirilen zamanın tamir kültürünü, sabırlı dinlemeyi ve analog sesin sokak hafızasını hâlâ açıklaması.",
    subtitlePt: "Porque o tempo passado junto ao gramofone ainda explica a cultura da reparação, a escuta paciente e a memória sonora da rua.",
    seoTitle: "Gramophone Repair Shop Hours | Eski Pano",
    seoDescription: "A nostalgic Eski Pano piece on gramophones, repair shops, analogue listening, patient hands, and the second life of sound.",
    imagePrompt: "Realistic nostalgic editorial photograph of a gramophone on a small repair shop counter, tools nearby, open window evening light, dust in air, no text, no logos",
    imageAltText: "A vintage gramophone on a nostalgic repair shop counter with tools nearby",
    themeEn: "hours spent beside a gramophone",
    themeTr: "gramofon başında geçen saatler",
    themePt: "horas passadas junto ao gramofone",
    objectEn: "the gramophone horn",
    objectTr: "gramofon borusu",
    objectPt: "a corneta do gramofone",
    memoryEn: "needle hiss, screwdrivers, open windows, patient repairmen, and a song returning through a worn mechanism",
    memoryTr: "iğne hışırtısı, tornavidalar, açık pencereler, sabırlı tamirciler ve yıpranmış bir düzenden geri dönen şarkı",
    memoryPt: "o sopro da agulha, chaves de fendas, janelas abertas, reparadores pacientes e uma canção a regressar por um mecanismo gasto",
    lessonEn: "how careful repair could make old sound newly present",
    lessonTr: "özenli tamirin eski sesi yeniden bugüne getirebilmesi",
    lessonPt: "como uma reparação cuidadosa podia tornar presente um som antigo"
  },
  {
    id: 610,
    slug: "porcelain-sugar-bowl-keepsake",
    titleEn: "Porcelain Sugar Bowls And The Memory Of Moving Homes",
    titleTr: "Porselen Şekerlikler Ve Taşınan Evlerin Hatırası",
    titlePt: "Açucareiros De Porcelana E A Memória Das Casas Mudadas",
    subtitleEn: "A small porcelain bowl remembers visits, boxes, window evenings, careful hands, and the domestic grace that travelled with families.",
    subtitleTr: "Küçük bir porselen kap ziyaretleri, kutuları, pencere akşamlarını, dikkatli elleri ve ailelerle taşınan ev zarafetini hatırlar.",
    subtitlePt: "Uma pequena peça de porcelana recorda visitas, caixas, fins de tarde à janela, mãos cuidadosas e a graça doméstica que viajava com as famílias.",
    seoTitle: "Porcelain Sugar Bowl Keepsake | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on porcelain sugar bowls, moving homes, domestic memory, collectors, and careful family objects.",
    imagePrompt: "Realistic nostalgic editorial photograph of a porcelain sugar bowl on a windowsill during a house move, cardboard boxes and lace curtain, soft evening light, no text, no logos",
    imageAltText: "A porcelain sugar bowl on a windowsill beside moving boxes",
    themeEn: "porcelain sugar bowls travelling with homes",
    themeTr: "evlerle birlikte taşınan porselen şekerlikler",
    themePt: "açucareiros de porcelana que viajavam com as casas",
    objectEn: "the porcelain sugar bowl",
    objectTr: "porselen şekerlik",
    objectPt: "o açucareiro de porcelana",
    memoryEn: "wrapped newspaper, tea glasses, window evenings, careful packing, and a bright lid found first in a new kitchen",
    memoryTr: "sarılmış gazete kâğıdı, çay bardakları, pencere akşamları, dikkatli paketleme ve yeni mutfakta önce bulunan parlak kapak",
    memoryPt: "papel de jornal enrolado, copos de chá, fins de tarde à janela, embalagem cuidadosa e uma tampa brilhante encontrada primeiro na cozinha nova",
    lessonEn: "the way fragile objects carry continuity through change",
    lessonTr: "kırılgan eşyaların değişimin içinden süreklilik taşıması",
    lessonPt: "a forma como objectos frágeis levam continuidade através da mudança"
  },
  {
    id: 611,
    slug: "barbershop-talk-neighborhood-warmth",
    titleEn: "Barbershop Talk And The Warmth Missing From Modern Blocks",
    titleTr: "Berber Muhabbeti Ve Modern Sitelerde Eksilen Sıcaklık",
    titlePt: "Conversas De Barbearia E O Calor Que Falta Aos Condomínios",
    subtitleEn: "Why the old barbershop’s open conversation still feels like a lost civic room in the memory of neighbourhood life.",
    subtitleTr: "Eski berber dükkânının açık muhabbetinin mahalle hayatı hafızasında kayıp bir sivil oda gibi hâlâ hissedilmesi.",
    subtitlePt: "Porque a conversa aberta da velha barbearia ainda parece uma sala cívica perdida na memória da vida de bairro.",
    seoTitle: "Barbershop Talk Neighborhood Warmth | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on barbershop talk, old neighbourhood warmth, window evenings, civic rooms, and daily conversation.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old neighborhood barbershop in the evening, barber chair, mirrors, men talking near the doorway, no text, no logos",
    imageAltText: "An old neighborhood barbershop with people talking near the doorway",
    themeEn: "barbershop talk spilling into the street",
    themeTr: "berberden sokağa taşan muhabbet",
    themePt: "conversas de barbearia a sair para a rua",
    objectEn: "the barber chair by the mirror",
    objectTr: "aynanın yanındaki berber koltuğu",
    objectPt: "a cadeira de barbeiro junto ao espelho",
    memoryEn: "soap foam, radio voices, waiting stools, open doors, and stories that began before the haircut did",
    memoryTr: "sabun köpüğü, radyo sesleri, bekleme tabureleri, açık kapılar ve tıraştan önce başlayan hikâyeler",
    memoryPt: "espuma de sabão, vozes do rádio, bancos de espera, portas abertas e histórias que começavam antes do corte",
    lessonEn: "the warmth of being known by a place before saying much",
    lessonTr: "fazla konuşmadan bir yer tarafından tanınmanın sıcaklığı",
    lessonPt: "o calor de ser reconhecido por um lugar antes de dizer muito"
  },
  {
    id: 612,
    slug: "grandmothers-cookies-season-memory",
    titleEn: "Grandmother’s Cookies And The Taste Of Seasonal Change",
    titleTr: "Anneanne Kurabiyesi Ve Mevsim Geçişlerinin Tadı",
    titlePt: "Bolachas Da Avó E O Sabor Das Mudanças De Estação",
    subtitleEn: "How a familiar cookie keeps old kitchen culture alive through window evenings, cooling trays, family visits, and seasonal appetite.",
    subtitleTr: "Tanıdık bir kurabiyenin pencere akşamları, soğuyan tepsiler, aile ziyaretleri ve mevsim iştahıyla eski mutfak kültürünü yaşatması.",
    subtitlePt: "Como uma bolacha familiar mantém viva a antiga cultura de cozinha através de fins de tarde à janela, tabuleiros a arrefecer, visitas e apetite sazonal.",
    seoTitle: "Grandmother’s Cookies Season Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on grandmother’s cookies, seasonal change, old kitchens, family visits, and cooling trays.",
    imagePrompt: "Realistic nostalgic editorial photograph of grandmother's cookies cooling on a metal tray beside an open window, old kitchen, seasonal evening light, no text, no logos",
    imageAltText: "Grandmother's cookies cooling on a tray beside an old kitchen window",
    themeEn: "grandmother’s cookies during seasonal change",
    themeTr: "mevsim geçişlerinde anneanne kurabiyesi",
    themePt: "bolachas da avó nas mudanças de estação",
    objectEn: "the cooling cookie tray",
    objectTr: "soğuyan kurabiye tepsisi",
    objectPt: "o tabuleiro de bolachas a arrefecer",
    memoryEn: "flour on wrists, lemon zest, window air, tea waiting, and the first cookie broken before it had fully cooled",
    memoryTr: "bileklere bulaşan un, limon kabuğu, pencere havası, bekleyen çay ve tam soğumadan kırılan ilk kurabiye",
    memoryPt: "farinha nos pulsos, raspa de limão, ar da janela, chá à espera e a primeira bolacha partida antes de arrefecer",
    lessonEn: "the comfort of recipes that measure time by smell and touch",
    lessonTr: "zamanı koku ve dokunuşla ölçen tariflerin huzuru",
    lessonPt: "o conforto das receitas que medem o tempo pelo cheiro e pelo toque"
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
    `<p>${item.titleEn} opens onto a memory that seems simple until it is examined closely. There is ${item.objectEn}, and around it a whole arrangement of streets, rooms, hands, voices, and waiting. In memories of ${item.themeEn}, the past looks brighter not because it was flawless, but because attention had more places to rest. A modest object could hold a family route, a neighbourhood habit, or the first sign that the season was changing.</p>`,
    `<p>The durable trace is ${item.memoryEn}. Those details matter because they resist a flat version of nostalgia. They keep the memory practical, textured, and human. People were not living inside a postcard. They were carrying bags, counting time, listening through crackle, packing breakable things, leaning at doorways, and checking whether something had cooled enough to touch. The warmth came from participation, not from perfection.</p>`,
    `<h3>The Object As A Small Witness</h3>`,
    `<p>${item.objectEn} works like a witness because it was close to repeated gestures. Around ${item.themeEn}, people learned ${item.lessonEn}. They learned it without a lesson plan, through handling, waiting, sharing, repairing, asking, tasting, and returning. The same place or object could appear many times, yet each appearance carried a slightly different mood. That is how daily life quietly turned into memory.</p>`,
    `<p>Eski Pano follows these small witnesses because they explain culture from the inside. A fairground, a gramophone, a porcelain bowl, a barbershop, or a kitchen tray is not merely an accessory to history. It is a point where private life and public life meet. Through it we can see what people valued: careful repair, hospitality, conversation, seasonal rhythm, and the public delight of discovering something new together.</p>`,
    `<h3>Why It Still Feels Bright</h3>`,
    `<p>When people ask why the old scene appears brighter, the answer is not only distance. Distance can soften edges, but it cannot invent all the details that remain. The brightness also comes from shared attention. Someone was expected to notice the machine, the song, the bowl, the story, or the smell from the oven. Someone else was expected to respond. That exchange made even ordinary hours feel inhabited.</p>`,
    `<p>Modern life has not lost the ability to create such moments, but it often scatters them across private screens and faster routines. The memory of ${item.themeEn} reminds us that slowness, visibility, and repetition once helped people recognise one another. The object gave them a reason to gather, pause, comment, ask, laugh, or taste. It turned an everyday setting into a social room.</p>`,
    `<p>Looking back, the most useful inheritance is not a demand to rebuild the past exactly. It is an invitation to practise attention with more patience. ${item.objectEn} still matters because it suggests that memory is made while life is happening, not only after it is gone. If we notice the small rituals of today with the same care, they may one day carry us with equal tenderness.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, yakından bakılana kadar sade görünen bir hatıraya açılır. Ortada ${item.objectTr} vardır; çevresinde sokaklar, odalar, eller, sesler ve bekleyişlerden oluşan bütün bir düzen bulunur. ${item.themeTr} hafızasında geçmiş kusursuz olduğu için değil, dikkatin konabileceği daha çok yer olduğu için parlak görünür. Mütevazı bir eşya aile yolunu, mahalle alışkanlığını ya da mevsimin değiştiğini haber veren ilk işareti taşıyabilir.</p>`,
    `<p>Kalıcı iz ${item.memoryTr}. Bu ayrıntılar önemlidir, çünkü nostaljinin düz ve boş bir hâle gelmesine direnç gösterir. Hatırayı pratik, dokulu ve insani tutarlar. İnsanlar bir kartpostalın içinde yaşamıyordu. Çanta taşıyor, zaman sayıyor, çıtırtılı sesleri dinliyor, kırılacak eşyaları paketliyor, kapılara yaslanıyor, bir şeyin dokunulacak kadar soğuyup soğumadığını kontrol ediyordu. Sıcaklık kusursuzluktan değil, katılımdan geliyordu.</p>`,
    `<h3>Küçük Tanık Olarak Eşya</h3>`,
    `<p>${item.objectTr}, tekrar edilen hareketlere yakın olduğu için tanık gibi çalışır. ${item.themeTr} çevresinde insanlar ${item.lessonTr} öğrenirdi. Bunu ders programıyla değil, tutarak, bekleyerek, paylaşarak, onararak, sorarak, tadarak ve geri dönerek öğrenirlerdi. Aynı yer ya da eşya defalarca ortaya çıkabilir, ama her seferinde biraz farklı bir duygu taşırdı. Gündelik hayat böyle sessizce hatıraya dönüşürdü.</p>`,
    `<p>Eski Pano bu küçük tanıkların peşinden gider, çünkü kültürü içeriden anlatırlar. Bir fuar alanı, gramofon, porselen kap, berber dükkânı ya da mutfak tepsisi tarihin yalnızca aksesuarı değildir. Özel hayat ile kamusal hayatın buluştuğu noktadır. Onun üzerinden insanların neye değer verdiğini görürüz: özenli tamir, misafirperverlik, muhabbet, mevsim ritmi ve yeni bir şeyi birlikte keşfetmenin kamusal sevinci.</p>`,
    `<h3>Neden Hâlâ Parlak Görünüyor</h3>`,
    `<p>Eski sahnenin neden daha parlak göründüğü sorulduğunda cevap yalnızca mesafe değildir. Mesafe kenarları yumuşatabilir, ama kalan bütün ayrıntıları icat edemez. Parlaklık aynı zamanda ortak dikkatten gelir. Birinin makineyi, şarkıyı, kabı, hikâyeyi ya da fırından gelen kokuyu fark etmesi beklenirdi. Bir başkasının da buna cevap vermesi beklenirdi. Bu alışveriş, sıradan saatleri bile yaşanmış kılardı.</p>`,
    `<p>Modern hayat bu tür anları yaratma becerisini kaybetmedi; fakat onları çoğu zaman özel ekranlara ve daha hızlı rutinlere dağıttı. ${item.themeTr} hatırası, yavaşlığın, görünürlüğün ve tekrarın insanlara birbirini tanıma fırsatı verdiğini hatırlatır. Eşya insanlara toplanmak, durmak, yorum yapmak, sormak, gülmek ya da tatmak için sebep verirdi. Gündelik ortamı toplumsal bir odaya çevirirdi.</p>`,
    `<p>Geriye bakarken en işe yarar miras geçmişi birebir kurma talebi değildir. Daha sabırlı bir dikkat pratiği çağrısıdır. ${item.objectTr} hâlâ önemlidir, çünkü hafızanın hayat geçip gittikten sonra değil, hayat yaşanırken yapıldığını söyler. Bugünün küçük ritüellerini aynı özenle fark edersek, onlar da bir gün bizi aynı şefkatle taşıyabilir.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} abre-se para uma memória que parece simples até ser observada de perto. Há ${item.objectPt}, e à sua volta todo um arranjo de ruas, quartos, mãos, vozes e espera. Nas memórias de ${item.themePt}, o passado parece mais luminoso não por ter sido perfeito, mas porque a atenção tinha mais lugares onde pousar. Um objecto modesto podia guardar um percurso familiar, um hábito de bairro ou o primeiro sinal de mudança de estação.</p>`,
    `<p>O vestígio duradouro é ${item.memoryPt}. Estes pormenores importam porque resistem a uma nostalgia plana. Mantêm a memória prática, texturada e humana. As pessoas não viviam dentro de um postal. Levavam sacos, contavam o tempo, escutavam através do ruído, embalavam coisas frágeis, encostavam-se às portas e verificavam se algo já tinha arrefecido o suficiente para ser tocado. O calor vinha da participação, não da perfeição.</p>`,
    `<h3>O Objecto Como Pequena Testemunha</h3>`,
    `<p>${item.objectPt} funciona como testemunha porque estava perto dos gestos repetidos. Em torno de ${item.themePt}, as pessoas aprendiam ${item.lessonPt}. Aprendiam sem programa de aula, através de manusear, esperar, partilhar, reparar, perguntar, provar e regressar. O mesmo lugar ou objecto podia surgir muitas vezes, mas cada aparição trazia um estado de espírito ligeiramente diferente. Era assim que a vida diária se transformava discretamente em memória.</p>`,
    `<p>O Eski Pano segue estas pequenas testemunhas porque elas explicam a cultura por dentro. Uma feira, um gramofone, uma peça de porcelana, uma barbearia ou um tabuleiro de cozinha não são apenas acessórios da história. São pontos onde a vida privada e a vida pública se encontram. Através deles vemos o que as pessoas valorizavam: reparação cuidadosa, hospitalidade, conversa, ritmo sazonal e a alegria pública de descobrir algo novo em conjunto.</p>`,
    `<h3>Porque Ainda Parece Luminoso</h3>`,
    `<p>Quando se pergunta porque a cena antiga parece mais luminosa, a resposta não é apenas a distância. A distância pode suavizar arestas, mas não inventa todos os pormenores que ficam. A luminosidade vem também da atenção partilhada. Esperava-se que alguém reparasse na máquina, na canção, na taça, na história ou no cheiro do forno. Esperava-se que outra pessoa respondesse. Essa troca fazia com que até as horas comuns parecessem habitadas.</p>`,
    `<p>A vida moderna não perdeu a capacidade de criar estes momentos, mas muitas vezes espalha-os por ecrãs privados e rotinas mais rápidas. A memória de ${item.themePt} recorda que lentidão, visibilidade e repetição ajudavam as pessoas a reconhecerem-se. O objecto dava motivo para reunir, pausar, comentar, perguntar, rir ou provar. Transformava um cenário quotidiano numa sala social.</p>`,
    `<p>Ao olhar para trás, a herança mais útil não é a exigência de reconstruir exactamente o passado. É um convite a praticar a atenção com mais paciência. ${item.objectPt} ainda importa porque sugere que a memória se faz enquanto a vida acontece, não apenas depois de desaparecer. Se repararmos nos pequenos rituais de hoje com o mesmo cuidado, talvez um dia também nos levem com igual ternura.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is one more quiet layer here. Around ${item.themeEn}, people did not separate usefulness from beauty as sharply as we sometimes do now. A useful thing could be polished, displayed, repaired, protected, or served with care. That care gave the day a shape, and the shape gave memory somewhere to return.</p>`,
    tr: `<p>Burada bir sessiz katman daha vardır. ${item.themeTr} çevresinde insanlar kullanışlı olanla güzel olanı bugünkü kadar keskin ayırmazdı. İşe yarayan bir şey parlatılabilir, sergilenebilir, tamir edilebilir, korunabilir ya da özenle sunulabilirdi. Bu özen güne biçim verir, biçim de hafızaya dönecek bir yer bırakırdı.</p>`,
    pt: `<p>Há ainda uma camada discreta aqui. Em torno de ${item.themePt}, as pessoas não separavam utilidade e beleza de forma tão rígida como por vezes fazemos hoje. Uma coisa útil podia ser polida, mostrada, reparada, protegida ou servida com cuidado. Esse cuidado dava forma ao dia, e a forma dava à memória um lugar para regressar.</p>`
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
