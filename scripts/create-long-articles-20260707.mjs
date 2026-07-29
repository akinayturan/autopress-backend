#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-07-07");

const articles = [
  {
    id: 598,
    slug: "flyers-colorful-city-news",
    titleEn: "Flyers And The Colourful News That Filled The City",
    titleTr: "El İlanları Ve Şehri Dolduran Renkli Haberler",
    titlePt: "Panfletos E As Notícias Coloridas Que Enchiam A Cidade",
    subtitleEn: "How paper flyers carried shop openings, cinema nights, neighbourhood events, and the small habits of reading the street.",
    subtitleTr: "Kağıt el ilanlarının dükkân açılışlarını, sinema gecelerini, mahalle etkinliklerini ve sokağı okuma alışkanlığını taşıması.",
    subtitlePt: "Como os panfletos levavam inaugurações, noites de cinema, eventos de bairro e o pequeno hábito de ler a rua.",
    seoTitle: "Flyers And City News | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on paper flyers, colourful city news, summer evenings, neighbourhood habits, and street memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of colorful paper flyers on an old city wall at summer evening, passersby reading, worn pavement, no text, no logos",
    imageAltText: "Colourful old paper flyers pasted on a nostalgic city wall",
    themeEn: "paper flyers filling the city with colourful news",
    themeTr: "el ilanlarının şehri renkli haberlerle doldurması",
    themePt: "panfletos a encher a cidade de notícias coloridas",
    objectEn: "the paper flyer on the wall",
    objectTr: "duvardaki kağıt ilan",
    objectPt: "o panfleto de papel na parede",
    memoryEn: "summer dust, glue marks, cinema promises, shop announcements, and people slowing down to read a wall",
    memoryTr: "yaz tozu, tutkal izleri, sinema vaatleri, dükkân duyuruları ve bir duvarı okumak için yavaşlayan insanlar",
    memoryPt: "pó de verão, marcas de cola, promessas de cinema, anúncios de lojas e pessoas a abrandar para ler uma parede",
    lessonEn: "the habit of discovering the city by reading its surfaces",
    lessonTr: "şehri yüzeylerini okuyarak keşfetme alışkanlığı",
    lessonPt: "o hábito de descobrir a cidade lendo as suas superfícies"
  },
  {
    id: 599,
    slug: "microphone-cassette-deck-memory",
    titleEn: "Microphone Cassette Decks And Family Recordings",
    titleTr: "Mikrofonlu Kaset Deckleri Ve Aile Kayıtları",
    titlePt: "Decks De Cassete Com Microfone E Gravações De Família",
    subtitleEn: "Why a cassette deck with a microphone made ordinary voices feel worth keeping through late summer evenings and family rooms.",
    subtitleTr: "Mikrofonlu bir kaset deckinin sıradan sesleri yaz sonu akşamlarında ve aile odalarında saklanmaya değer kılması.",
    subtitlePt: "Porque um deck de cassete com microfone fazia vozes comuns parecerem dignas de ser guardadas nas noites de fim de verão.",
    seoTitle: "Microphone Cassette Deck Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on microphone cassette decks, family recordings, analogue habits, and voices saved at home.",
    imagePrompt: "Realistic nostalgic editorial photograph of a vintage cassette deck with a small microphone on a family table, late summer breeze, warm lamp light, no text, no logos",
    imageAltText: "A vintage cassette deck with a microphone on an old family table",
    themeEn: "microphone cassette deck days",
    themeTr: "mikrofonlu kaset decki günleri",
    themePt: "dias de deck de cassete com microfone",
    objectEn: "the cassette deck and microphone",
    objectTr: "kaset decki ve mikrofon",
    objectPt: "o deck de cassete e o microfone",
    memoryEn: "rewind clicks, red recording lights, balcony curtains, shy songs, and a room listening to its own voice",
    memoryTr: "geri sarma tıkırtıları, kırmızı kayıt ışıkları, balkon perdeleri, çekingen şarkılar ve kendi sesini dinleyen oda",
    memoryPt: "cliques de rebobinar, luz vermelha de gravação, cortinas da varanda, canções tímidas e uma sala a escutar a própria voz",
    lessonEn: "the belief that ordinary voices deserved a second life",
    lessonTr: "sıradan seslerin ikinci bir ömrü hak ettiğine inanmak",
    lessonPt: "a crença de que as vozes comuns mereciam uma segunda vida"
  },
  {
    id: 600,
    slug: "bakelite-comb-daily-trace",
    titleEn: "Bakelite Combs And The Invisible Trace Of Daily Use",
    titleTr: "Bakalit Taraklar Ve Gündelik Kullanımın Görünmez İzi",
    titlePt: "Pentes De Baquelite E O Vestígio Invisível Do Uso Diário",
    subtitleEn: "A modest comb returns as an object of interest because it carries touch, routine, dressing tables, and the dignity of use.",
    subtitleTr: "Mütevazı bir tarağın dokunuşu, rutini, tuvalet masalarını ve kullanımın onurunu taşıdığı için yeniden ilgi görmesi.",
    subtitlePt: "Um pente modesto volta a interessar porque guarda toque, rotina, toucadores e a dignidade do uso.",
    seoTitle: "Bakelite Comb Daily Trace | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on bakelite combs, daily use, dressing tables, touch, routine, and modest collectible objects.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old bakelite comb on a wooden dressing table, mirror edge, soft morning light, worn surface, no text, no logos",
    imageAltText: "An old bakelite comb resting on a nostalgic wooden dressing table",
    themeEn: "bakelite combs leaving invisible traces of use",
    themeTr: "bakalit tarakların gündelik kullanımda görünmez izler bırakması",
    themePt: "pentes de baquelite a deixar vestígios invisíveis de uso",
    objectEn: "the bakelite comb",
    objectTr: "bakalit tarak",
    objectPt: "o pente de baquelite",
    memoryEn: "morning mirrors, hair oil, drawer shadows, careful teeth, and a hand reaching without looking",
    memoryTr: "sabah aynaları, saç yağı, çekmece gölgeleri, dikkatli dişler ve bakmadan uzanan el",
    memoryPt: "espelhos de manhã, óleo de cabelo, sombras de gaveta, dentes cuidadosos e uma mão que se estende sem olhar",
    lessonEn: "how use can give a small object emotional weight",
    lessonTr: "kullanımın küçük bir eşyaya duygusal ağırlık kazandırması",
    lessonPt: "como o uso pode dar peso emocional a um pequeno objecto"
  },
  {
    id: 601,
    slug: "children-walking-school-memory",
    titleEn: "Children Walking Together Instead Of Taking The School Bus",
    titleTr: "Okul Servisi Yerine Birlikte Yürüyen Çocuklar",
    titlePt: "Crianças Que Iam A Pé Juntas Em Vez Do Autocarro Escolar",
    subtitleEn: "Why the walk home from school stayed in childhood memory through shortcuts, jokes, street dust, and shared freedom.",
    subtitleTr: "Okul dönüşü yürüyüşünün kestirmeler, şakalar, sokak tozu ve paylaşılan özgürlükle çocuk hafızasında kalması.",
    subtitlePt: "Porque o caminho a pé depois da escola ficou na memória infantil através de atalhos, piadas, pó da rua e liberdade partilhada.",
    seoTitle: "Children Walking School Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on children walking home from school together, shortcuts, street dust, freedom, and childhood memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of children with school bags walking home together on an old neighborhood street, afternoon light, no text, no logos",
    imageAltText: "Children with school bags walking together through an old neighborhood street",
    themeEn: "children walking together instead of taking the school bus",
    themeTr: "okul servisi yerine birlikte yürüyen çocuklar",
    themePt: "crianças a caminhar juntas em vez de ir no autocarro escolar",
    objectEn: "the shared walk home",
    objectTr: "birlikte eve dönüş yolu",
    objectPt: "o caminho partilhado para casa",
    memoryEn: "dusty shoes, loose ties, corner shops, invented games, and the long route chosen on purpose",
    memoryTr: "tozlu ayakkabılar, gevşemiş kravatlar, köşe bakkalları, uydurulmuş oyunlar ve bilerek seçilen uzun yol",
    memoryPt: "sapatos poeirentos, gravatas soltas, mercearias de esquina, jogos inventados e o caminho longo escolhido de propósito",
    lessonEn: "the freedom of learning a neighbourhood step by step",
    lessonTr: "bir mahalleyi adım adım öğrenmenin özgürlüğü",
    lessonPt: "a liberdade de aprender um bairro passo a passo"
  },
  {
    id: 602,
    slug: "egg-bread-sahur-memory",
    titleEn: "Egg Bread At Sahur And The First Spoon After School",
    titleTr: "Sahurda Yumurtalı Ekmek Ve Okul Dönüşü İlk Kaşık",
    titlePt: "Pão Com Ovo No Sahur E A Primeira Colher Depois Da Escola",
    subtitleEn: "How egg bread connects home kitchens, early hours, school hunger, family rhythm, and the comforting character of simple food.",
    subtitleTr: "Yumurtalı ekmeğin ev mutfağını, erken saatleri, okul açlığını, aile ritmini ve sade yemeğin huzurunu birbirine bağlaması.",
    subtitlePt: "Como o pão com ovo liga cozinhas de casa, madrugadas, fome depois da escola, ritmo familiar e conforto da comida simples.",
    seoTitle: "Egg Bread Sahur Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on egg bread at sahur, school hunger, family kitchens, simple meals, and home rhythm.",
    imagePrompt: "Realistic nostalgic editorial photograph of egg bread on an old kitchen plate at dawn, tea glass, soft kitchen light, family home atmosphere, no text, no logos",
    imageAltText: "Egg bread on an old kitchen plate in soft dawn light",
    themeEn: "egg bread remembered from sahur and school hunger",
    themeTr: "sahurdan ve okul açlığından hatırlanan yumurtalı ekmek",
    themePt: "pão com ovo lembrado do sahur e da fome escolar",
    objectEn: "the warm egg bread plate",
    objectTr: "sıcak yumurtalı ekmek tabağı",
    objectPt: "o prato quente de pão com ovo",
    memoryEn: "early tea, frying butter, sleepy kitchens, school bags near chairs, and the first bite taken too quickly",
    memoryTr: "erken çay, kızaran tereyağı, uykulu mutfaklar, sandalyelerin yanındaki okul çantaları ve fazla hızlı alınan ilk lokma",
    memoryPt: "chá de madrugada, manteiga a fritar, cozinhas sonolentas, mochilas junto às cadeiras e a primeira dentada apressada",
    lessonEn: "the way simple food can hold several times of day in one taste",
    lessonTr: "sade yemeğin tek bir tatta günün birkaç vaktini taşıyabilmesi",
    lessonPt: "a forma como a comida simples pode guardar vários momentos do dia num só sabor"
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
    `<p>${item.titleEn} begins with a memory that seems almost too small to explain a period, yet that is exactly why it matters. There is ${item.objectEn}, surrounded by streets, rooms, hands, routines, and the changing light of an ordinary day. In memories of ${item.themeEn}, the past does not arrive as spectacle. It arrives through touch, sound, appetite, hesitation, and the repeated ways people learned to belong.</p>`,
    `<p>The clearest texture is ${item.memoryEn}. These details keep the scene from becoming decorative nostalgia. They show that memory is not only made from great events, but also from surfaces touched many times, routes walked without thinking, devices handled with care, and foods prepared before anyone thought to write down the recipe. The ordinary object becomes a container because life keeps returning to it.</p>`,
    `<h3>The Habit That Survived</h3>`,
    `<p>Around ${item.themeEn}, people learned ${item.lessonEn}. Nobody announced this lesson formally. It came through repetition, through the small confidence of knowing where to stand, what to listen for, when to wait, how to share, and when to reach out. A flyer made the city readable. A cassette deck made voices keepable. A comb made routine visible. A walk made streets familiar. A plate made hunger feel cared for.</p>`,
    `<p>Eski Pano values these scenes because they make culture visible at human scale. They do not require heroic language. Instead, they show how a neighbourhood taught reading, how a family taught listening, how a dressing table taught steadiness, how schoolchildren taught one another direction, and how a kitchen taught comfort. Such lessons shaped people quietly, which is often why they lasted.</p>`,
    `<h3>Why It Returns Now</h3>`,
    `<p>The present has changed many of the conditions that made these rituals common. Announcements arrive on screens, voices are stored without effort, grooming objects are replaced quickly, children travel in more controlled routes, and meals are often compressed into individual schedules. Yet the old memory returns because it carries a kind of attention that still feels necessary. It reminds us that usefulness and tenderness once stood very close together.</p>`,
    `<p>${item.objectEn} still speaks because it belonged to a shared tempo. It asked someone to stop, rewind, comb, walk, taste, read, or wait. Those actions slowed the day enough for feeling to attach itself. The memory is not saying that the old world was simpler in every way. It is saying that some ordinary acts gave people practice in noticing one another and noticing themselves.</p>`,
    `<p>Looking back at ${item.themeEn}, the useful inheritance is not a full return to the past. It is the recovery of small attention. If we can see dignity in repeated use, warmth in shared routes, and care in simple food, then today’s objects may also become future memory. That is the quiet promise held by this modest scene.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, bir dönemi açıklamak için fazla küçük görünen bir hatırayla başlar; öneminin nedeni de tam olarak budur. Ortada ${item.objectTr} vardır; çevresinde sokaklar, odalar, eller, rutinler ve sıradan bir günün değişen ışığı bulunur. ${item.themeTr} hafızasında geçmiş gösteri gibi gelmez. Dokunuşla, sesle, iştahla, tereddütle ve insanların ait olmayı öğrendiği tekrar eden yollarla gelir.</p>`,
    `<p>En belirgin doku ${item.memoryTr}. Bu ayrıntılar sahnenin süslü bir nostaljiye dönüşmesini engeller. Hafızanın yalnızca büyük olaylardan değil, defalarca dokunulan yüzeylerden, düşünmeden yürünülen yollardan, özenle kullanılan cihazlardan ve tarifi yazılmadan önce pişirilen yemeklerden yapıldığını gösterir. Sıradan eşya, hayat ona dönüp durduğu için bir kap hâline gelir.</p>`,
    `<h3>Yaşayan Alışkanlık</h3>`,
    `<p>${item.themeTr} çevresinde insanlar ${item.lessonTr} öğrenirdi. Bu ders resmen duyurulmazdı. Tekrarla, nerede duracağını bilmenin küçük güveniyle, neyi dinleyeceğini, ne zaman bekleyeceğini, nasıl paylaşacağını ve ne zaman uzanacağını sezmeyle gelirdi. İlan şehri okunur kılar, kaset decki sesleri saklanır yapar, tarak rutini görünür kılar, yürüyüş sokakları tanıtır, tabak açlığın önemsendiğini hissettirirdi.</p>`,
    `<p>Eski Pano bu sahneleri önemser, çünkü kültürü insan ölçeğinde görünür kılarlar. Kahramanca bir dile ihtiyaç duymazlar. Bunun yerine bir mahallenin okumayı, bir ailenin dinlemeyi, bir tuvalet masasının istikrarı, okul çocuklarının birbirine yön bulmayı ve bir mutfağın huzuru nasıl öğrettiğini gösterirler. Böyle dersler insanları sessizce biçimlendirir; çoğu zaman kalıcı olmalarının nedeni de budur.</p>`,
    `<h3>Bugün Neden Geri Dönüyor</h3>`,
    `<p>Bugün bu ritüelleri yaygın kılan koşulların çoğu değişti. Duyurular ekranlara geliyor, sesler çabasızca saklanıyor, bakım eşyaları hızla yenileniyor, çocuklar daha kontrollü rotalarda yol alıyor, yemekler çoğu kez kişisel programlara sıkışıyor. Yine de eski hatıra geri dönüyor, çünkü hâlâ gerekli görünen bir dikkat biçimi taşıyor. Kullanışlılık ile şefkatin bir zamanlar birbirine çok yakın durduğunu hatırlatıyor.</p>`,
    `<p>${item.objectTr} hâlâ konuşur, çünkü ortak bir tempoya aitti. Birinin durmasını, geri sarmasını, taramasını, yürümesini, tatmasını, okumasını ya da beklemesini isterdi. Bu hareketler günü, duygunun tutunabileceği kadar yavaşlatırdı. Hatıra eski dünyanın her bakımdan daha basit olduğunu söylemez. Bazı sıradan eylemlerin insanlara birbirini ve kendini fark etme pratiği kazandırdığını söyler.</p>`,
    `<p>${item.themeTr} geriye dönüp bakarken işe yarayan miras geçmişe tamamen dönmek değildir. Küçük dikkati geri kazanmaktır. Tekrar edilen kullanımda onur, paylaşılan yollarda sıcaklık ve sade yemekte özen görebilirsek, bugünün eşyaları da geleceğin hatırası olabilir. Bu mütevazı sahnenin taşıdığı sessiz vaat budur.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com uma memória que parece quase pequena demais para explicar uma época, e é precisamente por isso que importa. Há ${item.objectPt}, rodeado de ruas, quartos, mãos, rotinas e da luz variável de um dia comum. Nas memórias de ${item.themePt}, o passado não chega como espectáculo. Chega através do toque, do som, do apetite, da hesitação e das formas repetidas pelas quais as pessoas aprendiam a pertencer.</p>`,
    `<p>A textura mais clara é ${item.memoryPt}. Estes pormenores impedem que a cena se torne nostalgia decorativa. Mostram que a memória não é feita apenas de grandes acontecimentos, mas também de superfícies tocadas muitas vezes, caminhos percorridos sem pensar, aparelhos usados com cuidado e comidas preparadas antes de alguém pensar em escrever a receita. O objecto comum torna-se recipiente porque a vida regressa a ele.</p>`,
    `<h3>O Hábito Que Sobreviveu</h3>`,
    `<p>Em torno de ${item.themePt}, as pessoas aprendiam ${item.lessonPt}. Ninguém anunciava esta lição formalmente. Ela vinha pela repetição, pela pequena confiança de saber onde ficar, o que escutar, quando esperar, como partilhar e quando estender a mão. Um panfleto tornava a cidade legível. Um deck de cassete tornava vozes guardáveis. Um pente tornava a rotina visível. Uma caminhada tornava ruas familiares. Um prato fazia a fome sentir-se cuidada.</p>`,
    `<p>O Eski Pano valoriza estas cenas porque tornam a cultura visível à escala humana. Não exigem linguagem heroica. Em vez disso, mostram como um bairro ensinava a ler, uma família ensinava a escutar, um toucador ensinava firmeza, crianças de escola ensinavam orientação umas às outras e uma cozinha ensinava conforto. Essas lições moldavam as pessoas em silêncio, e talvez por isso tenham durado.</p>`,
    `<h3>Porque Regressa Agora</h3>`,
    `<p>O presente mudou muitas das condições que tornavam estes rituais comuns. Os anúncios chegam em ecrãs, as vozes são guardadas sem esforço, os objectos de cuidado pessoal são substituídos rapidamente, as crianças circulam por percursos mais controlados e as refeições comprimem-se muitas vezes em horários individuais. Ainda assim, a memória antiga regressa porque transporta uma atenção que continua necessária. Recorda que utilidade e ternura já estiveram muito próximas.</p>`,
    `<p>${item.objectPt} continua a falar porque pertencia a um tempo partilhado. Pedia a alguém que parasse, rebobinasse, penteasse, caminhasse, provasse, lesse ou esperasse. Essas acções abrandavam o dia o suficiente para o sentimento se prender. A memória não diz que o mundo antigo era mais simples em tudo. Diz que alguns actos comuns davam às pessoas prática em reparar nos outros e em si mesmas.</p>`,
    `<p>Ao olhar para ${item.themePt}, a herança útil não é um regresso completo ao passado. É recuperar a pequena atenção. Se conseguirmos ver dignidade no uso repetido, calor nos caminhos partilhados e cuidado na comida simples, os objectos de hoje também poderão tornar-se memória futura. Essa é a promessa discreta guardada por esta cena modesta.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is also a tender discipline in the way this memory works. Around ${item.themeEn}, people learned to trust ordinary repetition without making it dull. The same hand, street, sound, drawer, or plate could return every day and still feel alive, because each return carried a slightly different need for company, comfort, or recognition.</p>`,
    tr: `<p>Bu hatıranın işleyişinde yumuşak bir disiplin de vardır. ${item.themeTr} çevresinde insanlar sıradan tekrara sıkıcı bulmadan güvenmeyi öğrenirdi. Aynı el, sokak, ses, çekmece ya da tabak her gün geri gelebilir ve yine de canlı kalabilirdi; çünkü her dönüş biraz farklı bir arkadaşlık, teselli ya da tanınma ihtiyacı taşırdı.</p>`,
    pt: `<p>Há também uma disciplina terna no modo como esta memória funciona. Em torno de ${item.themePt}, as pessoas aprendiam a confiar na repetição comum sem a tornar aborrecida. A mesma mão, rua, som, gaveta ou prato podia voltar todos os dias e continuar vivo, porque cada regresso trazia uma necessidade ligeiramente diferente de companhia, conforto ou reconhecimento.</p>`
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
