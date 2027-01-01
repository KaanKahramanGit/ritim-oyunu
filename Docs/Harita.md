# Harita ve karakterler

Hızlı işler sohbetinde denenen harita ve sekiz karakter. Hepsi `Assets/RitimOyunu/Harita`
klasöründe ve kendi sahnesindedir. Köyün kuralları `Game/Town` ve `Game/Koy` klasörlerinden gelir.

## Açmak

Unity'de **Ritim Oyunu > Harita sahnesini aç**, sonra Play. Harita yalnız Play'deyken kurulur, öncesinde sahne boştur.
Önce yükleme ekranı, sonra açılış filmi (bir tuş geçer), sonra ana menü gelir; **Oyna** base'de, **Kampın kapısında başla** kampın önünde başlatır.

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
| F | topla, çıkış yap; kampın kapısını ve sandığını açar; ağacın yanında basılı tutunca keser, oltayla su kenarında balık tutar |
| Q, E, tekerlek | kamerayı döndür, yakınlaş; araç seçili ve imleç banttaysa tekerlek bandı çevirir |
| 5, 6 | can ve mana iksirleri |
| M, Tab | büyük harita (tıklayınca ışınlanır, yanında bölge ve boss listesi), düğme paneli |
| T | farenin olduğu yere ışınlan (test) |
| P | pasif yetenek ağacı ([Yetenek.md](Yetenek.md)) |
| Esc | açık sayfayı kapatır, inşa aracını bırakır; hiçbiri yoksa menüyü açar |
| N, R | kampın kapısına git (oradayken basınca deneme alanına); deneme alanını ya da bitmiş kampı yenile |
| B, Y | ana bina sergisi (32 çizim), yaratık sergisi (12 tür); tekrar basınca kampa dönülür |

## Neler var

- 2400 x 2400 birimlik harita, 42 bölge (aşağıda). Dağlar, nehirler, göller, 361 kamp, 156 mağara kapısı, 8 boss yeri, harabeler, kuleler.
- Gün döngüsü, yere düşen gölgeler, ateş ışıkları.
- Savaş sisi: gidilmeyen yer karanlık, uzaklaşılan yer son görüldüğü hâliyle kalır. **Test modunda kapalı başlar.**
- Altı base, ortak çıkışlar (4 saatte bir değişir), altı kaynak türü (lif, kil ve şifalı ot 31 Aralık 2026'da kalktı) ve balık, çanta ve base deposu.
- Çarpışma, çalıya saklanma, ağaç kesme, 12 tür yaratık (aşağıda).
- Sekiz karakter, on hareket, 360 derece yön.
- Oyuncunun seçtiği yere bir kez kurduğu ana bina ve köyü: conveyor ve altın (aşağıda).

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
kuşatmada maden ve bant durur. On vuruş sürüyü dağıtır. Dikenli yolda öldürülürse baskın olmaz, kamp ertesi sabah yenisini yollar.
Haritada dolaşan yaratıklar henüz oyuncunun canını azaltmaz ve Dikenli dışındakiler ölmez. Kamptakiler saldırır ve ölür.

## Kod

| Dosya | İçinde ne var |
| --- | --- |
| `Kod/HaritaVeri.cs` | harita, engel ve karakter verisini okur; geçilebilirlik ve görüş sorguları |
| `Kod/HaritaCizim.cs` | zemin, sprite ağları, malzemeler, efekt ağları |
| `Kod/HaritaOyun.cs` | girdi, gün döngüsü, sis, kaynak, çıkış, çarpışma |
| `Kod/HaritaBolge.cs` | element bölgeleri, yapılar, hava, ışınlanma |
| `Kod/HaritaAgac.cs` | ağaç kesmeyi haritaya bağlar |
| `Kod/HaritaYaratik.cs` | yaratıkları haritaya bağlar, yaratık sergisi |
| `Kod/HaritaSavasci.cs` | bütün karakterlerin hareketleri ve yönü |
| `Kod/HaritaSaldiri.cs` | saldırılar, mermiler, dalgalar |
| `Kod/HaritaEnvanter.cs` | envanter, iksir göstergeleri, nadirlik renkleri ve mod açıklamaları |
| `Kod/HaritaEsya.cs` | eşyaları haritaya bağlar: çanta, eldeki silah, uçan balta, fener, olta |
| `Kod/HaritaBina.cs` | ana bina sergisi (yalnız ön izleme, kural içermez) |
| `Kod/HaritaArayuz.cs` | deneme arayüzü (IMGUI) |
| `Kod/HaritaKoy.cs` | köyü haritaya bağlar: fare, inşa menüsü, çarpışma, sis |
| `Kod/HaritaSinematik.cs` | açılış filmi ve menünün arkasındaki döngü; video yoksa menü resimle açılır |
| `Kod/HaritaAnaMenu.cs` | yükleme ekranı, ana menü, karakter seçme, Esc menüsü |
| `Kod/HaritaAyar.cs` | oyuncunun ayarları ve sayfası |
| `Kod/HaritaKamp.cs` | deneme alanı, can çubukları, hasar sayıları |
| `Kod/HaritaKampSavas.cs` | kamp: yeri, çitleri, kapıları, saldırı uyarıları, tecrübe topları, anahtar, sandık |
| `Kod/HaritaYetenek.cs` | pasif yetenek ağacının ekranı ve oyuna bağlantısı |
| `Editor/HaritaMenu.cs` | sahne menüsü, doku ayarları, köprü komutları `sahne-harita` ve `harita-dene` |
| `Resources/Harita` | dokular, harita verisi, gölgelendiriciler |

Eksen: haritada `(x, y, yükseklik)`, Unity'de `(x, yükseklik, -y)`. Projenin görüntü ayarları değişmedi;
kenar yumuşatma (ayarlardan, başta 4x) yalnız sahne oynarken, ayarın bir kopyasıyla açılır.

Haritayı `Tools/Harita/uret.py` üretir, `orman.py` ağaç ekler (`uret.py` yeniden çalışırsa o da bir kez daha çalıştırılır).
`parca.py` ve `isle.py` bölge objelerini çizimlerden keser; kullandıkları ham çizimler depoda değildir.

Yeni karakter paketi: `Tools/Harita/karakter_paketle.py`. Haritanın tarayıcıdaki ilk hâli: `Tools/Harita/onizleme`
(klasörde `python3 -m http.server` çalıştırıp açın; yeni yedi karakterin animasyonları orada yok).

## Köy

Oyuna başlangıç kampında, köysüz başlanır. Sağ alttaki menüden **Ana bina** seçilip haritada istenen yere tıklanır, küçük bir
onaydan sonra kurulur. Hak tektir: ana bina taşınmaz, yıkılmaz, ikinci kez kurulmaz. Ücretsizdir ve 10 saniyede biter; bu sırada
gezilebilir. Bitince conveyor ve yık açılır (köyün yakınındayken).

Yer seçerken 3x3'lük yer, köy alanının sınırı ve alana giren altın madenleri görünür; yeşil uygun, kırmızı değil, nedeni menüde yazar.
Uygun yer: su, dağ, ağaç, kaya, saklanma çalısı, kaynak, kamp, çıkış, mağara, harabe gibi yerlerin dışında, düz ve karaktere en çok 12 birim uzakta olan yerdir. Bina konunca karakter ağaç, su ve bina arasında kapalı kalacaksa kurulmaz ("Çıkışını kapatır"; hesap
`Game/Koy/Sim/WalkMap.cs`). Haritanın %12'si, yürünür karanın %17'si uygundur; asıl engel
ağaçlardır. Yine de yürünen noktaların %97'sinde 12 birim içinde uygun bir yer vardır.

Binaların altında kalan ot, saz ve çiçek çizilmez, yıkınca geri gelir. Ölü karakter kuramaz ve inşa edemez. Köyün iki haritada da
çerçeveli kamp simgesiyle görünür.

Bant kuralları kasabanınkilerin aynısıdır. Köy dünya saatiyle işler: oyuncu
uzaktayken, çıkış yapınca ya da başlangıç kampı değişince de yerinde kalır ve üretir. Sayılar `Game/Koy/Sim/VillageSettings.cs`
dosyasındadır, başlangıç değeridir:

| Değer | Şimdi | Neden |
| --- | --- | --- |
| hücre | 2 birim | karakterin gövdesi 1,2 birim; bir hücrelik aradan rahat geçer. Ana bina 6 birim, çadır kadar |
| inşa yarıçapı | 40 birim | conveyor uzaktaki madene yetişsin; büyüme kuralı sonra |
| eğim sınırı | ana binanın altında 1 birim | bina havada ya da gömülü durmasın |

### Altın

**Beklemekle artmaz.** Haritada ne varsa odur; biten nokta ve maden yenilenmez.

| Nereden | Nasıl | Ne kadar |
| --- | --- | --- |
| Altın noktası (80 tane) | F ile toplanır, çantaya girer | bir alışta 5 |
| Altın madeni (69 tane) | conveyor ile ana binaya bağlanır, elle toplanmaz | başlangıç kamplarının yakınındaki ikişer maden 100, ötekiler 150-300; saniyede 1 |
| Ölen oyuncu | üstündeki altının **hepsi** yere düşer, üstünden geçen alır | taşıdığı kadar |
| Yaratık, boss, kamp sandığı | ölünce ya da açılınca yere düşer | 1-5, 60-75, 100 |

- Çantadaki altın ölünce düşer. Ana binanın yanında F ile bırakılan altın güvendedir ve köyün altınıdır; conveyor ondan ödenir.
- Madene conveyor aracıyla basılıp ana binaya sürüklenir. Bağlanmayan maden boşalmaz. Maden yıkılamaz, üstüne bina konmaz.
- Madenlerin yeri tohumdan seçilir (`GoldMines.cs`), harita sabitken hep aynıdır. Hepsinin yakınında ana binaya yer vardır.
- Online odada da altın düşer ve toplanır; yere kimin ne bıraktığına oda sahibi karar verir. Toplama ve köy odada hâlâ kapalı.
- Sayılar `Harita/Resources/Harita/AltinAyarlari.asset` dosyasında, yaratıkların ve sandığınki `YaratikAyarlari` içindedir.

Ana binanın seviyesi ve inşaat süreleri `MainBuilding.cs` dosyasındadır; şimdilik yalnız seviye 0 var.

**Çizimler.** PNG'ler `Assets/RitimOyunu/Game/Koy/Unity/Resources/Koy/Cizim` klasörüne aşağıdaki adlarla konur; dosya yoksa kodla
boyanan yer tutucu görünür. İçe aktarma ayarları kendiliğinden yapılır. Boylar ve ayak noktaları `Game/Koy/Sim/ArtTable.cs` dosyasındadır.
Hepsi saydam zeminli PNG, eni ve boyu 4'ün katıdır.

| Dosya | Piksel | Dünyada | Nasıl çizilir |
| --- | --- | --- | --- |
| `ana-bina-0.png` (sonra `-1`, `-2`...) | 1024x1024 | resmin eni 8,5 birim | önden, 48 derece yukarıdan; tabanı yuvarlak ya da sekizgen, ayağı alt ortada, alttan %4 boşluk |
| `ana-bina-insaat.png` | 1024x1024 | 8,5 birim | ana binayla aynı yer ve taban |
| `cevher.png` | 128x128 | 0,9 birim | önden, ayağı alttan %10 |
| `duman.png` (istenirse) | 128x128 | 0,8 birim | yumuşak top, ortadan |
| `bant-duz.png` | 256x256 | bir hücre, 2x2 birim | tam tepeden; akış alttan üste, üst ve alt kenarı kesintisiz |
| `bant-kose.png` | 256x256 | bir hücre | tam tepeden; soldan girer, üstten çıkar (sağdan giriş aynalanır) |
| `bant-uc.png` | 256x256 | bir hücre | tam tepeden; alttan gelir, üstte biter |

Akış oku ve kırmızı açık uç işareti kodla çizilir, resimlere konmaz. Gölge ve ışık da oyundan gelir.

`harita-dene` komutları: `koy uygun x y` (nedenini yazar), `koy kur x y` (onay sormaz; ikisi de harita noktası), `koy durum`. Köy
kurulunca, hücreler ana binanın ortasına göre (x doğu, y kuzey): `koy arac ana|bant|yik|yok`, `koy koy x y`,
`koy surukle x1 y1 x2 y2`, `koy cevir x y`.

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

31 Aralık 2026'da istendi ve eklendi, **ekip onayı bekliyor**. Base'e yakın, düz ve boş bir yere kurulur; yer yalnız haritaya bağlıdır.

1. **Meydan:** kapının önü. **N** buraya getirir, kampta ölen burada kalkar. Çitin dışıdır, oyuncular burada birbiriyle dövüşebilir;
   tek kişilikte deneme rakibi de burada bekler.
2. **Kapı (F):** açılınca savaş başlar. Avluda çadırlar ve kırılabilen 8 kutu vardır; kutular biraz tecrübe bırakır.
3. **Dört dalga:** önce 3 Yavru, sonra Tosvuran ve Dikenli de katılır, her dalga öncekinden güçlüdür.
4. **Boss:** dalgalar bitince iç kapı açılır, Koca Boynuz uyanır. Yer sarsar, hücum eder, oyuncuların üstüne gök taşı düşürür.
   Canının yarısından sonra hızlanır.
5. **Anahtar ve sandık:** boss anahtar düşürür, üstünden geçen alır. Arkadaki sandık onunla açılır. Anahtarı taşıyan ölürse anahtar yere düşer.

- **Saldırılar yerde görünür:** kızıl alan dolunca vurur. Alandan çıkan ya da o anda dash atan hasar yemez. Düz vuruş bloklanır, yetenek bloklanmaz.
- **Tecrübe:** ölen yaratık, kutu ve sandık yere sarı ışık topları bırakır. Üstünden geçen alır; odada paylaşılmaz.
- Yaratıklar çitin dışından vurulamaz, kapıdan çıkanın da peşini bırakır. Oklar ve yaratıklar çitten geçmez.
- Kampta 20 saniye ayakta kimse kalmazsa kapı kapanır, kamp baştan kurulur. Biten kampı R, yarıdakini sağdaki düğme yeniler.
- Kapı açılırken yakındaki her ek oyuncu yaratıkların canını %60 artırır.

Kurallar `Game/Yaratik/Sim/CampSim.cs` ve `CreatureSim.Fight.cs`; dalgalar, saldırılar ve tecrübe `Ayarlar/YaratikAyarlari.asset` içinde Camp ve Arms.
`harita-dene`: `kamp savas kapi|sandik|sifirla|kes|boss <hasar>|yer <doğu> <kuzey>`.

## Deneme alanı

Base'in yakınındaki en düz, en boş yere kurulur: bir ailenin bossu ve beş sıradan yaratığı. Üç aile arasında ekrandan geçilir,
**R** ya da düğme baştan kurar, sağdaki **Deneme alanı** düğmesi oraya götürür. Yerlerinde dururlar, itilince geri dönerler, baskına
katılmazlar. **Saldırıyorlar: açık / kapalı** düğmesi açılınca yaklaşanı hedef alır, düz vuruşlarını ve yeteneklerini kullanırlar; 12 türün hepsinin saldırısı var. Can çubuğu, uçan hasar sayıları ve saniyedeki hasar görünür. Canları: `YaratikAyarlari` > Trial Health.
Kurallar `Game/Yaratik/Sim/CreatureSim.Trial.cs`, ekran `Harita/Kod/HaritaKamp.cs`.

## Menüler ve ayarlar

- Yükleme aşama aşama yapılır, çubuk gerçek ilerlemeyi gösterir. Bir aşama hata verirse ekranda hangisi olduğu yazar.
- Açılış filmi oyuna her girişte oynar (editörde her Play), oyundan menüye dönünce oynamaz. Sahnesi (orman, doğan güneş, Koca Boynuz'un kalesi, ufukta Kök ve Taş yaratıklarının kaleleri, kükreme, tepedeki sekiz karakter) kullanıcının tarifidir; tema için **ekip onayı bekliyor**. Yeniden çekmek: `Tools/Sinematik/README.md`.
- Ana menüde dünya henüz başlamamıştır. **Esc menüsünde dünya durmaz**, çünkü oyun çevrim içi olacak.
- Ana menüye dönünce sahne baştan kurulur, koşudan hiçbir şey kalmaz. İlerleme henüz kaydedilmiyor.
- Ayarlar bilgisayarda saklanır: ekran, çözünürlük, VSync, kare sınırı, kenar yumuşatma, oyun içi yazı boyu, ses, ışık, kenar ışığı, hasar sayıları.
  Ekran ve çözünürlük yalnız derlenmiş oyunda değişir.
- Oyunun adı seçilince `HaritaAnaMenu.cs` başındaki `OyunAdi` değişecek. Şimdiki "Adsız Oyun" yer tutucudur.
- `Harita.unity` derleme listesine eklendi.
- `harita-dene` komutları: `menu oyna|kamp|esc|ana|durum`, `menu sayfa Karakter|Ayarlar|Nasil|Kok`, `menu film`, `menu film gec`. Öteki komutlar menüyü kendiliğinden geçer.

## Hâlâ açık

- Açılış filminin müziği koddan çalınan geçici müziktir; yaratıkların kükremesi başka bir oyundan (Roblox DOORS) alınmış geçici sestir. Yayımdan önce ikisi de değişecek.
- Haritada dolaşanlardan yalnız Dikenli'nin canı var (36); ötekiler vurulunca itilir ve ailesine göre tepki verir, oyuncuya hasar vermez. Kamptaki kurallar onlara da gelsin mi?
- Yavaşlatma ve zehir yalnız canı olanlara (Dikenli, kamp ve deneme alanı) işliyor.
- Kampın sandığından şimdilik yalnız tecrübe çıkar. Eşya gelince ne çıksın? Haritada kaç kamp olsun?
- Bölgelerin hasarı, dirençleri ve mağaraların içi yok.
- Ok, büyü ve yaratıkların görüşü binaların içinden geçiyor; binaların canı yok. Dövüşle birlikte kararlaştırılacak.
- İnşa ederken saldırıya uğrayınca araç kendiliğinden bırakılsın mı, yoksa sağ tıkla mı bırakılsın (şimdi böyle)?

## Eksikler

- Çapraz (ön çapraz, arka çapraz) çizim yok; çaprazda yan, ön ya da arka görünüş kullanılır.
- Savaşçının önden ve arkadan kılıç kareleri eldeki çizimlerden kol döndürülerek yapıldı.
- Ok, büyü, şişe ve dalgalar kodla çizilen geçici efektlerdir.
- Yaratıkların yürüyüşü çizildi, saldırı ve ölüm çizimleri yok. Birçok nesne hâlâ kodla çizilmiş yer tutucudur.
- Köy çizimleri yer tutucudur; ana bina, maden, bant ve cevher çizimleri üretilecek (liste yukarıda). Ok ve büyü binaların içinden geçer.
- Haritanın otomatik testi yok (köyün var); sahne Unity içinde `harita-dene` ile gezilerek denendi.

Karakter animasyonları, karakterler, kule, çadır ve boynuzlu yaratık AI ile üretildi (ElevenLabs, gpt-image-2.6-sunburst); Derin Kâhin ile Araf'ın bütün görselleri de onunla; öteki karakterlerin yetenek ve ağaç görselleri, portreler, menü ve yükleme resimleri Higgsfield ile. Ekipman, silah atlası ve envanter zemini Imagegen ile üretildi. [İstemler](EnvanterGorselleri.md). Steam beyanına yazılmalı.
