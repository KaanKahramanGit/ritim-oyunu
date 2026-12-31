# Karakter yetenekleri, seviye ve mana

**Durum:** kodda var (`s1-skill-tree` dalı). **Ekip onayı bekliyor**, çünkü `Dovus.md` dosyasındaki üç maddeyle çakışıyor:
"aktif yetenekler eşyadan gelir", "class'lar güç değil çeşitlilik verir" ve "bir oyuncuda kaç yetenek olsun?" (AÇIK).
Bütün sayılar başlangıç değeridir; yetenekler ve ultiler deneme için seçildi.

## Kurallar

- Yetenekler **1, 2, 3** tuşlarında, **ulti 4** tuşunda. Karakter seçimi **F1-F8** oldu (yalnız deneme için).
- Bir koşuda en çok **50 seviye**. Seviye oyuncunundur; ulti derecesi ve ustalık seçimi karaktere özeldir.
- **Pasif** 1. seviyede açıktır ve her seviyede büyür. Yetenekler 2, 4 ve 6. seviyede, ulti 10. seviyede açılır.
- Ulti 1. dereceyle gelir. 20, 30, 40 ve 50. seviyeler birer **ulti puanı** verir; her derece ultiyi %15 güçlendirir.
- Açılan yetenek her seviyede %0,5 güçlenir. Pasif ağaçtaki "yetenek gücü", "yetenek bekleme hızı" ve "ulti gücü" node'ları ile karaktere uygun hasar node'ları da işler.
- **Ustalık:** 50. seviyede her karakterin bir yeteneği iki yeni halden birine dönüşür. Seçim istenince değiştirilir.
- Çıkış yapınca ya da başka base'e geçince koşu yenilenir, seviye 1'e döner.

**Mana ve dinlenme**
- Yetenekler stamina değil **mana** harcar. Mana 100'dür; ağaç, INT ve pasifler artırır.
- **Deneme sürümünde mana gitmez:** `Ayarlar/DovusAyarlari.asset` içindeki **Free Mana** açıktır. Can bedeli ve bekleme süreleri işler. Mana dengesini denemek için ve asıl oyunda kapatılmalı.
- Savaş dışında saniyede **1 can ve 1 mana** dolar. 6 saniye boyunca hasar almamak ve vermemek gerekir; uzaktan vurulan ok ve süren zehir de sayılır.

**Dövüşle ilişkisi**
- Hasar veren her yeteneğin en az 0,5 sn hazırlığı vardır ve vuracağı yer yerde görünür. Yalnız kaçış yetenekleri hızlıdır (Geri Sıçrama 0,15 sn, Işınlanma 0,25 sn).
- Hazırlıktaki yetenek saldırı gibi sağ tıkla iptal edilir ve darbeyle kesilir.
- Yetenek tam imlece gider; imleç arkadaysa önce gövde döner (0,15 sn).
- **Dash (Boşluk) ile:** hazırlıktaki ya da çıkan yetenek dash ile kesilmez; önce sağ tıkla iptal edilir. Yetenek biterken basılan dash hemen ardından çıkar. Koşu tuşu basılıyken yetenek atılarak saldırıya dönmez.
- **Çalıda:** hasar veren yetenek karakteri görünür yapar; iyileştirme ve güçlendirme gizliliği bozmaz.
- **Yaratıklara karşı:** her vuruş, dövüşçülere verdiğinin zırhtan önceki hasarı kadar vurur; atılan ya da dönen yetenek aynı vuruşta aynı yaratığa bir kez değer. Yavaşlatma ve zehir canı olan yaratıklara (Dikenli ve deneme kampı) işler; canı olmayan yalnız itilir.
- Sürekli yetenekler (Kasırga'nın ustalıkları, Kar Fırtınası, Sonsuz Ezgi) aynı tuşa yeniden basınca, can ya da mana bitince durur. Bekleme süresi durunca başlar. Canla dönen Kasırga son canı yemez.

## Yetenekler

| Karakter | Pasif (her seviye) | 1 | 2 | 3 | 4 (ulti) |
| --- | --- | --- | --- | --- | --- |
| Savaşçı | yakın dövüş hasarı | Yarma | Atılma | Kasırga | Ezici Sıçrayış |
| Koruyucu | zırh | Kalkan Darbesi | Siper | Yer Yarığı | Yıkılmaz Kale |
| Suikastçı | bitirici, hareket hızı | Gölge Hamlesi | Zehirli Bıçak | Duman | Gölge İnfazı |
| Avcı | saldırı hızı | Üçlü Ok | Geri Sıçrama | Delici Ok | Ok Yağmuru |
| Büyücü | büyü hasarı, mana | Alev Topu | Buz Halkası | Işınlanma | Meteor |
| Savaş davulcusu | stamina dolma, dostlara güç | Şok Vuruşu | Şifa Vuruşu | Hızlı Tempo | Savaş Marşı |
| Simyacı | zehir hasarı | Asit Şişesi | Şifa İksiri | Yapışkan Karışım | Veba Bulutu |
| Usta | can, toplama hızı | Çekiç Savurma | Acil Tamir | Kıvılcım Bombası | Örs Darbesi |

**Birbirine benzeyenler ayrıldı (31 Aralık 2026).** Suikastçının ultisi ile Savaşçının Kasırga'sı aynı dönüştü; Koruyucunun ve Ustanın yer vuruşları da öyle.

| Yetenek | Yeni hali | PvE | PvP |
| --- | --- | --- | --- |
| Gölge İnfazı (Suikastçı 4) | Kendisi silikleşir, gölge kopyaları 1,5 saniyede alanı beş kez biçer, zehir bırakır. Sürerken ona vurulamaz, hızlı yürür | Sürünün içine girip toplu hasar | Hazırlığı görülür, alandan çıkan kurtulur |
| Duman (Suikastçı 3) | 4 saniye **görünmez** olur, hızlanır; vurunca, vurulunca ya da yetenek kullanınca biter. İlk vuruşu %25 güçlüdür | Yaratıklar izini kaybeder | Kaçış ya da arkadan giriş; duman yerini belli eder |
| Yer Yarığı (Koruyucu 3) | Önünde 6 metrelik dar yarık, sersemletir ve yavaşlatır | Dizilenleri birlikte vurur | Kaçanı tutar, yana adım atan kurtulur |
| Acil Tamir (Usta 2) | Can verirken zehri ve yavaşlatmayı da siler | Zehre karşı | Simyacı ve zehirci build'e karşı |

Kasırga'da yalnız Savaşçı döner. Her karakterin izi kendine özgüdür: Suikastçı gölge, Koruyucu kalkan ve kale, Usta örs ve kıvılcım, davulcu davul halkası, Büyücü buz ve krater, Avcı ok, Simyacı asit.

| Karakter | Ustalaşan | Seçenek 1 | Seçenek 2 |
| --- | --- | --- | --- |
| Savaşçı | Kasırga | **Kan Kasırgası:** durdurana kadar döner, can yer | **Bitmeyen Kasırga:** durdurana kadar döner, mana yer |
| Koruyucu | Siper | Kale Siperi: daha uzun ve sağlam, ağır yürür | Yürüyen Siper: hızlanır, sendelemez |
| Suikastçı | Gölge Hamlesi | Kan Hamlesi: canla ödenir, çok sert keser | Seri Hamle: neredeyse beklemesiz, çok mana |
| Avcı | Üçlü Ok | Beşli Ok: geniş yelpaze | Delici Üçlü: dar, içinden geçer |
| Büyücü | Buz Halkası | Kar Fırtınası: sürekli, mana yer | Buz Hapsi: neredeyse yerine çiviler |
| Savaş davulcusu | Şifa Vuruşu | Sonsuz Ezgi: sürekli can, mana yer | Büyük Şifa: canı tek vuruşta verir |
| Simyacı | Asit Şişesi | Asit Gölü: yerde kalır | Patlayıcı Asit: tek büyük patlama |
| Usta | Kıvılcım Bombası | Küme Bombası: dört küçük patlama | Ağır Bomba: geç patlar, savurur |

Hasar, menzil, süre, mana ve beklemeler: `Ayarlar/KarakterYetenekleri.asset`.

## AÇIK

- **Seviye nasıl kazanılacak?** Yaratıklardan yalnız Dikenli'nin canı var, deneyim puanı yok. Şimdilik "+1 seviye" ve "+10 seviye" deneme düğmeleri var.
- Seviye kazanınca ağaç puanı da gelsin mi?
- Aktif yetenek karakterden mi, eşyadan mı, ikisinden mi gelsin?
- Dostlara verilen güçler, takım kuralları gelene kadar yalnız davulcunun kendisine işler.

## Kod

| Yer | İçinde ne var |
| --- | --- |
| `Game/Combat/Sim/AbilitySettings.cs` | bir yeteneğin sayıları ve biçimleri |
| `Game/Combat/Sim/CombatSimAbilities.cs` | mana, bekleme, hazırlık, darbe, etkiler, dinlenme |
| `Game/Skill/Sim/HeroSettings.cs`, `HeroSim.cs` | karakterlerin yetenekleri; seviye, ulti derecesi, ustalık |
| `Harita/Kod/HaritaBeceri.cs` | tuşlar, ekranın altındaki çubuk, hangi anda hangi görüntünün çıkacağı |
| `Harita/Kod/HaritaBeceriCizim.cs` | karakterin yetenek kareleri, yere serilen ve ayakta duran efektler, mermiler |
| `Harita/Resources/Harita/AtlasBeceri*.png` | her karakterin yetenek kareleri: 4 yetenek, 3 yön, 6 kare |
| `Harita/Resources/Harita/AtlasEfekt.png`, `BeceriSimge.png` | efektler ve mermiler; simgeler |
| `Tools/Harita/yetenek_paketle.ps1` | tek tek çizimleri yukarıdaki dokulara dizer |

**Çizimler:** kareler, efektler ve simgeler yapay zekayla (Higgsfield) üretildi; karakterlerin eldeki çizimleri örnek verildi. Bir çizimi değiştirmek için yenisini aynı adla bir klasöre koyup paketleyiciyi çalıştırın; beklediği adlar dosyanın başında yazar. Ham çizimler depoda değildir.

`harita-dene` komutları: `beceri seviye <kaç>`, `beceri ulti`, `beceri usta <0/1>`, `beceri bas <1-4>`, `beceri uzak <metre>`, `beceri kosu`, `beceri bak`.
