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

1. **Ritim oyundan kalkıyor.** Haritadaki serbest gezme kalıyor; ızgarada vuruşa bağlı hareket kullanılmayacak.
2. **Sol tık:** haritada saldırı, kasabada bina kurma. İkisi arasında nasıl geçileceğine sonra bakılacak.

### Ritim kalkınca elden geçecekler

Bu dalda ritim kodu silinmedi; ne zaman ve nasıl kaldırılacağı ana sohbette planlanmalı.

- `Sim`, `Unity` ve `Game` klasörlerindeki vuruş saati, tempo, gecikme ayarı ve ritimli hareket; `VurusSaati` ve `Hareket` sahneleri.
- Kasaba: inşa ve bantlar şu an vuruşla ilerliyor (`BeatPipeline`), yerine normal zaman gerekir.
- README'deki oyun tanımı ve çalışma adı.
- Haritadaki "Ritim taşları" noktaları ve Savaş davulcusunun rolü: isim ve anlam olarak ritme dayanıyor, kod olarak bağlı değiller.

### Hâlâ açık

- Can ve hasar yok: vurulan yaratık yalnız geri itilir.

## Eksikler

- Çapraz (ön çapraz, arka çapraz) çizim yok; çaprazda yan, ön ya da arka görünüş kullanılır.
- Savaşçının önden ve arkadan kılıç kareleri eldeki çizimlerden kol döndürülerek yapıldı.
- Ok, büyü, şişe ve dalgalar kodla çizilen geçici efektlerdir.
- Yaratıkların tek duruşu var, animasyonu yok. Birçok nesne hâlâ kodla çizilmiş yer tutucudur.
- Otomatik test yok; sahne Unity içinde `harita-dene` ile gezilerek denendi.

Karakter animasyonları, karakterler, kule, çadır ve boynuzlu yaratık AI ile üretildi (ElevenLabs, gpt-image-2.6-sunburst). Steam beyanına yazılmalı.
