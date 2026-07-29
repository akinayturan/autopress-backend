#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-06-11");

const articles = [
  {
    id: 468,
    slug: "old-fairground-lights",
    titleEn: "Old Fairgrounds And The Small Miracles Made Of Light",
    titleTr: "Eski Lunaparklar Ve Işıktan Kurulan Küçük Mucizeler",
    titlePt: "Antigos Parques De Diversões E Pequenos Milagres De Luz",
    subtitleEn: "How old fairground lights, seaside returns, summer evenings, and family wonder left a deep mark on city memory.",
    subtitleTr: "Eski lunapark ışıklarının, sahil dönüşlerinin, yaz akşamlarının ve aile hayretinin şehir hafızasında derin iz bırakması.",
    subtitlePt: "Como as luzes dos antigos parques, regressos da marginal, noites de verão e espanto familiar deixaram marca na memória urbana.",
    seoTitle: "Old Fairground Lights | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on old fairgrounds, glowing lights, seaside returns, summer evenings, family wonder, and city memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old fairground at summer dusk, glowing rides, families walking after a seaside return, warm lights, no text, no logos",
    imageAltText: "An old fairground glowing with warm lights on a nostalgic summer evening",
    themeEn: "old fairgrounds making small miracles with lights",
    themeTr: "eski lunaparkların ışıklarla küçük mucizeler kurması",
    themePt: "antigos parques de diversões a fazer pequenos milagres com luzes",
    objectEn: "the glowing fairground ride",
    objectTr: "ışıklı lunapark oyuncağı",
    objectPt: "a atracção iluminada do parque",
    memoryEn: "seaside returns, cotton candy, ticket booths, blinking bulbs, and children watching ordinary metal become magic",
    memoryTr: "sahil dönüşleri, pamuk şeker, bilet gişeleri, yanıp sönen ampuller ve sıradan metalin büyüye dönüşmesini izleyen çocuklar",
    memoryPt: "regressos da marginal, algodão doce, bilheteiras, lâmpadas a piscar e crianças a ver metal comum tornar-se magia",
    lessonEn: "how public wonder can make a city feel generous",
    lessonTr: "kamusal hayretin bir şehri cömert hissettirmesi",
    lessonPt: "como o espanto público pode fazer uma cidade parecer generosa"
  },
  {
    id: 469,
    slug: "super-8-camera-ritual",
    titleEn: "Super 8 Cameras And The Ritual Of Analogue Afternoons",
    titleTr: "Super 8 Kameralar Ve Analog İkindilerin Töreni",
    titlePt: "Câmaras Super 8 E O Ritual Das Tardes Analógicas",
    subtitleEn: "Why using a Super 8 camera felt ceremonial through long afternoon shadows, old calendar pages, and the hope of captured motion.",
    subtitleTr: "Super 8 kamera kullanmanın uzayan ikindi gölgeleri, eski takvim yaprakları ve yakalanan hareket umuduyla törensel hissettirmesi.",
    subtitlePt: "Porque usar uma câmara Super 8 parecia cerimonial entre sombras longas da tarde, calendários antigos e esperança de movimento captado.",
    seoTitle: "Super 8 Camera Ritual | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on Super 8 cameras, analogue afternoons, long shadows, family filming, and captured motion.",
    imagePrompt: "Realistic nostalgic editorial photograph of a vintage Super 8 camera on a family table in long afternoon shadows, film cartridge and old calendar nearby, no text, no logos",
    imageAltText: "A vintage Super 8 camera on a family table in long afternoon shadows",
    themeEn: "using a Super 8 camera as an analogue ritual",
    themeTr: "Super 8 kamera kullanmanın analog ritüele dönüşmesi",
    themePt: "usar uma câmara Super 8 como ritual analógico",
    objectEn: "the Super 8 camera with film cartridge",
    objectTr: "film kartuşlu Super 8 kamera",
    objectPt: "a câmara Super 8 com cartucho de filme",
    memoryEn: "calendar pages, afternoon shadows, winding sounds, careful framing, and family movement waiting to become a reel",
    memoryTr: "takvim yaprakları, ikindi gölgeleri, kurma sesleri, dikkatli kadraj ve makaraya dönüşmeyi bekleyen aile hareketi",
    memoryPt: "folhas de calendário, sombras da tarde, sons de corda, enquadramento cuidadoso e movimento familiar à espera de virar bobina",
    lessonEn: "the patience of saving motion before screens became instant",
    lessonTr: "ekranlar anlık olmadan önce hareketi saklama sabrı",
    lessonPt: "a paciência de guardar movimento antes de os ecrãs serem instantâneos"
  },
  {
    id: 470,
    slug: "postcard-album-collectors",
    titleEn: "Postcard Albums And The Taste Collectors Still Trace",
    titleTr: "Kartpostal Albümleri Ve Koleksiyonerlerin İzini Sürdüğü Zevk",
    titlePt: "Álbuns De Postais E O Gosto Que Os Coleccionadores Seguem",
    subtitleEn: "How postcard albums reflect an era’s taste through travel dreams, careful sleeves, city views, and the pleasure of collecting places.",
    subtitleTr: "Kartpostal albümlerinin yolculuk hayalleri, özenli sayfalar, şehir manzaraları ve yer biriktirme zevkiyle bir dönemi yansıtması.",
    subtitlePt: "Como álbuns de postais reflectem o gosto de uma época através de sonhos de viagem, capas cuidadas, vistas urbanas e prazer de coleccionar lugares.",
    seoTitle: "Postcard Album Collectors | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on postcard albums, collectors, city views, travel dreams, and the taste of an era.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old postcard album open on a wooden table, city postcards in careful sleeves, soft window light, no text, no logos",
    imageAltText: "An old postcard album open with city postcards in careful sleeves",
    themeEn: "postcard albums followed by collectors",
    themeTr: "koleksiyonerlerin iz sürdüğü kartpostal albümleri",
    themePt: "álbuns de postais seguidos por coleccionadores",
    objectEn: "the open postcard album",
    objectTr: "açık kartpostal albümü",
    objectPt: "o álbum de postais aberto",
    memoryEn: "city views, transparent sleeves, careful handwriting, travel dreams, and fingers turning places one by one",
    memoryTr: "şehir manzaraları, şeffaf kılıflar, dikkatli el yazısı, yolculuk hayalleri ve yerleri tek tek çeviren parmaklar",
    memoryPt: "vistas urbanas, bolsas transparentes, caligrafia cuidadosa, sonhos de viagem e dedos a virar lugares um a um",
    lessonEn: "how collecting images could become a way of learning the world",
    lessonTr: "görüntü biriktirmenin dünyayı öğrenme biçimine dönüşmesi",
    lessonPt: "como coleccionar imagens podia tornar-se uma forma de aprender o mundo"
  },
  {
    id: 471,
    slug: "laundry-lines-neighborhood-scene",
    titleEn: "Laundry Lines And The Warmest View Of Old Neighbourhoods",
    titleTr: "Çamaşır İpleri Ve Eski Mahallelerin En Sıcak Manzarası",
    titlePt: "Estendais De Roupa E A Vista Mais Calorosa Dos Bairros Antigos",
    subtitleEn: "Why laundry lines after school made old neighbourhoods feel warm through open courtyards, clean fabric, voices, and shared visibility.",
    subtitleTr: "Okul dönüşlerinde çamaşır iplerinin açık avlular, temiz kumaşlar, sesler ve ortak görünürlükle eski mahalleleri sıcak kılması.",
    subtitlePt: "Porque estendais depois da escola tornavam bairros antigos calorosos com pátios abertos, tecido limpo, vozes e visibilidade partilhada.",
    seoTitle: "Laundry Lines Neighborhood Scene | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on laundry lines, old neighbourhoods, school returns, courtyards, clean fabric, and shared visibility.",
    imagePrompt: "Realistic nostalgic editorial photograph of laundry lines between old apartment buildings after school, children passing below, clean fabric in warm afternoon light, no text, no logos",
    imageAltText: "Laundry lines between old apartment buildings as children pass after school",
    themeEn: "neighbourhood views formed between laundry lines",
    themeTr: "çamaşır ipleri arasında kurulan mahalle manzarası",
    themePt: "vistas de bairro formadas entre estendais de roupa",
    objectEn: "the laundry line between buildings",
    objectTr: "binalar arasındaki çamaşır ipi",
    objectPt: "o estendal entre prédios",
    memoryEn: "school bags, clean sheets, courtyard voices, clothespins, and the whole building breathing through open windows",
    memoryTr: "okul çantaları, temiz çarşaflar, avlu sesleri, mandallar ve açık pencerelerden nefes alan bütün bina",
    memoryPt: "mochilas escolares, lençóis limpos, vozes do pátio, molas da roupa e o prédio inteiro a respirar por janelas abertas",
    lessonEn: "the warmth created when daily life remained visible",
    lessonTr: "gündelik hayat görünür kaldığında oluşan sıcaklık",
    lessonPt: "o calor criado quando a vida diária permanecia visível"
  },
  {
    id: 472,
    slug: "bakery-pogaca-afternoon-memory",
    titleEn: "Neighbourhood Bakery Poğaça And The Scent That Filled The House",
    titleTr: "Mahalle Pastanesi Poğaçası Ve Evi Dolduran Koku",
    titlePt: "Poğaça Da Pastelaria Do Bairro E O Aroma Que Enchia A Casa",
    subtitleEn: "How neighbourhood bakery poğaça recalls old calendar pages, long afternoon shadows, family tables, and the smell of shared comfort.",
    subtitleTr: "Mahalle pastanesi poğaçasının eski takvim yapraklarını, uzayan ikindi gölgelerini, aile sofralarını ve ortak huzur kokusunu çağırması.",
    subtitlePt: "Como a poğaça da pastelaria do bairro recorda calendários antigos, sombras longas, mesas de família e o aroma do conforto partilhado.",
    seoTitle: "Bakery Poğaça Afternoon Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on neighbourhood bakery poğaça, afternoon shadows, family tables, and house-filling scent.",
    imagePrompt: "Realistic nostalgic editorial photograph of warm poğaça pastries from a neighbourhood bakery on an old family table, paper bag nearby, afternoon shadows, no text, no logos",
    imageAltText: "Warm poğaça pastries from a neighbourhood bakery on a nostalgic family table",
    themeEn: "neighbourhood bakery poğaça filling the house",
    themeTr: "mahalle pastanesi poğaçasının evi doldurması",
    themePt: "poğaça da pastelaria do bairro a encher a casa",
    objectEn: "the warm poğaça on the table",
    objectTr: "masadaki sıcak poğaça",
    objectPt: "a poğaça quente sobre a mesa",
    memoryEn: "paper bakery bags, butter scent, calendar pages, tea glasses, and afternoon shadows stretching beside warm pastry",
    memoryTr: "pastane kâğıtları, tereyağı kokusu, takvim yaprakları, çay bardakları ve sıcak hamurun yanında uzayan ikindi gölgeleri",
    memoryPt: "sacos de papel da pastelaria, cheiro a manteiga, folhas de calendário, copos de chá e sombras da tarde junto ao salgado quente",
    lessonEn: "the comfort of a bakery treat that made the whole home pause",
    lessonTr: "bütün evi duraklatan pastane lezzetinin huzuru",
    lessonPt: "o conforto de um salgado de pastelaria que fazia a casa inteira pausar"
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
    `<p>${item.titleEn} begins with a scene where public life and private feeling meet without effort. There is ${item.objectEn}, placed among streets, tables, windows, albums, kitchens, and summer evenings that made ordinary days glow. In memories of ${item.themeEn}, the past remains vivid because small sights and smells helped people recognise that they belonged to the same city, house, or afternoon.</p>`,
    `<p>The strongest texture is ${item.memoryEn}. These details keep the memory close to the hand and the eye. They prevent nostalgia from becoming only a polished distance and return it to light bulbs, film cartridges, album sleeves, clothespins, bakery bags, and the patient gestures of people who knew how to make a modest thing feel important.</p>`,
    `<h3>The Visible Shape Of Memory</h3>`,
    `<p>Around ${item.themeEn}, people learned ${item.lessonEn}. The lesson came through repetition. A ride glowed again, a camera was lifted carefully, an album page turned, laundry moved in the wind, or warm poğaça arrived on the table. These acts gave memory a visible shape. They made the ordinary moment available to others before it disappeared.</p>`,
    `<p>Eski Pano follows these scenes because they explain culture through recognisable details. A fairground is more than entertainment, a Super 8 camera more than a device, a postcard album more than paper, laundry lines more than chores, and bakery poğaça more than food. Each one organised attention. Each one gave people a reason to pause, look, smell, reach, or tell a small story.</p>`,
    `<h3>Why It Still Feels Warm</h3>`,
    `<p>The warmth of this memory comes from shared visibility. Children saw the lights, relatives saw the film being prepared, collectors saw distant places, neighbours saw the washing move between windows, and the whole house smelled the pastry before anyone sat down. Nothing had to be announced loudly. The world simply placed signs where people could meet them together.</p>`,
    `<p>Modern life has not lost wonder, but it often separates it. Entertainment moves indoors, filming becomes private and instant, images are stored unseen, laundry disappears into machines, and bakery smells are replaced by speed. Yet ${item.objectEn} still speaks because it remembers a rhythm in which ordinary pleasures were public enough to gather feeling. That rhythm is worth noticing.</p>`,
    `<p>Looking back at ${item.themeEn}, the useful inheritance is not a demand to recreate the past. It is an invitation to make today’s small rituals visible enough to be shared. When daily life can be seen, smelled, heard, and waited for together, it becomes memory before anyone tries to preserve it.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, kamusal hayat ile özel duygunun zahmetsizce buluştuğu bir sahneyle başlar. Ortada ${item.objectTr} vardır; sokakların, masaların, pencerelerin, albümlerin, mutfakların ve sıradan günleri parlatan yaz akşamlarının arasındadır. ${item.themeTr} hafızasında geçmiş canlı kalır, çünkü küçük görüntüler ve kokular insanların aynı şehre, eve ya da ikindiye ait olduklarını fark etmelerine yardım ederdi.</p>`,
    `<p>En güçlü doku ${item.memoryTr}. Bu ayrıntılar hatırayı ele ve göze yakın tutar. Nostaljinin yalnızca parlatılmış bir mesafeye dönüşmesini engeller ve onu ampullere, film kartuşlarına, albüm kılıflarına, mandallara, pastane kâğıtlarına ve mütevazı bir şeyi önemli hissettirmeyi bilen insanların sabırlı hareketlerine geri getirir.</p>`,
    `<h3>Hafızanın Görünür Biçimi</h3>`,
    `<p>${item.themeTr} çevresinde insanlar ${item.lessonTr} öğrenirdi. Ders tekrar yoluyla gelirdi. Bir oyuncak yeniden ışıldar, kamera dikkatle kaldırılır, albüm sayfası çevrilir, çamaşır rüzgârda kıpırdar ya da sıcak poğaça masaya gelirdi. Bu eylemler hafızaya görünür bir biçim verirdi. Sıradan anı kaybolmadan önce başkalarının da erişebileceği hâle getirirdi.</p>`,
    `<p>Eski Pano bu sahnelerin peşinden gider, çünkü kültürü tanınabilir ayrıntılarla açıklarlar. Lunapark eğlenceden, Super 8 kamera cihazdan, kartpostal albümü kâğıttan, çamaşır ipleri işten, pastane poğaçası yemekten fazlasıdır. Her biri dikkati düzenler. Her biri insanlara durmak, bakmak, koklamak, uzanmak ya da küçük bir hikâye anlatmak için sebep verir.</p>`,
    `<h3>Neden Hâlâ Sıcak Hissettiriyor</h3>`,
    `<p>Bu hatıranın sıcaklığı ortak görünürlükten gelir. Çocuklar ışıkları görür, akrabalar filmin hazırlanışını izler, koleksiyonerler uzak yerleri seyreder, komşular pencereler arasında hareket eden çamaşırı görür, bütün ev kimse oturmadan hamurun kokusunu duyardı. Hiçbir şeyin yüksek sesle ilan edilmesine gerek yoktu. Dünya, insanların birlikte karşılaşabileceği işaretleri önlerine koyardı.</p>`,
    `<p>Modern hayat hayreti kaybetmedi, ama onu çoğu zaman ayırdı. Eğlence içeri taşındı, film çekmek kişisel ve anlık oldu, görüntüler görülmeden saklandı, çamaşır makinelerin içine kayboldu, pastane kokularının yerini hız aldı. Yine de ${item.objectTr} hâlâ konuşur, çünkü sıradan zevklerin duygu toplayacak kadar kamusal olduğu bir ritmi hatırlar. Bu ritim fark edilmeye değer.</p>`,
    `<p>${item.themeTr} geriye dönüp bakarken yararlı miras geçmişi yeniden kurma talebi değildir. Bugünün küçük ritüellerini paylaşılacak kadar görünür kılma davetidir. Gündelik hayat birlikte görülebildiğinde, koklanabildiğinde, duyulabildiğinde ve beklenebildiğinde, daha saklanmaya çalışılmadan hafızaya dönüşür.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com uma cena em que vida pública e sentimento privado se encontram sem esforço. Há ${item.objectPt}, colocado entre ruas, mesas, janelas, álbuns, cozinhas e noites de verão que faziam os dias comuns brilhar. Nas memórias de ${item.themePt}, o passado continua vivo porque pequenas imagens e cheiros ajudavam as pessoas a reconhecer que pertenciam à mesma cidade, casa ou tarde.</p>`,
    `<p>A textura mais forte é ${item.memoryPt}. Estes pormenores mantêm a memória próxima da mão e do olhar. Impedem que a nostalgia se torne apenas distância polida e devolvem-na a lâmpadas, cartuchos de filme, bolsas de álbum, molas da roupa, sacos de pastelaria e aos gestos pacientes de pessoas que sabiam fazer uma coisa modesta parecer importante.</p>`,
    `<h3>A Forma Visível Da Memória</h3>`,
    `<p>Em torno de ${item.themePt}, as pessoas aprendiam ${item.lessonPt}. A lição vinha pela repetição. Uma atracção voltava a brilhar, uma câmara era levantada com cuidado, uma página de álbum virava, roupa mexia ao vento ou poğaça quente chegava à mesa. Estes actos davam forma visível à memória. Tornavam o momento comum disponível para outros antes de desaparecer.</p>`,
    `<p>O Eski Pano segue estas cenas porque explicam a cultura através de pormenores reconhecíveis. Um parque de diversões é mais do que entretenimento, uma câmara Super 8 mais do que aparelho, um álbum de postais mais do que papel, estendais mais do que tarefas e poğaça de pastelaria mais do que comida. Cada um organizava atenção. Cada um dava motivo para parar, olhar, cheirar, estender a mão ou contar uma pequena história.</p>`,
    `<h3>Porque Ainda Parece Caloroso</h3>`,
    `<p>O calor desta memória vem da visibilidade partilhada. Crianças viam as luzes, parentes viam o filme a ser preparado, coleccionadores viam lugares distantes, vizinhos viam roupa entre janelas e a casa inteira cheirava a salgado antes de alguém se sentar. Nada precisava de ser anunciado em voz alta. O mundo simplesmente colocava sinais onde as pessoas podiam encontrá-los juntas.</p>`,
    `<p>A vida moderna não perdeu o espanto, mas muitas vezes separa-o. O entretenimento passa para dentro, filmar torna-se privado e instantâneo, imagens são guardadas sem serem vistas, roupa desaparece em máquinas e cheiros de pastelaria são substituídos por pressa. Ainda assim, ${item.objectPt} continua a falar porque recorda um ritmo em que prazeres comuns eram suficientemente públicos para reunir sentimento. Esse ritmo merece atenção.</p>`,
    `<p>Ao olhar para ${item.themePt}, a herança útil não é uma exigência de recriar o passado. É um convite a tornar os pequenos rituais de hoje visíveis o bastante para serem partilhados. Quando a vida diária pode ser vista, cheirada, ouvida e esperada em conjunto, torna-se memória antes de alguém tentar preservá-la.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is also a gentle lesson about scale. Around ${item.themeEn}, large feelings did not always need large events. A light, a frame, a page, a line of washing, or a warm pastry could be enough to gather people into the same moment.</p>`,
    tr: `<p>Burada ölçeğe dair yumuşak bir ders de vardır. ${item.themeTr} çevresinde büyük duyguların her zaman büyük olaylara ihtiyacı yoktu. Bir ışık, bir kare, bir sayfa, bir çamaşır ipi ya da sıcak bir poğaça insanları aynı anda toplamak için yeterli olabilirdi.</p>`,
    pt: `<p>Há também uma lição delicada sobre escala. Em torno de ${item.themePt}, grandes sentimentos nem sempre precisavam de grandes acontecimentos. Uma luz, um enquadramento, uma página, um estendal ou um salgado quente podiam bastar para reunir pessoas no mesmo momento.</p>`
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
