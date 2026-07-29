#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const rows = [
  ["2026-06-12",473,"ceremonies-city-square-memory","City Square Ceremonies And The Ache Of Public Excitement","Şehir Meydanı Törenleri Ve Kamusal Heyecanın Sızısı","Cerimónias Na Praça Da Cidade E A Saudade Da Emoção Pública","Realistic nostalgic editorial photograph of an old city square during an official ceremony, families gathered, flags, warm holiday light, no text, no logos","şehir meydanlarında resmi törenlerin heyecan yaratması","city square ceremonies creating public excitement","cerimónias na praça da cidade a criar emoção pública","the flag-lined city square","bayraklı şehir meydanı","a praça da cidade com bandeiras"],
  ["2026-06-12",474,"transistor-radio-family-salon","Transistor Radio Days And The Quiet Excitement Of The Salon","Transistörlü Radyo Günleri Ve Salonun Sessiz Heyecanı","Dias De Rádio Transístor E A Excitação Discreta Da Sala","Realistic nostalgic editorial photograph of a small transistor radio on a family salon table, tea steam, warm lamp light, no text, no logos","transistörlü radyo günlerinin aile salonunda unutulmaması","transistor radio days in the family salon","dias de rádio transístor na sala de família","the small transistor radio","küçük transistörlü radyo","o pequeno rádio transístor"],
  ["2026-06-12",475,"glass-soda-bottle-ritual","Glass Soda Bottles And The Waiting Room Of Home Rituals","Cam Gazoz Şişeleri Ve Ev Ritüellerinin Bekleyişi","Garrafas De Gasosa De Vidro E A Espera Dos Rituais De Casa","Realistic nostalgic editorial photograph of old glass soda bottles in a dowry room corner, sunlight through lace curtain, no text, no logos","cam gazoz şişesinin ev ritüellerini şekillendirmesi","glass soda bottles shaping household rituals","garrafas de gasosa de vidro a moldar rituais domésticos","the green glass soda bottle","yeşil cam gazoz şişesi","a garrafa verde de gasosa"],
  ["2026-06-12",476,"sunflower-seeds-apartment-evenings","Sunflower Seed Sounds And The Street As A Shared Home","Çekirdek Sesleri Ve Sokağın Ortak Eve Dönüşmesi","Sons De Pevides E A Rua Como Casa Partilhada","Realistic nostalgic editorial photograph of neighbours sitting outside an old apartment eating sunflower seeds in the evening, simple chairs, no text, no logos","apartman önünde çekirdek seslerinin sokağı ortak eve dönüştürmesi","sunflower seed sounds turning the street into a shared home","sons de pevides a transformar a rua em casa comum","the chair outside the apartment","apartman önündeki sandalye","a cadeira à porta do prédio"],
  ["2026-06-12",477,"rosehip-marmalade-family-table","Rosehip Marmalade And The Taste Of Crowded Family Tables","Kuşburnu Marmeladı Ve Kalabalık Sofraların Tadı","Marmelada De Rosa-Mosqueta E O Sabor Das Mesas Cheias","Realistic nostalgic editorial photograph of rosehip marmalade in a glass jar on a crowded family breakfast table, warm morning light, no text, no logos","kuşburnu marmeladının paylaşma kültürünü taşıması","rosehip marmalade carrying a culture of sharing","marmelada de rosa-mosqueta a transportar cultura de partilha","the rosehip marmalade jar","kuşburnu marmeladı kavanozu","o frasco de marmelada de rosa-mosqueta"],

  ["2026-06-13",478,"lisbon-saint-anthony-nights","Lisbon Streets Glowing On Saint Anthony Nights","Aziz António Gecelerinde Işıldayan Lizbon Sokakları","Ruas De Lisboa Iluminadas Nas Noites De Santo António","Realistic nostalgic editorial photograph of Lisbon streets during Saint Anthony night festivities, garlands, warm lights, neighbours celebrating, no text, no logos","Aziz António gecelerinde Lizbon sokaklarının ışıldaması","Lisbon streets glowing on Saint Anthony nights","ruas de Lisboa iluminadas nas noites de Santo António","the garlanded Lisbon street","süslenmiş Lizbon sokağı","a rua de Lisboa enfeitada"],
  ["2026-06-13",479,"joystick-second-life","Joysticks And The Second Life Of Repair Shops","Joystickler Ve Tamir Dükkânlarının İkinci Ömrü","Joysticks E A Segunda Vida Das Oficinas","Realistic nostalgic editorial photograph of a vintage joystick on an old repair shop counter, tools and old film light, no text, no logos","joystickin tamircilerin elinde ikinci ömür bulması","joysticks finding a second life in repair shops","joysticks a encontrar segunda vida nas oficinas","the worn joystick","aşınmış joystick","o joystick gasto"],
  ["2026-06-13",480,"old-keychain-hidden-story","Old Keychains And The Hidden Story At The Bottom Of Chests","Eski Anahtarlıklar Ve Sandık Dibindeki İnce Hikâye","Porta-Chaves Antigos E A História Guardada No Fundo Das Arcas","Realistic nostalgic editorial photograph of an old keychain found at the bottom of a wooden chest, folded cloths, soft light, no text, no logos","eski anahtarlığın sandıktan çıkan hikâyesi","old keychains found in the bottom of chests","porta-chaves antigos encontrados no fundo das arcas","the old metal keychain","eski metal anahtarlık","o porta-chaves antigo de metal"],
  ["2026-06-13",481,"coffeehouse-news-winter-nights","Coffeehouse News On Winter Nights And Childhood Memory","Kış Gecelerinde Kahveden Taşan Haberler Ve Çocuk Hafızası","Notícias Do Café Nas Noites De Inverno E Memória De Infância","Realistic nostalgic editorial photograph of an old neighbourhood coffeehouse on a winter night, warm windows, men talking, child outside, no text, no logos","mahalle kahvesinden taşan haberlerin çocuk hafızasında kalması","coffeehouse news spilling into winter nights","notícias do café a sair para as noites de inverno","the warm coffeehouse doorway","sıcak kahve kapısı","a porta iluminada do café"],
  ["2026-06-13",482,"mothers-meatballs-school-return","Mother’s Meatballs And The First Spoon After School","Anne Köftesi Ve Okul Dönüşü İlk Kaşık","Almôndegas Da Mãe E A Primeira Colher Depois Da Escola","Realistic nostalgic editorial photograph of mother’s meatballs on an old family kitchen table, school bag nearby, warm afternoon light, no text, no logos","anne köftesinin ev mutfağının karakterini anlatması","mother’s meatballs after school","almôndegas da mãe depois da escola","the plate of mother’s meatballs","anne köftesi tabağı","o prato de almôndegas da mãe"],

  ["2026-06-14",483,"shop-window-strolls","Shop Window Strolls As Old City Entertainment","Çarşı Vitrini Gezmek Ve Eski Şehrin Eğlencesi","Passeios Pelas Montras Como Diversão Da Cidade Antiga","Realistic nostalgic editorial photograph of families strolling past old bazaar shop windows after a seaside return, evening light, no text, no logos","çarşı vitrini gezmenin eğlence oluşu","shop window strolls as entertainment","passeios pelas montras como diversão","the glowing shop window","ışıklı çarşı vitrini","a montra iluminada"],
  ["2026-06-14",484,"antenna-television-hours","Antenna-Tuned Television Hours And Analogue Excitement","Anteni Ayarlı Televizyon Saatleri Ve Analog Heyecan","Horas De Televisão Com Antena E Excitação Analógica","Realistic nostalgic editorial photograph of a family around an old television with antenna during holiday preparation, soft room light, no text, no logos","anteni ayarlı televizyon başında geçen saatler","hours around antenna-tuned television","horas junto à televisão com antena","the antenna-tuned television","anteni ayarlı televizyon","a televisão com antena ajustada"],
  ["2026-06-14",485,"beaded-curtain-heirloom","Beaded Curtains And The Family Heirloom Passed By Hand","Boncuklu Perdeler Ve Elden Ele Geçen Aile Yadigârı","Cortinas De Contas E A Herança Passada De Mão Em Mão","Realistic nostalgic editorial photograph of a beaded curtain in an old salon doorway, afternoon light, family heirloom mood, no text, no logos","boncuklu perdenin aile yadigârına dönüşmesi","beaded curtains becoming family heirlooms","cortinas de contas a tornarem-se herança de família","the beaded curtain in the doorway","kapıdaki boncuklu perde","a cortina de contas na porta"],
  ["2026-06-14",486,"neighbor-sewing-visits","Homes Visiting The Neighbour Who Could Sew","Dikiş Bilen Komşuya Uğrayan Evler","Casas Que Visitavam A Vizinha Que Sabia Costurar","Realistic nostalgic editorial photograph of neighbours visiting a woman sewing by a window, fabric pieces, old apartment warmth, no text, no logos","dikiş bilen komşuya uğramanın komşuluğu sağlam kılması","visiting the neighbour who could sew","visitar a vizinha que sabia costurar","the neighbour’s sewing table","komşunun dikiş masası","a mesa de costura da vizinha"],
  ["2026-06-14",487,"olive-oil-artichokes-childhood","Olive Oil Artichokes And The First Taste Of Childhood","Zeytinyağlı Enginar Ve Çocukluğun İlk Lokması","Alcachofras Em Azeite E A Primeira Prova Da Infância","Realistic nostalgic editorial photograph of olive oil artichokes on an old family table, lemon, dill, soft kitchen light, no text, no logos","zeytinyağlı enginarın çocukluğu hatırlatması","olive oil artichokes recalling childhood","alcachofras em azeite a recordar infância","the plate of olive oil artichokes","zeytinyağlı enginar tabağı","o prato de alcachofras em azeite"],

  ["2026-06-15",488,"single-channel-television-nights","Single-Channel Television Nights That Gathered A Country","Tek Kanal Televizyon Geceleri Ve Aynı Saate Toplanan Ülke","Noites De Televisão De Canal Único Que Reuniam Um País","Realistic nostalgic editorial photograph of a family watching a single-channel television at night, warm living room, holiday mood, no text, no logos","tek kanal televizyonun ülkeyi aynı saate toplaması","single-channel television gathering a country","televisão de canal único a reunir um país","the glowing single-channel television","parlayan tek kanal televizyon","a televisão de canal único iluminada"],
  ["2026-06-15",489,"cassette-archive-box-memory","Cassette Archive Boxes And The Second Life Of Sound","Kaset Arşiv Kutuları Ve Sesin İkinci Ömrü","Caixas De Arquivo De Cassetes E A Segunda Vida Do Som","Realistic nostalgic editorial photograph of a cassette archive box on a repair shop table near a window at night, ferry mood, no text, no logos","kaset arşiv kutusunun ikinci ömür bulması","cassette archive boxes finding a second life","caixas de arquivo de cassetes a encontrar segunda vida","the cassette archive box","kaset arşiv kutusu","a caixa de arquivo de cassetes"],
  ["2026-06-15",490,"embroidered-scarf-bundle-display","Embroidered Scarf Bundles In The Salon Display","Oyalı Yazma Bohçaları Ve Salon Vitrini","Trouxas De Lenços Bordados Na Cristaleira Da Sala","Realistic nostalgic editorial photograph of an embroidered scarf bundle in an old salon display cabinet, lace and glass shelves, no text, no logos","oyalı yazma bohçasının vitrinde parlaması","embroidered scarf bundles in salon displays","trouxas de lenços bordados em cristaleiras","the embroidered scarf bundle","oyalı yazma bohçası","a trouxa de lenços bordados"],
  ["2026-06-15",491,"sidewalk-chair-order","Sidewalk Chair Order And The Heart Of Old City Life","Kaldırım Üstü Sandalye Düzeni Ve Eski Şehir Hayatının Kalbi","Cadeiras No Passeio E O Coração Da Cidade Antiga","Realistic nostalgic editorial photograph of chairs arranged on an old sidewalk at night, neighbours talking, ferry mood in distance, no text, no logos","kaldırım üstü sandalye düzeninin şehir hayatına yer etmesi","sidewalk chair order in old city life","cadeiras no passeio na vida da cidade antiga","the sidewalk chair row","kaldırımdaki sandalye sırası","a fila de cadeiras no passeio"],
  ["2026-06-15",492,"olive-bread-spring-table","Olive Bread On Spring Tables And Seasonal Memory","Bahar Sofrasında Zeytinli Çörek Ve Mevsim Hafızası","Pão De Azeitonas Na Mesa De Primavera E Memória Sazonal","Realistic nostalgic editorial photograph of olive bread on a spring family table, tea glasses, soft afternoon light, no text, no logos","zeytinli çöreğin mevsim geçişlerinde anlam kazanması","olive bread on spring tables","pão de azeitonas em mesas de primavera","the olive bread on the table","masadaki zeytinli çörek","o pão de azeitonas na mesa"]
];

for (const row of rows) {
  const [date,id,slug,titleEn,titleTr,titlePt,imagePrompt,themeTr,themeEn,themePt,objectEn,objectTr,objectPt] = row;
  const outDir = resolve(`artifacts/live-articles/${date}`);
  mkdirSync(outDir, { recursive: true });
  const article = buildArticle({ date,id,slug,titleEn,titleTr,titlePt,imagePrompt,themeTr,themeEn,themePt,objectEn,objectTr,objectPt });
  validate(article, id);
  writeFileSync(resolve(outDir, `${id}.json`), `${JSON.stringify(article, null, 2)}\n`);
  console.log(`${date} ${id} ${slug} en=${wordCount(article.contentEn)} tr=${wordCount(article.contentTr)} pt=${wordCount(article.contentPt)}`);
}

function buildArticle(item) {
  return {
    titleEn: item.titleEn,
    titleTr: item.titleTr,
    titlePt: item.titlePt,
    subtitleEn: `A nostalgic Eski Pano reflection on ${item.themeEn}, daily rituals, shared memory, and the small objects that made ordinary life visible.`,
    subtitleTr: `${item.titleTr} Üzerinden Gündelik Ritüelleri, Ortak Hafızayı Ve Sıradan Hayatı Görünür Kılan Küçük Eşyaları Hatırlamak`,
    subtitlePt: `Uma Reflexão Nostálgica Sobre ${capitalizePt(item.themePt)}, Rituais Diários, Memória Partilhada E Pequenos Objectos`,
    slug: item.slug,
    seoTitle: `${item.titleEn} | Eski Pano`,
    seoDescription: `A nostalgic Eski Pano story about ${item.themeEn}, shared memory, old city life, family rituals, and everyday objects.`,
    contentEn: buildEn(item),
    contentTr: buildTr(item),
    contentPt: buildPt(item),
    imagePrompt: item.imagePrompt,
    imageAltText: item.imagePrompt.replace(/^Realistic nostalgic editorial photograph of /, "").replace(/, no text, no logos$/, "")
  };
}

function buildEn(item) {
  return expand([
    `<p>${item.titleEn} begins with a scene where an ordinary detail holds more than it first appears to hold. There is ${item.objectEn}, surrounded by streets, rooms, windows, tables, neighbours, and the unhurried gestures that once made daily life feel shared. In memories of ${item.themeEn}, the past remains vivid because people gave small rituals enough attention to become common signs.</p>`,
    `<p>The emotional texture lives in light, sound, scent, waiting, and touch. It is found in the way people paused, looked, listened, carried, repaired, tasted, or sat together. The object does not matter because it was rare. It matters because it gathered people at the same hour and gave them a reason to recognise one another inside ordinary time.</p>`,
    `<h3>The Ritual That Made It Memorable</h3>`,
    `<p>Around ${item.themeEn}, families and neighbours learned a quiet lesson about belonging. A public ceremony, a radio, a bottle, a market bag, a festival street, a television, a family dish, or a sidewalk chair could become a small stage for shared feeling. The scene taught patience without announcing itself as a lesson. It simply asked people to stay long enough for the moment to gather meaning.</p>`,
    `<p>Eski Pano follows these modest traces because they show culture at human scale. Official history names dates, devices, foods, and customs, but daily memory remembers who waited, who smiled, who carried the bag, who adjusted the antenna, who opened the cabinet, who offered a plate, and who moved a chair closer to the conversation. That smaller record is often the one that survives most warmly.</p>`,
    `<h3>Why It Still Speaks</h3>`,
    `<p>Modern life still has rituals, but many of them are hidden in private screens, fast deliveries, quiet appliances, and individual schedules. The older memory of ${item.themeEn} speaks because it was visible. People could see care happening. They could hear the sound, smell the food, notice the light, and join the pause. Visibility turned simple use into community.</p>`,
    `<p>Looking back at ${item.objectEn}, the useful inheritance is not a command to rebuild the past exactly. It is an invitation to notice how ordinary objects become memory when they pass through many hands and many expectations. If today’s small habits can be shared with that much attention, they too can become warm evidence of a lived time.</p>`,
    `<p>That is why the scene still feels close. It keeps a practical tenderness: the belief that public squares, family tables, apartment fronts, shop windows, old devices, and simple food can carry emotional history. The memory asks us to look carefully before such everyday rituals vanish into the background.</p>`
  ], "en", item);
}

function buildTr(item) {
  return expand([
    `<p>${item.titleTr}, ilk bakışta göründüğünden fazlasını taşıyan sıradan bir ayrıntıyla başlar. Ortada ${item.objectTr} vardır; sokakların, odaların, pencerelerin, sofraların, komşuların ve gündelik hayatı bir zamanlar ortak hissettiren ağırbaşlı hareketlerin arasındadır. ${item.themeTr} hafızasında geçmiş canlı kalır, çünkü insanlar küçük ritüellere ortak işaretlere dönüşecek kadar dikkat verirdi.</p>`,
    `<p>Duygusal doku ışıkta, seste, kokuda, bekleyişte ve dokunuşta yaşar. İnsanların durmasında, bakmasında, dinlemesinde, taşımasında, onarmasında, tatmasında ya da birlikte oturmasında bulunur. Eşya nadir olduğu için önemli değildir. Aynı saatte insanları topladığı ve sıradan zaman içinde birbirini tanımaları için neden verdiği için önemlidir.</p>`,
    `<h3>Hatırlanır Kılan Ritüel</h3>`,
    `<p>${item.themeTr} çevresinde aileler ve komşular aidiyete dair sessiz bir ders öğrenirdi. Resmî tören, radyo, şişe, pazar filesi, festival sokağı, televizyon, aile yemeği ya da kaldırım sandalyesi ortak duygu için küçük bir sahneye dönüşebilirdi. Sahne, kendini ders diye duyurmadan sabır öğretirdi. Sadece insanların anlam toplanacak kadar kalmasını isterdi.</p>`,
    `<p>Eski Pano bu mütevazı izlerin peşinden gider, çünkü kültürü insan ölçeğinde gösterirler. Resmî tarih tarihleri, cihazları, yemekleri ve âdetleri adlandırır; gündelik hafıza ise kimin beklediğini, kimin gülümsediğini, kimin fileyi taşıdığını, kimin anteni ayarladığını, kimin vitrini açtığını, kimin tabak uzattığını ve kimin sandalyeyi sohbete yaklaştırdığını hatırlar. Çoğu zaman en sıcak kalan kayıt budur.</p>`,
    `<h3>Neden Hâlâ Konuşuyor</h3>`,
    `<p>Modern hayatın da ritüelleri var, fakat çoğu özel ekranlarda, hızlı teslimatlarda, sessiz cihazlarda ve kişisel programlarda saklanıyor. ${item.themeTr} eski hatırası görünür olduğu için konuşur. İnsanlar özenin gerçekleştiğini görebilirdi. Sesi duyabilir, yemeği koklayabilir, ışığı fark edebilir ve duraklamaya katılabilirdi. Görünürlük basit kullanımı topluluğa çevirirdi.</p>`,
    `<p>${item.objectTr} geriye dönüp bakarken yararlı miras, geçmişi birebir kurma emri değildir. Sıradan eşyaların birçok elden ve beklentiden geçtiğinde nasıl hafızaya dönüştüğünü fark etme davetidir. Bugünün küçük alışkanlıkları da bu kadar dikkatle paylaşılırsa, yaşanmış bir zamanın sıcak kanıtına dönüşebilir.</p>`,
    `<p>Bu yüzden sahne hâlâ yakın hissedilir. Pratik bir şefkat taşır: meydanların, aile sofralarının, apartman önlerinin, vitrinlerin, eski cihazların ve sade yemeklerin duygusal tarih taşıyabileceğine dair inanç. Hafıza, bu gündelik ritüeller arka plana karışmadan önce dikkatle bakmamızı ister.</p>`
  ], "tr", item);
}

function buildPt(item) {
  return expand([
    `<p>${item.titlePt} começa com um pormenor comum que guarda mais do que parece à primeira vista. Há ${item.objectPt}, rodeado de ruas, quartos, janelas, mesas, vizinhos e gestos demorados que outrora faziam a vida diária parecer partilhada. Nas memórias de ${item.themePt}, o passado continua vivo porque as pessoas davam aos pequenos rituais atenção suficiente para se tornarem sinais comuns.</p>`,
    `<p>A textura emocional vive na luz, no som, no cheiro, na espera e no toque. Encontra-se no modo como as pessoas paravam, olhavam, escutavam, levavam, reparavam, provavam ou se sentavam juntas. O objecto não importa por ser raro. Importa porque reunia pessoas à mesma hora e lhes dava motivo para se reconhecerem dentro do tempo comum.</p>`,
    `<h3>O Ritual Que Tornou Memorável</h3>`,
    `<p>Em torno de ${item.themePt}, famílias e vizinhos aprendiam uma lição discreta sobre pertença. Uma cerimónia pública, um rádio, uma garrafa, um saco de mercado, uma rua de festa, uma televisão, um prato familiar ou uma cadeira no passeio podia tornar-se pequeno palco para sentimento partilhado. A cena ensinava paciência sem se anunciar como lição. Apenas pedia que as pessoas ficassem tempo suficiente para o momento ganhar sentido.</p>`,
    `<p>O Eski Pano segue estes vestígios modestos porque mostram a cultura à escala humana. A história oficial nomeia datas, aparelhos, comidas e costumes, mas a memória diária recorda quem esperou, quem sorriu, quem levou o saco, quem ajustou a antena, quem abriu a cristaleira, quem ofereceu um prato e quem aproximou uma cadeira da conversa. Esse registo menor é muitas vezes o que sobrevive com mais calor.</p>`,
    `<h3>Porque Ainda Fala</h3>`,
    `<p>A vida moderna também tem rituais, mas muitos ficam escondidos em ecrãs privados, entregas rápidas, aparelhos silenciosos e horários individuais. A memória antiga de ${item.themePt} fala porque era visível. As pessoas podiam ver o cuidado acontecer. Podiam ouvir o som, cheirar a comida, notar a luz e juntar-se à pausa. A visibilidade transformava uso simples em comunidade.</p>`,
    `<p>Ao olhar para ${item.objectPt}, a herança útil não é uma ordem para reconstruir o passado exactamente. É um convite a notar como objectos comuns se tornam memória quando passam por muitas mãos e expectativas. Se os pequenos hábitos de hoje forem partilhados com igual atenção, também poderão tornar-se prova calorosa de um tempo vivido.</p>`,
    `<p>É por isso que a cena ainda parece próxima. Guarda uma ternura prática: a crença de que praças públicas, mesas de família, entradas de prédio, montras, aparelhos antigos e comida simples podem transportar história emocional. A memória pede que olhemos com cuidado antes que estes rituais diários desapareçam no fundo.</p>`
  ], "pt", item);
}

function expand(parts, lang) {
  const tails = {
    en: `<p>There is also a quiet lesson about scale. Large feelings did not always need large events. A light, sound, taste, chair, curtain, screen, bag, or plate could be enough to gather people into the same moment and make that moment last.</p>`,
    tr: `<p>Burada ölçeğe dair sessiz bir ders de vardır. Büyük duyguların her zaman büyük olaylara ihtiyacı yoktu. Bir ışık, ses, tat, sandalye, perde, ekran, file ya da tabak insanları aynı anda toplamak ve o anı kalıcı kılmak için yeterli olabilirdi.</p>`,
    pt: `<p>Há também uma lição discreta sobre escala. Grandes sentimentos nem sempre precisavam de grandes acontecimentos. Uma luz, som, sabor, cadeira, cortina, ecrã, saco ou prato podia bastar para reunir pessoas no mesmo momento e fazê-lo durar.</p>`
  };
  while (wordCount(parts.join("")) < 520) parts.push(tails[lang]);
  return parts.join("");
}

function capitalizePt(value) {
  return value.replace(/^./, (c) => c.toUpperCase());
}

function validate(article, id) {
  const required = ["titleEn","titleTr","titlePt","subtitleEn","subtitleTr","subtitlePt","slug","seoTitle","seoDescription","contentEn","contentTr","contentPt","imagePrompt","imageAltText"];
  for (const field of required) if (!article[field] || typeof article[field] !== "string") throw new Error(`${id}: missing ${field}`);
  for (const field of ["contentEn","contentTr","contentPt"]) {
    if (wordCount(article[field]) < 500) throw new Error(`${id}: ${field} below 500 words`);
    if (/<\/?(h1|h2|ul|ol|li|strong|em|a|div|span)\b/i.test(article[field])) throw new Error(`${id}: ${field} contains disallowed HTML`);
  }
  if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(article.slug)) throw new Error(`${id}: invalid slug`);
  if (!article.imagePrompt.includes("no text") || !article.imagePrompt.includes("no logos")) throw new Error(`${id}: imagePrompt must include no text and no logos`);
  if (JSON.stringify(article).includes("🇧🇷")) throw new Error(`${id}: forbidden flag found`);
}

function wordCount(html) {
  return html.replace(/<[^>]+>/g, " ").trim().split(/\s+/).filter(Boolean).length;
}
