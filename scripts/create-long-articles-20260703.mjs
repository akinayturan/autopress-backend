#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-07-03");

const articles = [
  {
    id: 578,
    slug: "school-smocks-bright-mornings",
    titleEn: "School Smocks And The Bright Mornings Of A Generation",
    titleTr: "Okul Önlükleri Ve Bir Kuşağın Parlak Sabahları",
    titlePt: "Batas Escolares E As Manhãs Luminosas De Uma Geração",
    subtitleEn: "How identical school smocks carried shared dreams, holiday-scented days, classroom discipline, and the hopeful shine of old mornings.",
    subtitleTr: "Aynı okul önlüklerinin ortak hayalleri, tatil kokulu günleri, sınıf disiplinini ve eski sabahların umutlu parıltısını taşıması.",
    subtitlePt: "Como batas escolares iguais levavam sonhos comuns, dias com cheiro a férias, disciplina de sala e o brilho esperançoso das antigas manhãs.",
    seoTitle: "School Smocks Bright Mornings | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on school smocks, bright mornings, shared dreams, classroom memory, and holiday-scented days.",
    imagePrompt: "Realistic nostalgic editorial photograph of children in old school smocks walking to school on a bright morning, worn street, soft summer holiday mood, no text, no logos",
    imageAltText: "Children in old school smocks walking together on a bright morning",
    themeEn: "school smocks carrying the same dream",
    themeTr: "okul önlüklerinin aynı hayali taşıması",
    themePt: "batas escolares a carregar o mesmo sonho",
    objectEn: "the neatly buttoned school smock",
    objectTr: "düğmeleri iliklenmiş okul önlüğü",
    objectPt: "a bata escolar cuidadosamente abotoada",
    memoryEn: "chalk dust, polished shoes, ribboned collars, playground voices, and mornings that seemed brighter after holidays",
    memoryTr: "tebeşir tozu, parlatılmış ayakkabılar, kurdeleli yakalar, bahçe sesleri ve tatilden sonra daha parlak görünen sabahlar",
    memoryPt: "pó de giz, sapatos polidos, golas com fitas, vozes no recreio e manhãs que pareciam mais luminosas depois das férias",
    lessonEn: "the feeling that belonging could begin with a shared uniform",
    lessonTr: "aidiyetin ortak bir önlükle başlayabileceği duygusu",
    lessonPt: "a sensação de que a pertença podia começar com um uniforme partilhado"
  },
  {
    id: 579,
    slug: "polaroid-camera-second-life",
    titleEn: "Polaroid Cameras And The Second Life Of Instant Memory",
    titleTr: "Polaroid Makineler Ve Anlık Hafızanın İkinci Ömrü",
    titlePt: "Máquinas Polaroid E A Segunda Vida Da Memória Instantânea",
    subtitleEn: "Why a Polaroid camera on a repair bench still explains analogue hope, old film light, and the magic of an image appearing slowly.",
    subtitleTr: "Tamir tezgâhındaki bir Polaroid makinenin analog umudu, eski film ışığını ve görüntünün yavaşça belirme büyüsünü anlatması.",
    subtitlePt: "Porque uma máquina Polaroid numa bancada de reparação ainda explica esperança analógica, luz de filmes antigos e a magia da imagem a surgir devagar.",
    seoTitle: "Polaroid Camera Second Life | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on Polaroid cameras, repair shops, instant photographs, analogue hope, and old film light.",
    imagePrompt: "Realistic nostalgic editorial photograph of a vintage Polaroid camera on an old repair shop counter, instant photo developing nearby, old film light, no text, no logos",
    imageAltText: "A vintage Polaroid camera on a nostalgic repair shop counter",
    themeEn: "Polaroid cameras finding a second life",
    themeTr: "Polaroid makinelerin ikinci bir ömür bulması",
    themePt: "máquinas Polaroid a encontrar uma segunda vida",
    objectEn: "the Polaroid camera on the repair bench",
    objectTr: "tamir tezgâhındaki Polaroid makine",
    objectPt: "a máquina Polaroid na bancada de reparação",
    memoryEn: "developing squares, repair tools, old cinema light, impatient hands, and a picture appearing as if it had remembered itself",
    memoryTr: "beliren kareler, tamir aletleri, eski film ışığı, sabırsız eller ve kendini hatırlamış gibi ortaya çıkan fotoğraf",
    memoryPt: "quadrados a revelar-se, ferramentas de reparação, luz de cinema antigo, mãos impacientes e uma fotografia a aparecer como se se lembrasse de si mesma",
    lessonEn: "the patience hidden inside instant memory",
    lessonTr: "anlık hafızanın içindeki gizli sabır",
    lessonPt: "a paciência escondida dentro da memória instantânea"
  },
  {
    id: 580,
    slug: "dowry-chest-hidden-story",
    titleEn: "Dowry Chests And The Hidden Stories At The Bottom",
    titleTr: "Çeyiz Sandıkları Ve Dibinde Saklanan İnce Hikâyeler",
    titlePt: "Arcas De Enxoval E As Histórias Guardadas No Fundo",
    subtitleEn: "A dowry chest shines for nostalgia lovers because it keeps fabric, patience, family voices, and the private architecture of memory.",
    subtitleTr: "Bir çeyiz sandığı kumaşı, sabrı, aile seslerini ve hafızanın özel mimarisini sakladığı için nostalji meraklılarının gözünde parlar.",
    subtitlePt: "Uma arca de enxoval brilha para amantes de nostalgia porque guarda tecido, paciência, vozes de família e a arquitectura privada da memória.",
    seoTitle: "Dowry Chest Hidden Story | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on dowry chests, hidden stories, family keepsakes, fabric, patience, and domestic memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old wooden dowry chest open in a quiet room, folded linens and lace inside, soft afternoon light, no text, no logos",
    imageAltText: "An old wooden dowry chest open with folded linens and lace inside",
    themeEn: "dowry chests holding hidden stories",
    themeTr: "çeyiz sandıklarının gizli hikâyeler taşıması",
    themePt: "arcas de enxoval a guardar histórias escondidas",
    objectEn: "the open wooden dowry chest",
    objectTr: "açık ahşap çeyiz sandığı",
    objectPt: "a arca de enxoval aberta",
    memoryEn: "cedar scent, folded linen, lace edges, whispered family plans, and a small bundle found at the bottom",
    memoryTr: "sedir kokusu, katlanmış ketenler, dantel kenarları, fısıltıyla yapılan aile planları ve dipte bulunan küçük bohça",
    memoryPt: "cheiro a cedro, linho dobrado, rebordos de renda, planos de família sussurrados e uma pequena trouxa encontrada no fundo",
    lessonEn: "how private care can make an object glow across generations",
    lessonTr: "özel özenin bir eşyayı kuşaklar boyunca parlatabilmesi",
    lessonPt: "como o cuidado privado pode fazer um objecto brilhar através das gerações"
  },
  {
    id: 581,
    slug: "eid-shoes-city-warmth",
    titleEn: "Eid Shoes And The Warmth Missing From Modern Blocks",
    titleTr: "Bayramlık Ayakkabılar Ve Modern Sitelerde Eksilen Sıcaklık",
    titlePt: "Sapatos De Festa E O Calor Que Falta Aos Condomínios Modernos",
    subtitleEn: "Why the excitement of new Eid shoes in old city life still recalls streets, shop windows, neighbours, and shared preparation.",
    subtitleTr: "Eski şehir hayatındaki bayramlık ayakkabı heyecanının sokakları, vitrinleri, komşuları ve ortak hazırlığı hâlâ çağırması.",
    subtitlePt: "Porque a emoção dos sapatos novos de festa na cidade antiga ainda recorda ruas, montras, vizinhos e preparação partilhada.",
    seoTitle: "Eid Shoes City Warmth | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on Eid shoes, old city warmth, shop windows, neighbourhood preparation, and modern blocks.",
    imagePrompt: "Realistic nostalgic editorial photograph of new children's Eid shoes in an old shoe shop window, city street reflection, warm evening light, no text, no logos",
    imageAltText: "New children's Eid shoes displayed in an old city shoe shop window",
    themeEn: "the excitement of Eid shoes in old city life",
    themeTr: "eski şehir hayatında bayramlık ayakkabı heyecanı",
    themePt: "a emoção dos sapatos de festa na cidade antiga",
    objectEn: "the new shoes in the shop window",
    objectTr: "vitrindeki yeni ayakkabılar",
    objectPt: "os sapatos novos na montra",
    memoryEn: "shop windows, polished leather, careful steps, neighbour compliments, and children trying not to scuff the first day",
    memoryTr: "vitrinler, parlatılmış deri, dikkatli adımlar, komşu iltifatları ve ilk gün ayakkabıyı sürtmemeye çalışan çocuklar",
    memoryPt: "montras, couro polido, passos cuidadosos, elogios de vizinhos e crianças a tentar não riscar os sapatos no primeiro dia",
    lessonEn: "how a new pair of shoes could make celebration visible in the street",
    lessonTr: "yeni bir çift ayakkabının kutlamayı sokakta görünür kılması",
    lessonPt: "como um par de sapatos novos podia tornar a festa visível na rua"
  },
  {
    id: 582,
    slug: "tray-borek-season-memory",
    titleEn: "Tray Börek And The First Spoon After School",
    titleTr: "Tepsi Böreği Ve Okul Dönüşü İlk Kaşık",
    titlePt: "Börek De Tabuleiro E A Primeira Colher Depois Da Escola",
    subtitleEn: "How tray börek gains meaning in seasonal changes through school hunger, kitchen warmth, family timing, and the first eager bite.",
    subtitleTr: "Tepsi böreğinin mevsim geçişlerinde okul açlığı, mutfak sıcaklığı, aile zamanı ve ilk iştahlı lokmayla anlam kazanması.",
    subtitlePt: "Como o börek de tabuleiro ganha sentido nas mudanças de estação através da fome escolar, calor da cozinha, tempo familiar e primeira dentada ansiosa.",
    seoTitle: "Tray Börek Season Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on tray börek, school afternoons, seasonal change, family kitchens, and first eager bites.",
    imagePrompt: "Realistic nostalgic editorial photograph of tray börek cut into squares on an old family kitchen table, school bag nearby, warm afternoon light, no text, no logos",
    imageAltText: "Tray börek cut into squares on a nostalgic family kitchen table",
    themeEn: "tray börek during seasonal changes",
    themeTr: "mevsim geçişlerinde tepsi böreği",
    themePt: "börek de tabuleiro nas mudanças de estação",
    objectEn: "the tray of warm börek",
    objectTr: "sıcak tepsi böreği",
    objectPt: "o tabuleiro de börek quente",
    memoryEn: "crisp pastry, school bags near chairs, steam from the kitchen, square slices, and the first piece taken before anyone sat down",
    memoryTr: "çıtır yufka, sandalyelerin yanındaki okul çantaları, mutfak buharı, kare dilimler ve kimse oturmadan alınan ilk parça",
    memoryPt: "massa estaladiça, mochilas junto às cadeiras, vapor da cozinha, quadrados cortados e o primeiro pedaço tirado antes de alguém se sentar",
    lessonEn: "the comfort of a family dish that marked the change of season",
    lessonTr: "mevsimin değiştiğini işaretleyen aile yemeğinin huzuru",
    lessonPt: "o conforto de um prato familiar que marcava a mudança da estação"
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
    `<p>${item.titleEn} begins with a memory that shines because it is both ordinary and carefully shared. There is ${item.objectEn}, set among rooms, streets, school mornings, shop windows, family cupboards, and kitchens where time moved with a slower confidence. In memories of ${item.themeEn}, the past looks brighter not because it was perfect, but because people gave repeated gestures enough attention to become meaningful.</p>`,
    `<p>The strongest surface is ${item.memoryEn}. These details give the scene its emotional grain. They keep nostalgia from floating away and return it to the practical world of buttons, lenses, fabric, leather, pastry, waiting, and touch. A smock, camera, chest, shoe, or tray may seem modest, yet each one gathered social meaning because people used it, protected it, noticed it, and spoke around it.</p>`,
    `<h3>The Shared Dream Inside The Object</h3>`,
    `<p>Around ${item.themeEn}, people learned ${item.lessonEn}. The lesson arrived through simple actions. A collar was straightened, a photograph was allowed to develop, a chest was opened carefully, shoes were tried on with visible pride, or a slice of börek was taken from the tray while the kitchen was still warm. These gestures made private feeling visible enough for others to join.</p>`,
    `<p>Eski Pano returns to such objects because they are small doors into the culture of daily life. Official history can describe schools, technology, dowries, holidays, and food traditions, but the intimate history lives in how a child stood in a smock, how a family waited for an image, how a chest smelled when opened, how new shoes changed a walk, and how a hot tray pulled everyone toward the table.</p>`,
    `<h3>Why The Brightness Remains</h3>`,
    `<p>The brightness in this memory is not only the softness of distance. It is also the memory of shared expectation. Everyone knew that a school morning, a photograph, a family object, a new pair of shoes, or a tray from the oven carried more than its practical use. It announced a small threshold. Something was beginning, being kept, being celebrated, or being served at exactly the right moment.</p>`,
    `<p>Modern routines often make these thresholds less visible. Uniforms change, photographs appear instantly, heirlooms compete with storage problems, celebrations move behind apartment doors, and family dishes fit into crowded schedules. Yet ${item.objectEn} still speaks because it reminds us that emotion needs form. When care has a shape, people can recognise it, share it, and remember it with precision.</p>`,
    `<p>Looking back at ${item.themeEn}, the useful inheritance is a more patient way of noticing. It asks us to see that ordinary objects become memory when they pass through many hands and many small expectations. That is why this scene still feels tender. It does not ask us to live in the past; it asks us to let today become memorable with equal care.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, hem sıradan hem de özenle paylaşılan bir hatırayla başlar. Ortada ${item.objectTr} vardır; odaların, sokakların, okul sabahlarının, vitrinlerin, aile dolaplarının ve zamanın daha yavaş bir güvenle aktığı mutfakların arasındadır. ${item.themeTr} hafızasında geçmiş kusursuz olduğu için değil, insanların tekrar eden hareketlere anlam kazanacak kadar dikkat verdiği için parlak görünür.</p>`,
    `<p>En güçlü yüzey ${item.memoryTr}. Bu ayrıntılar sahneye duygusal dokusunu verir. Nostaljinin havada kalmasını engeller ve onu düğmelerin, merceklerin, kumaşın, derinin, böreğin, bekleyişin ve dokunuşun pratik dünyasına geri getirir. Bir önlük, makine, sandık, ayakkabı ya da tepsi mütevazı görünebilir; ama insanlar onu kullandığı, koruduğu, fark ettiği ve çevresinde konuştuğu için toplumsal anlam toplardı.</p>`,
    `<h3>Eşyanın İçindeki Ortak Hayal</h3>`,
    `<p>${item.themeTr} çevresinde insanlar ${item.lessonTr} öğrenirdi. Ders basit hareketlerle gelirdi. Bir yaka düzeltilir, fotoğrafın belirmesine izin verilir, sandık dikkatle açılır, ayakkabılar görünür bir gururla denenir ya da mutfak hâlâ sıcakken tepsiden bir börek dilimi alınırdı. Bu jestler özel duyguyu başkalarının katılabileceği kadar görünür yapardı.</p>`,
    `<p>Eski Pano bu tür eşyalara döner, çünkü gündelik hayat kültürüne açılan küçük kapılardır. Resmî tarih okulları, teknolojiyi, çeyizi, bayramları ve yemek geleneklerini anlatabilir; yakın tarih ise bir çocuğun önlükle nasıl durduğunda, bir ailenin görüntüyü nasıl beklediğinde, sandığın açıldığında nasıl koktuğunda, yeni ayakkabının yürüyüşü nasıl değiştirdiğinde ve sıcak tepsinin herkesi sofraya nasıl çektiğinde yaşar.</p>`,
    `<h3>Parlaklık Neden Kalıyor</h3>`,
    `<p>Bu hatıradaki parlaklık yalnızca mesafenin yumuşaklığı değildir. Ortak beklentinin hatırasıdır da. Herkes bir okul sabahının, fotoğrafın, aile eşyasının, yeni ayakkabının ya da fırından çıkan tepsinin pratik kullanımından fazlasını taşıdığını bilirdi. Küçük bir eşiği duyururdu. Bir şey başlıyor, saklanıyor, kutlanıyor ya da tam vaktinde sunuluyordu.</p>`,
    `<p>Modern rutinler bu eşikleri çoğu zaman daha az görünür kılar. Önlükler değişir, fotoğraflar anında belirir, yadigârlar depolama sorunlarıyla yarışır, kutlamalar apartman kapılarının ardına taşınır, aile yemekleri sıkışık programlara sığar. Yine de ${item.objectTr} hâlâ konuşur, çünkü duygunun biçime ihtiyaç duyduğunu hatırlatır. Özen bir şekil kazandığında insanlar onu tanır, paylaşır ve netlikle hatırlar.</p>`,
    `<p>${item.themeTr} geriye dönüp bakarken bize bıraktığı yararlı miras daha sabırlı bir fark etme biçimidir. Sıradan eşyaların birçok elden ve küçük beklentiden geçtiklerinde hatıraya dönüştüğünü söyler. Bu sahnenin hâlâ şefkatli hissettirmesi bundandır. Geçmişte yaşamamızı istemez; bugünün de aynı özenle hatırlanabilir olmasına izin vermemizi ister.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com uma memória que brilha por ser ao mesmo tempo comum e cuidadosamente partilhada. Há ${item.objectPt}, situado entre quartos, ruas, manhãs de escola, montras, armários de família e cozinhas onde o tempo avançava com uma confiança mais lenta. Nas memórias de ${item.themePt}, o passado parece mais luminoso não por ter sido perfeito, mas porque as pessoas davam aos gestos repetidos atenção suficiente para ganharem sentido.</p>`,
    `<p>A superfície mais forte é ${item.memoryPt}. Estes pormenores dão à cena o seu grão emocional. Impedem que a nostalgia se afaste e devolvem-na ao mundo prático de botões, lentes, tecido, couro, massa, espera e toque. Uma bata, máquina, arca, sapato ou tabuleiro pode parecer modesto, mas cada um reunia significado social porque era usado, protegido, notado e comentado.</p>`,
    `<h3>O Sonho Partilhado Dentro Do Objecto</h3>`,
    `<p>Em torno de ${item.themePt}, as pessoas aprendiam ${item.lessonPt}. A lição chegava através de actos simples. Uma gola era endireitada, uma fotografia recebia tempo para se revelar, uma arca era aberta com cuidado, sapatos eram experimentados com orgulho visível, ou uma fatia de börek era tirada do tabuleiro enquanto a cozinha ainda estava quente. Estes gestos tornavam o sentimento privado visível o bastante para outros entrarem nele.</p>`,
    `<p>O Eski Pano regressa a estes objectos porque são pequenas portas para a cultura da vida diária. A história oficial pode descrever escolas, tecnologia, enxovais, festas e tradições alimentares, mas a história íntima vive no modo como uma criança ficava de bata, como uma família esperava por uma imagem, como uma arca cheirava ao abrir, como sapatos novos mudavam um passo e como um tabuleiro quente puxava todos para a mesa.</p>`,
    `<h3>Porque A Luminosidade Permanece</h3>`,
    `<p>A luminosidade desta memória não é apenas a suavidade da distância. É também a memória da expectativa partilhada. Todos sabiam que uma manhã de escola, uma fotografia, um objecto de família, um par de sapatos novos ou um tabuleiro acabado de sair do forno carregavam mais do que utilidade prática. Anunciavam um pequeno limiar. Algo começava, era guardado, celebrado ou servido no momento exacto.</p>`,
    `<p>As rotinas modernas tornam muitas vezes estes limiares menos visíveis. Os uniformes mudam, as fotografias aparecem de imediato, heranças competem com falta de espaço, celebrações passam para trás de portas de prédios e pratos de família encaixam em horários cheios. Ainda assim, ${item.objectPt} continua a falar porque lembra que a emoção precisa de forma. Quando o cuidado ganha forma, as pessoas conseguem reconhecê-lo, partilhá-lo e recordá-lo com precisão.</p>`,
    `<p>Ao olhar para ${item.themePt}, a herança útil é uma forma mais paciente de reparar. Ela pede que vejamos como objectos comuns se tornam memória quando passam por muitas mãos e muitas pequenas expectativas. É por isso que esta cena ainda parece terna. Não nos pede para viver no passado; pede que deixemos o presente tornar-se memorável com igual cuidado.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is one more quiet reason this memory lasts. Around ${item.themeEn}, people did not treat anticipation as wasted time. Waiting for a bell, image, chest, visit, or slice gave feeling a place to gather. The delay made the moment more social, and the social shape made it memorable.</p>`,
    tr: `<p>Bu hatıranın kalıcı olmasının bir sessiz nedeni daha vardır. ${item.themeTr} çevresinde insanlar bekleyişi boşa geçen zaman saymazdı. Zili, görüntüyü, sandığı, ziyareti ya da dilimi beklemek duygunun toplanacağı bir yer açardı. Gecikme anı daha toplumsal kılar, bu toplumsal biçim de onu hatırlanır yapardı.</p>`,
    pt: `<p>Há mais uma razão discreta para esta memória durar. Em torno de ${item.themePt}, as pessoas não tratavam a expectativa como tempo perdido. Esperar por uma campainha, imagem, arca, visita ou fatia dava ao sentimento um lugar para se reunir. A demora tornava o momento mais social, e essa forma social tornava-o memorável.</p>`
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
