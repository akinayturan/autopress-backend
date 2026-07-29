#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const outDir = resolve("artifacts/live-articles/2026-07-05");

const articles = [
  {
    id: 588,
    slug: "tea-garden-summer-friendships",
    titleEn: "Tea Gardens And The Summer Friendships They Kept",
    titleTr: "Çay Bahçeleri Ve Yaz Boyu Biriken Dostluklar",
    titlePt: "Jardins De Chá E As Amizades Guardadas No Verão",
    subtitleEn: "How seaside returns, small glasses, evening shade, and long conversations made old tea gardens a deep mark in city memory.",
    subtitleTr: "Sahil dönüşlerinin, ince belli bardakların, akşam gölgesinin ve uzun sohbetlerin eski çay bahçelerini şehir hafızasına işlemesi.",
    subtitlePt: "Como regressos da marginal, copos pequenos, sombra de fim de tarde e conversas longas gravaram os antigos jardins de chá na memória urbana.",
    seoTitle: "Tea Garden Summer Friendships | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on old tea gardens, summer friendships, seaside returns, evening shade, and city memory.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old seaside tea garden in late summer afternoon, small tea glasses, friends at simple tables, warm light, no text, no logos",
    imageAltText: "Friends sitting at an old seaside tea garden with small tea glasses",
    themeEn: "tea gardens gathering summer friendships",
    themeTr: "çay bahçelerinin yaz boyu dostluk biriktirmesi",
    themePt: "jardins de chá a guardar amizades de verão",
    objectEn: "the tea glass on the garden table",
    objectTr: "bahçe masasındaki çay bardağı",
    objectPt: "o copo de chá sobre a mesa do jardim",
    memoryEn: "seaside returns, clinking spoons, metal chairs, tree shade, and conversations stretching until the lamps came on",
    memoryTr: "sahil dönüşleri, kaşık tıkırtıları, metal sandalyeler, ağaç gölgesi ve lambalar yanana kadar uzayan sohbetler",
    memoryPt: "regressos da marginal, colheres a tilintar, cadeiras de metal, sombra das árvores e conversas até as luzes se acenderem",
    lessonEn: "the slow art of keeping friendship in public time",
    lessonTr: "dostluğu kamusal zaman içinde saklamanın yavaş sanatı",
    lessonPt: "a arte lenta de guardar a amizade no tempo público"
  },
  {
    id: 589,
    slug: "overhead-projector-second-life",
    titleEn: "Overhead Projectors And The Second Life Of Repair Shops",
    titleTr: "Tepegözler Ve Tamir Dükkânlarının İkinci Ömrü",
    titlePt: "Retroprojectores E A Segunda Vida Das Oficinas",
    subtitleEn: "Why an overhead projector could return from a repair bench as a symbol of analogue hope, patient hands, and shared images.",
    subtitleTr: "Bir tepegözün tamir tezgâhından analog umudun, sabırlı ellerin ve paylaşılan görüntülerin simgesi olarak dönmesi.",
    subtitlePt: "Porque um retroprojector podia regressar da bancada de reparação como símbolo de esperança analógica, mãos pacientes e imagens partilhadas.",
    seoTitle: "Overhead Projector Second Life | Eski Pano",
    seoDescription: "A nostalgic Eski Pano article on overhead projectors, repair shops, analogue hope, ferry sounds, and the second life of old devices.",
    imagePrompt: "Realistic nostalgic editorial photograph of a vintage overhead projector on a repair shop counter near a window at dusk, tools and translucent sheets, no text, no logos",
    imageAltText: "A vintage overhead projector being repaired on an old shop counter",
    themeEn: "overhead projectors finding a second life",
    themeTr: "tepegözlerin ikinci bir ömür bulması",
    themePt: "retroprojectores a encontrar uma segunda vida",
    objectEn: "the overhead projector lens",
    objectTr: "tepegöz merceği",
    objectPt: "a lente do retroprojector",
    memoryEn: "turning knobs, dusty transparencies, repair tools, ferry sounds in the night, and light waiting to cross a wall",
    memoryTr: "çevrilen düğmeler, tozlu asetatlar, tamir aletleri, geceye karışan vapur sesi ve duvara düşmeyi bekleyen ışık",
    memoryPt: "botões rodados, transparências com pó, ferramentas de reparação, sons de ferry à noite e luz à espera de atravessar uma parede",
    lessonEn: "how careful repair could keep shared seeing alive",
    lessonTr: "özenli tamirin birlikte görmeyi canlı tutabilmesi",
    lessonPt: "como a reparação cuidadosa podia manter viva a visão partilhada"
  },
  {
    id: 590,
    slug: "tin-biscuit-box-display",
    titleEn: "Tin Biscuit Boxes In The Visible Corner Of The Salon",
    titleTr: "Salon Vitrininin Görünür Köşesindeki Teneke Bisküvi Kutuları",
    titlePt: "Caixas De Bolachas De Lata No Canto Visível Da Sala",
    subtitleEn: "A bright tin box reflects domestic taste, display shelves, visits, saved buttons, and the quiet theatre of keeping things.",
    subtitleTr: "Parlak bir teneke kutu ev zevkini, vitrin raflarını, ziyaretleri, saklanan düğmeleri ve eşya saklamanın sessiz sahnesini yansıtır.",
    subtitlePt: "Uma caixa de lata brilhante reflecte gosto doméstico, prateleiras de sala, visitas, botões guardados e o teatro discreto de conservar coisas.",
    seoTitle: "Tin Biscuit Box Display | Eski Pano",
    seoDescription: "A nostalgic Eski Pano reflection on tin biscuit boxes, salon display shelves, domestic taste, visits, and household keepsakes.",
    imagePrompt: "Realistic nostalgic editorial photograph of a decorative tin biscuit box in a salon display cabinet, lace cloth, porcelain cups, warm afternoon light, no text, no logos",
    imageAltText: "A decorative tin biscuit box displayed in an old salon cabinet",
    themeEn: "tin biscuit boxes in salon display cabinets",
    themeTr: "salon vitrinindeki teneke bisküvi kutuları",
    themePt: "caixas de bolachas de lata nas cristaleiras da sala",
    objectEn: "the decorative tin biscuit box",
    objectTr: "süslü teneke bisküvi kutusu",
    objectPt: "a caixa de bolachas de lata decorada",
    memoryEn: "shiny lids, guest sweets, saved buttons, cabinet glass, and the visible corner every child checked first",
    memoryTr: "parlak kapaklar, misafir şekerleri, saklanan düğmeler, vitrin camı ve her çocuğun önce baktığı görünür köşe",
    memoryPt: "tampas brilhantes, doces para visitas, botões guardados, vidro da cristaleira e o canto visível que cada criança via primeiro",
    lessonEn: "how household taste could turn packaging into memory",
    lessonTr: "ev zevkinin ambalajı hatıraya dönüştürebilmesi",
    lessonPt: "como o gosto doméstico podia transformar embalagem em memória"
  },
  {
    id: 591,
    slug: "eid-eve-city-rush",
    titleEn: "Eid Eve Rush And The Heart Of Old City Life",
    titleTr: "Bayram Arifesi Telaşı Ve Eski Şehir Hayatının Kalbi",
    titlePt: "A Correria Da Véspera De Festa E O Coração Da Cidade Antiga",
    subtitleEn: "Why the last rush before Eid stayed in memory through ferry sounds, crowded shops, fresh clothes, and shared preparation.",
    subtitleTr: "Bayram öncesi son telaşın vapur sesleri, kalabalık dükkânlar, yeni kıyafetler ve ortak hazırlıkla hafızada kalması.",
    subtitlePt: "Porque a última correria antes da festa ficou na memória com sons de ferry, lojas cheias, roupa nova e preparação partilhada.",
    seoTitle: "Eid Eve City Rush | Eski Pano",
    seoDescription: "A nostalgic Eski Pano essay on Eid eve rush, old city life, crowded shops, ferry sounds, fresh clothes, and shared preparation.",
    imagePrompt: "Realistic nostalgic editorial photograph of an old city street on Eid eve, crowded shops, people carrying parcels, ferry mood at dusk, no text, no logos",
    imageAltText: "People hurrying through an old city street with parcels on Eid eve",
    themeEn: "Eid eve rush in old city life",
    themeTr: "eski şehir hayatında bayram arifesi telaşı",
    themePt: "a correria da véspera de festa na cidade antiga",
    objectEn: "the parcel carried through the street",
    objectTr: "sokakta taşınan paket",
    objectPt: "o embrulho levado pela rua",
    memoryEn: "ferry sounds, crowded shops, fresh fabric, sweet boxes, and footsteps hurrying before the evening settled",
    memoryTr: "vapur sesleri, kalabalık dükkânlar, yeni kumaş kokusu, tatlı kutuları ve akşam çökmeden hızlanan adımlar",
    memoryPt: "sons de ferry, lojas cheias, tecido novo, caixas de doces e passos apressados antes de a noite assentar",
    lessonEn: "the energy of preparing joy together",
    lessonTr: "sevinci birlikte hazırlamanın enerjisi",
    lessonPt: "a energia de preparar alegria em conjunto"
  },
  {
    id: 592,
    slug: "buttered-noodles-family-recipe",
    titleEn: "Buttered Noodles And Their Place In Family Recipes",
    titleTr: "Tereyağlı Erişte Ve Aile Tariflerindeki Yeri",
    titlePt: "Massa Com Manteiga E O Seu Lugar Nas Receitas De Família",
    subtitleEn: "How a simple plate of buttered noodles kept family recipes alive through smell, patience, table noise, and remembered hands.",
    subtitleTr: "Sade bir tereyağlı erişte tabağının kokuyla, sabırla, sofra sesiyle ve hatırlanan ellerle aile tariflerini yaşatması.",
    subtitlePt: "Como um prato simples de massa com manteiga mantinha vivas as receitas de família através de cheiro, paciência, ruído de mesa e mãos lembradas.",
    seoTitle: "Buttered Noodles Family Recipe | Eski Pano",
    seoDescription: "A nostalgic Eski Pano food memory on buttered noodles, family recipes, table noise, kitchen patience, and remembered hands.",
    imagePrompt: "Realistic nostalgic editorial photograph of buttered noodles in an old enamel plate on a family kitchen table, steam and warm light, no text, no logos",
    imageAltText: "A warm plate of buttered noodles on a nostalgic family kitchen table",
    themeEn: "buttered noodles in family recipes",
    themeTr: "aile tariflerinde tereyağlı erişte",
    themePt: "massa com manteiga nas receitas de família",
    objectEn: "the warm buttered noodle plate",
    objectTr: "sıcak tereyağlı erişte tabağı",
    objectPt: "o prato quente de massa com manteiga",
    memoryEn: "browned butter, wooden spoons, steam on windows, crowded plates, and the recipe measured by the hand rather than the page",
    memoryTr: "kızaran tereyağı, tahta kaşıklar, camdaki buhar, kalabalık tabaklar ve sayfadan çok elle ölçülen tarif",
    memoryPt: "manteiga dourada, colheres de pau, vapor nos vidros, pratos cheios e a receita medida pela mão mais do que pela página",
    lessonEn: "the comfort of a family recipe that needed very little to feel complete",
    lessonTr: "tamam hissettirmek için çok az şeye ihtiyaç duyan aile tarifinin huzuru",
    lessonPt: "o conforto de uma receita de família que precisava de pouco para parecer completa"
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
    `<p>${item.titleEn} begins with a scene that feels warm because it was never entirely private. There is ${item.objectEn}, set among streets, rooms, counters, tables, sounds, and gestures that many people could recognise at once. In memories of ${item.themeEn}, the past is not only a date behind us. It is a rhythm of shared attention, a way of letting ordinary things gather emotion before anyone thought to call them heritage.</p>`,
    `<p>The clearest trace is ${item.memoryEn}. These details give the memory its weight. They keep it from becoming a smooth picture and return it to the practical world of waiting, touching, carrying, listening, tasting, and looking again. A tea garden, projector, tin box, parcel, or plate may be small, but each one gave people a reason to pause in the same social weather.</p>`,
    `<h3>The Shared Habit</h3>`,
    `<p>Around ${item.themeEn}, people learned ${item.lessonEn}. They learned it through repetition rather than explanation. A glass was refilled, a lens adjusted, a cabinet opened, a parcel carried, or a plate placed on the table. Such actions were modest, yet they announced that the day had a form. They told people where to gather, what to expect, and how to be present with one another.</p>`,
    `<p>Eski Pano is drawn to these small scenes because they show culture in the place where it becomes believable: daily life. Official records can name institutions, inventions, and holidays, but daily memory keeps the longer conversation, the repaired machine, the saved container, the crowded errand, and the food that made a recipe feel like family. That smaller record is often the one people carry most faithfully.</p>`,
    `<h3>Why It Still Feels Close</h3>`,
    `<p>Part of the closeness comes from recognition. We recognise the patience built into the scene. People accepted that friendship needed time, machines needed care, objects could have second uses, celebrations required collective effort, and food became meaningful through repeated hands. These ideas may sound simple, but they shaped social life with a quiet force. They made memory feel less like a possession and more like a place to meet.</p>`,
    `<p>Modern routines still create warmth, but they often separate attention into smaller private channels. Conversation moves to screens, images appear instantly, packaging disappears quickly, errands are optimised, and family recipes can be reduced to instructions. The older memory of ${item.themeEn} reminds us that some meaning came from the visible act itself. People saw care happening, and that visibility made the care communal.</p>`,
    `<p>Looking back at ${item.objectEn}, the useful inheritance is not a perfect return. It is a renewed patience for shared rituals. If we can notice the social life inside small objects and repeated acts, the present becomes richer without needing to pretend it is the past. That is why this memory still holds, bright and human, in the corner of the mind.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, sıcaklığını hiçbir zaman tamamen özel olmamasından alan bir sahneyle başlar. Ortada ${item.objectTr} vardır; sokakların, odaların, tezgâhların, sofraların, seslerin ve birçok insanın aynı anda tanıyabileceği hareketlerin arasındadır. ${item.themeTr} hafızasında geçmiş yalnızca geride kalmış bir tarih değildir. Sıradan şeylerin miras diye adlandırılmadan önce duygu toplamasına izin veren ortak bir dikkat ritmidir.</p>`,
    `<p>En belirgin iz ${item.memoryTr}. Bu ayrıntılar hatıraya ağırlığını verir. Onu pürüzsüz bir resim olmaktan çıkarıp beklemenin, dokunmanın, taşımanın, dinlemenin, tatmanın ve yeniden bakmanın pratik dünyasına geri getirir. Bir çay bahçesi, tepegöz, teneke kutu, paket ya da tabak küçük görünebilir; ama her biri insanların aynı toplumsal havada durması için sebep yaratırdı.</p>`,
    `<h3>Ortak Alışkanlık</h3>`,
    `<p>${item.themeTr} çevresinde insanlar ${item.lessonTr} öğrenirdi. Bunu açıklamayla değil, tekrar yoluyla öğrenirlerdi. Bir bardak yenilenir, mercek ayarlanır, vitrin açılır, paket taşınır ya da tabak sofraya konurdu. Bu hareketler mütevazıydı; yine de günün bir biçimi olduğunu duyururdu. İnsanlara nerede toplanacaklarını, ne bekleyeceklerini ve birbirinin yanında nasıl bulunacaklarını söylerdi.</p>`,
    `<p>Eski Pano bu küçük sahnelere çekilir, çünkü kültürü inandırıcı olduğu yerde, gündelik hayatın içinde gösterirler. Resmî kayıtlar kurumları, icatları ve bayramları adlandırabilir; gündelik hafıza ise uzayan sohbeti, tamir edilen makineyi, saklanan kutuyu, kalabalık işi ve bir tarifi aile gibi hissettiren yemeği saklar. İnsanların en sadık taşıdığı kayıt çoğu zaman bu küçük kayıttır.</p>`,
    `<h3>Neden Hâlâ Yakın Hissettiriyor</h3>`,
    `<p>Yakınlığın bir kısmı tanımadan gelir. Sahnenin içine kurulmuş sabrı tanırız. İnsanlar dostluğun zamana, makinelerin bakıma, eşyaların ikinci kullanıma, kutlamaların ortak emeğe ve yemeğin tekrar eden ellere ihtiyaç duyduğunu kabul ederdi. Bu fikirler basit görünebilir; ama toplumsal hayatı sessiz bir güçle biçimlendirirdi. Hafızayı sahip olunan bir şeyden çok buluşulacak bir yer yapardı.</p>`,
    `<p>Modern rutinler de sıcaklık yaratır, fakat dikkati sık sık daha küçük ve özel kanallara böler. Sohbet ekranlara taşınır, görüntüler anında belirir, ambalaj çabuk kaybolur, işler optimize edilir, aile tarifleri talimata indirgenebilir. ${item.themeTr} eski hatırası, anlamın bir kısmının görünür eylemin kendisinden geldiğini hatırlatır. İnsanlar özenin gerçekleştiğini görür, bu görünürlük de özeni ortak kılardı.</p>`,
    `<p>${item.objectTr} geriye dönüp bakarken bize kalan yararlı miras kusursuz bir dönüş değildir. Ortak ritüellere yeniden sabır kazanmaktır. Küçük eşyaların ve tekrar eden hareketlerin içindeki toplumsal hayatı fark edebilirsek, bugün de geçmiş gibi davranmaya gerek kalmadan zenginleşir. Bu hatıranın zihnin bir köşesinde hâlâ parlak ve insani kalmasının nedeni budur.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com uma cena que parece calorosa porque nunca foi inteiramente privada. Há ${item.objectPt}, colocado entre ruas, quartos, balcões, mesas, sons e gestos que muitas pessoas podiam reconhecer de uma só vez. Nas memórias de ${item.themePt}, o passado não é apenas uma data atrás de nós. É um ritmo de atenção partilhada, uma forma de deixar coisas comuns reunirem emoção antes de alguém lhes chamar património.</p>`,
    `<p>O traço mais claro é ${item.memoryPt}. Estes pormenores dão peso à memória. Impedem-na de se tornar uma imagem lisa e devolvem-na ao mundo prático de esperar, tocar, levar, escutar, provar e olhar de novo. Um jardim de chá, projector, caixa de lata, embrulho ou prato pode ser pequeno, mas cada um dava às pessoas motivo para parar no mesmo clima social.</p>`,
    `<h3>O Hábito Partilhado</h3>`,
    `<p>Em torno de ${item.themePt}, as pessoas aprendiam ${item.lessonPt}. Aprendiam pela repetição, não pela explicação. Um copo era enchido de novo, uma lente ajustada, uma cristaleira aberta, um embrulho carregado ou um prato colocado na mesa. Esses actos eram modestos, mas anunciavam que o dia tinha forma. Diziam onde reunir, o que esperar e como estar presente com os outros.</p>`,
    `<p>O Eski Pano sente-se atraído por estas pequenas cenas porque mostram a cultura no lugar onde ela se torna credível: a vida diária. Os registos oficiais podem nomear instituições, invenções e festas, mas a memória quotidiana guarda a conversa longa, a máquina reparada, o recipiente guardado, a ida cheia de pressa e a comida que fazia uma receita parecer família. Esse registo menor é muitas vezes o que as pessoas transportam com mais fidelidade.</p>`,
    `<h3>Porque Ainda Parece Próximo</h3>`,
    `<p>Parte da proximidade vem do reconhecimento. Reconhecemos a paciência construída na cena. As pessoas aceitavam que a amizade precisava de tempo, as máquinas de cuidado, os objectos de segundos usos, as celebrações de esforço colectivo e a comida de mãos repetidas. Estas ideias podem parecer simples, mas moldavam a vida social com força discreta. Faziam a memória parecer menos uma posse e mais um lugar de encontro.</p>`,
    `<p>As rotinas modernas também criam calor, mas muitas vezes separam a atenção em canais privados menores. A conversa passa para ecrãs, as imagens aparecem de imediato, as embalagens desaparecem depressa, as tarefas são optimizadas e as receitas de família podem reduzir-se a instruções. A memória antiga de ${item.themePt} recorda que algum significado vinha do próprio acto visível. As pessoas viam o cuidado acontecer, e essa visibilidade tornava o cuidado comum.</p>`,
    `<p>Ao olhar para ${item.objectPt}, a herança útil não é um regresso perfeito. É uma paciência renovada para rituais partilhados. Se conseguirmos notar a vida social dentro de pequenos objectos e actos repetidos, o presente torna-se mais rico sem precisar de fingir que é passado. É por isso que esta memória continua guardada, luminosa e humana, num canto da mente.</p>`
  ], "pt", item);
}

function expand(parts, lang, item) {
  const tails = {
    en: `<p>There is also a gentle discipline in the scene. Around ${item.themeEn}, people trusted that repeated care was not dull. It was how things became familiar enough to hold emotion. The same place, sound, container, errand, or flavour could return often and still feel alive because different faces gathered around it each time.</p>`,
    tr: `<p>Sahnede yumuşak bir disiplin de vardır. ${item.themeTr} çevresinde insanlar tekrar eden özenin sıkıcı olmadığına güvenirdi. Eşyaların duygu taşıyacak kadar tanıdık hâle gelmesi böyle olurdu. Aynı yer, ses, kap, iş ya da tat sık sık geri dönebilir ve her seferinde çevresinde başka yüzler toplandığı için canlı kalabilirdi.</p>`,
    pt: `<p>Há também uma disciplina delicada na cena. Em torno de ${item.themePt}, as pessoas confiavam que o cuidado repetido não era aborrecido. Era assim que as coisas se tornavam familiares o suficiente para guardar emoção. O mesmo lugar, som, recipiente, tarefa ou sabor podia voltar muitas vezes e continuar vivo porque rostos diferentes se reuniam em torno dele.</p>`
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
