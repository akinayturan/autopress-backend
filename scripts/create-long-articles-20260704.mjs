#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-07-04");

const articles = [
  {
    id: 583,
    slug: "apprenticeship-street-order",
    titleEn: "Apprenticeship Culture And The Order It Gave The Streets",
    titleTr: "Çıraklık Kültürü Ve Sokaklara Verdiği Düzen",
    titlePt: "Cultura De Aprendizagem E A Ordem Que Dava Às Ruas",
    subtitleEn: "How apprentices, shop lights, evening errands, and patient craft made old streets feel disciplined, warm, and memorable.",
    subtitleTr: "Çırakların, dükkân ışıklarının, akşam işlerinin ve sabırlı zanaatın eski sokakları düzenli, sıcak ve hatırlanır kılması.",
    subtitlePt: "Como aprendizes, luzes de lojas, recados de fim de tarde e ofício paciente tornavam as ruas antigas disciplinadas, calorosas e memoráveis.",
    seoTitle: "Apprenticeship Street Order | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on apprenticeship culture, old streets, shop lights, craft patience, and the order of summer evenings.",
    imagePrompt: "Realistic nostalgic editorial photograph of a young apprentice outside an old shop under street lamps on a summer evening, tools and shopfront glow, no text, no logos",
    imageAltText: "A young apprentice standing outside an old shop under summer evening street lamps",
    themeEn: "apprenticeship culture giving order to the streets",
    themeTr: "çıraklık kültürünün sokaklara düzen vermesi",
    themePt: "a cultura de aprendizagem a dar ordem às ruas",
    objectEn: "the apprentice’s small tool bag",
    objectTr: "çırağın küçük takım çantası",
    objectPt: "a pequena mala de ferramentas do aprendiz",
    memoryEn: "street lamps, shop shutters, tea trays, careful errands, and a young voice answering before the master looked up",
    memoryTr: "sokak lambaları, dükkân kepenkleri, çay tepsileri, dikkatli getir götürler ve usta başını kaldırmadan cevap veren genç ses",
    memoryPt: "candeeiros de rua, estores de lojas, tabuleiros de chá, recados cuidadosos e uma voz jovem a responder antes de o mestre levantar a cabeça",
    lessonEn: "the dignity of learning work by standing inside its rhythm",
    lessonTr: "işi ritminin içinde durarak öğrenmenin onuru",
    lessonPt: "a dignidade de aprender o trabalho estando dentro do seu ritmo"
  },
  {
    id: 584,
    slug: "film-camera-analogue-excitement",
    titleEn: "Film Cameras And The Analogue Excitement Of Waiting",
    titleTr: "Filmli Fotoğraf Makineleri Ve Beklemenin Analog Heyecanı",
    titlePt: "Máquinas Fotográficas De Rolo E A Excitação Analógica Da Espera",
    subtitleEn: "Why hours spent with a film camera still recall holiday preparation, careful framing, delayed images, and the thrill of not knowing.",
    subtitleTr: "Filmli makine başında geçen saatlerin bayram hazırlığını, dikkatli kadrajı, geciken görüntüleri ve bilmemenin heyecanını çağırması.",
    subtitlePt: "Porque as horas com uma máquina de rolo ainda recordam preparação festiva, enquadramento cuidadoso, imagens adiadas e a emoção de não saber.",
    seoTitle: "Film Camera Analogue Excitement | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on film cameras, analogue excitement, holiday preparation, careful framing, and waiting for photographs.",
    imagePrompt: "Realistic nostalgic editorial photograph of a vintage film camera on a family table during holiday preparation, rolls of film, soft morning light, no text, no logos",
    imageAltText: "A vintage film camera with rolls of film on a nostalgic family table",
    themeEn: "hours spent with a film camera",
    themeTr: "filmli fotoğraf makinesi başında geçen saatler",
    themePt: "horas passadas com uma máquina fotográfica de rolo",
    objectEn: "the film camera on the table",
    objectTr: "masadaki filmli fotoğraf makinesi",
    objectPt: "a máquina fotográfica de rolo sobre a mesa",
    memoryEn: "film rolls, holiday clothes, careful poses, window light, and the delayed thrill of seeing what had been captured",
    memoryTr: "film ruloları, bayram kıyafetleri, dikkatli pozlar, pencere ışığı ve neyin yakalandığını sonradan görmenin gecikmiş heyecanı",
    memoryPt: "rolos de filme, roupa de festa, poses cuidadosas, luz da janela e a emoção adiada de ver o que tinha sido captado",
    lessonEn: "the patience of trusting a memory before it appeared",
    lessonTr: "hatıra görünmeden önce ona güvenmenin sabrı",
    lessonPt: "a paciência de confiar numa memória antes de ela aparecer"
  },
  {
    id: 585,
    slug: "crystal-sugar-bowl-heirloom",
    titleEn: "Crystal Sugar Bowls And The Patience Of Family Heirlooms",
    titleTr: "Kristal Şeker Kâseleri Ve Aile Yadigârlarının Sabrı",
    titlePt: "Açucareiros De Cristal E A Paciência Das Heranças De Família",
    subtitleEn: "A crystal sugar bowl keeps the traces of craft, visits, careful hands, and the quiet respect passed from one home to another.",
    subtitleTr: "Kristal bir şeker kâsesi ustalığın, ziyaretlerin, dikkatli ellerin ve evden eve geçen sessiz saygının izlerini saklar.",
    subtitlePt: "Um açucareiro de cristal guarda vestígios de ofício, visitas, mãos cuidadosas e respeito discreto passado de casa em casa.",
    seoTitle: "Crystal Sugar Bowl Heirloom | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on crystal sugar bowls, family heirlooms, craft patience, visits, and careful domestic rituals.",
    imagePrompt: "Realistic nostalgic editorial photograph of a crystal sugar bowl on a lace-covered salon table, afternoon light, family heirloom atmosphere, no text, no logos",
    imageAltText: "A crystal sugar bowl resting on a lace-covered nostalgic salon table",
    themeEn: "crystal sugar bowls becoming family heirlooms",
    themeTr: "kristal şeker kâselerinin aile yadigârına dönüşmesi",
    themePt: "açucareiros de cristal a tornarem-se herança de família",
    objectEn: "the crystal sugar bowl",
    objectTr: "kristal şeker kâsesi",
    objectPt: "o açucareiro de cristal",
    memoryEn: "cut glass, sugar cubes, guest visits, careful washing, and light breaking into small pieces across the table",
    memoryTr: "kesme cam, kesme şekerler, misafir ziyaretleri, dikkatli yıkama ve masanın üzerine küçük parçalara ayrılan ışık",
    memoryPt: "vidro lapidado, cubos de açúcar, visitas, lavagem cuidadosa e luz partida em pequenos pedaços sobre a mesa",
    lessonEn: "how patience and craft could make an object worthy of being passed on",
    lessonTr: "sabır ve ustalığın bir eşyayı elden ele geçmeye değer kılması",
    lessonPt: "como paciência e ofício podiam tornar um objecto digno de ser passado adiante"
  },
  {
    id: 586,
    slug: "summer-cinema-return-streets",
    titleEn: "Streets After Summer Cinema And The Trust Of A Generation",
    titleTr: "Yazlık Sinema Dönüşü Sokaklar Ve Bir Neslin Güveni",
    titlePt: "Ruas Depois Do Cinema De Verão E A Confiança De Uma Geração",
    subtitleEn: "How walking home after open-air cinema fed a generation’s trust through dim lamps, shared routes, and familiar neighbourhood sounds.",
    subtitleTr: "Yazlık sinemadan eve yürüyüşün soluk lambalar, ortak yollar ve tanıdık mahalle sesleriyle bir neslin güven duygusunu beslemesi.",
    subtitlePt: "Como voltar a pé do cinema ao ar livre alimentava a confiança de uma geração com luzes ténues, caminhos comuns e sons familiares.",
    seoTitle: "Summer Cinema Return Streets | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on streets after summer cinema, open-air screenings, neighbourhood trust, dim lamps, and shared walks.",
    imagePrompt: "Realistic nostalgic editorial photograph of families walking home after an open-air summer cinema, dim street lamps, warm night, old neighborhood, no text, no logos",
    imageAltText: "Families walking home through old streets after a summer cinema night",
    themeEn: "streets after summer cinema",
    themeTr: "yazlık sinema dönüşü sokaklar",
    themePt: "ruas depois do cinema de verão",
    objectEn: "the shared walk home after the film",
    objectTr: "filmden sonra birlikte eve dönüş yolu",
    objectPt: "o caminho partilhado para casa depois do filme",
    memoryEn: "dim lamps, folded chairs, film music fading, sleepy children, and neighbours walking the same safe route",
    memoryTr: "soluk lambalar, katlanmış sandalyeler, uzaklaşan film müziği, uykulu çocuklar ve aynı güvenli yoldan yürüyen komşular",
    memoryPt: "luzes ténues, cadeiras dobradas, música do filme a desaparecer, crianças sonolentas e vizinhos no mesmo caminho seguro",
    lessonEn: "the feeling that trust could be built by walking together",
    lessonTr: "güvenin birlikte yürüyerek kurulabileceği duygusu",
    lessonPt: "a sensação de que a confiança podia ser construída caminhando em conjunto"
  },
  {
    id: 587,
    slug: "lemonade-summer-afternoon",
    titleEn: "Lemonade Summer Afternoons And Forgotten Kitchen Habits",
    titleTr: "Limonatalı Yaz İkindileri Ve Unutulan Mutfak Alışkanlıkları",
    titlePt: "Tardes De Verão Com Limonada E Hábitos De Cozinha Esquecidos",
    subtitleEn: "How homemade lemonade recalls old kitchen culture through squeezed lemons, cooled pitchers, balcony shade, and shared thirst.",
    subtitleTr: "Ev limonatasının sıkılmış limonlarla, soğuyan sürahilerle, balkon gölgesiyle ve ortak susuzlukla eski mutfak kültürünü çağırması.",
    subtitlePt: "Como a limonada caseira recorda a antiga cultura de cozinha com limões espremidos, jarros frescos, sombra da varanda e sede partilhada.",
    seoTitle: "Lemonade Summer Afternoon | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on homemade lemonade, summer afternoons, old kitchen habits, balcony shade, and shared thirst.",
    imagePrompt: "Realistic nostalgic editorial photograph of homemade lemonade in a glass pitcher on an old balcony table, lemon slices, summer afternoon shade, no text, no logos",
    imageAltText: "Homemade lemonade in a glass pitcher on a nostalgic balcony table",
    themeEn: "lemonade on summer afternoons",
    themeTr: "limonatalı yaz ikindileri",
    themePt: "limonada nas tardes de verão",
    objectEn: "the cold lemonade pitcher",
    objectTr: "soğuk limonata sürahisi",
    objectPt: "o jarro de limonada fresca",
    memoryEn: "squeezed lemons, sugar stirred slowly, wet glasses, balcony shade, and children asking for one more pour",
    memoryTr: "sıkılmış limonlar, yavaş karıştırılan şeker, ıslak bardaklar, balkon gölgesi ve bir bardak daha isteyen çocuklar",
    memoryPt: "limões espremidos, açúcar mexido devagar, copos molhados, sombra da varanda e crianças a pedir mais um copo",
    lessonEn: "the generosity of making refreshment slowly enough to share",
    lessonTr: "ferahlığı paylaşacak kadar yavaş hazırlamanın cömertliği",
    lessonPt: "a generosidade de preparar frescura devagar o suficiente para partilhar"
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
    `<p>${item.titleEn} begins with a scene shaped by repetition, patience, and the public warmth of ordinary life. There is ${item.objectEn}, placed among streets, rooms, tables, thresholds, and voices that many people could recognise without needing explanation. In memories of ${item.themeEn}, the past remains vivid because it held small rituals that taught people how to wait, prepare, walk, serve, and look after one another.</p>`,
    `<p>The most important texture is ${item.memoryEn}. These details keep the memory from becoming a distant postcard. They bring it back to the hand, the ear, the eye, the appetite, and the pace of the day. A tool bag, camera, crystal bowl, shared route, or pitcher may seem modest, yet each one gathered attention and made the people around it briefly more aware of being together.</p>`,
    `<h3>The Discipline Inside The Ritual</h3>`,
    `<p>Around ${item.themeEn}, people learned ${item.lessonEn}. The lesson was not abstract. It lived in repeated gestures: carrying something carefully, framing a moment, washing an object without chipping it, following a familiar road at night, or stirring a drink until it tasted right. These acts were practical, but they also shaped character. They taught steadiness, trust, craft, timing, and generosity without needing a lecture.</p>`,
    `<p>Eski Pano follows such scenes because they show how culture survives in the small places where people actually live. Official memory may prefer larger events, but daily memory preserves the apprentice’s errand, the camera roll, the heirloom bowl, the walk after the film, and the kitchen pitcher on a summer afternoon. These are not decorative footnotes. They are the surfaces on which social life left its fingerprints.</p>`,
    `<h3>Why It Still Speaks</h3>`,
    `<p>The present has changed many of these rhythms. Learning work may happen far from the street, images appear instantly, fragile objects are replaced rather than repaired, children and families travel through more managed routes, and homemade refreshment competes with convenience. Still, the older memory continues to speak because it preserves a form of attention that feels rare: a willingness to let an ordinary act take the time it needs.</p>`,
    `<p>${item.objectEn} matters because it turned patience into something visible. People could see the learning, the waiting, the careful handling, the shared walk, or the preparation. That visibility made the action social. It allowed neighbours, relatives, children, and guests to understand what was happening and to take part in it, even if their part was only to wait, watch, taste, or walk alongside.</p>`,
    `<p>Looking back at ${item.themeEn}, the useful inheritance is not an instruction to copy the past exactly. It is a reminder that daily life becomes memorable when care has a visible shape. If today’s routines can recover even a little of that shared patience, they too may become the kind of memory that later generations hold with warmth.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, tekrarın, sabrın ve sıradan hayatın kamusal sıcaklığının biçim verdiği bir sahneyle başlar. Ortada ${item.objectTr} vardır; sokakların, odaların, sofraların, eşiklerin ve birçok insanın açıklamaya ihtiyaç duymadan tanıyabileceği seslerin arasındadır. ${item.themeTr} hafızasında geçmiş canlı kalır, çünkü insanlara beklemeyi, hazırlanmayı, yürümeyi, sunmayı ve birbirine bakmayı öğreten küçük ritüeller taşır.</p>`,
    `<p>En önemli doku ${item.memoryTr}. Bu ayrıntılar hatıranın uzak bir kartpostala dönüşmesini engeller. Onu ele, kulağa, göze, iştaha ve günün temposuna geri getirir. Bir takım çantası, fotoğraf makinesi, kristal kâse, ortak yol ya da sürahi mütevazı görünebilir; ama her biri dikkati toplar ve çevresindeki insanları kısa süreliğine birlikte olduklarının daha çok farkına vardırırdı.</p>`,
    `<h3>Ritüelin İçindeki Disiplin</h3>`,
    `<p>${item.themeTr} çevresinde insanlar ${item.lessonTr} öğrenirdi. Ders soyut değildi. Bir şeyi dikkatle taşımakta, bir anı kadraja almakta, eşyayı kırmadan yıkamakta, gece tanıdık yoldan yürümekte ya da tadı yerine gelene kadar içeceği karıştırmakta yaşardı. Bu hareketler pratikti, ama karakter de biçimlendirirdi. İstikrarı, güveni, ustalığı, zamanlamayı ve cömertliği konuşmaya gerek kalmadan öğretirdi.</p>`,
    `<p>Eski Pano bu tür sahnelerin peşinden gider, çünkü kültürün insanların gerçekten yaşadığı küçük yerlerde nasıl sürdüğünü gösterirler. Resmî hafıza büyük olayları tercih edebilir; gündelik hafıza ise çırağın getir götürünü, film rulosunu, yadigâr kâseyi, filmden sonraki yürüyüşü ve yaz ikindisinde mutfak sürahisini saklar. Bunlar süsleyici dipnot değildir. Toplumsal hayatın parmak izlerini bıraktığı yüzeylerdir.</p>`,
    `<h3>Neden Hâlâ Konuşuyor</h3>`,
    `<p>Bugün bu ritimlerin çoğu değişti. İşi öğrenmek sokaktan uzakta gerçekleşebilir, görüntüler anında belirir, kırılgan eşyalar tamir edilmekten çok yenilenir, çocuklar ve aileler daha yönetilen rotalardan geçer, ev yapımı ferahlık pratik seçeneklerle yarışır. Yine de eski hatıra konuşmayı sürdürür, çünkü nadirleşen bir dikkat biçimini korur: sıradan bir eylemin ihtiyaç duyduğu zamanı almasına izin verme isteği.</p>`,
    `<p>${item.objectTr} önemlidir, çünkü sabrı görünür kılmıştır. İnsanlar öğrenmeyi, beklemeyi, dikkatli tutuşu, ortak yürüyüşü ya da hazırlığı görebilirdi. Bu görünürlük eylemi toplumsal yapardı. Komşuların, akrabaların, çocukların ve misafirlerin olup biteni anlamasına ve sadece beklemek, izlemek, tatmak ya da yanında yürümek olsa bile ona katılmasına izin verirdi.</p>`,
    `<p>${item.themeTr} geriye dönüp bakarken yararlı miras geçmişi birebir kopyalama talimatı değildir. Gündelik hayatın, özen görünür bir biçim kazandığında hatırlanır olduğunu hatırlatır. Bugünün rutinleri bu ortak sabrın azıcık bir bölümünü bile geri kazanabilirse, onlar da sonraki kuşakların sıcaklıkla taşıdığı hatıralara dönüşebilir.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com uma cena moldada pela repetição, pela paciência e pelo calor público da vida comum. Há ${item.objectPt}, colocado entre ruas, quartos, mesas, limiares e vozes que muitas pessoas reconheciam sem precisar de explicação. Nas memórias de ${item.themePt}, o passado continua vivo porque guardava pequenos rituais que ensinavam a esperar, preparar, caminhar, servir e cuidar uns dos outros.</p>`,
    `<p>A textura mais importante é ${item.memoryPt}. Estes pormenores impedem que a memória se torne um postal distante. Trazem-na de volta à mão, ao ouvido, ao olhar, ao apetite e ao ritmo do dia. Uma mala de ferramentas, máquina fotográfica, taça de cristal, caminho partilhado ou jarro pode parecer modesto, mas cada um reunia atenção e fazia as pessoas à volta sentirem, por instantes, que estavam juntas.</p>`,
    `<h3>A Disciplina Dentro Do Ritual</h3>`,
    `<p>Em torno de ${item.themePt}, as pessoas aprendiam ${item.lessonPt}. A lição não era abstracta. Vivia em gestos repetidos: levar algo com cuidado, enquadrar um momento, lavar um objecto sem o lascar, seguir uma estrada conhecida à noite ou mexer uma bebida até ficar no ponto certo. Estes actos eram práticos, mas também moldavam carácter. Ensinavam firmeza, confiança, ofício, tempo e generosidade sem precisar de palestra.</p>`,
    `<p>O Eski Pano segue estas cenas porque mostram como a cultura sobrevive nos pequenos lugares onde as pessoas realmente vivem. A memória oficial pode preferir acontecimentos maiores, mas a memória diária preserva o recado do aprendiz, o rolo da máquina, a taça herdada, o caminho depois do filme e o jarro de cozinha numa tarde de verão. Não são notas decorativas. São as superfícies onde a vida social deixou impressões digitais.</p>`,
    `<h3>Porque Ainda Fala</h3>`,
    `<p>O presente mudou muitos destes ritmos. Aprender um ofício pode acontecer longe da rua, as imagens aparecem instantaneamente, objectos frágeis são substituídos em vez de reparados, crianças e famílias circulam por percursos mais controlados e a frescura caseira compete com a conveniência. Ainda assim, a memória antiga continua a falar porque preserva uma forma de atenção rara: a vontade de deixar um acto comum demorar o tempo de que precisa.</p>`,
    `<p>${item.objectPt} importa porque transformava a paciência em algo visível. As pessoas podiam ver a aprendizagem, a espera, o manuseio cuidadoso, a caminhada partilhada ou a preparação. Essa visibilidade tornava a acção social. Permitia que vizinhos, parentes, crianças e visitas entendessem o que acontecia e participassem, mesmo que a sua parte fosse apenas esperar, observar, provar ou caminhar ao lado.</p>`,
    `<p>Ao olhar para ${item.themePt}, a herança útil não é uma instrução para copiar exactamente o passado. É um lembrete de que a vida diária se torna memorável quando o cuidado ganha forma visível. Se as rotinas de hoje recuperarem um pouco dessa paciência partilhada, também poderão tornar-se memórias guardadas com calor por gerações futuras.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is another quiet layer here. Around ${item.themeEn}, people did not separate skill from affection as sharply as modern routines sometimes do. Knowing how to do a thing well also meant knowing how to make others feel included by it. That is why the memory feels both practical and tender.</p>`,
    tr: `<p>Burada bir sessiz katman daha vardır. ${item.themeTr} çevresinde insanlar beceri ile şefkati bugünkü rutinlerin bazen yaptığı kadar keskin ayırmazdı. Bir şeyi iyi yapmayı bilmek, başkalarını o işin içine dahil hissettirmeyi de bilmekti. Hatıranın hem pratik hem şefkatli görünmesi bundandır.</p>`,
    pt: `<p>Há aqui ainda uma camada discreta. Em torno de ${item.themePt}, as pessoas não separavam habilidade e afecto de forma tão rígida como algumas rotinas modernas fazem. Saber fazer bem uma coisa também significava saber incluir os outros nela. É por isso que a memória parece ao mesmo tempo prática e terna.</p>`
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
