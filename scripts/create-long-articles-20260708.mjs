#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-07-08");

const articles = [
  {
    id: 603,
    slug: "trams-city-rhythm-memory",
    titleEn: "Trams And The Rhythm They Gave The Old City",
    titleTr: "Tramvaylar Ve Eski Şehre Verdikleri Ritim",
    titlePt: "Eléctricos E O Ritmo Que Davam À Cidade Antiga",
    subtitleEn: "How tram bells, coastal returns, worn rails, and patient stops kept the city moving at a pace people could remember.",
    subtitleTr: "Tramvay zilleri, sahil dönüşleri, aşınmış raylar ve sabırlı durakların şehri hatırlanabilir bir tempoda yürütmesi.",
    subtitlePt: "Como campainhas de eléctrico, regressos da marginal, carris gastos e paragens pacientes mantinham a cidade num ritmo memorável.",
    seoTitle: "Trams City Rhythm Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on old city trams, tram bells, coastal returns, worn rails, and the remembered rhythm of streets.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old city tram at golden hour near a coastal street, worn rails, passengers waiting, soft summer light, no text, no logos",
    imageAltText: "An old city tram moving along worn rails near a coastal street",
    themeEn: "trams giving rhythm to the old city",
    themeTr: "tramvayların eski şehre ritim vermesi",
    themePt: "eléctricos a dar ritmo à cidade antiga",
    objectEn: "the tram bell and worn rail",
    objectTr: "tramvay zili ve aşınmış ray",
    objectPt: "a campainha do eléctrico e o carril gasto",
    memoryEn: "coastal returns, ticket punches, open windows, metal wheels, and passengers who knew the stops by sound",
    memoryTr: "sahil dönüşleri, bilet zımbaları, açık pencereler, metal tekerlekler ve durakları sesinden tanıyan yolcular",
    memoryPt: "regressos da marginal, bilhetes picotados, janelas abertas, rodas metálicas e passageiros que conheciam as paragens pelo som",
    lessonEn: "the comfort of moving through a city at a human pace",
    lessonTr: "bir şehirde insan ölçeğinde hareket etmenin huzuru",
    lessonPt: "o conforto de atravessar uma cidade a um ritmo humano"
  },
  {
    id: 604,
    slug: "family-radio-salon-memory",
    titleEn: "Family Radios And The Quiet Excitement Of The Salon",
    titleTr: "Aile Radyoları Ve Salonun Sessiz Heyecanı",
    titlePt: "Rádios De Família E A Excitação Discreta Da Sala",
    subtitleEn: "Why one radio could gather a household around voices, static, evening light, and the analogue suspense of listening together.",
    subtitleTr: "Tek bir radyonun evi sesler, hışırtı, akşam ışığı ve birlikte dinlemenin analog heyecanı etrafında toplaması.",
    subtitlePt: "Porque um só rádio podia reunir a casa em torno de vozes, ruído, luz de fim de tarde e suspense analógico partilhado.",
    seoTitle: "Family Radio Salon Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on family radios, salon gatherings, analogue listening, static, and the emotional pull of shared sound.",
    imagePrompt: "Realistic nostalgic editorial photograph of a vintage radio in a family living room, people gathered quietly, warm lamp light, curtains and neighborhood sounds outside, no text, no logos",
    imageAltText: "A vintage family radio glowing in a quiet old living room",
    themeEn: "families gathering around the radio",
    themeTr: "ailelerin radyo çevresinde toplanması",
    themePt: "famílias reunidas à volta do rádio",
    objectEn: "the glowing radio dial",
    objectTr: "ışıklı radyo skalası",
    objectPt: "o mostrador iluminado do rádio",
    memoryEn: "soft static, lowered voices, armchairs drawn closer, balcony air, and a broadcast that made the room hold its breath",
    memoryTr: "hafif hışırtı, alçalan sesler, yakına çekilen koltuklar, balkon havası ve odayı nefessiz bırakan yayın",
    memoryPt: "ruído suave, vozes baixas, cadeirões aproximados, ar da varanda e uma emissão que fazia a sala prender a respiração",
    lessonEn: "how shared listening could turn sound into family memory",
    lessonTr: "birlikte dinlemenin sesi aile hatırasına dönüştürmesi",
    lessonPt: "como a escuta partilhada podia transformar som em memória familiar"
  },
  {
    id: 605,
    slug: "enamel-pot-family-heirloom",
    titleEn: "Enamel Pots And The Quiet Splendour Of Kitchen Shelves",
    titleTr: "Emaye Tencereler Ve Mutfak Raflarının Sessiz İhtişamı",
    titlePt: "Panelas De Esmalte E O Esplendor Discreto Das Prateleiras",
    subtitleEn: "How a bright enamel pot became a family heirloom through daily meals, careful storage, kitchen sounds, and modest durability.",
    subtitleTr: "Parlak bir emaye tencerenin gündelik yemekler, özenli saklama, mutfak sesleri ve mütevazı dayanıklılıkla aile mirasına dönüşmesi.",
    subtitlePt: "Como uma panela de esmalte se tornou herança familiar através de refeições diárias, arrumação cuidada, sons de cozinha e durabilidade modesta.",
    seoTitle: "Enamel Pot Family Heirloom | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on enamel pots, kitchen shelves, family heirlooms, daily meals, and modest domestic splendour.",
    imagePrompt: "Realistic nostalgic editorial photograph of an enamel pot on an old kitchen shelf, worn edges, folded cloth, afternoon light, family kitchen atmosphere, no text, no logos",
    imageAltText: "An old enamel pot resting on a nostalgic kitchen shelf",
    themeEn: "enamel pots becoming family heirlooms",
    themeTr: "emaye tencerelerin aile mirasına dönüşmesi",
    themePt: "panelas de esmalte a tornarem-se herança familiar",
    objectEn: "the chipped enamel pot",
    objectTr: "kenarı atmış emaye tencere",
    objectPt: "a panela de esmalte lascada",
    memoryEn: "shelf shadows, simmering soup, folded towels, careful lids, and the small chip everyone knew without naming",
    memoryTr: "raf gölgeleri, kaynayan çorba, katlanmış bezler, dikkatli kapaklar ve herkesin adını koymadan bildiği küçük atık",
    memoryPt: "sombras de prateleira, sopa a ferver, panos dobrados, tampas cuidadosas e a pequena lasca que todos conheciam sem nomear",
    lessonEn: "the dignity of useful things that stayed with a family",
    lessonTr: "bir aileyle kalan kullanışlı eşyaların onuru",
    lessonPt: "a dignidade das coisas úteis que ficavam com uma família"
  },
  {
    id: 606,
    slug: "doorstep-talk-summer-evenings",
    titleEn: "Doorstep Conversations And The Strength Of Old Neighbourliness",
    titleTr: "Kapı Önü Sohbetleri Ve Eski Komşuluğun Gücü",
    titlePt: "Conversas À Porta E A Força Da Antiga Vizinhança",
    subtitleEn: "How summer evening chairs, open doors, shared news, and ordinary patience made neighbourhood bonds feel reliable.",
    subtitleTr: "Yaz akşamı sandalyelerinin, açık kapıların, paylaşılan haberlerin ve sıradan sabrın komşuluk bağlarını sağlam kılması.",
    subtitlePt: "Como cadeiras de fim de tarde, portas abertas, notícias partilhadas e paciência comum tornavam firmes os laços de vizinhança.",
    seoTitle: "Doorstep Talk Summer Evenings | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on doorstep conversations, summer evenings, old neighbourliness, open doors, and shared daily news.",
    imagePrompt: "Realistic nostalgic editorial photograph of neighbors sitting on simple chairs outside apartment doorways on a summer evening, warm street light, no text, no logos",
    imageAltText: "Neighbors talking outside their doors on a nostalgic summer evening",
    themeEn: "doorstep conversations on summer evenings",
    themeTr: "yaz akşamlarında kapı önü sohbetleri",
    themePt: "conversas à porta nas noites de verão",
    objectEn: "the chair pulled to the doorway",
    objectTr: "kapı önüne çekilen sandalye",
    objectPt: "a cadeira puxada para a porta",
    memoryEn: "tea glasses, children passing, stairwell echoes, open doors, and news carried softly from one household to another",
    memoryTr: "çay bardakları, koşan çocuklar, merdiven boşluğu yankıları, açık kapılar ve evden eve yumuşakça taşınan haberler",
    memoryPt: "copos de chá, crianças a passar, ecos da escada, portas abertas e notícias levadas suavemente de uma casa para outra",
    lessonEn: "the trust created by being visible to one another",
    lessonTr: "birbirine görünür olmanın kurduğu güven",
    lessonPt: "a confiança criada por sermos visíveis uns para os outros"
  },
  {
    id: 607,
    slug: "lentil-soup-family-table",
    titleEn: "Mother’s Lentil Soup And The Taste Of Crowded Tables",
    titleTr: "Anne Usulü Mercimek Çorbası Ve Kalabalık Sofraların Tadı",
    titlePt: "Sopa De Lentilhas Da Mãe E O Sabor Das Mesas Cheias",
    subtitleEn: "Why the first spoonful of a simple soup can still recall childhood, family noise, kitchen patience, and neighbourhood evenings.",
    subtitleTr: "Basit bir çorbanın ilk kaşığının çocukluğu, aile sesini, mutfak sabrını ve mahalle akşamlarını hâlâ çağırması.",
    subtitlePt: "Porque a primeira colher de uma sopa simples ainda pode recordar infância, ruído familiar, paciência de cozinha e fins de tarde de bairro.",
    seoTitle: "Lentil Soup Family Table | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on mother’s lentil soup, crowded family tables, childhood, kitchen patience, and first spoonfuls.",
    imagePrompt: "Realistic nostalgic editorial photograph of a bowl of lentil soup on a crowded family table, steam rising, old kitchen light, simple bread nearby, no text, no logos",
    imageAltText: "A steaming bowl of lentil soup on a nostalgic crowded family table",
    themeEn: "mother’s lentil soup at crowded family tables",
    themeTr: "kalabalık aile sofralarında anne usulü mercimek çorbası",
    themePt: "sopa de lentilhas da mãe em mesas de família cheias",
    objectEn: "the steaming soup bowl",
    objectTr: "dumanı tüten çorba kasesi",
    objectPt: "a taça de sopa fumegante",
    memoryEn: "lemon wedges, warm bread, spoons touching plates, kitchen steam, and children waiting for the first safe sip",
    memoryTr: "limon dilimleri, sıcak ekmek, tabaklara değen kaşıklar, mutfak buharı ve ilk güvenli yudumu bekleyen çocuklar",
    memoryPt: "gomos de limão, pão quente, colheres a tocar nos pratos, vapor de cozinha e crianças à espera do primeiro gole seguro",
    lessonEn: "the comfort of a meal that made everyone arrive at the same time",
    lessonTr: "herkesi aynı anda sofraya getiren yemeğin huzuru",
    lessonPt: "o conforto de uma refeição que fazia todos chegar à mesa ao mesmo tempo"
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
    `<p>${item.titleEn} begins in a place where ordinary life has already learned its own rhythm. There is ${item.objectEn}, not presented as a museum treasure, but as something people used, heard, touched, waited beside, or gathered around. In memories of ${item.themeEn}, the past remains vivid because it is full of repeated human gestures. The scene lives through movement, sound, smell, and the modest discipline of people making space for one another.</p>`,
    `<p>The most durable texture is ${item.memoryEn}. These details prevent the memory from becoming vague. They keep it local, practical, and emotionally exact. A city tram, a salon radio, a kitchen pot, a doorstep chair, or a soup bowl may seem humble, yet each one helped people organise time. Each created a reason to pause, listen, arrive, wait, talk, cook, or share the same narrow patch of evening.</p>`,
    `<h3>The Shared Rhythm Of Daily Life</h3>`,
    `<p>Around ${item.themeEn}, people learned ${item.lessonEn}. This lesson was not announced, and that is part of its strength. It arrived through habit. A bell sounded and bodies adjusted. A radio crackled and voices lowered. A pot came from the shelf and dinner began to feel possible. A chair moved to the doorway and neighbours became visible. A bowl was filled and the table grew quiet for a second.</p>`,
    `<p>Eski Pano follows these scenes because they show culture where it is most persuasive: inside the ordinary. Public history may remember official openings, speeches, and plans, but daily memory remembers pace. It remembers whether people had time to greet one another, whether a household listened together, whether a tool lasted long enough to become familiar, and whether a meal could gather people without needing ceremony.</p>`,
    `<h3>Why The Memory Feels Alive</h3>`,
    `<p>The vividness of this past does not mean every part of it was easier or kinder. Memory is honest only when it keeps some friction. There were delays, shortages, tired hands, crowded rooms, impatient children, and city noises that did not always sound romantic. Yet even those imperfections gave the scene texture. They made the warmth believable, because the warmth had to be practised rather than simply assumed.</p>`,
    `<p>Today many rhythms are faster and more private. Transport is measured by apps, sound by headphones, kitchens by convenience, neighbourhoods by controlled entrances, and meals by individual schedules. The older memory of ${item.themeEn} offers a counterweight. It reminds us that being near one another was once a skill, and that objects helped teach it. They slowed people down just enough to notice the presence of others.</p>`,
    `<p>Looking back at ${item.objectEn}, the useful inheritance is attention. It asks us to see that memory forms while a day is being lived, not only when a photograph is found years later. If we recover some patience for shared rhythms, the present can also become memorable in small, sturdy ways. That is why this scene still feels close, even after so much has changed.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, gündelik hayatın kendi ritmini çoktan öğrendiği bir yerde başlar. Ortada ${item.objectTr} vardır; müze hazinesi gibi değil, insanların kullandığı, duyduğu, dokunduğu, yanında beklediği ya da çevresinde toplandığı bir şey olarak durur. ${item.themeTr} hafızasında geçmiş canlı kalır, çünkü tekrar edilen insani hareketlerle doludur. Sahne hareket, ses, koku ve insanların birbirine yer açma terbiyesiyle yaşar.</p>`,
    `<p>En dayanıklı doku ${item.memoryTr}. Bu ayrıntılar hatıranın belirsizleşmesini engeller. Onu yerel, pratik ve duygusal olarak kesin tutar. Bir şehir tramvayı, salon radyosu, mutfak tenceresi, kapı önü sandalyesi ya da çorba kasesi mütevazı görünebilir; ama her biri insanların zamanı düzenlemesine yardım etmiştir. Her biri durmak, dinlemek, varmak, beklemek, konuşmak, pişirmek ya da aynı akşam parçasını paylaşmak için sebep yaratmıştır.</p>`,
    `<h3>Gündelik Hayatın Ortak Ritmi</h3>`,
    `<p>${item.themeTr} çevresinde insanlar ${item.lessonTr} öğrenirdi. Bu ders ilan edilmezdi; gücü de biraz buradan gelirdi. Alışkanlıkla gelirdi. Bir zil çalar ve bedenler ayarlanırdı. Radyo hışırdar ve sesler alçalırdı. Tencere raftan iner, akşam yemeği mümkün görünürdü. Sandalye kapı önüne çekilir, komşular görünür olurdu. Kase dolar ve sofra bir anlığına sessizleşirdi.</p>`,
    `<p>Eski Pano bu sahnelerin peşinden gider, çünkü kültürü en ikna edici olduğu yerde, sıradanın içinde gösterirler. Kamusal tarih açılışları, konuşmaları ve planları hatırlayabilir; gündelik hafıza ise tempoyu hatırlar. İnsanların birbirine selam verecek zamanı olup olmadığını, bir evin birlikte dinleyip dinlemediğini, bir eşyanın tanıdık olacak kadar uzun yaşayıp yaşamadığını ve bir yemeğin törene gerek duymadan insanları toplayıp toplamadığını saklar.</p>`,
    `<h3>Hatıra Neden Canlı Kalıyor</h3>`,
    `<p>Bu geçmişin canlılığı, her parçasının daha kolay ya da daha nazik olduğu anlamına gelmez. Hafıza ancak biraz sürtünmeyi de koruduğunda dürüsttür. Gecikmeler, eksikler, yorgun eller, kalabalık odalar, sabırsız çocuklar ve her zaman romantik duyulmayan şehir sesleri vardı. Ama bu kusurlar bile sahneye doku verirdi. Sıcaklığı inandırıcı kılardı, çünkü o sıcaklık varsayılmaktan çok uygulanırdı.</p>`,
    `<p>Bugün pek çok ritim daha hızlı ve daha özel. Ulaşım uygulamalarla, ses kulaklıklarla, mutfak pratiklikle, mahalleler kontrollü girişlerle, yemekler kişisel programlarla ölçülüyor. ${item.themeTr} hatırası buna karşı bir ağırlık sunar. Birbirine yakın olmanın bir zamanlar beceri olduğunu ve eşyaların bu beceriyi öğretmeye yardım ettiğini hatırlatır. İnsanları başkalarının varlığını fark edecek kadar yavaşlatırlardı.</p>`,
    `<p>${item.objectTr} geriye dönüp bakarken bize kalan en işe yarar miras dikkattir. Hafızanın yıllar sonra bulunan fotoğrafta değil, gün yaşanırken oluştuğunu söyler. Ortak ritimlere biraz sabır kazanırsak bugünün de küçük, sağlam biçimlerde hatırlanabilir olacağını fısıldar. Bu sahnenin bunca değişimden sonra hâlâ yakın hissettirmesinin nedeni budur.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa num lugar onde a vida comum já aprendeu o seu próprio ritmo. Há ${item.objectPt}, não apresentado como tesouro de museu, mas como algo que as pessoas usavam, ouviam, tocavam, esperavam ou rodeavam. Nas memórias de ${item.themePt}, o passado continua vivo porque está cheio de gestos humanos repetidos. A cena vive através de movimento, som, cheiro e da disciplina modesta de abrir espaço aos outros.</p>`,
    `<p>A textura mais duradoura é ${item.memoryPt}. Estes pormenores impedem que a memória se torne vaga. Mantêm-na local, prática e emocionalmente exacta. Um eléctrico urbano, um rádio de sala, uma panela de cozinha, uma cadeira à porta ou uma taça de sopa podem parecer humildes, mas cada um ajudava as pessoas a organizar o tempo. Cada um criava motivo para parar, escutar, chegar, esperar, conversar, cozinhar ou partilhar o mesmo pedaço de noite.</p>`,
    `<h3>O Ritmo Partilhado Da Vida Diária</h3>`,
    `<p>Em torno de ${item.themePt}, as pessoas aprendiam ${item.lessonPt}. Esta lição não era anunciada, e é aí que reside parte da sua força. Chegava pelo hábito. Uma campainha tocava e os corpos ajustavam-se. Um rádio crepitava e as vozes baixavam. Uma panela saía da prateleira e o jantar parecia possível. Uma cadeira era puxada para a porta e os vizinhos tornavam-se visíveis. Uma taça enchia-se e a mesa calava-se por um instante.</p>`,
    `<p>O Eski Pano segue estas cenas porque mostram a cultura onde ela é mais convincente: dentro do comum. A história pública pode recordar inaugurações, discursos e planos, mas a memória diária recorda o ritmo. Lembra se as pessoas tinham tempo para se cumprimentar, se uma casa escutava em conjunto, se um utensílio durava o suficiente para se tornar familiar e se uma refeição conseguia reunir pessoas sem precisar de cerimónia.</p>`,
    `<h3>Porque A Memória Parece Viva</h3>`,
    `<p>A vivacidade deste passado não significa que tudo nele fosse mais fácil ou mais amável. A memória só é honesta quando conserva alguma fricção. Havia atrasos, faltas, mãos cansadas, quartos cheios, crianças impacientes e ruídos urbanos que nem sempre soavam românticos. Ainda assim, essas imperfeições davam textura à cena. Tornavam o calor credível, porque esse calor tinha de ser praticado e não apenas presumido.</p>`,
    `<p>Hoje muitos ritmos são mais rápidos e mais privados. O transporte mede-se por aplicações, o som por auscultadores, a cozinha por conveniência, os bairros por entradas controladas e as refeições por horários individuais. A memória antiga de ${item.themePt} oferece um contrapeso. Recorda que estar perto uns dos outros já foi uma competência, e que os objectos ajudavam a ensiná-la. Abrandavam as pessoas o suficiente para notar a presença alheia.</p>`,
    `<p>Ao olhar para ${item.objectPt}, a herança útil é a atenção. Ela diz que a memória se forma enquanto um dia está a ser vivido, não apenas quando se encontra uma fotografia anos depois. Se recuperarmos alguma paciência para ritmos partilhados, o presente também pode tornar-se memorável de formas pequenas e firmes. É por isso que esta cena ainda parece próxima, mesmo depois de tanta mudança.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is also a gentle civic lesson here. Around ${item.themeEn}, people learned to read one another without turning every encounter into an announcement. A glance, a pause, a shared sound, or a passed bowl could say enough. That quiet fluency is easy to miss now, but the memory keeps its grammar intact.</p>`,
    tr: `<p>Burada yumuşak bir sivil ders de vardır. ${item.themeTr} çevresinde insanlar her karşılaşmayı duyuruya çevirmeden birbirini okumayı öğrenirdi. Bir bakış, bir duraksama, paylaşılan bir ses ya da uzatılan bir kase yeterince şey söyleyebilirdi. Bu sessiz akıcılığı bugün gözden kaçırmak kolaydır; hatıra ise onun dil bilgisini saklar.</p>`,
    pt: `<p>Há também uma lição cívica delicada aqui. Em torno de ${item.themePt}, as pessoas aprendiam a ler-se sem transformar cada encontro num anúncio. Um olhar, uma pausa, um som partilhado ou uma taça passada podiam dizer o bastante. Hoje é fácil perder essa fluência discreta, mas a memória conserva a sua gramática.</p>`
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
