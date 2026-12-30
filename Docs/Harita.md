# Harita ve karakterler

Hızlı işler sohbetinde denenen harita ve sekiz karakter. Hepsi `Assets/RitimOyunu/Harita`
klasöründe ve kendi sahnesindedir. Base'lerdeki köyün kuralları `Game/Town` ve `Game/Koy` klasörlerinden gelir.

## Açmak

Unity'de **Ritim Oyunu > Harita sahnesini aç**, sonra Play. Harita yalnız Play'deyken kurulur, öncesinde sahne boştur.

| Tuş | İş |
| --- | --- |
| WASD / oklar, Shift | yürü, koş |
| Sol tık | karakterin saldırısı; inşa aracı seçiliyken inşa |
| Sağ tık | inşa aracını bırakır |
| Boşluk, R, X, C, H, K | zıpla, takla, dash, eğil, darbe al, öl / kalk |
| 1-8 | karakter seç |
| F | topla, çıkış yap |
| Q, E, tekerlek | kamerayı döndür, yakınlaş; araç seçili ve imleç banttaysa tekerlek bandı çevirir |
| M, I | büyük harita, düğme paneli |

## Neler var

- 960 x 960 birimlik harita: 14 bölge, dağlar, nehirler, göller, mağaralar, yaratık kampları, harabeler.
- Gün döngüsü, yere düşen gölgeler, ateş ışıkları.
- Savaş sisi: gidilmeyen yer karanlık, uzaklaşılan yer son görüldüğü hâliyle kalır.
- Altı base, altı ortak çıkış (4 saatte bir değişir), dokuz kaynak türü, çanta ve base deposu.
- Çarpışma, çalıya ve nesne arkasına saklanma, yaratıkların fark etmesi.
- Sekiz karakter, on hareket, 360 derece yön.
- Her base'de ana bina ve köy alanı: maden, bant, altın (aşağıda).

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

## Kod

| Dosya | İçinde ne var |
| --- | --- |
| `Kod/HaritaVeri.cs` | harita, engel ve karakter verisini okur; geçilebilirlik ve görüş sorguları |
| `Kod/HaritaCizim.cs` | zemin, sprite ağları, malzemeler, efekt ağları |
| `Kod/HaritaOyun.cs` | girdi, gün döngüsü, sis, kaynak, çıkış, çarpışma, yaratıklar |
| `Kod/HaritaSavasci.cs` | bütün karakterlerin hareketleri ve yönü |
| `Kod/HaritaSaldiri.cs` | saldırılar, mermiler, dalgalar |
| `Kod/HaritaArayuz.cs` | deneme arayüzü (IMGUI) |
| `Kod/HaritaKoy.cs` | köyü haritaya bağlar: fare, inşa menüsü, çarpışma, sis |
| `Editor/HaritaMenu.cs` | sahne menüsü, doku ayarları, köprü komutları `sahne-harita` ve `harita-dene` |
| `Resources/Harita` | dokular, harita verisi, gölgelendiriciler |

Eksen: haritada `(x, y, yükseklik)`, Unity'de `(x, yükseklik, -y)`. Projenin görüntü ayarları değişmedi;
4x kenar yumuşatma yalnız sahne oynarken, ayarın bir kopyasıyla açılır.

Yeni karakter paketi: `Tools/Harita/karakter_paketle.py`. Haritanın tarayıcıdaki ilk hâli: `Tools/Harita/onizleme`
(klasörde `python3 -m http.server` çalıştırıp açın; yeni yedi karakterin animasyonları orada yok).

## Köy

Base'ine yakınken sağ altta inşa menüsü çıkar. Kurallar kasabanınkilerin aynısıdır; altın, F ile toplanan kaynaklardan ve
çantadan ayrıdır. Bütün köyler aynı dünya saatiyle işler, oyuncu uzaktayken de üretir. Sayılar `Game/Koy/Sim/VillageSettings.cs`
dosyasındadır, başlangıç değeridir:

| Değer | Şimdi | Neden |
| --- | --- | --- |
| hücre | 2 birim | karakterin gövdesi 1,2 birim; bir hücrelik aradan rahat geçer. Ana bina 6 birim, eski çadır kadar |
| inşa yarıçapı | 13 birim | base düzlüğü ve taş halka 14 birimde |
| cevher yatağı | base başına 2, her biri 2x2 hücre | ana binadan ve birbirinden en uzak yerler; harita dosyasından hesaplanır, rastgele değildir |

Su, dağ, ağaç, kaya, kaynak noktaları, bayrak direği, kütük, kuzeydeki kapı ve önündeki 6 birimlik yol inşaya kapalıdır. Ana bina,
base ortasındaki ateşin ve çadırların yerini aldı. Başkasının köyü yalnız görüş alanında görünür; uzaklaşınca akılda ana binası kalır.

`harita-dene` komutları (hücreler ana binanın ortasına göre, x doğu, y kuzey): `koy arac maden|bant|yik|yok`, `koy koy x y`,
`koy surukle x1 y1 x2 y2`, `koy cevir x y`, `koy durum`.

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

Haritada saldırı; alt menüden inşa aracı seçiliyken bina kurma. Sağ tık aracı bırakır, sol tık yeniden saldırı olur.

### 5. Davulcu kalıyor

Savaş davulcusu destek karakteridir: healer / priest gibi düşünülür. İyileştirmenin nasıl çalışacağı, can ve dövüş
konuşulurken kararlaştırılacak.

### 6. Köy ana haritanın içinde büyür

Ayrı bir kasaba haritası olmayacak. Ana haritada her oyuncunun bir **ana binası** olur; oyuncu köyünü Age of Empires'taki gibi
bu binanın etrafında büyütür. `Kasaba` sahnesi yalnız kuralları denemek içindir. Köy alanının ne kadar ve nasıl
genişleyeceği sonra kararlaştırılacak.

### 7. Sonraya bırakılanlar

Oyunun adı ve inşaat süresi, iş ilerlerken kararlaştırılacak.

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

## Hâlâ açık

- Can ve hasar yok: vurulan yaratık yalnız geri itilir.

## Eksikler

- Çapraz (ön çapraz, arka çapraz) çizim yok; çaprazda yan, ön ya da arka görünüş kullanılır.
- Savaşçının önden ve arkadan kılıç kareleri eldeki çizimlerden kol döndürülerek yapıldı.
- Ok, büyü, şişe ve dalgalar kodla çizilen geçici efektlerdir.
- Yaratıkların tek duruşu var, animasyonu yok. Birçok nesne hâlâ kodla çizilmiş yer tutucudur.
- Köy küplerle çizilir; ana bina, maden, bant ve cevher çizimleri üretilecek. Ok ve büyü binaların içinden geçer.
- Haritanın otomatik testi yok (köyün var); sahne Unity içinde `harita-dene` ile gezilerek denendi.

Karakter animasyonları, karakterler, kule, çadır ve boynuzlu yaratık AI ile üretildi (ElevenLabs, gpt-image-2.6-sunburst). Steam beyanına yazılmalı.
