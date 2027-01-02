# Harita ve karakterler

Hızlı işler sohbetinde denenen harita ve sekiz karakter. Hepsi `Assets/RitimOyunu/Harita`
klasöründe ve kendi sahnesindedir. Köyün kuralları `Game/Town` ve `Game/Koy` klasörlerinden gelir.

## Açmak

Unity'de **Ritim Oyunu > Harita sahnesini aç**, sonra Play. Harita yalnız Play'deyken kurulur, öncesinde sahne boştur.
Önce yükleme ekranı, sonra açılış filmi (bir tuş geçer), sonra ana menü gelir; **Oyna** lobiyi açar, oradan maça girilir; **Deneme modu** eski serbest gezintidir (sis kapalı, deneme düğmeleri açık), **Kampın kapısında başla** kampın önünde başlatır.

| Tuş | İş |
| --- | --- |
| WASD / oklar, Shift | yürü, koş |
| Sol tık | karakterin saldırısı: yüzün baktığı yöne ya da iki çaprazına, fareye en yakın olana; fare arkadaysa önce döner, biraz geç vurur |
| Sol tık basılı | ağır saldırı |
| Sağ tık | blok (basılı tut); saldırı hazırlığındayken saldırıyı iptal eder |
| İnşa aracı seçiliyken | sol tık yer seçer ve inşa eder, sağ tık aracı bırakır; saldırı ve blok araç bırakılınca döner |
| Boşluk + sol tık | atılarak saldırı; dash'in ardından basılan sol tık hızlı ve hafif vurur |
| Boşluk | dash |
| I | envanter, ekipman, ana binada yapım ([Esya.md](Esya.md)) |
| X | öteki eldeki silaha geç |
| L | fener |
| G | silah deneme paneli: basılan silahı ele verir (deneme) |
| H, K | darbe al, öl / kalk (deneme) |
| 1, 2, 3 / 4 | yetenekler / ulti ([Beceri.md](Beceri.md)) |
| F1-F10 | karakter seç (deneme) |
| F | topla, basılı tutunca altın kazar, yerdeki eşyayı ve yığını alır, çıkış yap; kampın kapısını ve sandığını açar; ağacın yanında basılı tutunca keser, oltayla su kenarında balık tutar |
| Q, E, tekerlek | kamerayı döndür, yakınlaş |
| 5, 6 | can ve mana iksirleri |
| M, Tab | büyük harita (tıklayınca ışınlanır, yanında bölge ve boss listesi), düğme paneli |
| T | farenin olduğu yere ışınlan (test) |
| P | pasif yetenek ağacı ([Yetenek.md](Yetenek.md)) |
| Esc | açık sayfayı kapatır, inşa aracını bırakır; hiçbiri yoksa menüyü açar |
| N, R | kampın kapısına git (oradayken basınca deneme alanına); deneme alanını yenile |
| B, Y | ana bina sergisi (32 çizim), yaratık sergisi (12 tür); tekrar basınca kampa dönülür |

## Neler var

- 2400 x 2400 birimlik harita, 42 bölge (aşağıda). Dağlar, nehirler, göller, 361 kamp, 156 mağara kapısı, 8 boss yeri, harabeler, kuleler.
- Gün döngüsü, yere düşen gölgeler, ateş ışıkları.
- Savaş sisi: gidilmeyen yer karanlık, uzaklaşılan yer son görüldüğü hâliyle kalır. **Test modunda kapalı başlar.**
- Altı base, ortak çıkışlar (4 saatte bir değişir), altı kaynak türü (lif, kil ve şifalı ot 31 Aralık 2026'da kalktı) ve balık, çanta ve base deposu.
- Çarpışma, çalıya saklanma, ağaç kesme, 12 tür yaratık (aşağıda).
- Sekiz karakter, on hareket, 360 derece yön.
- Oyuncunun seçtiği yere bir kez kurduğu base: dört seviye, sur, koruyucu boss, depo, tezgâh (aşağıda).

| Karakter | Saldırı |
| --- | --- |
| Savaşçı | geniş kılıç |
| Koruyucu | gürz, en güçlü itme |
| Suikastçı | iki hızlı hançer |
| Avcı | ok, gövdeye çarpınca durur |
| Büyücü | patlayan büyü topu |
| Savaş davulcusu | her yöne yayılan dalga |
| Simyacı | yaylı şişe, zehir bulutu |
| Usta | yere çekiç, çevresini sarsar |

## Bölgeler

Ortada yeşil topraklar; kuzeyde buz, doğuda yıldırım, güneyde ateş, batıda karanlık. Köşelerde ikişerli karışımlar var: buz ve
yıldırım, yıldırım ve ateş, ateş ve karanlık, karanlık ve buz. İki özel yer: Donmuş yanardağ ve Fırtına çukuru. Her bölgenin
kendi zemini, yapıları, ışığı ve havası (kar, yağmur, şimşek, kor) vardır. **Bölgeler şimdilik yalnız görüntüdür:** hasar, direnç
ve yavaşlatma yoktur.

## Ağaç kesme

Kurallar `Game/Agac`, sayılar `Resources/Harita/AgacAyarlari.asset`. Yaklaşık 51 bin ağacın hepsi kesilir.

| Tür (orta boy) | Odun | Süre |
| --- | --- | --- |
| Kuru ağaç | 3 | 1 sn |
| Huş | 6 | 2 sn |
| Çam | 10 | 3 sn |
| Karlı çam | 12 | 4 sn |
| Kızıl ağaç | 14 | 4 sn |
| Meşe | 18 | 6 sn |
| Ulu ağaç | 80 | 25 sn |

Alet gerekmez, karakter kendi saldırısıyla keser.
Genç ağaç bunların yarısı, büyük ağaç iki katıdır. Her vuruş 4 stamina harcar; bitince karakter soluklanıp sürdürür. Ağaç kesenden
uzağa devrilir ve altında kalana boyuna göre 8-60 hasar verir. Bu hasarı kesenin güçleri artırmaz, hedefin zırhı azaltır.
Kesilen ağacın yeri yürünür olur ve oraya bina kurulabilir.

## Yaratıklar

Kurallar `Game/Yaratik`, sayılar `Ayarlar/YaratikAyarlari.asset`. Her aile kendi kampında yaşar.

| Aile | Türler |
| --- | --- |
| Boynuzlular | Yavru: merakla gelir, korkunca kaçar. Tosvuran: eşinir, dümdüz hücum eder. Dikenli: gözcü. Koca Boynuz: kükreyip aileyi toplar |
| Kayıplar | Sürünen: toprağın altından çıkar. Nöbetçi: bakınca donar. Fenerci: gece ışığıyla tuzağa çeker. Çağıran: Sürünenleri çağırır |
| Taşkanlar | Çakıl: taş sanılır, basınca yuvarlanır. Yontuk: yuvanın yolunu kapatır. Oyucu: yerin altından gelir. Ocakkalp: yuvanın ocağı, yerinden ayrılmaz |

**Baskın:** Dikenli seni görünce izler, köyünü bulursa kampına haber götürür. Sürü 30 saniye toplanır, köye yürür ve kuşatır;
kuşatmada tezgâh durur, sürü önünü kesen sura ve ardından ana binaya vurur (Yavru ve Dikenli 2, Tosvuran 10, Koca Boynuz 14; 1,5 saniyede bir).
Boss ayaktayken sürüyü tek başına yenebilir, ölüyken base yıkılabilir. Baskın ancak sürünün hepsi ölünce biter; ekranda kaç tanesinin kaldığı yazar. Köyün çevresinde 30 saniye kimse kalmazsa da biter. Yolda ve kuşatmada dibine gelene saldırırlar. Dikenli yolda öldürülürse baskın olmaz.

**Savaş.** Haritada gezen on iki tür de savaşır ve ölür; saldırıları ve yerdeki uyarıları kamptakilerle aynıdır. Ölen ertesi sabah
kampında yenilenir. Her tür kendi huyuyla başlar:

| Kim | Ne zaman saldırır |
| --- | --- |
| Yavru, Dikenli, Fenerci | yalnız vurulunca ya da yakınındaki ailesi vurulunca |
| Tosvuran | seni görüp yaklaştığında |
| Koca Boynuz, Çağıran | önce kükrer ya da Sürünenleri çağırır, sonra saldırır; ikisi de kampından ayrılmaz |
| Sürünen, Oyucu | topraktan çıkınca |
| Nöbetçi | sen bakmazken yanına varınca |
| Çakıl | dağıldıktan sonra |
| Yontuk, Ocakkalp | fazla yaklaşınca |

Vurulana 16 birimden yakın olan ailesi yardıma gelir. Seni dört saniye göremezse ya da kampından çok uzaklaşırsa bırakır; uzaklaşıp dönenin
canı dolar. Dövüş dışında kalan yavaş yavaş iyileşir.

**Bölge zorluğu (ÖNERİ).** Her bölgenin 1-5 arası bir zorluğu vardır: orta 1-2, dört yön 3-4, köşeler ve iki özel yer 5. Yaratığın canı
zorluğa göre %60, 80, 100, 130, 160, hasarı %60, 80, 100, 120, 140 olur. Altın yatağının boyu da bundan gelir.
Sayılar `Harita/Resources/Harita/GanimetAyarlari.asset` ve `YaratikAyarlari.asset` dosyalarındadır.

**Ganimet (ÖNERİ).** Ölen yaratık tecrübe topları, bazen ailesinin malzemesini (boynuz, yankı tozu, kor taşı), çok nadiren bir silah bırakır.
İhtimaller türün ailedeki yerine bağlıdır: malzeme %10, 20, 35, 100; silah %0,5, 1, 3, 10. Silahın nadirliği bölgenin zorluğundan gelir ve
blueprint'i kapalı silahlar da düşer. Yere düşeni F ile ilk alan alır. Malzemeler henüz bir yerde harcanmıyor, yerdeki çizimleri geçicidir.
Dalgalı kamptakiler (ödülleri sandıktadır), base koruyucuları ve deneme alanındakiler eşya düşürmez. Odada düşen ortaktır: herkes görür, ilk alan alır.

## Kod

| Dosya | İçinde ne var |
| --- | --- |
| `Kod/HaritaVeri.cs` | harita, engel ve karakter verisini okur; geçilebilirlik ve görüş sorguları |
| `Kod/HaritaCizim.cs` | zemin, sprite ağları, malzemeler, efekt ağları |
| `Kod/HaritaOyun.cs` | girdi, gün döngüsü, sis, kaynak, çıkış, çarpışma |
| `Kod/HaritaBolge.cs` | element bölgeleri, yapılar, hava, ışınlanma |
| `Kod/HaritaAgac.cs` | ağaç kesmeyi haritaya bağlar |
| `Kod/HaritaYaratik.cs` | yaratıkları haritaya bağlar, yaratık sergisi |
| `Kod/HaritaGanimet.cs` | yaratıktan düşenler; kuralları `Game/Ganimet` |
| `Kod/HaritaSavasci.cs` | bütün karakterlerin hareketleri ve yönü |
| `Kod/HaritaSaldiri.cs` | saldırılar, mermiler, dalgalar |
| `Kod/HaritaEnvanter.cs` | envanter, iksir göstergeleri, nadirlik renkleri ve mod açıklamaları |
| `Kod/HaritaEsya.cs` | eşyaları haritaya bağlar: çanta, eldeki silah, uçan balta, fener, olta |
| `Kod/HaritaBina.cs` | ana bina sergisi (yalnız ön izleme, kural içermez) |
| `Kod/HaritaArayuz.cs` | deneme arayüzü (IMGUI) |
| `Kod/HaritaKoy.cs` | base'i haritaya bağlar: yer seçme, fare, inşa menüsü, çarpışma |
| `Kod/HaritaBase.cs` | surun ve ana binanın aldığı hasar, koruyucu boss, depo, altın kazma, yerdeki yığınlar |
| `Kod/HaritaSinematik.cs` | açılış filmi ve menünün arkasındaki döngü; video yoksa menü resimle açılır |
| `Kod/HaritaAnaMenu.cs` | yükleme ekranı, ana menü, karakter seçme, Esc menüsü |
| `Kod/HaritaAyar.cs` | oyuncunun ayarları ve sayfası |
| `Kod/HaritaKamp.cs` | deneme alanı, can çubukları, hasar sayıları |
| `Kod/HaritaMac.cs` | lobi, maçın başı ve sonu, maç paneli, sonuç ekranı |
| `Kod/HaritaKampSavas.cs` | kamp: yeri, çitleri, kapıları, saldırı uyarıları, tecrübe topları, anahtar, sandık |
| `Kod/HaritaBoss.cs` | sekiz boss yeri, yerdeki ortak ganimet |
| `Kod/HaritaYetenek.cs` | pasif yetenek ağacının ekranı ve oyuna bağlantısı |
| `Editor/HaritaMenu.cs` | sahne menüsü, doku ayarları, köprü komutları `sahne-harita` ve `harita-dene` |
| `Resources/Harita` | dokular, harita verisi, gölgelendiriciler |

Eksen: haritada `(x, y, yükseklik)`, Unity'de `(x, yükseklik, -y)`. Projenin görüntü ayarları değişmedi;
kenar yumuşatma (ayarlardan, başta 4x) yalnız sahne oynarken, ayarın bir kopyasıyla açılır.

Haritayı `Tools/Harita/uret.py` üretir, `orman.py` ağaç ekler (`uret.py` yeniden çalışırsa o da bir kez daha çalıştırılır).
`parca.py` ve `isle.py` bölge objelerini çizimlerden keser; kullandıkları ham çizimler depoda değildir.

Yeni karakter paketi: `Tools/Harita/karakter_paketle.py`. Haritanın tarayıcıdaki ilk hâli: `Tools/Harita/onizleme`
(klasörde `python3 -m http.server` çalıştırıp açın; yeni yedi karakterin animasyonları orada yok).

## Base

Oyuna başlangıç kampında, base'siz başlanır. Sağ alttaki menüden **Ana bina** seçilip haritada istenen yere tıklanır, küçük bir
onaydan sonra kurulur; onay kutusu o bölgenin koruyucu boss'unu da yazar. Hak tektir: taşınmaz, yıkılırsa o maçta yenisi kurulmaz.
Ücretsizdir ve 10 saniyede biter. Bitince boss gelir; sur, kapı, yık ve yükselt açılır (base'in yakınındayken).

Uygun yer: su, dağ, ağaç, kaya, saklanma çalısı, kaynak, kamp, çıkış, mağara, harabe gibi yerlerin dışında, düz, karaktere en çok 12 birim
uzakta olan yerdir. Bina konunca karakter ağaç, su ve bina arasında kapalı kalacaksa kurulmaz ("Çıkışını kapatır"; hesap `Game/Koy/Sim/WalkMap.cs`).
Binaların altında kalan ot, saz ve çiçek çizilmez, yıkınca geri gelir. Ölü karakter kuramaz ve inşa edemez. Base iki haritada da
çerçeveli kamp simgesiyle görünür.

**Grup.** Base grubundur: her ek oyuncu yükseltme bedelini %60 artırır, depoya 5 göz ekler (`BaseSettings`). Odada oradaki herkes sayılır.

**Seviye.** Tezgâh, boss, depo ve sur hep base'in seviyesindedir. Yükselirken base eski seviyesiyle çalışmayı sürdürür.

| Seviye | Bedel | Süre | Sur parçası | Ana bina | Depo | Boss | Boss'un açılan özelliği | Dönüşü |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 0 | ücretsiz | 10 sn | 150 | 800 | 10 göz | 400 | düz vuruş ve 1. yetenek | 2 dk |
| 1 | 60 odun, 50 altın | 15 sn | 300 | 1200 | 20 | 650 | 2. yetenek | 2,5 dk |
| 2 | 150 odun, 150 altın | 20 sn | 500 | 1700 | 30 | 900 | 3. yetenek, 2 yardımcı | 3 dk |
| 3 | 250 odun, 250 altın, 150 taş | 30 sn | 750 | 2400 | 40 | 1200 | yarı canın altında hızlanır, 4 yardımcı | 3,5 dk |

Bedeller, süreler ve ana binanın canı başlangıç değeridir, oynanarak ayarlanacak. Seviye atlayınca surun, ana binanın ve boss'un canı
dolmaz; yalnız aradaki fark eklenir (120/300 olan 320/500 olur).

**Sur.** Parçası 2 odundur, basılı tutup sürükleyerek çizilir. Kapı boş yere ya da duran surun üstüne konur, yalnız sahibine ve takımına
açılır, canı surun yarısıdır. Son darbeden 20 saniye sonra onarım başlar, saniyede %1. Yıkılan parça geri gelmez, yeniden çizilir.
Yık, sağlam parçanın odununu geri verir. Yaratığın ya da bir oyuncunun değdiği hücreye sur konmaz.
Düşmanın oku ve büyüsü surda durur, seninki içinden geçer.

**Boss.** Bölge belirler: orta ve kuzey Koca Boynuz, batı Çağıran, güney ve doğu Ocakkalp (kuzey ve doğu kendi boss'ları çizilene kadar
böyle). Saldırıları sıra sıra aynı hasarda ve aynı beklemededir. Sahibine ve takımına dokunmaz, base'inden ayrılmaz. Çağıran ve Ocakkalp
yürümez: rakip uzaktaysa toprağa girip yanında çıkar. Kendi boss'un yolunu kesmez ve sen ona vuramazsın. Düşen yardımcı 45 saniyede döner.
Yakında rakip oyuncu yoksa base'i kuşatan sürüye vurur: 4 saniyede bir, yardımcılar 8 saniyede bir.

**Altın.** Haritadaki 86 yatak tükenir ve o maçta dolmaz. Yanında F basılı tutulur. En çok 50 altın taşınır; ölünce olduğu yere düşer,
üstünden geçen alır. Yaratık (1-5), boss (60-75) ve kamp sandığı (100) da altın düşürür; 50'den fazlasını taşıyamazsın, kalanı yerde durur. Yatağın boyu bölgenin zorluğundan gelir: 5 zengin, 4 orta, kalanı küçük; zengin olan hem daha çok altın
taşır hem daha hızlı kazılır. Küçük yatak da 3. seviyeye yeter.
Altı başlangıç kampının her birine yaklaşık 80 birim uzakta bir küçük yatak vardır.

**Yıkılma ve maç sonu.** Ana binanın canı bitince base kalkar, yeri **zindan** olur ve haritada boss simgesiyle görünür.
6 saniye sonra base'in boss'u 1,5 kat canla, bir fazla yetenekle ve 2 fazla yardımcıyla kalkar; eski sahibine de saldırır, ölünce geri gelmez.
Ortadaki sandık o ölünce açılır (F): deponun tamamı, yükseltmelere harcananın yarısı ve 30 altın. Kırık surlar ve totemler geçici çizimdir.
Denemek için base'in yanında **Deneme: base'ine saldır** ile ana binayı yık; `koy hasar 5000` ve `yaratik boss 99999` komutları da kısaltır. Haritadan çıkınca maç biter:
base ve depo sıfırlanır, yataklar dolar.

**Tek başına denemek için:** base'in yakınındayken menünün üstündeki **Deneme: base'ine saldır** düğmesi kendi base'ini sana düşman yapar: boss
saldırır, kapı kapanır, sur ve ana bina vurulabilir. **Deneme: baskın çağır** en yakın Boynuzlu kampını beklemeden getirir (`yaratik baskin`). Envanterin tezgâh sayfasındaki **Kaynak ver** odun, taş ve altın verir.

**Maden binası** (2 Ocak 2027, `Game/Koy/Sim/Mine.cs`, `HaritaMaden.cs`): bant yoktur. Bitmiş base'i olan, altın yatağının yanındaki düğmeyle yatağın üstüne
maden kurar; maden çıkardığını **kendi içinde** biriktirir, dolunca durur, oyuncu gidip F ile alır (yine en çok 50, kemer moduyla biraz fazlası, taşınır). Yatak elle de kazılabilir.
**ÖNERİ** sayılar (`BaseAyarlari.asset`): 20 odun ve 10 taş, 10 saniyede kurulur, 2 saniyede 1 altın, içine 50 sığar. Base düşerse maden işlemeyi sürdürür ve
herkes alabilir (**ÖNERİ**). **AÇIK:** düşman ayaktaki base'in madeninden çalabilir ya da onu yıkabilir mi, bir base kaç maden kurabilir? Bugün çalamaz, yıkamaz, sınır yok.
Görseli geçicidir: haritanın kulübesi.

Base odada da çalışır ([Online.md](Online.md), protokol 11); iki "Deneme" düğmesi odada yoktur. Görseller geçicidir: sur için haritanın kazık, duvar ve kapı çizimleri, yardımcılar ve
boss'lar için yaratık çizimleri kullanılır.

Sayılar: `Harita/Resources/Harita/BaseAyarlari.asset` (seviye, sur, altın), `EsyaAyarlari.asset` (tezgâh), `Ayarlar/YaratikAyarlari.asset` içinde
**Guard** (boss). Yer seçme sayıları `Game/Koy/Sim/VillageSettings.cs` dosyasındadır: hücre 2 birim, inşa yarıçapı 15, eğim sınırı 1.
Kasabanın bant, kule ve atölye kodu (`Game/Town`) duruyor ama haritada kullanılmıyor; haritaya bağlayan `HaritaInsa.cs` `KOY_BANTLI` ile kapalıdır.

**Çizimler.** PNG'ler `Assets/RitimOyunu/Game/Koy/Unity/Resources/Koy/Cizim` klasörüne aşağıdaki adlarla konur; dosya yoksa kodla
boyanan yer tutucu görünür. İçe aktarma ayarları kendiliğinden yapılır. Boylar ve ayak noktaları `Game/Koy/Sim/ArtTable.cs` dosyasındadır.
Hepsi saydam zeminli PNG, eni ve boyu 4'ün katıdır.

| Dosya | Piksel | Dünyada | Nasıl çizilir |
| --- | --- | --- | --- |
| `ana-bina-0.png` (sonra `-1`, `-2`...) | 1024x1024 | resmin eni 8,5 birim | önden, 48 derece yukarıdan; tabanı yuvarlak ya da sekizgen, ayağı alt ortada, alttan %4 boşluk |
| `ana-bina-insaat.png` | 1024x1024 | 8,5 birim | ana binayla aynı yer ve taban |

Çizilecek yeni parçalar: dört seviye sur, kapı (açık ve kapalı), depo sandığı, tezgâh, kuzeyin ve doğunun boss'ları. Gölge ve ışık oyundan gelir.

`harita-dene` komutları: `koy uygun x y` (nedenini yazar), `koy kur x y` (onay sormaz; ikisi de harita noktası), `koy durum`. Köy
kurulunca, hücreler ana binanın ortasına göre (x doğu, y kuzey): `koy arac ana|sur|kapi|yik|yok`, `koy koy x y`,
`koy surukle x1 y1 x2 y2`, `koy yukselt`, `koy rakip 0|1`, `koy hasar n`. `koy altin` en yakın dolu yatağa götürür.

## Kararlar (30 Aralık 2026, Kaan)

### 1. Ritim mekaniği oyundan tamamen kalkıyor

Yalnız yürüme değil, **ritme bağlı olan her şey** kalkıyor. Bugüne kadar ritim üzerine alınmış bütün kararlar geçersizdir;
eski plan ve görevlerde ritimle ilgili bir madde görülürse uygulanmaz.

| Alan | Geçersiz olan |
| --- | --- |
| Hareket | ızgarada, vuruşa bağlı adım; vuruş penceresi, basılı tutma ve seri basma kuralları |
| Dövüş | ritim dövüşü; saldırı ve skill'lerin vuruşta basılması ya da ritme göre güçlenmesi |
| Tempo | şarkıya göre hızlanıp yavaşlayan oyun, varsayılan BPM seçimi |
| Kasaba | vuruşa bağlı inşa; vuruşla ilerleyen maden, bant ve ekonomi |
| Ayar ve ekran | metronom, gecikme ayarı, basış testi, ritim paneli |
| Tanım | oyunun "ritim oyunu" diye anlatılması ve çalışma adı |

Ritmin yerine ne geleceği **şimdi kararlaştırılmadı**. Kalan planlar (dövüş, kasaba, ekonomi, extraction, skill'ler)
zamanı gelince Kaan ve ekiple tek tek konuşulup ayrıntılandırılacak. O konuşma olmadan yerine yeni bir mekanik uydurulmaz.

### 2. Dünya canlı ve düzenli kalıyor, ama ritimsiz

Ritim kalkınca dünya durmaz, rastgele de akmaz. Ağaçların sallanması, konveyörlerin yük taşıması, madenin üretmesi
gibi her hareket **belli bir düzen içinde** sürer. Fark şu: düzeni müzik değil, oyunun kendi sabit zamanı verir.

**Kurallar**

- Tek bir **dünya saati** olur. Sabit hızla akar; müziğe, şarkıya, BPM'e ya da oyuncunun bastığı tuşa bağlı değildir.
- Saatin sınırı: tek karede en çok 0,25 saniye işlenir, fazlası atılır. Uzun takılmada dünya durmuş gibi olur, sonradan
  yetişmeye çalışmaz; saniyede 4 karenin altında dünya yavaşlar.
- Müzik yalnız müziktir. Çalan şarkı değişse de kapansa da dünyanın hızı aynı kalır.
- Süreler **saniye**, hızlar **saniyede hücre / birim** ile yazılır. "Vuruş" birimi hiçbir yerde kalmaz.
- Hareket akıcıdır: her vuruşta zıplayan, duraklayıp atan ya da nabız gibi büyüyüp küçülen hareket olmaz.
- Oyun durunca dünya saati de durur. Kare hızı ne olursa olsun, işlenen süre aynıysa üretim ve taşıma
  aynı sonucu verir.

**İki tür düzen**

| Tür | Örnek | Nasıl hareket eder |
| --- | --- | --- |
| İşleyen şeyler | konveyör, maden, inşaat, ileride makineler | dünya saatine bağlı; aynı tür her yerde aynı hızda, bantlar birbiriyle uyumlu, yük eşit aralıkla ve kesintisiz kayar |
| Doğa ve süs | ağaç, ot, su, ateş, bayrak, yaratıkların nefesi | yavaş ve sürekli döngü; her biri biraz farklı anda başlar, hepsi aynı anda aynı yöne sallanmaz |

**Kasabadaki karşılıkları** (`TownSettings`). Saniyeler kasabanın denendiği 120 BPM'den çevrildi, bugünkü hızı
koruyan başlangıç değeridir (Kaan onayladı, 30 Aralık 2026); son değerler oynanarak seçilecek. `k7-dunya-saati`
dalında uygulandı:

| Eskiden | Şimdi |
| --- | --- |
| bant: vuruşta 2 hücre | saniyede 4 hücre, akıcı |
| maden: 4 vuruşta 1 cevher | 2 saniyede 1 cevher |
| ritim dışı konan bina 4 vuruş iskele kalır | ritim cezası kalktı; bina şimdilik anında biter, inşaat süresi sonra kararlaştırılacak |

Bu daldaki harita zaten böyle çalışıyor: ağaçlar, su ve ateş müziğe bağlı değil, konumlarına göre farklı anlarda hareket ediyor.

### 3. Haritada serbest gezme kalıyor

Bu daldaki hareket geçerlidir: 360 derece, ızgarasız.

### 4. Sol tık

Haritada saldırı; alt menüden inşa aracı seçiliyken bina kurma. Sağ tık önce aracı bırakır; araç yokken sol tık saldırı,
sağ tık bloktur. Karakter ölünce araç kendiliğinden bırakılır.

### 5. Davulcu kalıyor

Savaş davulcusu destek karakteridir: healer / priest gibi düşünülür. İyileştirmenin nasıl çalışacağı, can ve dövüş
konuşulurken kararlaştırılacak.

### 6. Köy ana haritanın içinde, oyuncunun seçtiği yerde büyür

Ayrı bir kasaba haritası olmayacak. Karakter haritaya girince ana bina hazır gelmez: herkesin **bir kez** base kurma hakkı var ve
yerini kendi seçer. Ana bina seviye 0 olarak kurulur, inşası 10 saniye sürer. İleride seviye yükseltilecek ve her seviye daha uzun
sürecek; maliyeti ve süreleri sonra kararlaştırılacak. Seviye çizimlerini Kaan üretecek. Köy, Age of Empires'taki gibi bu binanın
etrafında büyür; alanın ne kadar ve nasıl genişleyeceği sonra kararlaştırılacak. Haritadaki altı base yalnız başlangıç kampıdır.
`Kasaba` sahnesi yalnız kuralları denemek içindir.

### 7. Objeler hep kameraya dönük

Görünüş Don't Starve Together gibidir. Q/E ile harita döndürülünce objelerin arkası ya da yanı görülmez: ağaç, çadır, ana bina,
maden, cevher hep kameraya döner ve tek ön yüzü görünür. Haritada 3B küp ya da model bina olmaz. Bantlar ve cevher yatakları
zemin gibi yere yatıktır, haritayla döner; yönleri böyle okunur. `Kasaba` deneme sahnesi küplerle kalır.

### 8. Altın beklemekle artmaz (1 Ocak 2027, Kaan)

Altın haritada kaynak olarak bulunur, ölenin üstünden düşer, sınırlı madenlerden çekilir; saniye saniye artmaz. Madene conveyor'ı oyuncu
kendi bağlar, maden bitince biter. Ölen üstündekinin hepsini düşürür, ana binadaki güvendedir. Yaratık, boss ve kamp sandığı da altın verir.
Altın conveyor ve ana binanın seviyeleri içindir; seviyeler henüz yok. Oyunda kalacak kaynaklar odun, taş, altın ve balıktır (ötekiler daha gizlenmedi).
Miktarlar, madenlerin sayısı ve inşa alanının 40 birim olması **ÖNERİ**.

### 9. Sonraya bırakılanlar

Oyunun adı, bandın inşaat süresi, ana binanın seviye 1 ve sonrası, iş ilerlerken kararlaştırılacak.

## Ritmi kaldırırken elden geçenler

`k7-dunya-saati` dalında ritim kodu silindi. Unity'de denenmesi bekleniyor.

- [x] **Kasaba** (`Game/Town`): dünya saatiyle işliyor (karar 2). Saat `Game/Sim/WorldClock.cs`, tikteki sıra `Game/Town/Sim/TownGame.cs`.
- [x] **Ortak dünya** (`Game/Sim`): doluluk bilgisi `World.cs` kaldı, vuruş hattı silindi.
- [x] **Ritimli hareket:** kodu, testleri ve `Hareket` sahnesi silindi. Kasabada karakter `Game/Sim/Walker.cs` ile 360 derece yürüyor;
  haritadaki karakter kodu kasabaya henüz bağlanmadı, ayrı iştir.
- [x] **Vuruş saati:** tempo, gecikme, metronom ve `VurusSaati` sahnesi silindi.
- [x] **Testler:** ritim testleri kalktı, kasaba testleri dünya saatine uyarlandı.
- [x] **README:** oyun tanımı, sahne listesi ve klasör tablosu.
- [x] **İsim ve anlam:** Savaş davulcusu (karar 5) ve haritadaki "Ritim taşları" kalıyor. Klasör, ad alanı ve menülerdeki
  "RitimOyunu" oyunun adı seçilince değişecek.

## Kamp

31 Aralık 2026'da eklendi, 2 Ocak 2027'de haritaya yayıldı; **ekip onayı bekliyor**. Haritada **23 dalgalı kamp** vardır: altı başlangıcın her
birinin yakınında bir kolay kamp, kalan 17'si dışarıda. Yerleri `Resources/Harita/KampYerleri.json` dosyasındadır; her satır bir kapıdır.
Kamp haritada kızıl çerçeveli kamp simgesiyle, gezilince görünür; biteni soluktur.

| Bölgenin zorluğu | 1 | 2 | 3 | 4 | 5 |
| --- | --- | --- | --- | --- | --- |
| Dalgalı kamp | 6 | 1 | 6 | 5 | 5 |

Zorluk yaratıkların canını ve hasarını (gezenlerle aynı çarpanlar) ve sandığın nadirliğini belirler. Ailesi bölgesine göredir: orta ve kuzey
Boynuzlular, batı Kayıplar, doğu ve güney Taş ailesi. Yürüyemeyen boss'lar uzaktaki oyuncuya toprağın altından gelir.

1. **Meydan:** kapının önü. **N** en yakın bitmemiş kampın meydanına getirir, kampta ölen burada kalkar. Çitin dışıdır;
   tek kişilikte deneme rakibi de burada bekler.
2. **Kapı (F):** açılınca savaş başlar. Avluda çadırlar ve kırılabilen 8 kutu vardır; kutular biraz tecrübe bırakır.
3. **Dört dalga:** önce en zayıf türden 3 tane, sonra ailenin öteki türleri de katılır (Boynuzlularda Yavru, sonra Tosvuran ve Dikenli), her dalga öncekinden güçlüdür.
4. **Boss:** dalgalar bitince iç kapı açılır, ailenin boss'u uyanır. Koca Boynuz yer sarsar, hücum eder, oyuncuların üstüne gök taşı düşürür.
   Canının yarısından sonra hızlanır.
5. **Anahtar ve sandık:** boss anahtar düşürür, üstünden geçen alır. Arkadaki sandık onunla açılır. Anahtarı taşıyan ölürse anahtar yere düşer.
   Sandıktan tecrübe ve havuzdan rastgele bir silah çıkar; şansları `HaritaPlani.md` H3 tablosundadır, blueprint'i kapalı silahlar da çıkar.
   Silah sandığın önüne **ortak ganimet** olarak düşer (aşağıda, "Boss yerleri").

- **Saldırılar yerde görünür:** kızıl alan dolunca vurur. Alandan çıkan ya da o anda dash atan hasar yemez. Düz vuruş bloklanır, yetenek bloklanmaz.
- **Tecrübe:** ölen yaratık, kutu ve sandık yere sarı ışık topları bırakır. Üstünden geçen alır; odada paylaşılmaz.
- Yaratıklar çitin dışından vurulamaz, kapıdan çıkanın da peşini bırakır. Oklar ve yaratıklar çitten geçmez.
- Kampta 20 saniye ayakta kimse kalmazsa kapı kapanır, kamp baştan kurulur. Yarıdakini sağdaki düğme de yeniler.
- **Biten kamp o maçta yeniden açılmaz** (karar, 2 Ocak 2027). Yeni maçta ya da odaya girince hepsi yeniden kapalıdır.
- **Kampın içinde PvP hep açıktır** (karar, 2 Ocak 2027): odanın PvP'si kapalı olsa da aynı kampın içindekiler birbirine vurur. Kapının önünde düğme geçerlidir.
- Kapı açılırken yakındaki her ek oyuncu yaratıkların canını %60 artırır.

Kurallar `Game/Yaratik/Sim/CampWorld.cs` (hepsi), `CampSim.cs` (biri), `XpOrbs.cs` ve `CreatureSim.Fight.cs`; dalgalar, saldırılar ve tecrübe `Ayarlar/YaratikAyarlari.asset` içinde Camp ve Arms.
`harita-dene`: `kamp savas git <sıra 0-22>|kapi|sandik|sifirla|kes|boss <hasar>|yer <doğu> <kuzey>`.

### Seçkin yaratıklar

2 Ocak 2027'de eklendi, **oynanıp onaylanmadı**; sayılar ÖNERİ. Element bölgelerinde gezen yaratıkların bir kısmı seçkin doğar: zorluk 3'te %5'i 1 mod, 4'te %8'i 2, 5'te %12'si 3 mod taşır. Karışık olmayan bölgede havuz iki modluktur. Liderler, kamplar, boss yerleri ve base koruyucuları sıradan kalır. Ölen ertesi sabah yeniden çekilir.

| Bölge | Mod | Etki |
| --- | --- | --- |
| Buz | Buz İzi | Dövüşürken geçtiği yerde 5 sn kalır: yavaşlatır (%60 hız), az soğuk hasarı |
| Buz | Kırılgan | Öldükten 1,5 sn sonra buz patlar: 12 hasar, 2 sn üşüme |
| Yıldırım | Fırtına Çağıran | 5 sn'de bir, 1,2 sn önce işaretlenen yere yıldırım: 12 hasar |
| Yıldırım | Kalkanlı | Canının yarısı kadar kalkan; 4 sn vurulmazsa dolar |
| Ateş | Alev İzi | Dövüşürken geçtiği yerde 5 sn kalır: yarım saniyede 3 ateş hasarı |
| Ateş | Erimiş | Öldükten 3 sn sonra patlar: 20 hasar |
| Karanlık | Ruh Yiyen | 14 birim içinde ölen her yaratıkla %10 sert vurur, %10 iyileşir, en çok 5 |
| Karanlık | Kan Emen | Verdiği hasarın 3 katı iyileşir; bloklanan vuruş beslemez |

- Her mod canı %35 artırır. Adı ve ayağının altındaki halka modunu gösterir; pusudaki seçkin ele verilmez. Hasarlar bölge zorluğuyla çarpılır, elementi olan saldırıya o direnç işler, soğuk direnci üşümeyi de kısaltır.
- Seçkin 3 kat sık eşya düşürür, her mod nadir eşya şansına %30 ekler.
- **Deneme:** deneme alanında "Seçkin" düğmesi modları sırayla verir (sonuncusu hepsi); "Saldırıyorlar" da açık olmalı. Odada düğme yalnız kuranda vardır.
- Kural `Game/Yaratik/Sim/CreatureSim.Elite.cs`, sayılar yaratık ayarındaki `Elite` alanı, görüntü `Kod/HaritaSeckin.cs`.

## Boss yerleri

2 Ocak 2027'de eklendi, **oynanıp onaylanmadı**. Sekiz taş halkanın her birinde bir boss uyur. Canı ve hasarı bölgesinin zorluğundan gelir:

| Boss | Zorluk | Can (tek oyuncu) | Geçici çizimi ve saldırıları |
| --- | --- | --- | --- |
| Boynuzlu Kral | 1 | 1080 | Koca Boynuz |
| Buzun altındaki | 4 | 2340 | Koca Boynuz |
| Kül Devi, Bakır taç | 4 | 3120 | Ocakkalp |
| Donmuş yanardağın kalbi | 5 | 3840 | Ocakkalp |
| Fırtına çukurunun dibi, Şimşek yutan, Külün bekçisi | 5 | 2560 | Çağıran |

- **Başı:** halkaya giren boss'u uyandırır; uyurken ona vurulmaz. Yerdeki kızıl çizgi dövüş alanıdır (yarıçap 19 birim): boss dışarıdakine
  saldırmaz, dışarıdan da ona vurulmaz. Alandaki her ek oyuncu canını %60 artırır, sonradan giren de sayılır.
- **Sonu:** boss ölünce 200 tecrübe ve türünün tecrübesi saçılır, ganimeti düşer. **Aynı maçta geri gelmez** (karar). Alanda 10 saniye ayakta
  kimse kalmazsa iyileşip uyur.
- **PvP alanın içinde hep açıktır** (karar), odanın düğmesi kapalıyken de.
- **Ortak ganimet (karar):** düşeni herkes görür, F ile ilk alan alır, başkası alamaz. Aynı anda basanlardan yakın olan alır, eşitse zar atılır;
  kararı oda sahibi verir. Kamp sandığının silahı da böyle düşer. Çantası dolu olan alamaz.
- **GEÇİCİ:** şimdi tek silah düşer, sandık tablosundan, en az 3. zorluk. Her yaratığın kendi eşya havuzu olacak; içi sonra belirlenecek.

Kurallar `Game/Yaratik/Sim/BossWorld.cs` ve `Game/Ganimet/Sim/SharedDrops.cs`, sayılar `YaratikAyarlari.asset` içinde Boss.
`harita-dene`: `boss git <sıra 0-7> [doğu güney]`, `boss vur <sıra> <hasar>`, `boss al`, `boss dusur`.

## Deneme alanı

Base'in yakınındaki en düz, en boş yere kurulur: bir ailenin bossu ve beş sıradan yaratığı. Üç aile arasında ekrandan geçilir,
**R** ya da düğme baştan kurar, sağdaki **Deneme alanı** düğmesi oraya götürür. Yerlerinde dururlar, itilince geri dönerler, baskına
katılmazlar. **Saldırıyorlar: açık / kapalı** düğmesi açılınca yaklaşanı hedef alır, düz vuruşlarını ve yeteneklerini kullanırlar; 12 türün hepsinin saldırısı var. Can çubuğu, uçan hasar sayıları ve saniyedeki hasar görünür. Canları: `YaratikAyarlari` > Trial Health.
Kurallar `Game/Yaratik/Sim/CreatureSim.Trial.cs`, ekran `Harita/Kod/HaritaKamp.cs`.

## Menüler ve ayarlar

- Yükleme aşama aşama yapılır, çubuk gerçek ilerlemeyi gösterir. Bir aşama hata verirse ekranda hangisi olduğu yazar.
- Açılış filmi oyuna her girişte oynar (editörde her Play), oyundan menüye dönünce oynamaz. Sahnesi (orman, doğan güneş, Koca Boynuz'un kalesi, ufukta Kök ve Taş yaratıklarının kaleleri, kükreme, tepedeki sekiz karakter) kullanıcının tarifidir; tema için **ekip onayı bekliyor**. Yeniden çekmek: `Tools/Sinematik/README.md`.
- Ana menüde dünya henüz başlamamıştır. **Esc menüsünde dünya durmaz**, çünkü oyun çevrim içi olacak.
- Ana menüye dönünce sahne baştan kurulur, koşudan hiçbir şey kalmaz. Lobi sandığı ve blueprint'ler bilgisayarda saklanır.
- **Maç** (`Kod/HaritaMac.cs`, kuralları `Game/Esya/Sim/Vault.cs`, testleri `VaultTests`): lobi, soldaki maç paneli, ölüm ve çıkışta sonuç ekranı. Deneme düğmeleri, rakip ve serbest ışınlanma maçta yoktur. Tek kişiliktir, odalar eskisi gibi çalışır.
- Ayarlar bilgisayarda saklanır: ekran, çözünürlük, VSync, kare sınırı, kenar yumuşatma, oyun içi yazı boyu, ses, ışık, kenar ışığı, hasar sayıları.
  Ekran ve çözünürlük yalnız derlenmiş oyunda değişir.
- Oyunun adı seçilince `HaritaAnaMenu.cs` başındaki `OyunAdi` değişecek. Şimdiki "Adsız Oyun" yer tutucudur.
- `Harita.unity` derleme listesine eklendi.
- `harita-dene` komutları: `menu oyna|kamp|esc|ana|durum`, `menu sayfa Karakter|Ayarlar|Nasil|Kok`, `menu film`, `menu film gec`. Öteki komutlar menüyü kendiliğinden geçip deneme moduna girer. Maç için `mac lobi|gir|ayir n|geri n|iksir|ol|lobiye|durum`.

## Hâlâ açık

- Açılış filminin müziği koddan çalınan geçici müziktir; yaratıkların kükremesi başka bir oyundan (Roblox DOORS) alınmış geçici sestir. Yayımdan önce ikisi de değişecek.
- Haritada dolaşanlardan yalnız Dikenli'nin canı var (36); ötekiler vurulunca itilir ve ailesine göre tepki verir, oyuncuya hasar vermez. Kamptaki kurallar onlara da gelsin mi?
- Yavaşlatma ve zehir yalnız canı olanlara (Dikenli, kamp ve deneme alanı) işliyor.
- Bölgelerin hasarı, dirençleri ve mağaraların içi yok.
- Ok, büyü ve yaratıkların görüşü binaların içinden geçiyor; binaların canı yok. Dövüşle birlikte kararlaştırılacak.
- İnşa ederken saldırıya uğrayınca araç kendiliğinden bırakılsın mı, yoksa sağ tıkla mı bırakılsın (şimdi böyle)?

## Eksikler

- Çapraz (ön çapraz, arka çapraz) çizim yok; çaprazda yan, ön ya da arka görünüş kullanılır.
- Savaşçının önden ve arkadan kılıç kareleri eldeki çizimlerden kol döndürülerek yapıldı.
- Ok, büyü, şişe ve dalgalar kodla çizilen geçici efektlerdir.
- Yaratıkların yürüyüşü çizildi, saldırı ve ölüm çizimleri yok. Birçok nesne hâlâ kodla çizilmiş yer tutucudur.
- Köy çizimleri yer tutucudur; ana bina, sur, kapı ve boss çizimleri üretilecek (liste yukarıda).
- Haritanın otomatik testi yok (köyün var); sahne Unity içinde `harita-dene` ile gezilerek denendi.

Karakter animasyonları, karakterler, kule, çadır ve boynuzlu yaratık AI ile üretildi (ElevenLabs, gpt-image-2.6-sunburst); Derin Kâhin ile Araf'ın bütün görselleri de onunla; öteki karakterlerin yetenek ve ağaç görselleri, portreler, menü ve yükleme resimleri Higgsfield ile. Ekipman, silah atlası ve envanter zemini Imagegen ile üretildi. [İstemler](EnvanterGorselleri.md). Steam beyanına yazılmalı.
