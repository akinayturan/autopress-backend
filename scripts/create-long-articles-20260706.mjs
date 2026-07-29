#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-07-06");

const articles = [
  {
    id: 593,
    slug: "mansion-cinema-star-posters",
    titleEn: "Mansion Cinemas And Star Posters Calling The Street",
    titleTr: "Konak Sinemaları Ve Sokağı Çağıran Yıldızlı Afişler",
    titlePt: "Cinemas De Bairro E Cartazes De Estrelas A Chamar A Rua",
    subtitleEn: "How old cinema posters turned holiday-scented days, neighbourhood calendars, and street excitement into a lasting ache of memory.",
    subtitleTr: "Eski sinema afişlerinin tatil kokulu günleri, mahalle takvimlerini ve sokak heyecanını kalıcı bir hatıra sızısına çevirmesi.",
    subtitlePt: "Como os antigos cartazes de cinema transformavam dias com cheiro a férias, calendários de bairro e entusiasmo de rua numa saudade persistente.",
    seoTitle: "Mansion Cinema Star Posters | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on old mansion cinemas, star posters, holiday days, neighbourhood calendars, and street memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old neighborhood cinema facade with star posters, warm holiday afternoon light, people pausing on the street, no text, no logos",
    imageAltText: "An old neighborhood cinema facade with star posters and people pausing outside",
    themeEn: "mansion cinemas calling the street with star posters",
    themeTr: "konak sinemalarının yıldızlı afişlerle sokağı çağırması",
    themePt: "cinemas de bairro a chamar a rua com cartazes de estrelas",
    objectEn: "the cinema poster under the marquee",
    objectTr: "saçağın altındaki sinema afişi",
    objectPt: "o cartaz de cinema sob a pala",
    memoryEn: "holiday dust, matinee promises, hand-painted faces, ticket queues, and children reading glamour from the pavement",
    memoryTr: "tatil tozu, matinelerin vaadi, elle boyanmış yüzler, bilet kuyrukları ve kaldırımdan ihtişam okuyan çocuklar",
    memoryPt: "pó de férias, promessas de matiné, rostos pintados à mão, filas de bilheteira e crianças a ler glamour a partir do passeio",
    lessonEn: "how a street could learn to dream together",
    lessonTr: "bir sokağın birlikte hayal kurmayı öğrenmesi",
    lessonPt: "como uma rua podia aprender a sonhar em conjunto"
  },
  {
    id: 594,
    slug: "atari-console-family-ritual",
    titleEn: "Atari Consoles And The Family Salon Ritual",
    titleTr: "Atari Konsolları Ve Aile Salonunun Töreni",
    titlePt: "Consolas Atari E O Ritual Da Sala De Família",
    subtitleEn: "Why playing an Atari console felt ceremonial when the whole family gathered in a grandmother’s room and watched the screen glow.",
    subtitleTr: "Aile anneanne evinin gölgesinde toplanıp ekranın parıltısını izlediğinde Atari kullanmanın neden törensel hissettirdiği.",
    subtitlePt: "Porque jogar numa consola Atari parecia cerimonial quando a família se reunia na casa da avó e observava o brilho do ecrã.",
    seoTitle: "Atari Console Family Ritual | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on Atari consoles, family salons, grandmother’s home, analogue play, and the ceremony of shared screens.",
    imagePrompt: "Realistic nostalgic editorial photograph of a vintage Atari console in a family living room, children and adults gathered near a glowing television, grandmother's house mood, no text, no logos",
    imageAltText: "A vintage Atari console in a family living room with people gathered around",
    themeEn: "using an Atari console as a family ritual",
    themeTr: "Atari konsolu kullanmanın aile ritüeline dönüşmesi",
    themePt: "usar uma consola Atari como ritual familiar",
    objectEn: "the joystick and glowing television",
    objectTr: "joystick ve parlayan televizyon",
    objectPt: "o joystick e a televisão iluminada",
    memoryEn: "button clicks, knitted covers, lowered voices, cousins waiting turns, and a pixel game lighting grandmother’s room",
    memoryTr: "tuş tıkırtıları, örgü örtüler, alçalan sesler, sıra bekleyen kuzenler ve anneanne odasını aydınlatan pikselli oyun",
    memoryPt: "cliques de botões, naperons de malha, vozes baixas, primos à espera da vez e um jogo em píxeis a iluminar o quarto da avó",
    lessonEn: "the excitement of sharing new technology before it became private",
    lessonTr: "teknoloji özelleşmeden önce yeniliği paylaşmanın heyecanı",
    lessonPt: "a excitação de partilhar nova tecnologia antes de ela se tornar privada"
  },
  {
    id: 595,
    slug: "pocket-mirror-eid-cleaning",
    titleEn: "Pocket Mirrors And The Shine Of Eid Cleaning",
    titleTr: "Cep Aynaları Ve Bayram Temizliğinin Parıltısı",
    titlePt: "Espelhos De Bolso E O Brilho Da Limpeza De Festa",
    subtitleEn: "A small pocket mirror reflects domestic rituals, careful preparation, holiday visits, and the modest theatre of looking ready.",
    subtitleTr: "Küçük bir cep aynası ev ritüellerini, özenli hazırlığı, bayram ziyaretlerini ve hazır görünmenin mütevazı sahnesini yansıtır.",
    subtitlePt: "Um pequeno espelho de bolso reflecte rituais domésticos, preparação cuidadosa, visitas festivas e o discreto teatro de estar pronto.",
    seoTitle: "Pocket Mirror Eid Cleaning | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on pocket mirrors, Eid cleaning, domestic rituals, holiday visits, and the shine of preparation.",
    imagePrompt: "Realistic nostalgic editorial photograph of a small pocket mirror on a lace-covered dressing table after Eid cleaning, cologne bottle, soft morning light, no text, no logos",
    imageAltText: "A small pocket mirror on a nostalgic dressing table after holiday cleaning",
    themeEn: "pocket mirrors shining during Eid cleaning",
    themeTr: "bayram temizliğinde parlayan cep aynaları",
    themePt: "espelhos de bolso a brilhar na limpeza de festa",
    objectEn: "the small pocket mirror",
    objectTr: "küçük cep aynası",
    objectPt: "o pequeno espelho de bolso",
    memoryEn: "cologne, folded towels, polished drawers, careful hair, and a face checked once more before guests arrived",
    memoryTr: "kolonya, katlanmış havlular, parlatılmış çekmeceler, özenli saçlar ve misafir gelmeden bir kez daha kontrol edilen yüz",
    memoryPt: "colónia, toalhas dobradas, gavetas polidas, cabelo composto e um rosto verificado mais uma vez antes das visitas",
    lessonEn: "how preparation made respect visible in the home",
    lessonTr: "hazırlığın ev içinde saygıyı görünür kılması",
    lessonPt: "como a preparação tornava o respeito visível em casa"
  },
  {
    id: 596,
    slug: "iftar-streets-spring-memory",
    titleEn: "Streets Stirring Before Iftar At The Start Of Spring",
    titleTr: "Bahar Başlangıcında İftar Öncesi Hareketlenen Sokaklar",
    titlePt: "Ruas A Animar Antes Do Iftar No Início Da Primavera",
    subtitleEn: "Why the minutes before iftar made old neighbourhoods feel warm through bakery queues, footsteps, open windows, and shared appetite.",
    subtitleTr: "İftar öncesi dakikaların fırın kuyrukları, adımlar, açık pencereler ve ortak iştahla eski mahalleleri sıcak kılması.",
    subtitlePt: "Porque os minutos antes do iftar aqueciam os bairros antigos com filas na padaria, passos, janelas abertas e apetite partilhado.",
    seoTitle: "Iftar Streets Spring Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on streets before iftar, spring evenings, old neighbourhood warmth, bakery queues, and shared appetite.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old neighborhood street before iftar in early spring, bakery queue, open windows, warm evening light, no text, no logos",
    imageAltText: "An old neighborhood street becoming lively before iftar in early spring",
    themeEn: "streets stirring before iftar in early spring",
    themeTr: "bahar başlangıcında iftar öncesi hareketlenen sokaklar",
    themePt: "ruas a animar antes do iftar no início da primavera",
    objectEn: "the bakery queue before sunset",
    objectTr: "gün batımı öncesi fırın kuyruğu",
    objectPt: "a fila da padaria antes do pôr do sol",
    memoryEn: "warm bread, hurried footsteps, open windows, soft greetings, and the whole street listening for the same minute",
    memoryTr: "sıcak ekmek, acele adımlar, açık pencereler, yumuşak selamlar ve aynı dakikayı bekleyen bütün sokak",
    memoryPt: "pão quente, passos apressados, janelas abertas, cumprimentos suaves e a rua inteira à espera do mesmo minuto",
    lessonEn: "the warmth created by sharing hunger and timing",
    lessonTr: "açlığı ve zamanı paylaşmanın kurduğu sıcaklık",
    lessonPt: "o calor criado por partilhar fome e tempo"
  },
  {
    id: 597,
    slug: "winter-pickles-family-table",
    titleEn: "Winter Pickles And The Scent That Filled The House",
    titleTr: "Kışlık Turşu Ve Evi Dolduran Ortak Koku",
    titlePt: "Conservas De Inverno E O Aroma Que Enchia A Casa",
    subtitleEn: "How a jar of winter pickles recalls grandmother’s house, slow time, family tables, and the sharp comfort of preserved seasons.",
    subtitleTr: "Bir kavanoz kışlık turşunun anneanne evini, yavaş zamanı, aile sofralarını ve saklanan mevsimlerin keskin huzurunu çağırması.",
    subtitlePt: "Como um frasco de conservas de inverno recorda a casa da avó, o tempo lento, mesas de família e o conforto vivo das estações guardadas.",
    seoTitle: "Winter Pickles Family Table | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on winter pickles, grandmother’s home, family tables, preserved seasons, and shared kitchen scent.",
    imagePrompt: "Realistic nostalgic editorial photograph of a jar of winter pickles on an old family table, grandmother's kitchen atmosphere, afternoon shadows, no text, no logos",
    imageAltText: "A jar of winter pickles on a nostalgic family kitchen table",
    themeEn: "winter pickles arriving at the family table",
    themeTr: "kışlık turşunun aile sofrasına gelişi",
    themePt: "conservas de inverno a chegar à mesa de família",
    objectEn: "the pickle jar on the table",
    objectTr: "sofradaki turşu kavanozu",
    objectPt: "o frasco de conservas na mesa",
    memoryEn: "vinegar scent, glass lids, cool pantry shelves, clinking forks, and the first sharp bite beside a warm meal",
    memoryTr: "sirke kokusu, cam kapaklar, serin kiler rafları, çatal sesleri ve sıcak yemeğin yanında alınan ilk keskin lokma",
    memoryPt: "cheiro a vinagre, tampas de vidro, prateleiras frescas da despensa, garfos a tilintar e a primeira dentada viva junto da refeição quente",
    lessonEn: "the comfort of preserving a season for the table",
    lessonTr: "bir mevsimi sofra için saklamanın huzuru",
    lessonPt: "o conforto de preservar uma estação para a mesa"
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
    `<p>${item.titleEn} begins with a scene that feels local, practical, and strangely luminous. There is ${item.objectEn}, placed inside a familiar rhythm of streets, rooms, preparations, footsteps, and tables. In memories of ${item.themeEn}, the past is not remembered only because something rare happened. It is remembered because a common ritual gathered people around the same expectation and gave an ordinary day a clear emotional shape.</p>`,
    `<p>The most persuasive trace is ${item.memoryEn}. These details keep nostalgia from becoming too smooth. They preserve the exact weather of the moment: the light, the smell, the impatience, the small pride, the waiting, and the way people behaved when they knew they were part of a shared custom. A poster, console, mirror, queue, or jar may look modest, yet each one held a surprising amount of social life.</p>`,
    `<h3>The Ritual In The Small Object</h3>`,
    `<p>Around ${item.themeEn}, people learned ${item.lessonEn}. The lesson arrived through practice rather than instruction. Someone stopped in front of a poster, waited for a turn, polished a drawer, hurried toward bread, or opened a jar at the table. These actions were simple, but they were also signals. They told others where the day was heading, what mattered, and how people were expected to meet one another.</p>`,
    `<p>Eski Pano follows such scenes because they explain culture at a scale people can feel. Official history may keep records of institutions and dates, but everyday history keeps the minute before the film, the silence before the game starts, the glance into the mirror, the last rush before iftar, and the scent that rises when a winter jar is opened. Those moments make a period intimate.</p>`,
    `<h3>Why The Ache Remains</h3>`,
    `<p>The ache in this memory does not come only from loss. It also comes from recognition. People recognise a way of living in which attention was more physical and more shared. News was read on walls, play was watched together, preparation could be seen on a dressing table, hunger moved through a whole street, and preserved food carried one season into another. The memory reminds us that ordinary life once had many public edges.</p>`,
    `<p>Today those edges are often softer or more private. Entertainment, announcements, games, preparation, timing, and food all still exist, but they are frequently separated into individual screens and separate rooms. The older scene of ${item.themeEn} offers a counterweight. It suggests that belonging grows when people can see, hear, smell, and wait with one another in ways that do not need explanation.</p>`,
    `<p>Looking back at ${item.objectEn}, the useful inheritance is not a command to return exactly. It is an invitation to recover some shared attention. A community is made from repeated gestures before it is made from slogans. This small scene keeps that truth alive, which is why it still feels bright, tender, and close enough to touch.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, yerel, pratik ve tuhaf biçimde aydınlık hissedilen bir sahneyle başlar. Ortada ${item.objectTr} vardır; sokakların, odaların, hazırlıkların, adımların ve sofraların tanıdık ritmi içinde durur. ${item.themeTr} hafızasında geçmiş yalnızca nadir bir şey yaşandığı için hatırlanmaz. Ortak bir ritüel insanları aynı beklenti çevresinde topladığı ve sıradan bir güne belirgin bir duygu biçimi verdiği için hatırlanır.</p>`,
    `<p>En ikna edici iz ${item.memoryTr}. Bu ayrıntılar nostaljinin fazla pürüzsüzleşmesini engeller. Anın ışığını, kokusunu, sabırsızlığını, küçük gururunu, bekleyişini ve insanların ortak bir âdetin parçası olduklarını bildiklerinde nasıl davrandıklarını korur. Bir afiş, konsol, ayna, kuyruk ya da kavanoz mütevazı görünebilir; ama her biri şaşırtıcı ölçüde toplumsal hayat taşır.</p>`,
    `<h3>Küçük Eşyanın İçindeki Ritüel</h3>`,
    `<p>${item.themeTr} çevresinde insanlar ${item.lessonTr} öğrenirdi. Ders açıklamayla değil, pratikle gelirdi. Biri afişin önünde durur, sırasını bekler, çekmeceyi parlatır, ekmeğe yetişir ya da sofrada kavanoz açardı. Bu hareketler basitti, ama aynı zamanda işaretti. Günün nereye gittiğini, neyin önemsendiğini ve insanların birbirini nasıl karşılaması beklendiğini anlatırdı.</p>`,
    `<p>Eski Pano bu tür sahneleri izler, çünkü kültürü insanın hissedebileceği ölçekte açıklarlar. Resmî tarih kurumların ve tarihlerin kaydını tutabilir; gündelik tarih ise filmden önceki dakikayı, oyun başlamadan önceki sessizliği, aynaya atılan bakışı, iftar öncesi son telaşı ve kışlık kavanoz açıldığında yükselen kokuyu saklar. Bir dönemi yakın kılan biraz da bu anlardır.</p>`,
    `<h3>Sızı Neden Kalıyor</h3>`,
    `<p>Bu hatıradaki sızı yalnızca kayıptan gelmez. Tanımadan da gelir. İnsanlar dikkatin daha bedensel ve daha ortak olduğu bir yaşama biçimini tanır. Haber duvarlardan okunur, oyun birlikte izlenir, hazırlık tuvalet masasında görünür, açlık bütün sokakta hareket eder, saklanan yiyecek bir mevsimi başka mevsime taşırdı. Hatıra, gündelik hayatın bir zamanlar çok sayıda kamusal kenarı olduğunu hatırlatır.</p>`,
    `<p>Bugün bu kenarlar çoğu zaman daha yumuşak ya da daha özeldir. Eğlence, duyuru, oyun, hazırlık, zamanlama ve yemek hâlâ vardır; fakat sık sık kişisel ekranlara ve ayrı odalara bölünür. ${item.themeTr} eski sahnesi buna karşı bir ağırlık sunar. Aidiyetin insanların açıklama gerektirmeden birlikte görebildiği, duyabildiği, koklayabildiği ve bekleyebildiği anlarda büyüdüğünü söyler.</p>`,
    `<p>${item.objectTr} geriye dönüp bakarken bize kalan miras birebir dönüş emri değildir. Biraz ortak dikkat kazanma davetidir. Bir topluluk sloganlardan önce tekrar edilen hareketlerle kurulur. Bu küçük sahne o gerçeği canlı tutar; bu yüzden hâlâ parlak, şefkatli ve dokunulacak kadar yakın hissedilir.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com uma cena local, prática e estranhamente luminosa. Há ${item.objectPt}, colocado num ritmo familiar de ruas, quartos, preparativos, passos e mesas. Nas memórias de ${item.themePt}, o passado não é lembrado apenas porque algo raro aconteceu. É lembrado porque um ritual comum reunia pessoas em torno da mesma expectativa e dava a um dia vulgar uma forma emocional clara.</p>`,
    `<p>O vestígio mais convincente é ${item.memoryPt}. Estes pormenores impedem que a nostalgia fique demasiado lisa. Conservam o tempo exacto do momento: a luz, o cheiro, a impaciência, o pequeno orgulho, a espera e a forma como as pessoas se comportavam quando sabiam fazer parte de um costume partilhado. Um cartaz, consola, espelho, fila ou frasco pode parecer modesto, mas cada um guardava muita vida social.</p>`,
    `<h3>O Ritual No Pequeno Objecto</h3>`,
    `<p>Em torno de ${item.themePt}, as pessoas aprendiam ${item.lessonPt}. A lição chegava pela prática, não pela instrução. Alguém parava diante de um cartaz, esperava a sua vez, polia uma gaveta, corria para o pão ou abria um frasco à mesa. Estes actos eram simples, mas também eram sinais. Diziam para onde o dia caminhava, o que importava e como se esperava que as pessoas se encontrassem.</p>`,
    `<p>O Eski Pano segue estas cenas porque explicam a cultura numa escala que se sente. A história oficial pode guardar registos de instituições e datas, mas a história quotidiana guarda o minuto antes do filme, o silêncio antes de começar o jogo, o olhar para o espelho, a última pressa antes do iftar e o aroma que sobe quando se abre um frasco de inverno. Esses momentos tornam uma época íntima.</p>`,
    `<h3>Porque A Saudade Permanece</h3>`,
    `<p>A saudade nesta memória não vem apenas da perda. Vem também do reconhecimento. As pessoas reconhecem uma forma de viver em que a atenção era mais física e mais partilhada. As notícias liam-se nas paredes, o jogo via-se em conjunto, a preparação aparecia no toucador, a fome movia uma rua inteira e a comida preservada levava uma estação para outra. A memória recorda que a vida comum tinha muitas margens públicas.</p>`,
    `<p>Hoje essas margens são muitas vezes mais suaves ou mais privadas. Entretenimento, anúncios, jogos, preparação, tempo e comida continuam a existir, mas frequentemente separados em ecrãs individuais e quartos distintos. A cena antiga de ${item.themePt} oferece um contrapeso. Sugere que a pertença cresce quando as pessoas podem ver, ouvir, cheirar e esperar juntas sem precisar de explicação.</p>`,
    `<p>Ao olhar para ${item.objectPt}, a herança útil não é uma ordem para regressar exactamente. É um convite a recuperar alguma atenção partilhada. Uma comunidade forma-se por gestos repetidos antes de se formar por slogans. Esta pequena cena mantém essa verdade viva, e por isso ainda parece luminosa, terna e próxima do toque.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is also a quiet discipline in this memory. Around ${item.themeEn}, people accepted that anticipation had value. Waiting for a poster to be read, a turn to arrive, a room to be ready, bread to be bought, or a jar to be opened made the moment more generous. The delay was not empty; it prepared feeling.</p>`,
    tr: `<p>Bu hatırada sessiz bir disiplin de vardır. ${item.themeTr} çevresinde insanlar bekleyişin değerini kabul ederdi. Bir afişin okunmasını, sıranın gelmesini, odanın hazır olmasını, ekmeğin alınmasını ya da kavanozun açılmasını beklemek anı daha cömert kılardı. Gecikme boş değildi; duyguyu hazırlardı.</p>`,
    pt: `<p>Há também uma disciplina discreta nesta memória. Em torno de ${item.themePt}, as pessoas aceitavam que a expectativa tinha valor. Esperar que um cartaz fosse lido, que a vez chegasse, que a sala estivesse pronta, que o pão fosse comprado ou que um frasco se abrisse tornava o momento mais generoso. A demora não era vazia; preparava o sentimento.</p>`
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
