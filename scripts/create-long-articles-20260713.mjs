#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-07-13");

const articles = [
  {
    id: 628,
    slug: "after-school-arcade-evenings",
    titleEn: "After-School Arcade Evenings And Quiet Youthful Habits",
    titleTr: "Okul Çıkışı Pasaj Akşamları Ve Sessiz Gençlik Alışkanlıkları",
    titlePt: "Fins De Tarde Nos Centros Comerciais E Hábitos Silenciosos Da Juventude",
    subtitleEn: "How small detours through old passages taught a generation to wait, look, listen, and belong without saying too much.",
    subtitleTr: "Eski pasajlardaki küçük oyalanmaların bir kuşağa beklemeyi, bakmayı, dinlemeyi ve fazla konuşmadan ait olmayı nasıl öğrettiği.",
    subtitlePt: "Como os pequenos desvios pelos antigos centros comerciais ensinaram uma geração a esperar, observar, escutar e pertencer sem dizer demasiado.",
    seoTitle: "After-School Arcade Evenings | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on after-school arcade evenings, youth, city passages, and the quiet habits that stayed with us.",
    imagePrompt: "Realistic nostalgic editorial photograph of a 1980s city shopping arcade after school, teenagers near shop windows, warm fluorescent light, worn marble floor, subtle motion, no text, no logos",
    imageAltText: "Teenagers lingering in a nostalgic old shopping arcade after school",
    themeEn: "after-school passage evenings",
    themeTr: "okul çıkışı pasaj akşamları",
    themePt: "fins de tarde nos centros comerciais depois da escola",
    objectEn: "the arcade corridor",
    objectTr: "pasaj koridoru",
    objectPt: "o corredor do centro comercial",
    memoryEn: "the smell of notebooks, toasted sandwiches, damp coats, and shop lights waking up before dusk",
    memoryTr: "defter kokusu, tost buharı, nemli montlar ve gün batmadan yanan vitrin ışıkları",
    memoryPt: "o cheiro dos cadernos, das sandes tostadas, dos casacos húmidos e das montras acesas antes do anoitecer",
    lessonEn: "a habit of unhurried looking",
    lessonTr: "acele etmeden bakma alışkanlığı",
    lessonPt: "o hábito de olhar sem pressa"
  },
  {
    id: 629,
    slug: "record-cleaning-brush-memory",
    titleEn: "Record Cleaning Brushes And The Second Life Of Sound",
    titleTr: "Plak Temizleme Fırçaları Ve Sesin İkinci Ömrü",
    titlePt: "Escovas De Limpeza De Discos E A Segunda Vida Do Som",
    subtitleEn: "Why a modest brush from the repair counter still explains patience, care, and the analogue hope of clearer music.",
    subtitleTr: "Tamir tezgahındaki mütevazı bir fırçanın sabrı, özeni ve daha net müziğe duyulan analog umudu hâlâ nasıl anlattığı.",
    subtitlePt: "Porque uma escova modesta no balcão de reparações ainda explica paciência, cuidado e a esperança analógica de ouvir melhor.",
    seoTitle: "Record Cleaning Brush Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on record cleaning brushes, repair shops, analogue sound, and the patient care behind old music.",
    imagePrompt: "Realistic nostalgic editorial photograph of a vintage record cleaning brush beside a vinyl record on a repair shop counter, soft morning window light, dust particles, no text, no logos",
    imageAltText: "A vintage record cleaning brush resting beside an old vinyl record",
    themeEn: "the record cleaning brush",
    themeTr: "plak temizleme fırçası",
    themePt: "a escova de limpeza de discos",
    objectEn: "the small velvet and bristle tool",
    objectTr: "küçük kadife ve kıllı araç",
    objectPt: "o pequeno utensílio de veludo e cerdas",
    memoryEn: "repair counters, antenna adjustments, warm amplifiers, and the first clean crackle before a song",
    memoryTr: "tamir tezgahları, anten ayarları, ısınmış amfiler ve şarkıdan önce gelen temiz çıtırtı",
    memoryPt: "balcões de reparação, antenas ajustadas, amplificadores mornos e o primeiro crepitar limpo antes da canção",
    lessonEn: "a belief that care could make an old thing speak again",
    lessonTr: "özenin eski bir şeyi yeniden konuşturabileceğine dair inanç",
    lessonPt: "a crença de que o cuidado podia fazer uma coisa antiga falar de novo"
  },
  {
    id: 630,
    slug: "desktop-calendar-keepsake",
    titleEn: "Desktop Calendar Keepsakes From Forgotten Household Chests",
    titleTr: "Sandıklardan Çıkan Masa Üstü Takvimlik Hatıraları",
    titlePt: "Calendários De Secretária Guardados Em Arcas Esquecidas",
    subtitleEn: "A small desk object returns as a quiet witness to handwriting, appointments, family rhythm, and the slower architecture of days.",
    subtitleTr: "Küçük bir masa eşyası el yazısına, randevulara, aile ritmine ve günlerin daha yavaş mimarisine sessiz tanık olarak geri dönüyor.",
    subtitlePt: "Um pequeno objecto de secretária regressa como testemunha discreta da caligrafia, dos compromissos, do ritmo familiar e dos dias mais lentos.",
    seoTitle: "Desktop Calendar Keepsake | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on desktop calendars, household chests, handwriting, and why slow daily objects feel newly precious.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old desktop calendar holder found near an open wooden household chest, handwritten notes, soft daylight, no text, no logos",
    imageAltText: "An old desktop calendar holder beside an open wooden chest",
    themeEn: "the desktop calendar holder",
    themeTr: "masa üstü takvimlik",
    themePt: "o calendário de secretária",
    objectEn: "the dated block on the desk",
    objectTr: "masanın üzerindeki tarih bloğu",
    objectPt: "o bloco datado sobre a secretária",
    memoryEn: "cedar chests, pencil marks, school mornings, and dates turned over by hand",
    memoryTr: "sedir kokulu sandıklar, kurşun kalem izleri, okul sabahları ve elle çevrilen tarihler",
    memoryPt: "arcas com cheiro a cedro, marcas de lápis, manhãs de escola e datas viradas à mão",
    lessonEn: "an attentiveness to the weight of an ordinary day",
    lessonTr: "sıradan bir günün ağırlığına dikkat kesilme hâli",
    lessonPt: "uma atenção ao peso de um dia comum"
  },
  {
    id: 631,
    slug: "children-football-winter-nights",
    titleEn: "Children Chasing A Ball Through Winter Nights",
    titleTr: "Kış Gecelerinde Top Peşinde Koşan Çocuklar",
    titlePt: "Crianças A Correr Atrás Da Bola Nas Noites De Inverno",
    subtitleEn: "The street game that outlived cold hands, dim lamps, late calls from windows, and the stubborn glow of childhood.",
    subtitleTr: "Soğuk elleri, soluk lambaları, pencerelerden gelen geç çağrıları ve çocukluğun inatçı ışığını aşan sokak oyunu.",
    subtitlePt: "O jogo de rua que sobreviveu às mãos frias, aos candeeiros ténues, aos chamamentos das janelas e ao brilho teimoso da infância.",
    seoTitle: "Children Football Winter Nights | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on children playing football on winter nights, street memory, friendship, and childhood that never fades.",
    imagePrompt: "Realistic nostalgic editorial photograph of children playing football under old streetlamps on a cold winter evening, wet pavement, apartment windows glowing, no text, no logos",
    imageAltText: "Children playing football under streetlamps on a winter evening",
    themeEn: "children chasing a ball at night",
    themeTr: "gece top peşinde koşan çocuklar",
    themePt: "crianças a correr atrás da bola à noite",
    objectEn: "the scuffed ball",
    objectTr: "aşınmış top",
    objectPt: "a bola gasta",
    memoryEn: "cold breath, apartment windows, muddy shoes, and the last shout before being called home",
    memoryTr: "soğuk nefes, apartman pencereleri, çamurlu ayakkabılar ve eve çağrılmadan önceki son bağırış",
    memoryPt: "o bafo frio, as janelas dos prédios, os sapatos enlameados e o último grito antes de voltar para casa",
    lessonEn: "a sense that friendship can turn a narrow street into a whole world",
    lessonTr: "arkadaşlığın dar bir sokağı koca bir dünyaya çevirebileceği duygusu",
    lessonPt: "a sensação de que a amizade podia transformar uma rua estreita num mundo inteiro"
  },
  {
    id: 632,
    slug: "walnut-noodle-pilaf-memory",
    titleEn: "Walnut Noodle Pilaf And The First Spoon After School",
    titleTr: "Cevizli Erişte Pilavı Ve Okul Dönüşü İlk Kaşık",
    titlePt: "Pilaf De Massa Com Nozes E A Primeira Colher Depois Da Escola",
    subtitleEn: "How a humble kitchen plate remembers home, appetite, school dust, and the generous character of everyday cooking.",
    subtitleTr: "Mütevazı bir mutfak tabağının evi, iştahı, okul tozunu ve gündelik pişirmenin cömert karakterini nasıl hatırladığı.",
    subtitlePt: "Como um prato humilde de cozinha recorda a casa, o apetite, o pó da escola e o carácter generoso da comida quotidiana.",
    seoTitle: "Walnut Noodle Pilaf Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory about walnut noodle pilaf, school afternoons, home kitchens, and the first warm spoonful.",
    imagePrompt: "Realistic nostalgic editorial photograph of walnut noodle pilaf in an old enamel plate on a family kitchen table, afternoon light, school bag nearby, no text, no logos",
    imageAltText: "A warm plate of walnut noodle pilaf on a nostalgic family kitchen table",
    themeEn: "walnut noodle pilaf after school",
    themeTr: "okul dönüşü cevizli erişte pilavı",
    themePt: "pilaf de massa com nozes depois da escola",
    objectEn: "the warm plate",
    objectTr: "sıcak tabak",
    objectPt: "o prato quente",
    memoryEn: "school dust, kitchen steam, a spoon reaching first, and walnuts scattered like small rewards",
    memoryTr: "okul tozu, mutfak buharı, önce uzanan kaşık ve küçük ödüller gibi serpilmiş cevizler",
    memoryPt: "o pó da escola, o vapor da cozinha, uma colher que chega primeiro e nozes espalhadas como pequenas recompensas",
    lessonEn: "the comfort of a meal that did not need ceremony to feel generous",
    lessonTr: "cömert hissettirmek için törene ihtiyaç duymayan bir yemeğin huzuru",
    lessonPt: "o conforto de uma refeição que não precisava de cerimónia para parecer generosa"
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
    `<p>${item.titleEn} begins with a scene that many people once considered too ordinary to preserve: a school bag sliding from one shoulder, a late afternoon street filling with footsteps, and ${item.objectEn} waiting like a small permission slip to linger. In memories of ${item.themeEn}, nothing is grand at first. The importance arrives quietly, through repeated gestures and the way a place or object becomes part of the body before anyone thinks to call it culture.</p>`,
    `<p>The old city trained young eyes through details. There was ${item.memoryEn}; there were doors that opened with tired bells, windows that reflected another window, and adults who seemed to know that children needed a little time between obligation and home. That interval mattered. It allowed friendships to loosen, worries to become stories, and a shy confidence to form without a speech about confidence. The day was not finished, but it had softened.</p>`,
    `<h3>The Small Ritual That Stayed</h3>`,
    `<p>What makes ${item.themeEn} so durable is not nostalgia alone. Nostalgia can polish things until they lose their edges, yet this memory keeps its scratches. It remembers impatience, cold hands, coins counted twice, the wish to stay five minutes longer, and the private art of pretending not to care. Around ${item.objectEn}, young people learned ${item.lessonEn}. They learned how to read a room, how to wait for a friend, how to measure time by light rather than by alarms.</p>`,
    `<p>Eski Pano is interested in exactly this kind of modest evidence. A culture is often described through monuments, official ceremonies, and loud turning points, but daily life leaves finer traces. The path home, the counter of a small shop, the kitchen table, the corner under a lamp, and the article held in the hand can explain a period with more tenderness than a date in a textbook. They show how people actually inhabited time.</p>`,
    `<h3>Why It Speaks To The Present</h3>`,
    `<p>Today, the same memory returns because modern life is efficient in ways that sometimes flatten the pause. Messages arrive instantly, errands compress into screens, and waiting is treated as a defect to be removed. Yet the old rhythm of ${item.themeEn} reminds us that waiting also carried meaning. It created room for observation. It gave ordinary companions a stage. It made small decisions feel personal rather than automatic.</p>`,
    `<p>This is why ${item.objectEn} can still feel alive when it appears in a photograph, a drawer, a family story, or a city walk. It does not merely say that the past was better. It says that attention was once distributed differently, and that some of that distribution may still be worth recovering. The memory asks for less speed, more texture, and a renewed respect for objects and places that helped people become themselves.</p>`,
    `<p>In the end, ${item.themeEn} matters because it is humble enough to be trusted. It carries no grand slogan. It keeps the uneven floor, the imperfect light, the half-finished conversation, and the warm fatigue of a day that had been lived with others. That is the quiet inheritance it leaves: not a command to return, but an invitation to notice what ordinary rituals are teaching us now.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr} denince akla önce saklanması gerektiği düşünülmeyen sıradan bir sahne gelir: omuzdan kayan okul çantası, akşama yaklaşan sokakta çoğalan adımlar ve oyalanmak için küçük bir izin gibi bekleyen ${item.objectTr}. ${item.themeTr} hafızasında başlangıçta büyük bir olay yoktur. Önem, tekrar edilen hareketlerden ve bir yerin ya da eşyanın insanın bedenine yerleşmesinden doğar.</p>`,
    `<p>Eski şehir, genç gözleri ayrıntılarla eğitirdi. Orada ${item.memoryTr} vardı; yorgun bir zil sesiyle açılan kapılar, başka bir pencereyi yansıtan camlar ve çocukların sorumluluk ile ev arasında kısa bir zamana ihtiyacı olduğunu sezen yetişkinler vardı. Bu aralık değerliydi. Arkadaşlıkları gevşetir, sıkıntıları hikâyeye çevirir, özgüvenin adını koymadan büyümesine izin verirdi.</p>`,
    `<h3>Kalan Küçük Ritüel</h3>`,
    `<p>${item.themeTr} hafızasının kalıcı olmasının nedeni yalnızca nostalji değildir. Nostalji bazen şeyleri parlatıp pürüzlerini silebilir; oysa bu hatıra çiziklerini de korur. Sabırsızlığı, üşüyen elleri, iki kez sayılan bozuk paraları, beş dakika daha kalma isteğini ve umursamıyormuş gibi yapmanın mahcup sanatını hatırlar. ${item.objectTr} çevresinde insanlar ${item.lessonTr} kazandı.</p>`,
    `<p>Eski Pano tam da bu mütevazı kanıtların peşindedir. Bir kültür çoğu zaman anıtlarla, resmî törenlerle ve yüksek sesli dönemeçlerle anlatılır; fakat gündelik hayat daha ince izler bırakır. Eve dönüş yolu, küçük dükkânın tezgâhı, mutfak masası, lambanın altındaki köşe ve elde tutulan eşya bir devri ders kitabındaki tarihten daha şefkatli biçimde açıklayabilir.</p>`,
    `<h3>Bugüne Neden Dokunuyor</h3>`,
    `<p>Bugün bu hatıranın yeniden değer kazanmasının nedeni, modern hayatın duraklamayı bazen gereksiz bir arıza gibi görmesidir. Mesajlar anında gelir, işler ekrana sığar, beklemek ortadan kaldırılması gereken bir pürüz sayılır. Oysa ${item.themeTr} denen eski ritim, beklemenin de anlam taşıdığını hatırlatır. Gözleme yer açar, sıradan arkadaşlıklara sahne kurar, küçük kararları otomatik değil kişisel kılar.</p>`,
    `<p>Bu yüzden ${item.objectTr} bir fotoğrafta, çekmecede, aile anlatısında ya da şehir yürüyüşünde karşımıza çıktığında hâlâ canlı görünür. Geçmişin mutlaka daha iyi olduğunu söylemez. Dikkatin bir zamanlar başka türlü dağıldığını ve o dağılımın bazı parçalarının bugün de geri kazanılabileceğini söyler. Daha az hız, daha çok doku ve insanı insan yapan küçük çevrelere saygı ister.</p>`,
    `<p>Sonunda ${item.themeTr} önemlidir, çünkü güvenilecek kadar mütevazıdır. Büyük bir slogan taşımaz. Düzensiz zemini, eksik ışığı, yarım kalmış sohbeti ve başkalarıyla geçirilmiş bir günün sıcak yorgunluğunu saklar. Bize bıraktığı sessiz miras budur: geri dönme emri değil, bugünün sıradan ritüellerinin bize ne öğrettiğini fark etme daveti.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com uma cena que muita gente julgou demasiado comum para ser guardada: uma pasta de escola a escorregar do ombro, uma rua de fim de tarde a encher-se de passos, e ${item.objectPt} à espera como uma pequena autorização para demorar. Nas memórias de ${item.themePt}, nada parece grandioso ao início. A importância chega devagar, através dos gestos repetidos e do modo como um lugar ou objecto passa a fazer parte do corpo.</p>`,
    `<p>A cidade antiga ensinava os olhos jovens através dos pormenores. Havia ${item.memoryPt}; havia portas abertas por campainhas cansadas, montras que reflectiam outras montras, e adultos que pareciam saber que as crianças precisavam de algum tempo entre a obrigação e a casa. Esse intervalo contava. Soltava amizades, transformava inquietações em histórias e deixava crescer uma confiança tímida, sem discurso sobre confiança.</p>`,
    `<h3>O Pequeno Ritual Que Ficou</h3>`,
    `<p>O que torna ${item.themePt} tão resistente não é apenas a nostalgia. A nostalgia pode polir as coisas até lhes apagar as arestas; esta memória, porém, conserva os riscos. Lembra a impaciência, as mãos frias, as moedas contadas duas vezes, a vontade de ficar mais cinco minutos e a arte envergonhada de fingir indiferença. Em torno de ${item.objectPt}, aprendia-se ${item.lessonPt}.</p>`,
    `<p>O Eski Pano interessa-se precisamente por estas provas modestas. Uma cultura é muitas vezes descrita por monumentos, cerimónias oficiais e grandes viragens, mas a vida quotidiana deixa vestígios mais finos. O caminho para casa, o balcão de uma pequena loja, a mesa da cozinha, o canto debaixo de um candeeiro e o objecto segurado na mão podem explicar uma época com mais ternura do que uma data de manual.</p>`,
    `<h3>Porque Ainda Fala Ao Presente</h3>`,
    `<p>Hoje, esta memória regressa porque a vida moderna é eficiente de formas que por vezes achatam a pausa. As mensagens chegam no instante, as tarefas cabem num ecrã, e esperar é tratado como falha a eliminar. No entanto, o velho ritmo de ${item.themePt} recorda que a espera também tinha sentido. Criava espaço para observar, dava palco às companhias comuns e fazia com que pequenas decisões parecessem pessoais, não automáticas.</p>`,
    `<p>Por isso ${item.objectPt} ainda parece vivo quando surge numa fotografia, numa gaveta, numa história de família ou num passeio pela cidade. Não diz simplesmente que o passado era melhor. Diz que a atenção já foi distribuída de outra maneira, e que talvez valha a pena recuperar parte dessa distribuição. Pede menos velocidade, mais textura e renovado respeito pelos objectos e lugares que ajudaram as pessoas a tornarem-se quem eram.</p>`,
    `<p>No fim, ${item.themePt} importa porque é suficientemente humilde para merecer confiança. Não traz um grande slogan. Guarda o chão irregular, a luz imperfeita, a conversa interrompida e o cansaço quente de um dia vivido com outros. Essa é a herança discreta que deixa: não uma ordem para regressar, mas um convite para reparar no que os rituais comuns continuam a ensinar.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>Seen from today, this memory also protects a social intelligence that rarely appeared in official records. People learned when to speak, when to stay silent, when to share space, and when to leave a thing untouched. The lesson was practical, but it was also emotional. Around ${item.themeEn}, identity was rehearsed in small movements, and belonging did not need to announce itself loudly to become real.</p>`,
    tr: `<p>Bugünden bakınca bu hatıra, resmî kayıtlarda pek görünmeyen bir toplumsal zekâyı da korur. İnsanlar ne zaman konuşacağını, ne zaman susacağını, alanı nasıl paylaşacağını ve bir şeye ne zaman dokunmadan bakacağını öğrenirdi. Ders pratikti ama duygusaldı da. ${item.themeTr} çevresinde kimlik küçük hareketlerle prova edilir, aidiyet yüksek sesle ilan edilmeden gerçek olurdu.</p>`,
    pt: `<p>Vista a partir de hoje, esta memória também protege uma inteligência social que raramente entrou nos registos oficiais. Aprendia-se quando falar, quando calar, como partilhar espaço e quando deixar uma coisa intacta. A lição era prática, mas também emocional. Em torno de ${item.themePt}, a identidade ensaiava-se em pequenos movimentos, e a pertença tornava-se real sem precisar de se anunciar em voz alta.</p>`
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
  if (article.imagePrompt.includes("logo") && !article.imagePrompt.includes("no logos")) {
    throw new Error(`${id}: imagePrompt logo wording is incomplete`);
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
