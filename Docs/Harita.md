# Harita ve karakterler

Hızlı işler sohbetinde denenen harita ve sekiz karakter. Ritim ve kasaba kodundan bağımsızdır:
hepsi `Assets/RitimOyunu/Harita` klasöründe ve kendi sahnesinde durur.

## Açmak

Unity'de **Ritim Oyunu > Harita sahnesini aç**, sonra Play. Harita yalnız Play'deyken kurulur, öncesinde sahne boştur.

| Tuş | İş |
| --- | --- |
| WASD / oklar, Shift | yürü, koş |
| Sol tık | karakterin saldırısı |
| Boşluk, R, X, C, H, K | zıpla, takla, dash, eğil, darbe al, öl / kalk |
| 1-8 | karakter seç |
| F | topla, çıkış yap |
| Q, E, tekerlek | kamerayı döndür, yakınlaş |
| M, I | büyük harita, düğme paneli |

## Neler var

- 960 x 960 birimlik harita: 14 bölge, dağlar, nehirler, göller, mağaralar, yaratık kampları, harabeler.
- Gün döngüsü, yere düşen gölgeler, ateş ışıkları.
- Savaş sisi: gidilmeyen yer karanlık, uzaklaşılan yer son görüldüğü hâliyle kalır.
- Altı base, altı ortak çıkış (4 saatte bir değişir), dokuz kaynak türü, çanta ve base deposu.
- Çarpışma, çalıya ve nesne arkasına saklanma, yaratıkların fark etmesi.
- Sekiz karakter, on hareket, 360 derece yön.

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
| `Editor/HaritaMenu.cs` | sahne menüsü, doku ayarları, köprü komutları `sahne-harita` ve `harita-dene` |
| `Resources/Harita` | dokular, harita verisi, gölgelendiriciler |

Eksen: haritada `(x, y, yükseklik)`, Unity'de `(x, yükseklik, -y)`. Projenin görüntü ayarları değişmedi;
4x kenar yumuşatma yalnız sahne oynarken, ayarın bir kopyasıyla açılır.

Yeni karakter paketi: `Tools/Harita/karakter_paketle.py`. Haritanın tarayıcıdaki ilk hâli: `Tools/Harita/onizleme`
(klasörde `python3 -m http.server` çalıştırıp açın; yeni yedi karakterin animasyonları orada yok).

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

### 2. Haritada serbest gezme kalıyor

Bu daldaki hareket geçerlidir: 360 derece, ızgarasız.

### 3. Sol tık

Haritada saldırı, kasabada bina kurma. İkisi arasındaki geçişe sonra bakılacak.

## Ritmi kaldırırken elden geçecekler

Bu dalda ritim kodu **silinmedi**. Kasaba ona bağlı olduğu için silme işi ana sohbette sırayla planlanmalı.

1. **Kasaba** (`Game/Town`): vuruşla ilerleyen akış (`BeatPipeline`, `BeatConductor`) normal zamana geçmeli. Önce bu yapılmalı.
2. **Ortak dünya** (`Game/Sim/World.cs`, `BeatPipeline.cs`): doluluk bilgisi kasabada kullanılıyor, vuruş hattı kısmı kalkmalı.
3. **Ritimli hareket** (`Game/Sim`, `Game/Unity`): `GridMoveSim`, `MoveSession`, `MoveTest...` dosyaları ve `Hareket` sahnesi.
4. **Vuruş saati** (`Sim`, `Unity`): tempo, vuruş, gecikme, metronom ve `VurusSaati` sahnesi.
5. **Testler:** ritim kurallarını sınayan testler ilgili kodla birlikte kalkar, kasaba testleri normal zamana uyarlanır.
6. **README:** oyun tanımı, sahne listesi ve klasör tablosu.
7. **İsim ve anlam:** haritadaki "Ritim taşları" noktaları ve Savaş davulcusu ritim fikrinden geliyor. Kodları ritme bağlı değil,
   çalışmaya devam ederler; kalıp kalmayacakları ya da ne olacakları Kaan'a sorulacak.

## Hâlâ açık

- Can ve hasar yok: vurulan yaratık yalnız geri itilir.

## Eksikler

- Çapraz (ön çapraz, arka çapraz) çizim yok; çaprazda yan, ön ya da arka görünüş kullanılır.
- Savaşçının önden ve arkadan kılıç kareleri eldeki çizimlerden kol döndürülerek yapıldı.
- Ok, büyü, şişe ve dalgalar kodla çizilen geçici efektlerdir.
- Yaratıkların tek duruşu var, animasyonu yok. Birçok nesne hâlâ kodla çizilmiş yer tutucudur.
- Otomatik test yok; sahne Unity içinde `harita-dene` ile gezilerek denendi.

Karakter animasyonları, karakterler, kule, çadır ve boynuzlu yaratık AI ile üretildi (ElevenLabs, gpt-image-2.6-sunburst). Steam beyanına yazılmalı.
