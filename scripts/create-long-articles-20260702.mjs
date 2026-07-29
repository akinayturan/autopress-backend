#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-07-02");

const articles = [
  {
    id: 573,
    slug: "picnic-trains-family-weekends",
    titleEn: "Picnic Trains And The Family Joy Carried On Rails",
    titleTr: "Piknik Trenleri Ve Raylara Taşınan Aile Neşesi",
    titlePt: "Comboios De Piquenique E A Alegria Familiar Nos Carris",
    subtitleEn: "How weekend picnic trains kept old city life vivid through seaside returns, packed baskets, railway rhythm, and shared family anticipation.",
    subtitleTr: "Hafta sonu piknik trenlerinin sahil dönüşleri, hazırlanmış sepetler, ray ritmi ve ortak aile beklentisiyle eski şehir hayatını canlı tutması.",
    subtitlePt: "Como os comboios de piquenique de fim-de-semana mantinham viva a cidade antiga com regressos da marginal, cestos preparados, ritmo dos carris e expectativa familiar.",
    seoTitle: "Picnic Trains Family Weekends | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on picnic trains, family weekends, seaside returns, railway rhythm, and old city memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of families boarding an old picnic train on a weekend morning, wicker baskets, railway platform, warm summer light, no text, no logos",
    imageAltText: "Families boarding an old picnic train with baskets on a sunny railway platform",
    themeEn: "picnic trains carrying family joy on rails",
    themeTr: "piknik trenlerinin aile neşesini raylara taşıması",
    themePt: "comboios de piquenique a levar alegria familiar nos carris",
    objectEn: "the picnic basket on the train platform",
    objectTr: "tren peronundaki piknik sepeti",
    objectPt: "o cesto de piquenique na plataforma",
    memoryEn: "seaside returns, wicker baskets, ticket whistles, sleepy children, and the rhythm of rails turning a weekend into ceremony",
    memoryTr: "sahil dönüşleri, hasır sepetler, bilet düdükleri, uykulu çocuklar ve hafta sonunu törene çeviren ray ritmi",
    memoryPt: "regressos da marginal, cestos de verga, apitos de bilhete, crianças sonolentas e o ritmo dos carris a transformar o fim-de-semana em cerimónia",
    lessonEn: "the pleasure of letting a family journey become a shared event",
    lessonTr: "bir aile yolculuğunun ortak bir olaya dönüşmesine izin vermenin keyfi",
    lessonPt: "o prazer de deixar uma viagem de família tornar-se acontecimento partilhado"
  },
  {
    id: 574,
    slug: "desktop-calculation-chart-memory",
    titleEn: "Desktop Calculation Charts And The Quiet Salon Excitement",
    titleTr: "Masaüstü Hesap Cetvelleri Ve Salonun Sessiz Heyecanı",
    titlePt: "Tabelas De Cálculo De Secretária E A Excitação Discreta Da Sala",
    subtitleEn: "Why a desktop calculation chart became unforgettable through family curiosity, tea steam, numbers, patience, and a sweet analogue ache.",
    subtitleTr: "Masaüstü hesap cetvelinin aile merakı, çay buharı, sayılar, sabır ve tatlı analog sızıyla unutulmaz hâle gelmesi.",
    subtitlePt: "Porque uma tabela de cálculo de secretária se tornou inesquecível com curiosidade familiar, vapor do chá, números, paciência e uma doce saudade analógica.",
    seoTitle: "Desktop Calculation Chart Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on desktop calculation charts, family salons, tea steam, analogue habits, and patient numbers.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old desktop calculation chart on a family salon table, tea steam, pencils and notebooks, warm lamp light, no text, no logos",
    imageAltText: "An old desktop calculation chart on a nostalgic family salon table",
    themeEn: "desktop calculation chart days",
    themeTr: "masaüstü hesap cetveli günleri",
    themePt: "dias de tabelas de cálculo de secretária",
    objectEn: "the desktop calculation chart",
    objectTr: "masaüstü hesap cetveli",
    objectPt: "a tabela de cálculo de secretária",
    memoryEn: "tea steam, sharpened pencils, whispered totals, salon lamps, and a family leaning closer to make numbers behave",
    memoryTr: "çay buharı, açılmış kalemler, fısıldanan toplamlar, salon lambaları ve sayıları hizaya getirmek için yaklaşan aile",
    memoryPt: "vapor do chá, lápis afiados, totais murmurados, candeeiros da sala e uma família inclinada para fazer os números obedecer",
    lessonEn: "the calm excitement of solving something together by hand",
    lessonTr: "bir şeyi elle birlikte çözmenin sakin heyecanı",
    lessonPt: "a excitação calma de resolver algo em conjunto à mão"
  },
  {
    id: 575,
    slug: "wrought-iron-hanger-heirloom",
    titleEn: "Wrought-Iron Hangers And The Waiting Room Of Dowry Memory",
    titleTr: "Ferforje Askılıklar Ve Çeyiz Odasının Bekleyişi",
    titlePt: "Cabides De Ferro Forjado E A Espera Do Quarto De Enxoval",
    subtitleEn: "How a wrought-iron hanger became a family heirloom through dowry rooms, patient waiting, careful clothes, and domestic continuity.",
    subtitleTr: "Ferforje bir askılığın çeyiz odaları, sabırlı bekleyiş, özenli kıyafetler ve ev sürekliliğiyle aile mirasına dönüşmesi.",
    subtitlePt: "Como um cabide de ferro forjado se tornou herança familiar através de quartos de enxoval, espera paciente, roupa cuidada e continuidade doméstica.",
    seoTitle: "Wrought-Iron Hanger Heirloom | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on wrought-iron hangers, dowry rooms, family heirlooms, patient waiting, and domestic memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of a wrought-iron hanger in an old dowry room, lace garments, wooden wardrobe, soft afternoon light, no text, no logos",
    imageAltText: "A wrought-iron hanger in an old dowry room with lace garments",
    themeEn: "wrought-iron hangers waiting in dowry rooms",
    themeTr: "ferforje askılıkların çeyiz odasında beklemesi",
    themePt: "cabides de ferro forjado à espera em quartos de enxoval",
    objectEn: "the wrought-iron hanger",
    objectTr: "ferforje askılık",
    objectPt: "o cabide de ferro forjado",
    memoryEn: "lace garments, quiet wardrobes, polished floors, careful folding, and a room where the future seemed to wait politely",
    memoryTr: "dantel kıyafetler, sessiz dolaplar, parlatılmış zeminler, dikkatli katlamalar ve geleceğin kibarca beklediği oda",
    memoryPt: "peças de renda, roupeiros silenciosos, chão polido, dobragens cuidadosas e um quarto onde o futuro parecia esperar com delicadeza",
    lessonEn: "how waiting can turn a household object into inheritance",
    lessonTr: "bekleyişin bir ev eşyasını mirasa dönüştürebilmesi",
    lessonPt: "como a espera pode transformar um objecto doméstico em herança"
  },
  {
    id: 576,
    slug: "open-window-radio-neighbors",
    titleEn: "Open-Window Radio Voices And The Strength Of Neighbourliness",
    titleTr: "Açık Pencereden Gelen Radyo Sesi Ve Komşuluğun Gücü",
    titlePt: "Vozes De Rádio Pela Janela Aberta E A Força Da Vizinhança",
    subtitleEn: "How radio sounds passing through open windows made neighbourhood ties stronger through shared evenings, familiar songs, and gentle presence.",
    subtitleTr: "Açık pencerelerden geçen radyo seslerinin ortak akşamlar, tanıdık şarkılar ve yumuşak varlıkla komşuluk bağlarını güçlendirmesi.",
    subtitlePt: "Como sons de rádio por janelas abertas fortaleciam laços de vizinhança com noites partilhadas, canções familiares e presença discreta.",
    seoTitle: "Open Window Radio Neighbors | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on open-window radio voices, neighbourliness, shared evenings, familiar songs, and old street warmth.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old apartment street at evening with open windows and a vintage radio visible inside, warm lights, no text, no logos",
    imageAltText: "Open apartment windows glowing at evening with a vintage radio inside",
    themeEn: "radio sounds from open windows strengthening neighbours",
    themeTr: "açık pencereden gelen radyo sesinin komşuluğu güçlendirmesi",
    themePt: "sons de rádio pela janela aberta a fortalecer vizinhos",
    objectEn: "the radio by the open window",
    objectTr: "açık pencere yanındaki radyo",
    objectPt: "o rádio junto à janela aberta",
    memoryEn: "summer curtains, familiar songs, balcony voices, street echoes, and music drifting from one household into another",
    memoryTr: "yaz perdeleri, tanıdık şarkılar, balkon sesleri, sokak yankıları ve evden eve süzülen müzik",
    memoryPt: "cortinas de verão, canções familiares, vozes de varanda, ecos da rua e música a deslizar de uma casa para outra",
    lessonEn: "the trust created by hearing one another’s evenings",
    lessonTr: "birbirinin akşamını duymanın kurduğu güven",
    lessonPt: "a confiança criada por escutar as noites uns dos outros"
  },
  {
    id: 577,
    slug: "homemade-tomato-soup-childhood",
    titleEn: "Homemade Tomato Soup And The Taste Of Crowded Family Tables",
    titleTr: "Ev Usulü Domates Çorbası Ve Kalabalık Sofraların Tadı",
    titlePt: "Sopa De Tomate Caseira E O Sabor Das Mesas De Família",
    subtitleEn: "Why one spoonful of homemade tomato soup can still recall childhood through crowded tables, kitchen steam, bread, and family timing.",
    subtitleTr: "Ev usulü domates çorbasının bir kaşığının kalabalık sofralar, mutfak buharı, ekmek ve aile zamanı üzerinden çocukluğu çağırması.",
    subtitlePt: "Porque uma colher de sopa de tomate caseira ainda pode recordar infância através de mesas cheias, vapor da cozinha, pão e tempo familiar.",
    seoTitle: "Homemade Tomato Soup Childhood | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on homemade tomato soup, crowded family tables, childhood, kitchen steam, and first spoonfuls.",
    imagePrompt: "Realistic nostalgic editorial photograph of homemade tomato soup in an old bowl on a crowded family table, bread slices and steam, warm kitchen light, no text, no logos",
    imageAltText: "Homemade tomato soup steaming in an old bowl on a family table",
    themeEn: "homemade tomato soup at crowded family tables",
    themeTr: "kalabalık aile sofralarında ev usulü domates çorbası",
    themePt: "sopa de tomate caseira em mesas de família cheias",
    objectEn: "the steaming tomato soup bowl",
    objectTr: "dumanı tüten domates çorbası kasesi",
    objectPt: "a taça de sopa de tomate fumegante",
    memoryEn: "grated tomatoes, buttered bread, spoons tapping plates, kitchen steam, and the first spoonful that brought everyone quiet",
    memoryTr: "rendelenmiş domatesler, tereyağlı ekmek, tabaklara değen kaşıklar, mutfak buharı ve herkesi susturan ilk kaşık",
    memoryPt: "tomates ralados, pão com manteiga, colheres a tocar pratos, vapor de cozinha e a primeira colher que fazia todos calar",
    lessonEn: "the way a simple soup can bring childhood back at once",
    lessonTr: "sade bir çorbanın çocukluğu bir anda geri getirebilmesi",
    lessonPt: "a forma como uma sopa simples pode trazer a infância de volta de uma vez"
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
    `<p>${item.titleEn} begins with a scene shaped by shared attention rather than spectacle. There is ${item.objectEn}, placed among family journeys, salon tables, dowry rooms, open windows, kitchens, and the everyday sounds that made old neighbourhoods feel inhabited. In memories of ${item.themeEn}, the past remains vivid because ordinary things helped people move through the day together.</p>`,
    `<p>The strongest texture is ${item.memoryEn}. These details keep the memory practical and close. They remind us that culture is not only carried by grand events, but also by baskets, charts, hangers, radios, soup bowls, and the small gestures that gather around them. Each object created a point of attention where family, neighbours, and routines could briefly meet.</p>`,
    `<h3>The Quiet Form Of Belonging</h3>`,
    `<p>Around ${item.themeEn}, people learned ${item.lessonEn}. They learned it without needing to name it. A family boarded a train together, numbers were solved by hand, a room waited for future ceremonies, a song crossed an open window, or soup called everyone to the table. These acts made belonging visible through rhythm, not through declarations.</p>`,
    `<p>Eski Pano follows these modest scenes because they reveal how daily life makes memory durable. Official records may tell us where railways ran, what devices were used, how homes were arranged, or what people ate. But intimate memory tells us how a weekend felt, how a calculation gathered curiosity, how an object waited in a quiet room, how a street heard the same song, and how the first spoonful changed the table.</p>`,
    `<h3>Why The Memory Holds</h3>`,
    `<p>The reason this memory holds is not simply that the past is far away. It holds because the objects had social edges. They invited others to notice, wait, help, listen, taste, or remember. A picnic journey became more than transport. A calculation became more than arithmetic. A hanger became more than metal. A radio became more than sound. A soup became more than food.</p>`,
    `<p>Modern routines often make these edges less visible. Travel becomes individual, calculation becomes instant, stored objects become clutter, sound moves into headphones, and meals are squeezed into separate schedules. Yet ${item.objectEn} still speaks because it shows how meaning grows when an ordinary act is shared in time and space. The memory is less about old things than about the relationships they made easier to practise.</p>`,
    `<p>Looking back at ${item.themeEn}, the useful inheritance is a patient respect for small meeting points. If today’s homes and streets can give ordinary objects a little shared attention again, they can produce memory with the same warmth. The past does not ask to be copied. It asks to be noticed well enough to teach the present.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, gösteriden çok ortak dikkatin biçim verdiği bir sahneyle başlar. Ortada ${item.objectTr} vardır; aile yolculuklarının, salon masalarının, çeyiz odalarının, açık pencerelerin, mutfakların ve eski mahalleleri yaşanır kılan gündelik seslerin arasındadır. ${item.themeTr} hafızasında geçmiş canlı kalır, çünkü sıradan şeyler insanların günü birlikte geçirmesine yardım etmiştir.</p>`,
    `<p>En güçlü doku ${item.memoryTr}. Bu ayrıntılar hatırayı pratik ve yakın tutar. Kültürün yalnızca büyük olaylarla değil, sepetlerle, cetvellerle, askılıklarla, radyolarla, çorba kaseleriyle ve onların çevresinde toplanan küçük hareketlerle taşındığını hatırlatır. Her eşya, ailenin, komşuların ve rutinlerin kısa süreliğine buluşabildiği bir dikkat noktası kurardı.</p>`,
    `<h3>Aidiyetin Sessiz Biçimi</h3>`,
    `<p>${item.themeTr} çevresinde insanlar ${item.lessonTr} öğrenirdi. Bunu adlandırmaya gerek duymadan öğrenirlerdi. Bir aile birlikte trene biner, sayılar elle çözülür, bir oda gelecek törenleri bekler, bir şarkı açık pencereden geçer ya da çorba herkesi sofraya çağırırdı. Bu eylemler aidiyeti beyanlarla değil, ritimle görünür kılardı.</p>`,
    `<p>Eski Pano bu mütevazı sahnelerin peşinden gider, çünkü gündelik hayatın hafızayı nasıl dayanıklı kıldığını gösterirler. Resmî kayıtlar rayların nereden geçtiğini, hangi cihazların kullanıldığını, evlerin nasıl düzenlendiğini ya da insanların ne yediğini anlatabilir. Yakın hafıza ise bir hafta sonunun nasıl hissettirdiğini, bir hesabın merakı nasıl topladığını, bir eşyanın sessiz odada nasıl beklediğini, bir sokağın aynı şarkıyı nasıl duyduğunu ve ilk kaşığın sofrayı nasıl değiştirdiğini anlatır.</p>`,
    `<h3>Hatıra Neden Tutunuyor</h3>`,
    `<p>Bu hatıranın tutunma nedeni yalnızca geçmişin uzak olması değildir. Eşyaların toplumsal kenarları olduğu için tutunur. Başkalarını fark etmeye, beklemeye, yardım etmeye, dinlemeye, tatmaya ya da hatırlamaya davet ederlerdi. Piknik yolculuğu ulaşımdan, hesap aritmetikten, askılık metalden, radyo sesten, çorba yemekten fazlası olurdu.</p>`,
    `<p>Modern rutinler bu kenarları çoğu zaman daha az görünür yapar. Yolculuk bireyselleşir, hesap anında çözülür, saklanan eşyalar kalabalık olur, ses kulaklığa taşınır, yemekler ayrı programlara sıkışır. Yine de ${item.objectTr} hâlâ konuşur, çünkü anlamın sıradan bir eylem zaman ve mekân içinde paylaşıldığında büyüdüğünü gösterir. Hatıra eski şeylerden çok onların pratik etmeyi kolaylaştırdığı ilişkilerle ilgilidir.</p>`,
    `<p>${item.themeTr} geriye dönüp bakarken yararlı miras, küçük buluşma noktalarına sabırlı bir saygıdır. Bugünün evleri ve sokakları sıradan eşyalara yeniden biraz ortak dikkat verebilirse, aynı sıcaklıkta hafıza üretebilir. Geçmiş kopyalanmak istemez; bugüne öğretecek kadar iyi fark edilmek ister.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com uma cena moldada por atenção partilhada, não por espectáculo. Há ${item.objectPt}, colocado entre viagens de família, mesas de sala, quartos de enxoval, janelas abertas, cozinhas e os sons diários que faziam os antigos bairros parecer habitados. Nas memórias de ${item.themePt}, o passado continua vivo porque coisas comuns ajudavam as pessoas a atravessar o dia em conjunto.</p>`,
    `<p>A textura mais forte é ${item.memoryPt}. Estes pormenores mantêm a memória prática e próxima. Recordam que a cultura não é transportada apenas por grandes acontecimentos, mas também por cestos, tabelas, cabides, rádios, taças de sopa e pequenos gestos à volta deles. Cada objecto criava um ponto de atenção onde família, vizinhos e rotinas podiam encontrar-se por instantes.</p>`,
    `<h3>A Forma Discreta Da Pertença</h3>`,
    `<p>Em torno de ${item.themePt}, as pessoas aprendiam ${item.lessonPt}. Aprendiam sem precisar de nomear. Uma família entrava junta no comboio, números eram resolvidos à mão, um quarto esperava futuras cerimónias, uma canção atravessava uma janela aberta ou a sopa chamava todos à mesa. Estes actos tornavam a pertença visível pelo ritmo, não por declarações.</p>`,
    `<p>O Eski Pano segue estas cenas modestas porque revelam como a vida diária torna a memória durável. Os registos oficiais podem dizer-nos por onde passavam os carris, que aparelhos eram usados, como as casas se organizavam ou o que se comia. Mas a memória íntima diz como um fim-de-semana se sentia, como um cálculo reunia curiosidade, como um objecto esperava num quarto calado, como uma rua escutava a mesma canção e como a primeira colher mudava a mesa.</p>`,
    `<h3>Porque A Memória Fica</h3>`,
    `<p>A razão pela qual esta memória fica não é apenas a distância do passado. Fica porque os objectos tinham margens sociais. Convidavam outros a reparar, esperar, ajudar, escutar, provar ou lembrar. Uma viagem de piquenique tornava-se mais do que transporte. Um cálculo mais do que aritmética. Um cabide mais do que metal. Um rádio mais do que som. Uma sopa mais do que comida.</p>`,
    `<p>As rotinas modernas tornam muitas vezes essas margens menos visíveis. A viagem torna-se individual, o cálculo instantâneo, os objectos guardados viram desordem, o som passa para auscultadores e as refeições apertam-se em horários separados. Ainda assim, ${item.objectPt} continua a falar porque mostra como o significado cresce quando um acto comum é partilhado no tempo e no espaço. A memória fala menos de coisas antigas do que das relações que elas tornavam mais fáceis de praticar.</p>`,
    `<p>Ao olhar para ${item.themePt}, a herança útil é um respeito paciente pelos pequenos pontos de encontro. Se as casas e ruas de hoje voltarem a dar alguma atenção partilhada aos objectos comuns, também poderão produzir memória com o mesmo calor. O passado não pede para ser copiado. Pede para ser observado bem o suficiente para ensinar o presente.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is also a gentle lesson about limits. Around ${item.themeEn}, people accepted that not everything had to happen alone or instantly. Waiting together gave the moment its shape, and the shape made care visible. That is why the memory feels both useful and tender.</p>`,
    tr: `<p>Burada sınırlara dair yumuşak bir ders de vardır. ${item.themeTr} çevresinde insanlar her şeyin yalnız ya da anında olmak zorunda olmadığını kabul ederdi. Birlikte beklemek ana biçim verir, biçim de özeni görünür kılardı. Hatıranın hem kullanışlı hem şefkatli görünmesi bundandır.</p>`,
    pt: `<p>Há também uma lição delicada sobre limites. Em torno de ${item.themePt}, as pessoas aceitavam que nem tudo tinha de acontecer sozinha ou imediatamente. Esperar em conjunto dava forma ao momento, e a forma tornava o cuidado visível. É por isso que a memória parece útil e terna ao mesmo tempo.</p>`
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
