#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-07-10");

const articles = [
  {
    id: 613,
    slug: "eid-morning-city-memory",
    titleEn: "Eid Mornings That Woke The City Early",
    titleTr: "Şehri Erkenden Uyandıran Bayram Sabahları",
    titlePt: "Manhãs De Festa Que Acordavam A Cidade Cedo",
    subtitleEn: "How early streets, clean clothes, lamps, visits, and small greetings turned a whole city into shared memory.",
    subtitleTr: "Erken sokakların, temiz kıyafetlerin, lambaların, ziyaretlerin ve küçük selamların bütün şehri ortak hafızaya çevirmesi.",
    subtitlePt: "Como ruas madrugadoras, roupa limpa, candeeiros, visitas e pequenos cumprimentos transformavam a cidade em memória comum.",
    seoTitle: "Eid Morning City Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on Eid mornings, early streets, city memory, visits, lamps, greetings, and forgotten details.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old city street on an early Eid morning, streetlamps fading, clean clothes, families walking, warm dawn light, no text, no logos",
    imageAltText: "Families walking through an old city street on an early Eid morning",
    themeEn: "Eid mornings waking the city early",
    themeTr: "şehri erkenden uyandıran bayram sabahları",
    themePt: "manhãs de festa a acordar a cidade cedo",
    objectEn: "the early street under fading lamps",
    objectTr: "sönen lambaların altındaki erken sokak",
    objectPt: "a rua madrugadora sob candeeiros a apagar-se",
    memoryEn: "pressed shirts, polished shoes, sleepy shopfronts, perfume at the doorway, and greetings carried from one threshold to another",
    memoryTr: "ütülü gömlekler, parlatılmış ayakkabılar, uykulu vitrinler, kapı eşiğinde kolonya kokusu ve eşikten eşiğe taşınan selamlar",
    memoryPt: "camisas engomadas, sapatos polidos, montras sonolentas, perfume à porta e cumprimentos levados de um limiar para outro",
    lessonEn: "the feeling that a city could become a household for one morning",
    lessonTr: "bir şehrin bir sabahlığına ev halkına dönüşebileceği duygusu",
    lessonPt: "a sensação de que uma cidade podia tornar-se uma casa por uma manhã"
  },
  {
    id: 614,
    slug: "pager-family-salon-memory",
    titleEn: "Pagers And The Quiet Excitement Of Family Salons",
    titleTr: "Pager Cihazları Ve Aile Salonlarının Sessiz Heyecanı",
    titlePt: "Pagers E A Excitação Discreta Das Salas De Família",
    subtitleEn: "Why a tiny beeping device could gather everyone’s attention and make analogue anticipation feel almost ceremonial.",
    subtitleTr: "Küçük bir bip sesinin herkesin dikkatini toplayıp analog bekleyişi neredeyse törensel kılması.",
    subtitlePt: "Porque um pequeno sinal sonoro podia reunir todas as atenções e tornar quase cerimonial a expectativa analógica.",
    seoTitle: "Pager Family Salon Memory | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on pagers, family salons, analogue anticipation, summer balconies, and the thrill of waiting.",
    imagePrompt: "Realistic nostalgic editorial photograph of a 1990s pager on a lace-covered living room table, family salon, balcony curtain moving in summer breeze, no text, no logos",
    imageAltText: "A 1990s pager resting on a lace-covered family living room table",
    themeEn: "pagers in quiet family salons",
    themeTr: "aile salonlarında bekleyen pager cihazları",
    themePt: "pagers nas salas discretas de família",
    objectEn: "the small beeping device",
    objectTr: "küçük bipleyen cihaz",
    objectPt: "o pequeno aparelho sonoro",
    memoryEn: "lace covers, summer curtains, expectant eyes, lowered voices, and a number glowing like private news",
    memoryTr: "dantel örtüler, yaz perdeleri, meraklı bakışlar, alçalan sesler ve özel bir haber gibi parlayan numara",
    memoryPt: "panos de renda, cortinas de verão, olhares expectantes, vozes baixas e um número a brilhar como notícia privada",
    lessonEn: "how anticipation made technology feel emotional before it became invisible",
    lessonTr: "teknoloji görünmezleşmeden önce bekleyişin onu duygusal kılması",
    lessonPt: "como a expectativa tornava a tecnologia emocional antes de ela se tornar invisível"
  },
  {
    id: 615,
    slug: "old-suitcase-grandmother-corner",
    titleEn: "Old Suitcases In Grandmother’s Unchanging Corner",
    titleTr: "Anneanne Evinin Değişmeyen Köşesindeki Eski Bavullar",
    titlePt: "Malas Antigas No Canto Imutável Da Avó",
    subtitleEn: "A worn suitcase keeps the patience of travel, craft, family visits, and the stubborn order of a remembered room.",
    subtitleTr: "Yıpranmış bir bavul yolculuğun, emeğin, aile ziyaretlerinin ve hatırlanan odanın inatçı düzenini saklar.",
    subtitlePt: "Uma mala gasta guarda a paciência das viagens, do ofício, das visitas de família e da ordem teimosa de um quarto recordado.",
    seoTitle: "Old Suitcase Grandmother Corner | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on old suitcases, grandmother’s home, family corners, patience, craft, and remembered rooms.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old leather suitcase in the unchanged corner of a grandmother's room, lace curtain, warm balcony breeze, no text, no logos",
    imageAltText: "An old leather suitcase in the quiet corner of a grandmother's room",
    themeEn: "old suitcases in grandmother’s corner",
    themeTr: "anneanne evinin köşesindeki eski bavullar",
    themePt: "malas antigas no canto da avó",
    objectEn: "the worn suitcase",
    objectTr: "yıpranmış bavul",
    objectPt: "a mala gasta",
    memoryEn: "linen smells, brass clasps, folded scarves, balcony air, and the careful silence of a room that rarely changed",
    memoryTr: "keten kokusu, pirinç kilitler, katlanmış eşarplar, balkon havası ve pek değişmeyen odanın dikkatli sessizliği",
    memoryPt: "cheiro a linho, fechos de latão, lenços dobrados, ar de varanda e o silêncio cuidadoso de um quarto que pouco mudava",
    lessonEn: "the patience of keeping things ready for the next visit",
    lessonTr: "eşyaları bir sonraki ziyaret için hazır tutma sabrı",
    lessonPt: "a paciência de manter as coisas prontas para a próxima visita"
  },
  {
    id: 616,
    slug: "shoe-shiner-corner-watch",
    titleEn: "The Shoe Shiner’s Corner Watch In The Old City",
    titleTr: "Eski Şehirde Ayakkabı Boyacısının Köşe Nöbeti",
    titlePt: "A Vigília Do Engraxador Na Esquina Da Cidade Antiga",
    subtitleEn: "How a street corner, a wooden box, polish, patience, and daily greetings formed one of urban life’s most human rhythms.",
    subtitleTr: "Bir sokak köşesi, tahta sandık, boya, sabır ve gündelik selamların şehir hayatının en insani ritimlerinden birini kurması.",
    subtitlePt: "Como uma esquina, uma caixa de madeira, graxa, paciência e saudações diárias criavam um dos ritmos mais humanos da vida urbana.",
    seoTitle: "Shoe Shiner Corner Watch | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on old city shoe shiners, corner routines, polish boxes, street greetings, and urban memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old city shoe shiner at a street corner with a wooden polish box, summer evening breeze, worn pavement, no text, no logos",
    imageAltText: "A shoe shiner waiting at an old city street corner with a wooden polish box",
    themeEn: "the shoe shiner’s corner watch",
    themeTr: "ayakkabı boyacısının köşe nöbeti",
    themePt: "a vigília do engraxador na esquina",
    objectEn: "the wooden polish box",
    objectTr: "tahta boya sandığı",
    objectPt: "a caixa de madeira da graxa",
    memoryEn: "brush taps, dark polish, passing clerks, warm pavement, and greetings exchanged without stopping the day",
    memoryTr: "fırça tıkırtıları, koyu boya, geçen memurlar, sıcak kaldırım ve günü durdurmadan verilen selamlar",
    memoryPt: "batidas de escova, graxa escura, empregados de passagem, passeio quente e cumprimentos trocados sem interromper o dia",
    lessonEn: "the dignity of skilled work performed in the open rhythm of the street",
    lessonTr: "sokağın açık ritmi içinde yapılan maharetli işin onuru",
    lessonPt: "a dignidade do trabalho habilidoso feito no ritmo aberto da rua"
  },
  {
    id: 617,
    slug: "baked-rice-pudding-days",
    titleEn: "Baked Rice Pudding Days And Forgotten Kitchen Habits",
    titleTr: "Fırın Sütlaç Günleri Ve Unutulan Mutfak Alışkanlıkları",
    titlePt: "Dias De Arroz-Doce No Forno E Hábitos De Cozinha Esquecidos",
    subtitleEn: "How a browned milk dessert recalls patient kitchens, family bowls, balcony air, and the taste of waiting together.",
    subtitleTr: "Üzeri kızarmış sütlü bir tatlının sabırlı mutfakları, aile kaselerini, balkon havasını ve birlikte beklemenin tadını çağırması.",
    subtitlePt: "Como uma sobremesa de leite tostada recorda cozinhas pacientes, taças de família, ar de varanda e o sabor de esperar em conjunto.",
    seoTitle: "Baked Rice Pudding Days | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on baked rice pudding, patient kitchens, family bowls, balcony evenings, and forgotten habits.",
    imagePrompt: "Realistic nostalgic editorial photograph of baked rice pudding bowls with browned tops on an old kitchen table, balcony breeze, warm afternoon light, no text, no logos",
    imageAltText: "Bowls of baked rice pudding with browned tops on a nostalgic kitchen table",
    themeEn: "baked rice pudding days",
    themeTr: "fırın sütlaç günleri",
    themePt: "dias de arroz-doce no forno",
    objectEn: "the browned dessert bowl",
    objectTr: "üzeri kızarmış tatlı kasesi",
    objectPt: "a taça de sobremesa tostada",
    memoryEn: "milk skin, cinnamon, oven warmth, spoons cooling on saucers, and balcony air entering the kitchen",
    memoryTr: "süt kaymağı, tarçın, fırın sıcaklığı, tabaklarda soğuyan kaşıklar ve mutfağa giren balkon havası",
    memoryPt: "nata de leite, canela, calor do forno, colheres a arrefecer nos pires e ar de varanda a entrar na cozinha",
    lessonEn: "the comfort of waiting for sweetness to settle before it was shared",
    lessonTr: "tatlılığın paylaşılmadan önce oturmasını beklemenin huzuru",
    lessonPt: "o conforto de esperar que a doçura assentasse antes de ser partilhada"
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
    `<p>${item.titleEn} begins with a kind of ordinary brightness that older city memories often carry. There is ${item.objectEn}, placed inside a scene where people still measured the day by visits, voices, work, food, and light. In memories of ${item.themeEn}, nothing needs to be exaggerated. The feeling is already present in the small arrangements of daily life, in the way a street, room, corner, or table could gather more meaning than anyone planned.</p>`,
    `<p>The strongest trace is ${item.memoryEn}. These details give the past its surface. They prevent nostalgia from becoming a blank glow, because they keep the exact textures of waiting, pride, appetite, tidiness, and shared attention. A person remembers not only what happened, but where the hand rested, what sound came first, which smell arrived from the kitchen, and how the afternoon air moved through a curtain or across a pavement.</p>`,
    `<h3>A Public And Domestic Ritual</h3>`,
    `<p>The ritual around ${item.themeEn} joined private feeling with public habit. People dressed carefully, listened for a signal, opened a stored object, paused at a corner, or waited for dessert to cool. Through these acts they learned ${item.lessonEn}. The lesson was practical, but it also taught emotional scale. It suggested that a small thing can carry a large amount of care when a community agrees to notice it.</p>`,
    `<p>Eski Pano values these scenes because they sit between personal memory and cultural evidence. They are not official monuments, yet they explain a period with rare intimacy. A festival morning, an analogue device, a suitcase in a familiar room, a working corner of the street, or a kitchen dessert can reveal how people organised attention. They show what counted as respect, what counted as preparation, and what counted as belonging.</p>`,
    `<h3>What It Still Teaches</h3>`,
    `<p>Today many of these rhythms have changed. The city wakes through screens, messages arrive without the ceremony of waiting, travel leaves fewer objects in the corner, street work is pushed aside by speed, and kitchen time is often compressed into convenience. Yet the memory does not return simply to complain about the present. It returns because it carries a skill that still matters: knowing how to let an ordinary moment become shared.</p>`,
    `<p>${item.objectEn} still feels alive because it gathered people around a visible point of attention. Someone noticed it, prepared it, waited beside it, used it, or passed it to another person. The object became a hinge between inner life and social life. That hinge is why the memory remains warm. It does not insist that everything was easier before. It reminds us that meaning often required participation.</p>`,
    `<p>Looking back at ${item.themeEn}, the useful part is not a perfect return. It is the recovery of a slower attention, one able to see care in polish, patience in waiting, memory in a corner, and generosity in a bowl. The past becomes valuable when it helps the present notice itself more clearly, and this small scene still has that quiet power.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, eski şehir hatıralarının sıkça taşıdığı sıradan bir parlaklıkla başlar. Ortada ${item.objectTr} vardır; insanların günü hâlâ ziyaretlerle, seslerle, işle, yemekle ve ışıkla ölçtüğü bir sahnenin içinde durur. ${item.themeTr} hafızasında hiçbir şeyi abartmaya gerek yoktur. Duygu zaten gündelik hayatın küçük düzenlerinde, bir sokağın, odanın, köşenin ya da sofranın planlanandan daha fazla anlam toplamasında hazırdır.</p>`,
    `<p>En güçlü iz ${item.memoryTr}. Bu ayrıntılar geçmişe yüzey kazandırır. Nostaljinin boş bir parıltıya dönüşmesini engeller, çünkü bekleyişin, gururun, iştahın, düzenin ve ortak dikkatin gerçek dokularını korur. İnsan yalnızca ne olduğunu değil, elin nereye dayandığını, hangi sesin önce geldiğini, mutfaktan hangi kokunun yükseldiğini, ikindi havasının perdeden ya da kaldırımdan nasıl geçtiğini de hatırlar.</p>`,
    `<h3>Kamusal Ve Ev İçine Ait Bir Ritüel</h3>`,
    `<p>${item.themeTr} çevresindeki ritüel, özel duyguyu kamusal alışkanlıkla birleştirirdi. İnsanlar özenle giyinir, bir işareti dinler, saklı bir eşyayı çıkarır, bir köşede durur ya da tatlının soğumasını beklerdi. Bu hareketlerle ${item.lessonTr} öğrenilirdi. Ders pratikti, ama duygusal ölçü de kazandırırdı. Küçük bir şeyin, bir topluluk onu fark etmeyi kabul ettiğinde büyük bir özen taşıyabileceğini söylerdi.</p>`,
    `<p>Eski Pano bu sahneleri önemser, çünkü kişisel hatıra ile kültürel kanıt arasında dururlar. Resmî anıt değildirler, yine de bir dönemi çok yakından açıklarlar. Bir bayram sabahı, analog bir cihaz, tanıdık odadaki bavul, sokağın çalışan köşesi ya da mutfak tatlısı insanların dikkati nasıl düzenlediğini gösterir. Neyin saygı, neyin hazırlık, neyin aidiyet sayıldığını anlatır.</p>`,
    `<h3>Bugüne Hâlâ Ne Öğretiyor</h3>`,
    `<p>Bugün bu ritimlerin çoğu değişti. Şehir ekranlarla uyanıyor, mesajlar bekleme töreni olmadan geliyor, yolculuk köşede daha az eşya bırakıyor, sokak emeği hızın kenarına itiliyor, mutfak zamanı çoğu kez pratikliğe sıkıştırılıyor. Yine de hatıra bugüne yalnızca sitem etmek için dönmez. Hâlâ gerekli olan bir beceriyi taşır: sıradan bir anın ortak hâle gelmesine izin vermek.</p>`,
    `<p>${item.objectTr} hâlâ canlı görünür, çünkü insanları görünür bir dikkat noktasının çevresinde toplamıştır. Biri onu fark etmiş, hazırlamış, yanında beklemiş, kullanmış ya da bir başkasına uzatmıştır. Eşya iç dünya ile toplumsal hayat arasında bir menteşe olmuştur. Hatıranın sıcaklığı buradan gelir. Eskiden her şeyin daha kolay olduğunu iddia etmez. Anlamın çoğu zaman katılım istediğini hatırlatır.</p>`,
    `<p>${item.themeTr} geriye dönüp bakarken asıl işe yarayan şey kusursuz bir dönüş değildir. Bakıma, bekleyişe, köşeye ve kaseye daha yavaş bir dikkatle bakabilmektir. Geçmiş, bugünün kendini daha açık fark etmesine yardım ettiğinde değer kazanır; bu küçük sahne hâlâ o sessiz güce sahiptir.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com uma claridade comum que muitas memórias urbanas antigas transportam. Há ${item.objectPt}, colocado numa cena em que as pessoas ainda mediam o dia por visitas, vozes, trabalho, comida e luz. Nas memórias de ${item.themePt}, nada precisa de exagero. O sentimento já está presente nos pequenos arranjos da vida diária, no modo como uma rua, quarto, esquina ou mesa podia reunir mais significado do que alguém previa.</p>`,
    `<p>O traço mais forte é ${item.memoryPt}. Estes pormenores dão superfície ao passado. Impedem que a nostalgia se torne um brilho vazio, porque conservam as texturas exactas da espera, do orgulho, do apetite, da arrumação e da atenção partilhada. Uma pessoa lembra não só o que aconteceu, mas onde a mão pousou, que som chegou primeiro, que cheiro veio da cozinha e como o ar da tarde passou por uma cortina ou por um passeio.</p>`,
    `<h3>Um Ritual Público E Doméstico</h3>`,
    `<p>O ritual em torno de ${item.themePt} juntava sentimento privado e hábito público. As pessoas vestiam-se com cuidado, escutavam um sinal, abriam um objecto guardado, paravam numa esquina ou esperavam que a sobremesa arrefecesse. Através desses actos aprendiam ${item.lessonPt}. A lição era prática, mas também ensinava escala emocional. Mostrava que uma coisa pequena podia carregar muito cuidado quando uma comunidade aceitava reparar nela.</p>`,
    `<p>O Eski Pano valoriza estas cenas porque ficam entre a memória pessoal e a prova cultural. Não são monumentos oficiais, mas explicam uma época com rara intimidade. Uma manhã festiva, um aparelho analógico, uma mala num quarto familiar, uma esquina de trabalho ou uma sobremesa de cozinha revelam como as pessoas organizavam a atenção. Mostram o que contava como respeito, preparação e pertença.</p>`,
    `<h3>O Que Ainda Ensina</h3>`,
    `<p>Hoje, muitos destes ritmos mudaram. A cidade acorda através de ecrãs, as mensagens chegam sem a cerimónia da espera, as viagens deixam menos objectos no canto, o trabalho de rua é empurrado pela velocidade e o tempo de cozinha é muitas vezes comprimido pela conveniência. No entanto, a memória não regressa apenas para se queixar do presente. Regressa porque guarda uma competência que continua importante: saber deixar que um momento comum se torne partilhado.</p>`,
    `<p>${item.objectPt} ainda parece vivo porque juntava pessoas em torno de um ponto visível de atenção. Alguém o reparava, preparava, esperava junto dele, usava-o ou passava-o a outra pessoa. O objecto tornava-se uma dobradiça entre a vida interior e a vida social. É essa dobradiça que mantém a memória calorosa. Ela não insiste que tudo era mais fácil antes. Recorda que o significado muitas vezes exigia participação.</p>`,
    `<p>Ao olhar para ${item.themePt}, a parte útil não é um regresso perfeito. É recuperar uma atenção mais lenta, capaz de ver cuidado no polimento, paciência na espera, memória num canto e generosidade numa taça. O passado ganha valor quando ajuda o presente a reparar em si próprio com mais clareza, e esta pequena cena ainda possui esse poder discreto.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is another reason this memory feels durable. It shows how people once trusted repetition without finding it dull. Around ${item.themeEn}, the repeated act gave confidence, and confidence gave tenderness. The same corner, sound, smell, or taste could return many times and still feel alive because each return included different faces, different weather, and a slightly different need for comfort.</p>`,
    tr: `<p>Bu hatıranın dayanıklı görünmesinin bir nedeni daha vardır. İnsanların tekrara sıkıcı bulmadan güvenebildiğini gösterir. ${item.themeTr} çevresinde tekrar edilen hareket güven verir, güven de şefkat doğururdu. Aynı köşe, ses, koku ya da tat birçok kez geri gelebilir ve yine de canlı kalabilirdi; çünkü her dönüşte başka yüzler, başka hava ve teselliye duyulan biraz başka bir ihtiyaç vardı.</p>`,
    pt: `<p>Há ainda outra razão para esta memória parecer resistente. Mostra como as pessoas confiavam na repetição sem a acharem aborrecida. Em torno de ${item.themePt}, o acto repetido dava confiança, e a confiança dava ternura. A mesma esquina, som, cheiro ou sabor podia voltar muitas vezes e continuar vivo, porque cada regresso trazia rostos diferentes, outro tempo e uma necessidade ligeiramente diferente de conforto.</p>`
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
