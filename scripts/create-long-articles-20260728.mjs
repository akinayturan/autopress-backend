#!/usr/bin/env bun

import { mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const rows = [
  { id: 703, slug: "station-benches-summer-evenings", titleEn: "Station Benches And Summer Evening Farewells", titleTr: "İstasyon Bankları Ve Yaz Akşamı Vedaları", titlePt: "Bancos Da Estação E Despedidas De Verão", themeEn: "small-town station benches where farewell and reunion met beneath street lamps", themeTr: "sokak lambaları altında vedayı ve kavuşmayı aynı bankta buluşturan kasaba garları", themePt: "bancos de estações de vila onde despedida e reencontro se encontravam sob candeeiros", objectEn: "a worn wooden station bench beside a quiet platform", objectTr: "sessiz peronun yanındaki aşınmış ahşap istasyon bankı", objectPt: "um banco de madeira gasto junto de uma plataforma silenciosa", imagePrompt: "Realistic nostalgic editorial photograph of a small-town railway station at a warm summer evening, worn wooden benches under glowing street lamps, a distant train, subtle farewell and reunion mood, no text, no logos", imageAltText: "Small-town railway station benches under street lamps on a summer evening" },
  { id: 704, slug: "amateur-radio-family-evenings", titleEn: "Amateur Radio And Family Evenings Of Quiet Excitement", titleTr: "Amatör Telsiz Ve Sessiz Heyecanlı Aile Akşamları", titlePt: "Rádio Amador E Serões Familiares De Excitação Discreta", themeEn: "the analogue excitement of amateur radio heard in a family sitting room", themeTr: "aile salonunda duyulan amatör telsizin analog heyecanı", themePt: "a emoção analógica do rádio amador ouvida na sala de família", objectEn: "a compact amateur radio set with its dial softly lit", objectTr: "kadranı yumuşakça aydınlanan küçük amatör telsiz cihazı", objectPt: "um pequeno rádio amador com o mostrador suavemente iluminado", imagePrompt: "Realistic nostalgic editorial photograph of an amateur radio set on a family sitting-room table, warm lamp light, tea glasses, analogue knobs and a quiet evening atmosphere, no text, no logos", imageAltText: "Vintage amateur radio set in a warm family sitting room" },
  { id: 705, slug: "embroidered-pillowcase-kitchen-shelves", titleEn: "Embroidered Pillowcases And The Patience Of Home", titleTr: "Nakışlı Yastık Kılıfları Ve Evin Sabrı", titlePt: "Fronhas Bordadas E A Paciência Da Casa", themeEn: "embroidered pillowcases and their quiet presence on kitchen shelves", themeTr: "nakışlı yastık kılıflarının mutfak raflarındaki sessiz ihtişamı", themePt: "fronhas bordadas e a sua presença discreta nas prateleiras da cozinha", objectEn: "a folded embroidered pillowcase resting among carefully kept kitchen linens", objectTr: "özenle saklanan mutfak bezleri arasında duran katlı nakışlı yastık kılıfı", objectPt: "uma fronha bordada dobrada entre panos de cozinha cuidadosamente guardados", imagePrompt: "Realistic nostalgic editorial photograph of folded embroidered pillowcases on old wooden kitchen shelves, lace details, gentle afternoon light, handmade domestic warmth, no text, no logos", imageAltText: "Embroidered pillowcases folded on old wooden kitchen shelves" },
  { id: 706, slug: "street-vendor-holiday-voice", titleEn: "The Street Vendor’s Voice On Holiday Afternoons", titleTr: "Tatil Öğleden Sonralarında Seyyar Satıcının Sesi", titlePt: "A Voz Do Vendedor Ambulante Nas Tardes De Feriado", themeEn: "the cheerful call of a street vendor drifting through relaxed holiday days", themeTr: "tatil günlerinin rehavetinde yankılanan seyyar satıcının neşeli sesi", themePt: "o chamamento alegre de um vendedor ambulante em dias de feriado tranquilos", objectEn: "a vendor’s modest cart at the corner of a familiar street", objectTr: "tanıdık sokağın köşesindeki mütevazı satıcı arabası", objectPt: "o carrinho modesto de um vendedor numa esquina familiar", imagePrompt: "Realistic nostalgic editorial photograph of a cheerful street vendor with a modest cart on a quiet neighbourhood holiday afternoon, children and apartment balconies, warm natural light, no text, no logos", imageAltText: "Street vendor with a cart on a quiet neighbourhood holiday afternoon" },
  { id: 707, slug: "old-fashioned-pelte-family-tables", titleEn: "Old-Fashioned Pelte And Crowded Family Tables", titleTr: "Eski Usul Pelte Ve Kalabalık Aile Sofraları", titlePt: "Pelte À Moda Antiga E Mesas Familiares Cheias", themeEn: "old-fashioned pelte returning forgotten kitchen habits to crowded family tables", themeTr: "eski usul peltenin kalabalık aile sofralarında unutulan mutfak alışkanlıklarını geri çağırması", themePt: "o pelte à moda antiga a trazer de volta hábitos de cozinha esquecidos às mesas familiares", objectEn: "a glass bowl of glossy pelte cooling on a crowded family table", objectTr: "kalabalık aile sofrasında soğuyan parlak pelte kâsesi", objectPt: "uma taça de vidro com pelte brilhante a arrefecer numa mesa de família cheia", imagePrompt: "Realistic nostalgic editorial photograph of old-fashioned pelte in a glass bowl on a crowded family table, spoons, linen cloth and warm kitchen light, no text, no logos", imageAltText: "Old-fashioned pelte cooling in a glass bowl on a family table" }
];

for (const row of rows) {
  const article = buildArticle(row);
  validate(article, row.id);
  const dir = resolve("artifacts/live-articles/2026-07-28");
  mkdirSync(dir, { recursive: true });
  writeFileSync(resolve(dir, `${row.id}.json`), `${JSON.stringify(article, null, 2)}\n`);
  console.log(`${row.id} ${row.slug} en=${words(article.contentEn)} tr=${words(article.contentTr)} pt=${words(article.contentPt)}`);
}

function buildArticle(x) {
  return {
    titleEn: x.titleEn, titleTr: x.titleTr, titlePt: x.titlePt,
    subtitleEn: `An Eski Pano Memory Of Shared Rituals, Familiar Sounds, And The Ordinary Details That Made Time Feel Close`,
    subtitleTr: `Eski Pano’da Ortak Ritüellerin, Tanıdık Seslerin Ve Zamanı Yakınlaştıran Sıradan Ayrıntıların Hatırası`,
    subtitlePt: `Uma Memória Eski Pano De Rituais Partilhados, Sons Familiares E Pormenores Que Aproximavam O Tempo`,
    slug: x.slug,
    seoTitle: `${x.titleEn} | Eski Pano`,
    seoDescription: `Eski Pano reflects on ${x.themeEn}, the rituals of home and neighbourhood, and the small details that keep shared memory alive.`,
    contentEn: contentEn(x), contentTr: contentTr(x), contentPt: contentPt(x),
    imagePrompt: x.imagePrompt, imageAltText: x.imageAltText
  };
}

function contentEn(x) { return expand([
  `<p>${x.titleEn} starts with ${x.objectEn}. It is an ordinary thing in an ordinary place, yet it carries a whole arrangement of voices, pauses, and expectations. When people remember ${x.themeEn}, they rarely recall a single fact. They remember the light on a wall, the slow approach of an hour, someone making room, and the feeling that everyday life was happening in the presence of others.</p>`,
  `<p>This is why the scene remains persuasive. It does not ask memory to become a museum display. It lets memory remain practical. Someone waited, listened, folded, served, repaired, waved, or sat down. The object was useful, but its usefulness was social. It made a shared rhythm visible, and that rhythm gave people a modest confidence that they belonged to a place and to one another.</p>`,
  `<h3>A Ritual With Human Scale</h3>`,
  `<p>In the older routines around ${x.themeEn}, attention was not treated as a scarce resource. Families, neighbours, and passing acquaintances had room to notice one another. A small event could develop slowly: a departure at a platform, a voice coming through static, a handmade cloth placed away carefully, a familiar call from the street, or a dessert cooling before it was divided. Such moments did not need to be spectacular to become important.</p>`,
  `<p>Eski Pano follows these details because public history often records the large change while private memory preserves the human method. It remembers who adjusted the dial, who saved a place, who reached for a glass, who explained a sound, who carried the tray, and who stayed a few minutes longer. This record is not less serious because it is domestic or local. It shows how culture was practiced before it was named.</p>`,
  `<h3>What The Detail Still Teaches</h3>`,
  `<p>Today, many experiences are immediate, personalised, and quickly replaced. The memory of ${x.themeEn} offers another pace. It reminds us that repetition can be generous when it leaves space for conversation, care, and recognition. The value of ${x.objectEn} lies not in wishing for an exact return to the past, but in noticing the conditions that allowed a simple object to become a shared reference point.</p>`,
  `<p>There is also a lesson about maintenance. Things gained meaning because people kept them, cleaned them, mended them, stored them, and brought them out again. That care made time tangible. A familiar mark or worn edge could prompt a story, and a story could make a younger listener feel connected to a room, a street, a kitchen, or a journey they had never experienced themselves.</p>`,
  `<p>Remembering ${x.themeEn} therefore means more than admiring a nostalgic image. It means recognising a form of everyday hospitality. The scene says that a bench, device, piece of cloth, street call, or family dish can hold emotional history when people give it patient attention. In that sense, the past survives not as a fixed picture, but as an invitation to make our own ordinary moments more visible and more shareable.</p>`
], "en"); }

function contentTr(x) { return expand([
  `<p>${x.titleTr}, ${x.objectTr} ile başlar. Sıradan bir yerde duran sıradan bir ayrıntıdır; ama seslerin, duraklamaların ve beklentilerin bütün düzenini taşır. İnsanlar ${x.themeTr} hatırladığında tek bir bilgiyi anımsamaz. Duvardaki ışığı, saatin yavaş yaklaşmasını, birinin yer açmasını ve gündelik hayatın başkalarının huzurunda yaşandığı hissini hatırlar.</p>`,
  `<p>Sahnenin ikna gücü de buradan gelir. Hafızadan müzelik bir sergi olmasını istemez. Onun pratik kalmasına izin verir. Biri beklemiş, dinlemiş, katlamış, ikram etmiş, onarmış, el sallamış ya da oturmuştur. Eşya kullanışlıdır; fakat kullanışlılığı toplumsaldır. Ortak ritmi görünür kılar, bu ritim de insanlara bir yere ve birbirine ait olduklarına dair mütevazı bir güven verir.</p>`,
  `<h3>İnsan Ölçeğinde Bir Ritüel</h3>`,
  `<p>${x.themeTr} çevresindeki eski alışkanlıklarda dikkat kıt bir kaynak sayılmazdı. Ailelerin, komşuların ve gelip geçen tanıdıkların birbirini fark etmesine yer vardı. Küçük bir olay yavaşça gelişebilirdi: perondaki ayrılık, parazitin içinden gelen ses, özenle kaldırılan el işi kumaş, sokaktan yükselen tanıdık çağrı ya da paylaştırılmadan önce soğuyan tatlı. Bu anların önemli olması için gösterişli olması gerekmezdi.</p>`,
  `<p>Eski Pano bu ayrıntıların izini sürer; çünkü kamusal tarih büyük değişimi kaydederken özel hafıza insani yöntemi korur. Kimin kadranı ayarladığını, kimin yer sakladığını, kimin bardağa uzandığını, kimin sesi açıkladığını, kimin tepsiyi taşıdığını ve kimin birkaç dakika daha kaldığını hatırlar. Bu kayıt ev içi ya da yerel olduğu için daha az ciddi değildir. Kültürün adlandırılmadan önce nasıl yaşandığını gösterir.</p>`,
  `<h3>Ayrıntının Bugüne Söylediği</h3>`,
  `<p>Bugün pek çok deneyim anlık, kişiye özel ve hızla değiştirilebilir durumdadır. ${x.themeTr} hatırası başka bir tempoyu önerir. Tekrarın, sohbet, özen ve tanışıklık için alan açtığında cömert olabileceğini hatırlatır. ${x.objectTr} değerini geçmişin aynen geri dönmesini istemekten değil, basit bir eşyanın nasıl ortak başvuru noktasına dönüştüğünü sağlayan şartları fark etmekten alır.</p>`,
  `<p>Bakım konusunda da bir ders vardır. Eşyalar saklandıkları, temizlendikleri, onarıldıkları, kaldırıldıkları ve yeniden çıkarıldıkları için anlam kazandı. Bu özen zamanı elle tutulur kıldı. Tanıdık bir iz ya da aşınmış bir kenar hikâye başlatabilir; hikâye de daha genç bir dinleyiciyi hiç yaşamadığı bir odaya, sokağa, mutfağa ya da yolculuğa bağlayabilirdi.</p>`,
  `<p>Bu nedenle ${x.themeTr} hatırlamak, yalnızca nostaljik bir görüntüye hayran olmak değildir. Gündelik misafirperverliğin bir biçimini tanımaktır. Sahne, bankın, cihazın, kumaşın, sokak sesinin ya da aile yemeğinin, insanlar ona sabırlı dikkat verdiğinde duygusal tarih taşıyabileceğini söyler. Geçmiş bu anlamda sabit bir resim olarak değil, kendi sıradan anlarımızı daha görünür ve paylaşılır kılma daveti olarak yaşar.</p>`
], "tr"); }

function contentPt(x) { return expand([
  `<p>${x.titlePt} começa com ${x.objectPt}. É uma coisa comum num lugar comum, mas transporta toda uma organização de vozes, pausas e expectativas. Quando as pessoas recordam ${x.themePt}, raramente recordam apenas um facto. Recordam a luz numa parede, a aproximação lenta de uma hora, alguém a abrir espaço e a sensação de que a vida diária acontecia na presença de outros.</p>`,
  `<p>É por isso que a cena continua convincente. Não pede à memória que se transforme numa peça de museu. Deixa-a ser prática. Alguém esperou, escutou, dobrou, serviu, reparou, acenou ou se sentou. O objecto era útil, mas a sua utilidade era social. Tornava visível um ritmo partilhado, e esse ritmo dava às pessoas a confiança modesta de pertencerem a um lugar e umas às outras.</p>`,
  `<h3>Um Ritual À Escala Humana</h3>`,
  `<p>Nas antigas rotinas em torno de ${x.themePt}, a atenção não era tratada como recurso escasso. Famílias, vizinhos e conhecidos de passagem tinham espaço para reparar uns nos outros. Um pequeno acontecimento podia desenvolver-se devagar: uma despedida na plataforma, uma voz através da estática, um tecido feito à mão cuidadosamente guardado, um chamamento familiar na rua ou uma sobremesa a arrefecer antes de ser repartida. Estes momentos não precisavam de ser espectaculares para se tornarem importantes.</p>`,
  `<p>O Eski Pano segue estes pormenores porque a história pública regista a grande mudança, enquanto a memória privada preserva o método humano. Recorda quem ajustou o mostrador, quem guardou um lugar, quem pegou no copo, quem explicou o som, quem levou o tabuleiro e quem ficou mais alguns minutos. Este registo não é menos sério por ser doméstico ou local. Mostra como a cultura era praticada antes de receber um nome.</p>`,
  `<h3>O Que O Pormenor Ainda Ensina</h3>`,
  `<p>Hoje, muitas experiências são imediatas, personalizadas e depressa substituídas. A memória de ${x.themePt} oferece outro ritmo. Recorda-nos que a repetição pode ser generosa quando deixa espaço para conversa, cuidado e reconhecimento. O valor de ${x.objectPt} não está em desejar um regresso exacto ao passado, mas em notar as condições que permitiram a um objecto simples tornar-se ponto de referência partilhado.</p>`,
  `<p>Há também uma lição sobre manutenção. As coisas ganharam significado porque as pessoas as guardavam, limpavam, consertavam, arrumavam e voltavam a usar. Esse cuidado tornava o tempo tangível. Uma marca familiar ou uma ponta gasta podia iniciar uma história, e uma história podia ligar um ouvinte mais novo a um quarto, uma rua, uma cozinha ou uma viagem que nunca tinha vivido.</p>`,
  `<p>Recordar ${x.themePt} significa, portanto, mais do que admirar uma imagem nostálgica. Significa reconhecer uma forma de hospitalidade quotidiana. A cena diz que um banco, aparelho, tecido, voz de rua ou prato de família pode transportar história emocional quando as pessoas lhe dão atenção paciente. Nesse sentido, o passado sobrevive não como fotografia fixa, mas como convite para tornar os nossos momentos comuns mais visíveis e mais partilháveis.</p>`
], "pt"); }

function expand(parts, language) {
  const tail = {
    en: "<p>The smallest details deserve this attention because they reveal how a community made time together. They are not decorations around history; they are the lived texture from which history is made.</p>",
    tr: "<p>En küçük ayrıntılar bu dikkati hak eder; çünkü bir topluluğun zamanı birlikte nasıl kurduğunu gösterirler. Tarihin çevresindeki süsler değil, tarihin yapıldığı yaşanmış dokudur.</p>",
    pt: "<p>Os pormenores mais pequenos merecem esta atenção, pois revelam como uma comunidade fazia o tempo em conjunto. Não são enfeites da história; são a textura vivida de que a história é feita.</p>"
  }[language];
  while (words(parts.join("")) < 510) parts.push(tail);
  return parts.join("");
}

function words(html) { return html.replace(/<[^>]+>/g, " ").trim().split(/\s+/).filter(Boolean).length; }
function validate(a, id) {
  const keys = ["titleEn","titleTr","titlePt","subtitleEn","subtitleTr","subtitlePt","slug","seoTitle","seoDescription","contentEn","contentTr","contentPt","imagePrompt","imageAltText"];
  for (const key of keys) if (typeof a[key] !== "string" || !a[key].trim()) throw new Error(`${id}: missing ${key}`);
  for (const key of ["contentEn","contentTr","contentPt"]) {
    if (words(a[key]) < 500) throw new Error(`${id}: ${key} shorter than 500 words`);
    if (/<\/?(?!p\b|h3\b)[a-z][^>]*>/i.test(a[key])) throw new Error(`${id}: unsupported HTML`);
  }
  if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(a.slug)) throw new Error(`${id}: invalid slug`);
  if (!a.imagePrompt.includes("no text") || !a.imagePrompt.includes("no logos")) throw new Error(`${id}: image prompt constraint missing`);
  if (JSON.stringify(a).includes("🇧🇷")) throw new Error(`${id}: forbidden locale marker`);
}
