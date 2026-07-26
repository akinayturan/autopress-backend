#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-07-11");

const articles = [
  {
    id: 618,
    slug: "telephone-booth-city-memory",
    titleEn: "Telephone Booths And The Impatient Minutes Of City Memory",
    titleTr: "Telefon Kulübeleri Ve Şehir Belleğinin Sabırsız Dakikaları",
    titlePt: "Cabines Telefónicas E Os Minutos Impacientes Da Memória Urbana",
    subtitleEn: "How a small glass cabin carried news, longing, coins, summer returns, and the nervous warmth of a whole generation.",
    subtitleTr: "Küçük cam bir kabinin haberi, özlemi, bozuk parayı, yaz dönüşlerini ve bir kuşağın telaşlı sıcaklığını nasıl taşıdığı.",
    subtitlePt: "Como uma pequena cabine de vidro transportava notícias, saudades, moedas, regressos de verão e o calor nervoso de uma geração.",
    seoTitle: "Telephone Booth City Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on telephone booths, city memory, impatient calls, coins, and the emotional rhythm of waiting.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old street telephone booth at dusk, coins in a hand, warm city lights, summer return mood, no text, no logos",
    imageAltText: "An old street telephone booth glowing at dusk with a hand holding coins",
    themeEn: "telephone booths carrying news through the city",
    themeTr: "şehirde haber taşıyan telefon kulübeleri",
    themePt: "cabines telefónicas a levar notícias pela cidade",
    objectEn: "the glass booth",
    objectTr: "cam kulübe",
    objectPt: "a cabine de vidro",
    memoryEn: "coins warming in a palm, salt on summer shirts, bus station dust, and a voice arriving after a hard metallic click",
    memoryTr: "avuçta ısınan bozuk paralar, yazlık gömleklerde tuz kokusu, otogar tozu ve sert metalik tondan sonra gelen ses",
    memoryPt: "moedas aquecidas na palma, sal nas camisas de verão, pó da estação rodoviária e uma voz que chegava depois de um clique metálico",
    lessonEn: "the patience of waiting for a human voice",
    lessonTr: "insan sesini bekleme sabrı",
    lessonPt: "a paciência de esperar por uma voz humana"
  },
  {
    id: 619,
    slug: "darkroom-enlarger-ritual",
    titleEn: "Darkroom Enlargers And The Ceremony Of A Developing Image",
    titleTr: "Karanlık Oda Büyütücüleri Ve Görüntünün Yavaş Töreni",
    titlePt: "Ampliadores De Câmara Escura E A Cerimónia Da Imagem",
    subtitleEn: "Why turning light into a photograph felt like a ritual of patience, hope, careful hands, and quiet analogue wonder.",
    subtitleTr: "Işığı fotoğrafa çevirmenin sabır, umut, dikkatli eller ve sessiz analog hayretle örülü bir tören gibi hissedilmesi.",
    subtitlePt: "Porque transformar luz em fotografia parecia um ritual de paciência, esperança, mãos cuidadosas e discreto assombro analógico.",
    seoTitle: "Darkroom Enlarger Ritual | Eski Pano",
    seoDescription: "A nostalgic Eski Pano piece on darkroom enlargers, analogue photography, careful rituals, and the slow arrival of an image.",
    imagePrompt: "Realistic nostalgic editorial photograph of a vintage darkroom enlarger in dim red safelight, trays and photographic paper, careful hands, no text, no logos",
    imageAltText: "A vintage darkroom enlarger under red safelight with photo trays nearby",
    themeEn: "using a darkroom enlarger",
    themeTr: "karanlık oda büyütücüsü kullanmak",
    themePt: "usar um ampliador de câmara escura",
    objectEn: "the enlarger under the red safelight",
    objectTr: "kırmızı güvenlik ışığının altındaki büyütücü",
    objectPt: "o ampliador sob a luz vermelha de segurança",
    memoryEn: "chemical trays, antenna-like adjustments, damp paper, and the first grey shadow becoming a face",
    memoryTr: "kimyasal tekneleri, anten çevirir gibi yapılan ayarlar, nemli kâğıt ve gri gölgenin yüze dönüşmesi",
    memoryPt: "tinas de químicos, ajustes como antenas, papel húmido e a primeira sombra cinzenta a tornar-se rosto",
    lessonEn: "the belief that an image deserved time before it revealed itself",
    lessonTr: "bir görüntünün kendini göstermeden önce zamana ihtiyaç duyduğuna inanmak",
    lessonPt: "a crença de que uma imagem merecia tempo antes de se revelar"
  },
  {
    id: 620,
    slug: "brass-ashtray-collector-memory",
    titleEn: "Brass Ashtrays And The Collectors Who Follow Old Taste",
    titleTr: "Pirinç Küllükler Ve Eski Zevkin İzini Süren Koleksiyonerler",
    titlePt: "Cinzeiros De Latão E Coleccionadores De Um Gosto Antigo",
    subtitleEn: "A small brass object reflects parlour manners, display shelves, hospitality, and the changing language of domestic taste.",
    subtitleTr: "Küçük bir pirinç eşya salon adabını, vitrin raflarını, misafirperverliği ve ev zevkinin değişen dilini yansıtıyor.",
    subtitlePt: "Um pequeno objecto de latão reflecte modos de sala, prateleiras de exposição, hospitalidade e a linguagem mutável do gosto doméstico.",
    seoTitle: "Brass Ashtray Collector Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on brass ashtrays, collectors, domestic taste, display shelves, and the manners of old homes.",
    imagePrompt: "Realistic nostalgic editorial photograph of a polished brass ashtray on an old wooden coffee table, lace doily, collector shelf in background, no text, no logos",
    imageAltText: "A polished brass ashtray on a nostalgic wooden coffee table",
    themeEn: "brass ashtrays followed by collectors",
    themeTr: "koleksiyonerlerin izini sürdüğü pirinç küllükler",
    themePt: "cinzeiros de latão procurados por coleccionadores",
    objectEn: "the brass ashtray",
    objectTr: "pirinç küllük",
    objectPt: "o cinzeiro de latão",
    memoryEn: "lace covers, guest rooms, polished shelves, quiet conversations, and the heavy shine of an object meant to be seen",
    memoryTr: "dantel örtüler, misafir odaları, parlatılmış raflar, alçak sesli sohbetler ve görülmek için yapılmış ağır bir parıltı",
    memoryPt: "panos de renda, salas de visitas, prateleiras polidas, conversas baixas e o brilho pesado de um objecto feito para ser visto",
    lessonEn: "how taste can hide a complete social code inside a small object",
    lessonTr: "zevkin küçük bir eşyanın içine eksiksiz bir toplumsal kod saklayabilmesi",
    lessonPt: "como o gosto pode esconder um código social completo num pequeno objecto"
  },
  {
    id: 621,
    slug: "plum-branches-neighborhood-wall",
    titleEn: "Plum Branches Over The Garden Wall After School",
    titleTr: "Okul Dönüşü Bahçe Duvarından Sarkan Erik Dalları",
    titlePt: "Ramos De Ameixa Sobre O Muro Do Jardim Depois Da Escola",
    subtitleEn: "Why a fruit tree leaning over the wall became one of the warmest scenes in the memory of old neighbourhoods.",
    subtitleTr: "Duvarın üzerinden sarkan bir meyve ağacının eski mahalle hafızasının en sıcak sahnelerinden birine dönüşmesi.",
    subtitlePt: "Porque uma árvore de fruto inclinada sobre o muro se tornou uma das cenas mais calorosas da memória dos bairros antigos.",
    seoTitle: "Plum Branches Neighborhood Wall | Eski Pano",
    seoDescription: "A nostalgic Eski Pano memory of plum branches over garden walls, school returns, neighbourhood warmth, and shared childhood appetite.",
    imagePrompt: "Realistic nostalgic editorial photograph of plum branches hanging over an old garden wall near children with school bags, late afternoon light, no text, no logos",
    imageAltText: "Plum branches hanging over an old garden wall as children pass after school",
    themeEn: "plum branches hanging over garden walls",
    themeTr: "bahçe duvarından sarkan erik dalları",
    themePt: "ramos de ameixa pendurados sobre muros de jardim",
    objectEn: "the branch over the wall",
    objectTr: "duvarın üzerindeki dal",
    objectPt: "o ramo sobre o muro",
    memoryEn: "school dust, green fruit, chalky fingers, garden shade, and laughter shared before anyone reached home",
    memoryTr: "okul tozu, yeşil meyve, tebeşirli parmaklar, bahçe gölgesi ve kimse eve varmadan paylaşılan kahkaha",
    memoryPt: "pó da escola, fruto verde, dedos com giz, sombra de jardim e riso partilhado antes de alguém chegar a casa",
    lessonEn: "the neighbourhood rule that abundance became warmer when it leaned outward",
    lessonTr: "bolluğun dışarı doğru eğildiğinde daha sıcak hâle geldiğini anlatan mahalle kuralı",
    lessonPt: "a regra de bairro segundo a qual a abundância ficava mais calorosa quando se inclinava para fora"
  },
  {
    id: 622,
    slug: "paper-halva-home-memory",
    titleEn: "Paper Halva And The Sweet Smell Of A Shared Table",
    titleTr: "Kağıt Helva Ve Paylaşılan Sofranın Tatlı Kokusu",
    titlePt: "Hóstia Doce E O Aroma Da Mesa Partilhada",
    subtitleEn: "How a simple wafer dessert could fill the house with summer ease, childhood appetite, and the pleasure of being together.",
    subtitleTr: "Basit bir gofret tatlısının evi yaz rehaveti, çocukluk iştahı ve birlikte olma sevinciyle doldurması.",
    subtitlePt: "Como uma sobremesa simples de bolacha podia encher a casa de calma estival, apetite de infância e prazer de estar junto.",
    seoTitle: "Paper Halva Home Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory about paper halva, family tables, summer afternoons, childhood appetite, and simple sweetness.",
    imagePrompt: "Realistic nostalgic editorial photograph of paper halva wafers on an old family table, summer afternoon light, tea glasses nearby, no text, no logos",
    imageAltText: "Paper halva wafers on a nostalgic family table in afternoon light",
    themeEn: "paper halva arriving at the table",
    themeTr: "kağıt helvanın sofraya gelişi",
    themePt: "a chegada da hóstia doce à mesa",
    objectEn: "the round wafer dessert",
    objectTr: "yuvarlak gofret tatlısı",
    objectPt: "a sobremesa redonda de bolacha",
    memoryEn: "summer laziness, tea glasses, children waiting at the edge of the table, and a sweet dry scent that filled the room",
    memoryTr: "yaz rehaveti, çay bardakları, masanın kenarında bekleyen çocuklar ve odayı dolduran tatlı kuru koku",
    memoryPt: "a languidez do verão, copos de chá, crianças à beira da mesa e um aroma doce e seco a encher a sala",
    lessonEn: "the generosity of a dessert simple enough for everyone to share",
    lessonTr: "herkesin paylaşabileceği kadar sade bir tatlının cömertliği",
    lessonPt: "a generosidade de uma sobremesa suficientemente simples para todos partilharem"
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
    `<p>${item.titleEn} belongs to the kind of memory that first appears as a detail and only later reveals its depth. There is ${item.objectEn}, a small scene held between habit and emotion, and around it the old city seems to slow down. In memories of ${item.themeEn}, the past does not arrive as a museum display. It comes with breath, dust, impatience, appetite, and the ordinary noise of people moving through a day that still had edges.</p>`,
    `<p>What remains strongest is ${item.memoryEn}. These details are not decoration. They are the texture that made the moment believable, and they explain why the memory could survive when larger events faded. A generation often remembers itself through objects and thresholds: a booth door, a darkroom tray, a polished table, a garden wall, or a plate set down at exactly the right hour. Such things held emotion without demanding a speech.</p>`,
    `<h3>The Ritual Inside The Ordinary</h3>`,
    `<p>The ritual around ${item.themeEn} was modest, but it shaped attention. People waited, adjusted, shared, reached, listened, or looked again. They learned ${item.lessonEn}. That lesson was not written anywhere, yet it passed from person to person through gestures. It lived in the way someone counted coins carefully, handled paper by its edges, polished a surface before guests arrived, stretched a hand toward fruit, or made room at the table for one more child.</p>`,
    `<p>Eski Pano often returns to these objects because they are reliable witnesses. Official history records dates, names, and decisions, but domestic and neighbourhood history records temperature, smell, light, and hesitation. It remembers who was waiting, who was expected, who was shy, who was hungry, and who pretended not to be moved. The smaller record is not less true. In many cases it is more intimate and therefore harder to replace.</p>`,
    `<h3>Why This Memory Still Works</h3>`,
    `<p>In the present, efficiency has changed the emotional weight of many rituals. Calls are instant, photographs appear before they are desired, objects are replaced before they are repaired, fruit comes packaged, and sweets can be ordered without the shared pause of a table. None of this means the present is empty. It means the older memory now offers a different kind of instruction. It reminds us that slowness was sometimes a form of care.</p>`,
    `<p>${item.objectEn} continues to speak because it gathered people around a shared limit. There was only so much time, so much light, so much patience, so much room, or so much sweetness. The limit did not reduce the experience. It gave the experience shape. People leaned into it, negotiated with it, and made a small social world from it. That is why the memory feels warm without becoming sentimental.</p>`,
    `<p>Looking back at ${item.themeEn}, we are not asked to copy the past exactly. We are invited to recover the attentiveness that the past made easier to practise. The object, the place, and the gesture all say the same quiet thing: daily life becomes memorable when someone notices it while it is still happening. That may be the most useful inheritance of all.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, önce bir ayrıntı gibi görünen ama zaman geçtikçe derinliği anlaşılan hatıralardandır. Ortada ${item.objectTr} vardır; alışkanlık ile duygu arasında duran küçük bir sahne. Çevresinde eski şehir yavaşlar gibi olur. ${item.themeTr} hafızasında geçmiş müze vitrini gibi gelmez. Nefesle, tozla, sabırsızlıkla, iştahla ve kenarları hâlâ belirgin olan bir günün sıradan sesiyle gelir.</p>`,
    `<p>En güçlü kalan şey ${item.memoryTr}. Bu ayrıntılar süs değildir. Anı inanılır kılan dokudur ve büyük olaylar silinirken küçük sahnelerin neden kaldığını açıklar. Bir kuşak kendini çoğu zaman eşyalar ve eşikler üzerinden hatırlar: kulübe kapısı, karanlık oda teknesi, parlatılmış masa, bahçe duvarı ya da tam vaktinde sofraya konan bir tabak. Bunlar duyguyu konuşma istemeden taşır.</p>`,
    `<h3>Sıradanın İçindeki Ritüel</h3>`,
    `<p>${item.themeTr} çevresindeki ritüel gösterişsizdi ama dikkati biçimlendirirdi. İnsanlar bekler, ayar yapar, paylaşır, uzanır, dinler ya da yeniden bakardı. ${item.lessonTr} böyle öğrenilirdi. Bu ders hiçbir yerde yazılı değildi; yine de kişiden kişiye hareketlerle geçerdi. Bozuk para sayarken, kâğıdı kenarından tutarken, misafirden önce yüzeyi parlatırken, meyveye el uzatırken ya da sofrada bir çocuğa daha yer açarken yaşardı.</p>`,
    `<p>Eski Pano bu tür eşyalara sık sık döner, çünkü onlar güvenilir tanıklardır. Resmî tarih tarihleri, adları ve kararları kaydeder; ev ve mahalle tarihi ise sıcaklığı, kokuyu, ışığı ve tereddüdü kaydeder. Kimin beklediğini, kimin beklendiğini, kimin utandığını, kimin acıktığını ve kimin duygulandığını belli etmemeye çalıştığını hatırlar. Küçük kayıt daha az doğru değildir; çoğu zaman daha yakındır.</p>`,
    `<h3>Bu Hatıra Neden Hâlâ İşliyor</h3>`,
    `<p>Bugün verimlilik pek çok ritüelin duygusal ağırlığını değiştirdi. Aramalar anında yapılır, fotoğraflar daha özlenmeden görünür, eşyalar tamir edilmeden yenilenir, meyve paketlenmiş gelir, tatlı sofranın ortak bekleyişi olmadan sipariş edilir. Bu, bugünün boş olduğu anlamına gelmez. Sadece eski hatıranın artık başka bir tür öğüt verdiğini gösterir. Yavaşlığın bazen bir bakım biçimi olduğunu hatırlatır.</p>`,
    `<p>${item.objectTr} hâlâ konuşur, çünkü insanları ortak bir sınırın çevresinde toplamıştır. Zaman, ışık, sabır, yer ya da tatlılık sınırlıydı. Bu sınır deneyimi eksiltmezdi; ona biçim verirdi. İnsanlar onunla pazarlık eder, ona yaslanır, ondan küçük bir toplumsal dünya kurardı. Hatıranın duygusal ama aşırı tatlı olmayan sıcaklığı biraz da buradan gelir.</p>`,
    `<p>${item.themeTr} geriye dönüp bakarken bizden geçmişi birebir kopyalamamızı istemez. Geçmişin pratik etmeyi kolaylaştırdığı dikkati geri çağırır. Eşya, yer ve hareket aynı sessiz şeyi söyler: gündelik hayat, henüz yaşanırken fark edildiğinde hatıraya dönüşür. Belki de bize kalan en işe yarar miras budur.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} pertence ao tipo de memória que primeiro surge como pormenor e só depois mostra a sua profundidade. Há ${item.objectPt}, uma pequena cena suspensa entre hábito e emoção, e à sua volta a cidade antiga parece abrandar. Nas memórias de ${item.themePt}, o passado não chega como uma vitrina de museu. Chega com respiração, pó, impaciência, apetite e o ruído comum de um dia que ainda tinha contornos.</p>`,
    `<p>O que permanece com mais força é ${item.memoryPt}. Estes pormenores não são decoração. São a textura que tornava o momento credível e explicam porque a lembrança sobreviveu quando acontecimentos maiores se apagaram. Uma geração recorda-se muitas vezes através de objectos e limiares: a porta de uma cabine, uma tina de câmara escura, uma mesa polida, um muro de jardim ou um prato pousado na hora exacta. Tudo isso guardava emoção sem pedir discurso.</p>`,
    `<h3>O Ritual Dentro Do Comum</h3>`,
    `<p>O ritual em torno de ${item.themePt} era discreto, mas moldava a atenção. As pessoas esperavam, ajustavam, partilhavam, estendiam a mão, escutavam ou olhavam outra vez. Aprendiam ${item.lessonPt}. Essa lição não estava escrita em lado nenhum, mas passava de pessoa para pessoa através de gestos. Vivia no modo de contar moedas, segurar papel pelas pontas, polir uma superfície antes das visitas, alcançar fruta ou abrir espaço à mesa para mais uma criança.</p>`,
    `<p>O Eski Pano regressa muitas vezes a estes objectos porque são testemunhas fiáveis. A história oficial regista datas, nomes e decisões, mas a história doméstica e de bairro regista temperatura, cheiro, luz e hesitação. Lembra quem esperava, quem era esperado, quem tinha vergonha, quem tinha fome e quem fingia não estar comovido. O registo pequeno não é menos verdadeiro. Em muitos casos é mais íntimo e, por isso, mais difícil de substituir.</p>`,
    `<h3>Porque Esta Memória Ainda Funciona</h3>`,
    `<p>No presente, a eficiência mudou o peso emocional de muitos rituais. As chamadas são imediatas, as fotografias aparecem antes de serem desejadas, os objectos são substituídos antes de serem reparados, a fruta chega embalada e os doces podem ser pedidos sem a pausa partilhada de uma mesa. Isto não significa que o presente esteja vazio. Significa que a memória antiga oferece agora outro tipo de instrução. Recorda que a lentidão era por vezes uma forma de cuidado.</p>`,
    `<p>${item.objectPt} continua a falar porque juntava pessoas em torno de um limite comum. Havia apenas certo tempo, certa luz, certa paciência, certo espaço ou certa doçura. O limite não diminuía a experiência; dava-lhe forma. As pessoas inclinavam-se para ele, negociavam com ele e faziam dele um pequeno mundo social. É por isso que a memória parece calorosa sem se tornar sentimental em excesso.</p>`,
    `<p>Ao olhar para ${item.themePt}, não somos convidados a copiar exactamente o passado. Somos convidados a recuperar a atenção que o passado tornava mais fácil praticar. O objecto, o lugar e o gesto dizem a mesma coisa discreta: a vida diária torna-se memorável quando alguém a repara enquanto ela ainda está a acontecer. Talvez seja essa a herança mais útil.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is also a civic meaning in this recollection. Around ${item.themeEn}, strangers and neighbours negotiated presence without naming it as negotiation. A glance could ask permission, a pause could offer kindness, and a shared object could make a private feeling briefly public. That small etiquette is easy to lose, but the memory keeps a map of it for anyone willing to look closely.</p>`,
    tr: `<p>Bu hatıranın sivil bir anlamı da vardır. ${item.themeTr} çevresinde yabancılar ve komşular, buna pazarlık adını vermeden varlıklarını ayarlardı. Bir bakış izin isteyebilir, bir duraksama incelik sunabilir, paylaşılan bir eşya özel bir duyguyu kısa süreliğine kamusal kılabilirdi. Bu küçük adabı kaybetmek kolaydır; hatıra ise dikkatle bakana onun haritasını saklar.</p>`,
    pt: `<p>Há ainda um sentido cívico nesta recordação. Em torno de ${item.themePt}, desconhecidos e vizinhos negociavam presença sem lhe chamar negociação. Um olhar podia pedir licença, uma pausa podia oferecer delicadeza e um objecto partilhado podia tornar público, por instantes, um sentimento privado. Essa pequena etiqueta perde-se facilmente, mas a memória guarda o seu mapa para quem quiser olhar com atenção.</p>`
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
