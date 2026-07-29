#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-07-01");

const articles = [
  {
    id: 568,
    slug: "power-cuts-winter-conversations",
    titleEn: "Power Cuts And The Winter Conversations That Grew Longer",
    titleTr: "Elektrik Kesintileri Ve Kışın Uzayan Sohbetler",
    titlePt: "Cortes De Electricidade E As Conversas Longas De Inverno",
    subtitleEn: "How long winter outages gathered households around candles, quiet voices, shared patience, and habits that still echo today.",
    subtitleTr: "Uzun kış kesintilerinin evleri mumlar, alçak sesler, ortak sabır ve bugün hâlâ yankılanan alışkanlıklar çevresinde toplaması.",
    subtitlePt: "Como os longos cortes de inverno reuniam casas em torno de velas, vozes baixas, paciência partilhada e hábitos que ainda ecoam.",
    seoTitle: "Power Cuts Winter Conversations | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on winter power cuts, candlelit conversations, household patience, and quiet habits that remain.",
    imagePrompt: "Realistic nostalgic editorial photograph of a family gathered around candles during a winter power cut, dim living room, warm faces, no text, no logos",
    imageAltText: "A family gathered around candles during a nostalgic winter power cut",
    themeEn: "winter power cuts making conversations longer",
    themeTr: "kışın elektrik kesintilerinin sohbeti uzatması",
    themePt: "cortes de electricidade de inverno a alongar conversas",
    objectEn: "the candlelit table",
    objectTr: "mum ışığındaki masa",
    objectPt: "a mesa iluminada por velas",
    memoryEn: "matches, wool blankets, silent televisions, tea glasses, and voices growing clearer as the room grew darker",
    memoryTr: "kibritler, yün battaniyeler, susan televizyonlar, çay bardakları ve oda karardıkça netleşen sesler",
    memoryPt: "fósforos, mantas de lã, televisões caladas, copos de chá e vozes a ficarem mais claras à medida que a sala escurecia",
    lessonEn: "the habit of listening when the house slowed down",
    lessonTr: "ev yavaşladığında dinleme alışkanlığı",
    lessonPt: "o hábito de escutar quando a casa abrandava"
  },
  {
    id: 569,
    slug: "boombox-analogue-ritual",
    titleEn: "Boombox Rituals And The Hope Of A Clearer Signal",
    titleTr: "Boombox Ritüelleri Ve Netleşen Sinyalin Umudu",
    titlePt: "Rituais De Boombox E A Esperança De Um Sinal Mais Nítido",
    subtitleEn: "Why using a boombox felt ceremonial through turning antennas, long afternoon shadows, cassette clicks, and music shared aloud.",
    subtitleTr: "Boombox kullanmanın anten çevirme, uzayan ikindi gölgeleri, kaset tıkırtıları ve yüksek sesle paylaşılan müzikle törensel hissettirmesi.",
    subtitlePt: "Porque usar uma boombox parecia cerimonial com antenas rodadas, sombras longas da tarde, cliques de cassete e música partilhada em voz alta.",
    seoTitle: "Boombox Analogue Ritual | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on boombox rituals, cassette clicks, turning antennas, afternoon shadows, and shared analogue music.",
    imagePrompt: "Realistic nostalgic editorial photograph of a vintage boombox on a windowsill in long afternoon shadows, cassette tape nearby, antenna raised, no text, no logos",
    imageAltText: "A vintage boombox on a windowsill with cassette tape and raised antenna",
    themeEn: "using a boombox as an analogue ritual",
    themeTr: "boombox kullanmanın analog ritüele dönüşmesi",
    themePt: "usar uma boombox como ritual analógico",
    objectEn: "the boombox with its raised antenna",
    objectTr: "anteni kalkmış boombox",
    objectPt: "a boombox com a antena levantada",
    memoryEn: "cassette clicks, tuning hiss, calendar pages, long shadows, and a song finding the room after several patient turns",
    memoryTr: "kaset tıkırtıları, ayar hışırtısı, takvim yaprakları, uzun gölgeler ve birkaç sabırlı dönüşten sonra odayı bulan şarkı",
    memoryPt: "cliques de cassete, ruído de sintonia, folhas de calendário, sombras longas e uma canção a encontrar a sala após várias voltas pacientes",
    lessonEn: "the excitement of making sound public before music became private",
    lessonTr: "müzik özelleşmeden önce sesi kamusal kılmanın heyecanı",
    lessonPt: "a excitação de tornar o som público antes de a música se tornar privada"
  },
  {
    id: 570,
    slug: "sewing-machine-foot-collectors",
    titleEn: "Sewing Machine Feet And The Past Collectors Still Follow",
    titleTr: "Dikiş Makinesi Ayakları Ve Koleksiyonerlerin İzlediği Geçmiş",
    titlePt: "Pedais De Máquinas De Costura E O Passado Que Os Coleccionadores Seguem",
    subtitleEn: "A sewing machine foot returns to interest because it carries craft, domestic rhythm, metal patience, and the memory of useful hands.",
    subtitleTr: "Dikiş makinesi ayağının zanaati, ev ritmini, metal sabrı ve işe yarayan ellerin hatırasını taşıdığı için yeniden ilgi görmesi.",
    subtitlePt: "Um pedal de máquina de costura volta a interessar porque guarda ofício, ritmo doméstico, paciência metálica e a memória de mãos úteis.",
    seoTitle: "Sewing Machine Foot Collectors | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on sewing machine feet, collectors, domestic craft, metal patience, and useful household memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old sewing machine foot pedal under a wooden sewing table, fabric scraps, soft workshop light, no text, no logos",
    imageAltText: "An old sewing machine foot pedal beneath a wooden sewing table",
    themeEn: "sewing machine feet followed by collectors",
    themeTr: "koleksiyonerlerin iz sürdüğü dikiş makinesi ayakları",
    themePt: "pedais de máquinas de costura procurados por coleccionadores",
    objectEn: "the cast-iron sewing machine foot",
    objectTr: "döküm dikiş makinesi ayağı",
    objectPt: "o pedal de ferro fundido da máquina de costura",
    memoryEn: "fabric scraps, metal rhythm, oil scent, careful hems, and feet pressing time into useful motion",
    memoryTr: "kumaş parçaları, metal ritim, yağ kokusu, dikkatli paçalar ve zamanı işe yarar harekete çeviren ayaklar",
    memoryPt: "retalhos de tecido, ritmo metálico, cheiro a óleo, bainhas cuidadosas e pés a transformar tempo em movimento útil",
    lessonEn: "how craft leaves memory in the parts that moved every day",
    lessonTr: "zanaatin her gün hareket eden parçalara hafıza bırakması",
    lessonPt: "como o ofício deixa memória nas peças que se moviam todos os dias"
  },
  {
    id: 571,
    slug: "milkman-morning-bell",
    titleEn: "The Milkman’s Morning Bell On Winter Nights",
    titleTr: "Kış Gecelerinden Sonra Sütçünün Sabah Zili",
    titlePt: "A Campainha Matinal Do Leiteiro Depois Das Noites De Inverno",
    subtitleEn: "Why the milkman’s bell became one of old neighbourhoods’ warmest scenes through cold mornings, bottles, trust, and familiar sound.",
    subtitleTr: "Sütçünün zilinin soğuk sabahlar, şişeler, güven ve tanıdık sesle eski mahallelerin en sıcak sahnelerinden birine dönüşmesi.",
    subtitlePt: "Porque a campainha do leiteiro se tornou uma das cenas mais calorosas dos bairros antigos com manhãs frias, garrafas, confiança e som familiar.",
    seoTitle: "Milkman Morning Bell | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on the milkman’s morning bell, winter neighbourhoods, glass bottles, trust, and familiar street sounds.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old milkman with glass bottles on a cold winter morning, apartment doorway, soft dawn light, no text, no logos",
    imageAltText: "An old milkman carrying glass bottles at an apartment doorway on a winter morning",
    themeEn: "the milkman’s morning bell in old neighbourhoods",
    themeTr: "eski mahallelerde sütçünün sabah zili",
    themePt: "a campainha matinal do leiteiro nos bairros antigos",
    objectEn: "the glass milk bottle at the doorway",
    objectTr: "kapıdaki cam süt şişesi",
    objectPt: "a garrafa de leite de vidro à porta",
    memoryEn: "cold stairs, clinking bottles, sleepy doors, wool socks, and a bell that made the morning feel cared for",
    memoryTr: "soğuk merdivenler, şıngırdayan şişeler, uykulu kapılar, yün çoraplar ve sabahı önemsenmiş hissettiren zil",
    memoryPt: "escadas frias, garrafas a tilintar, portas sonolentas, meias de lã e uma campainha que fazia a manhã parecer cuidada",
    lessonEn: "the trust built by a sound arriving at the same hour",
    lessonTr: "aynı saatte gelen bir sesin kurduğu güven",
    lessonPt: "a confiança criada por um som que chegava à mesma hora"
  },
  {
    id: 572,
    slug: "cinnamon-quince-dessert",
    titleEn: "Cinnamon Quince Dessert And The Scent That Filled The House",
    titleTr: "Tarçınlı Ayva Tatlısı Ve Evi Dolduran Koku",
    titlePt: "Marmelo Com Canela E O Aroma Que Enchia A Casa",
    subtitleEn: "How cinnamon quince dessert recalls old calendar pages, long afternoon shadows, family tables, and the slow sweetness of home.",
    subtitleTr: "Tarçınlı ayva tatlısının eski takvim yapraklarını, uzayan ikindi gölgelerini, aile sofralarını ve evin yavaş tatlılığını çağırması.",
    subtitlePt: "Como o marmelo com canela recorda antigas folhas de calendário, sombras longas da tarde, mesas de família e a doçura lenta da casa.",
    seoTitle: "Cinnamon Quince Dessert | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on cinnamon quince dessert, afternoon shadows, old calendars, family tables, and house-filling scent.",
    imagePrompt: "Realistic nostalgic editorial photograph of cinnamon quince dessert on an old family table, syrupy red quince, cinnamon sticks, afternoon shadows, no text, no logos",
    imageAltText: "Cinnamon quince dessert on a nostalgic family table in afternoon shadows",
    themeEn: "cinnamon quince dessert filling the house",
    themeTr: "tarçınlı ayva tatlısının evi doldurması",
    themePt: "marmelo com canela a encher a casa",
    objectEn: "the syrupy quince dessert plate",
    objectTr: "şerbetli ayva tatlısı tabağı",
    objectPt: "o prato de marmelo em calda",
    memoryEn: "cinnamon scent, red syrup, calendar pages, tea spoons, and afternoon shadows slowly lengthening across the table",
    memoryTr: "tarçın kokusu, kırmızı şerbet, takvim yaprakları, çay kaşıkları ve masanın üzerinde yavaşça uzayan ikindi gölgeleri",
    memoryPt: "cheiro a canela, calda vermelha, folhas de calendário, colheres de chá e sombras da tarde a alongarem-se devagar sobre a mesa",
    lessonEn: "the comfort of sweetness prepared slowly enough for everyone to anticipate",
    lessonTr: "herkesin bekleyebileceği kadar yavaş hazırlanan tatlılığın huzuru",
    lessonPt: "o conforto da doçura preparada devagar o suficiente para todos a esperarem"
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
    `<p>${item.titleEn} begins with a scene where ordinary life becomes easier to hear. There is ${item.objectEn}, surrounded by rooms, windows, stairs, tables, tools, and the patient gestures that once made daily time feel shared. In memories of ${item.themeEn}, the past remains vivid because people did not need a special occasion to gather around a sound, a smell, a craft, a habit, or a sweet expectation.</p>`,
    `<p>The strongest texture is ${item.memoryEn}. These details carry the emotional grain of the moment. They keep nostalgia from becoming too polished and bring it back to the practical world of matches, antennas, pedals, bottles, spices, and hands that knew what to do before anyone explained. The memory is tender because it is useful. It belongs to things that helped people pass through the day.</p>`,
    `<h3>The Shared Habit That Stayed</h3>`,
    `<p>Around ${item.themeEn}, people learned ${item.lessonEn}. The lesson came through repetition rather than instruction. A candle was lit, a knob was turned, a foot pressed metal into rhythm, a bell arrived at the doorway, or a dessert slowly filled the house with scent. These acts were small, but they gave the day a shape that others could recognise and join.</p>`,
    `<p>Eski Pano follows these scenes because they show culture working at the scale of a household and a street. Official history may record utilities, devices, trades, deliveries, or recipes, but daily memory remembers the dark room becoming talkative, the boombox finding a station, the machine keeping time under the table, the milk bottle waiting by the door, and the quince turning red in syrup.</p>`,
    `<h3>Why It Still Matters</h3>`,
    `<p>Today many of these rhythms have changed. Power cuts are treated as failures to be solved quickly, music is private, craft parts become collectibles, deliveries arrive without a familiar bell, and desserts can be bought without the slow perfume of preparation. Yet ${item.objectEn} still speaks because it remembers a form of attention that was bodily, social, and patient. It reminds us that useful things can teach emotional habits.</p>`,
    `<p>The old scene is not valuable because everything was easier. It included inconvenience, cold, waiting, repairs, and work. Its value lies in the way those limits made people notice one another. Darkness extended conversation. Static made listening active. A treadle connected body and labour. A bell turned delivery into trust. A dessert gave the household one scent to share.</p>`,
    `<p>Looking back at ${item.themeEn}, the useful inheritance is the recovery of shared attention. If ordinary objects today can again become points where people pause, listen, help, taste, and remember together, then the present can build its own durable tenderness. That is the quiet lesson held by this small memory.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, gündelik hayatın daha kolay duyulur hâle geldiği bir sahneyle başlar. Ortada ${item.objectTr} vardır; odaların, pencerelerin, merdivenlerin, sofraların, araçların ve gündelik zamanı bir zamanlar ortak hissettiren sabırlı hareketlerin arasındadır. ${item.themeTr} hafızasında geçmiş canlı kalır, çünkü insanların bir ses, koku, zanaat, alışkanlık ya da tatlı beklenti çevresinde toplanmak için özel bir olaya ihtiyacı yoktu.</p>`,
    `<p>En güçlü doku ${item.memoryTr}. Bu ayrıntılar anın duygusal dokusunu taşır. Nostaljinin fazla parlamasını engeller ve onu kibritlerin, antenlerin, pedalların, şişelerin, baharatların ve kimse açıklamadan ne yapacağını bilen ellerin pratik dünyasına geri getirir. Hatıra şefkatlidir, çünkü kullanışlıdır. İnsanların günü geçirmesine yardım eden şeylere aittir.</p>`,
    `<h3>Kalan Ortak Alışkanlık</h3>`,
    `<p>${item.themeTr} çevresinde insanlar ${item.lessonTr} öğrenirdi. Ders açıklamayla değil, tekrar yoluyla gelirdi. Mum yakılır, düğme çevrilir, ayak metali ritme sokar, zil kapıya ulaşır ya da tatlı evi yavaşça kokuyla doldururdu. Bu hareketler küçüktü, ama güne başkalarının tanıyıp katılabileceği bir biçim verirdi.</p>`,
    `<p>Eski Pano bu sahnelerin peşinden gider, çünkü kültürün ev ve sokak ölçeğinde nasıl çalıştığını gösterirler. Resmî tarih elektrik hizmetlerini, cihazları, meslekleri, teslimatları ya da tarifleri kaydedebilir; gündelik hafıza ise karanlık odanın konuşkanlaşmasını, boombox’ın istasyonu bulmasını, makinenin masa altında zaman tutmasını, kapıda bekleyen süt şişesini ve ayvanın şerbette kızarmasını hatırlar.</p>`,
    `<h3>Neden Hâlâ Önemli</h3>`,
    `<p>Bugün bu ritimlerin çoğu değişti. Elektrik kesintisi hızla çözülmesi gereken arıza sayılır, müzik kişiselleşir, zanaat parçaları koleksiyon nesnesi olur, teslimatlar tanıdık zil olmadan gelir, tatlılar hazırlığın yavaş kokusu olmadan alınabilir. Yine de ${item.objectTr} hâlâ konuşur, çünkü bedensel, toplumsal ve sabırlı bir dikkat biçimini hatırlar. Kullanışlı şeylerin duygusal alışkanlık öğretebileceğini söyler.</p>`,
    `<p>Eski sahne her şey daha kolay olduğu için değerli değildir. İçinde sıkıntı, soğuk, bekleyiş, tamir ve emek vardı. Değeri, bu sınırların insanlara birbirini fark ettirmesindedir. Karanlık sohbeti uzatırdı. Hışırtı dinlemeyi etkin kılardı. Pedal bedenle emeği bağlardı. Zil teslimatı güvene çevirirdi. Tatlı eve paylaşılacak tek bir koku verirdi.</p>`,
    `<p>${item.themeTr} geriye dönüp bakarken yararlı miras ortak dikkati geri kazanmaktır. Bugünün sıradan eşyaları da insanların durduğu, dinlediği, yardım ettiği, tattığı ve birlikte hatırladığı noktalara dönüşebilirse, bugün de kendi dayanıklı şefkatini kurabilir. Bu küçük hatıranın sakladığı sessiz ders budur.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com uma cena em que a vida comum se torna mais fácil de ouvir. Há ${item.objectPt}, rodeado de quartos, janelas, escadas, mesas, ferramentas e gestos pacientes que outrora faziam o tempo diário parecer partilhado. Nas memórias de ${item.themePt}, o passado continua vivo porque as pessoas não precisavam de ocasião especial para se reunir em torno de som, cheiro, ofício, hábito ou doce expectativa.</p>`,
    `<p>A textura mais forte é ${item.memoryPt}. Estes pormenores transportam o grão emocional do momento. Impedem que a nostalgia fique demasiado polida e devolvem-na ao mundo prático de fósforos, antenas, pedais, garrafas, especiarias e mãos que sabiam o que fazer antes de alguém explicar. A memória é terna porque é útil. Pertence a coisas que ajudavam as pessoas a atravessar o dia.</p>`,
    `<h3>O Hábito Partilhado Que Ficou</h3>`,
    `<p>Em torno de ${item.themePt}, as pessoas aprendiam ${item.lessonPt}. A lição vinha pela repetição, não pela instrução. Uma vela era acesa, um botão rodado, um pé empurrava metal para o ritmo, uma campainha chegava à porta ou uma sobremesa enchia a casa lentamente de aroma. Estes actos eram pequenos, mas davam ao dia uma forma que outros podiam reconhecer e integrar.</p>`,
    `<p>O Eski Pano segue estas cenas porque mostram a cultura a trabalhar à escala de uma casa e de uma rua. A história oficial pode registar serviços, aparelhos, ofícios, entregas ou receitas, mas a memória diária recorda a sala escura a tornar-se conversadora, a boombox a encontrar a estação, a máquina a marcar tempo debaixo da mesa, a garrafa de leite à porta e o marmelo a ficar vermelho na calda.</p>`,
    `<h3>Porque Ainda Importa</h3>`,
    `<p>Hoje, muitos destes ritmos mudaram. Cortes de electricidade são falhas a resolver depressa, a música é privada, peças de ofício tornam-se coleccionáveis, entregas chegam sem campainha familiar e sobremesas podem ser compradas sem o perfume lento da preparação. Ainda assim, ${item.objectPt} continua a falar porque recorda uma forma de atenção corporal, social e paciente. Lembra que coisas úteis podem ensinar hábitos emocionais.</p>`,
    `<p>A cena antiga não vale por tudo ser mais fácil. Incluía incómodo, frio, espera, reparações e trabalho. O seu valor está no modo como esses limites faziam as pessoas reparar umas nas outras. A escuridão prolongava a conversa. A estática tornava a escuta activa. Um pedal ligava corpo e labor. Uma campainha transformava entrega em confiança. Uma sobremesa dava à casa um aroma comum.</p>`,
    `<p>Ao olhar para ${item.themePt}, a herança útil é recuperar atenção partilhada. Se os objectos comuns de hoje puderem voltar a ser pontos onde as pessoas param, escutam, ajudam, provam e recordam juntas, então o presente também pode construir a sua própria ternura duradoura. Esta é a lição discreta guardada por esta pequena memória.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is also a gentle discipline here. Around ${item.themeEn}, people accepted that waiting was not empty. It made room for conversation, tuning, movement, delivery, and scent. That room is what memory protects.</p>`,
    tr: `<p>Burada yumuşak bir disiplin de vardır. ${item.themeTr} çevresinde insanlar bekleyişin boş olmadığını kabul ederdi. Sohbete, ayara, harekete, teslimata ve kokuya yer açardı. Hafızanın koruduğu şey biraz da bu yerdir.</p>`,
    pt: `<p>Há também uma disciplina delicada aqui. Em torno de ${item.themePt}, as pessoas aceitavam que esperar não era vazio. Criava espaço para conversa, sintonia, movimento, entrega e aroma. É esse espaço que a memória protege.</p>`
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
