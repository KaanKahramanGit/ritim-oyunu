# Karakter yetenekleri, seviye ve mana

**Durum:** kodda var (`s1-skill-tree` dalı). **Ekip onayı bekliyor**, çünkü `Dovus.md` dosyasındaki üç maddeyle çakışıyor:
"aktif yetenekler eşyadan gelir", "class'lar güç değil çeşitlilik verir" ve "bir oyuncuda kaç yetenek olsun?" (AÇIK).
Bütün sayılar başlangıç değeridir; yetenekler ve ultiler deneme için seçildi.

## Kurallar

- Yetenekler **1, 2, 3** tuşlarında, **ulti 4** tuşunda. Karakter seçimi **F1-F11** oldu (yalnız deneme için).
- Bir koşuda en çok **15 seviye** (31 Aralık 2026'da istek üzerine 50'den indi). Seviye oyuncunundur; ulti derecesi ve ustalık seçimi karaktere özeldir.
- **Tecrübe:** yaratıkların, kutuların ve kampın sandığının yere bıraktığı sarı ışık toplarından gelir; üstünden geçen alır. 2. seviye 20, sonraki her seviye 10 fazla ister (`Xp Per Level`, `Xp Growth`). Bir kampın tamamı tek oyuncuyu 9. seviyeye getirir.
- **Pasif** 1. seviyede açıktır ve her seviyede büyür. Yetenekler 2, 4 ve 6. seviyede, ulti 10. seviyede açılır.
- Ulti 1. dereceyle gelir. 10. seviyeden sonraki her seviye bir **ulti puanı** verir; her derece ultiyi %12 güçlendirir.
- Atlanan her seviye en çok cana **+10** ekler (`Health Per Level`); 15. seviyede toplam +140. En çok manaya da **+5** ekler (`Mana Per Level`, toplam +70). Can ve mananın doluluk oranı korunur. Ağacın can sınırına sayılmaz.
- Açılan yetenek her seviyede %1,75 güçlenir. Seviye sayısı azalınca pasifler de seviye başına büyütüldü: son seviyedeki güç eskisine yakın kaldı. Pasif ağaçtaki "yetenek gücü", "yetenek bekleme hızı" ve "ulti gücü" node'ları ile karaktere uygun hasar node'ları da işler.
- **Ustalık:** 15. seviyede her karakterin bir yeteneği iki yeni halden birine dönüşür. Seçim istenince değiştirilir.
- Çıkış yapınca ya da başka base'e geçince koşu yenilenir, seviye 1'e döner.

**Mana ve dinlenme**
- Yetenekler stamina değil **mana** harcar. Mana 100'dür; seviye, ağaç, INT ve pasifler artırır.
- **Mana harcanır.** `Ayarlar/DovusAyarlari.asset` içinde Free Mana kapalıdır. 6 ile mana iksiri içilir. [İksirler](Esya.md).
- Savaş dışında saniyede **1 can ve 1 mana** dolar. 6 saniye boyunca hasar almamak ve vermemek gerekir; uzaktan vurulan ok ve süren zehir de sayılır.

**Dövüşle ilişkisi**
- Hasar veren her yeteneğin en az 0,5 sn hazırlığı vardır ve vuracağı yer yerde görünür. Yalnız kaçış yetenekleri hızlıdır (Geri Sıçrama 0,15 sn, Işınlanma 0,25 sn). **İstisna (2 Ocak 2027, onaylandı):** Araf'ın düşük hasarlı savunma ve kaçışı, Işık Halkası (8 hasar, 0,3 sn) ile Kanat Hamlesi (10 hasar, 0,15 sn).
- Hazırlıktaki yetenek saldırı gibi sağ tıkla iptal edilir ve darbeyle kesilir.
- Yetenek tam imlece gider; imleç arkadaysa önce gövde döner (0,15 sn).
- **Dash (Boşluk) ile:** hazırlıktaki ya da çıkan yetenek dash ile kesilmez; önce sağ tıkla iptal edilir. Yetenek biterken basılan dash hemen ardından çıkar. Yetenek atılarak saldırıya dönmez.
- **Çalıda:** hasar veren yetenek karakteri görünür yapar; iyileştirme ve güçlendirme gizliliği bozmaz.
- **Yaratıklara karşı:** her vuruş, dövüşçülere verdiğinin zırhtan önceki hasarı kadar vurur; atılan ya da dönen yetenek aynı vuruşta aynı yaratığa bir kez değer. Yavaşlatma ve zehir canı olan yaratıklara (Dikenli, kamp ve deneme alanı) işler; canı olmayan yalnız itilir.
- **Süren zehir oyuncuya saniyede bir vurur** ve %70'i işler (`Poison Beat`, `Poison On Players`). Üstündeki bütün zehirler aynı anda, tek sayı olarak iner; bir oyuncunun üst üste binen bulutları tek bulut sayılır. Yavaşlatma hemen başlar. Tek seferlik patlamalar (Asit Şişesi'nin ilk vuruşu, Patlayıcı Asit) ve yaratıklara işleyen zehir değişmedi.
- Sürekli yetenekler (Kasırga'nın ustalıkları, Kar Fırtınası, davulcunun iki davulu) aynı tuşa yeniden basınca, can ya da mana bitince durur. Bekleme süresi durunca başlar. Canla dönen Kasırga son canı yemez.

## Yetenekler

| Karakter | Pasif (her seviye) | 1 | 2 | 3 | 4 (ulti) |
| --- | --- | --- | --- | --- | --- |
| Savaşçı | yakın dövüş hasarı | Yarma | Atılma | Kasırga | Ezici Sıçrayış |
| Koruyucu | zırh | Kalkan Darbesi | Siper | Yer Yarığı | Meydan Okuma |
| Suikastçı | bitirici, hareket hızı | Gölge Hamlesi | Zehirli Bıçak | Duman | Gölge İnfazı |
| Avcı | saldırı hızı | Üçlü Ok | Geri Sıçrama | Delici Ok | Ok Yağmuru |
| Büyücü | büyü hasarı, mana | Alev Topu | Buz Halkası | Işınlanma | Meteor |
| Savaş davulcusu | stamina dolma, dostlara güç | Şok Vuruşu (aç / kapa) | Şifa Vuruşu (aç / kapa) | Hızlı Tempo | Savaş Marşı |
| Simyacı | zehir hasarı | Asit Şişesi | Uyku Gazı | Yapışkan Karışım | Veba Bulutu |
| Usta | can, toplama hızı | Çekiç Savurma | Taret | Kıvılcım Bombası | Örs Darbesi |

## Zayıf kalan üç karakter yenilendi (1 Ocak 2027)

**Simyacı: zehir birikir.** Düz vuruşundaki gaz, 1. yeteneği ve ultisi ayrı birer zehir bırakır. Her kaynak kendi süresiyle işler ve ötekilerin
üstüne biner: biri "Zehir", ikisi "Zehir x2", üçü "Zehir x3". Aynı kaynağın yeniden değmesi zehri artırmaz, yalnız süresini yeniler. Her biri 6 saniye,
saniyede 4. Uyku Gazı ve Yapışkan Karışım zehir bırakmaz. Aynı kural herkesin zehri için geçerlidir (Zehirli Bıçak, Gölge İnfazı, zehir node'u), yani
iki oyuncunun farklı zehirleri de birikir. Sayı, rakibin ve yaratığın can çubuğunun yanında yazar. Oyuncuya yine saniyede bir ve %70 payla işler.

**Usta: taret.**

| Ne | Nasıl |
| --- | --- |
| Taret (2) | En çok 4 m öteye kurulur, yürümez. 50 can, 7 m menzil, 1,25 sn'de bir atış. En çok 3 taret durur, fazlası en eskisinin yerine geçer. Bekleme 14 sn |
| Hedefi | En yakın düşman. Duvarın arkasına atmaz. Yaratıklar ve PvP açıkken rakipler ona saldırabilir; sahibi ve dostları zarar veremez |
| Çekiç Savurma (1) tarete değerse | Taret vurulan yöne 4 m kayar ve 6 saniye kızar: çevresi alev alır, iki kat hızlı ve 1,6 kat sert vurur |
| Örs Darbesi (4) tarete değerse | Yere vuruşu ve hasarı aynı. Değdiği taretin canı dolar, yanına bir taret daha kurulur |

Taretin sayıları `Ayarlar/DovusAyarlari.asset` içinde **Turret** ve **Turret Rules** altındadır. Çark Tuzağı kalktı.

**Savaş davulcusu: davul susana kadar çalar.**

| Ne | Nasıl |
| --- | --- |
| Şok Vuruşu (1) | Saniyede bir davula vurur, 3,4 m çevreye 8 hasar. Vuruş başına 6 mana |
| Şifa Vuruşu (2) | Saniyede bir, kendine ve 5 m içindeki dostlara 4 can. Vuruş başına 7 mana |
| Hızlı Tempo (3) | Aynı; artık 6 m içindeki dostlara da işler |
| Savaş Marşı (4) | Önüne kocaman bir davul gelir. Rakiplere hasar verir, kendine ve 5 m içindeki dostlara 20 can ve güçlendirme verir |

Aynı tuş, mana bitmesi ya da dash davulu susturur; darbe yemek susturmaz (Kasırga gibi, çıkmış vuruş kesilmez). **İki davul birlikte çalmaz:** biri çalarken ötekine basınca ona geçer.
Çalarken %75 hızla yürünür.

**Birbirine benzeyenler ayrıldı (31 Aralık 2026).** Suikastçının ultisi ile Savaşçının Kasırga'sı aynı dönüştü; Koruyucunun ve Ustanın yer vuruşları da öyle.

| Yetenek | Yeni hali | PvE | PvP |
| --- | --- | --- | --- |
| Gölge İnfazı (Suikastçı 4) | Kendisi silikleşir, gölge kopyaları 1,5 saniyede alanı beş kez biçer, zehir bırakır. Sürerken ona vurulamaz, hızlı yürür | Sürünün içine girip toplu hasar | Hazırlığı görülür, alandan çıkan kurtulur |
| Duman (Suikastçı 3) | 4 saniye **görünmez** olur, hızlanır; vurunca, vurulunca ya da yetenek kullanınca biter. İlk vuruşu %25 güçlüdür | Yaratıklar izini kaybeder | Kaçış ya da arkadan giriş; duman yerini belli eder |
| Yer Yarığı (Koruyucu 3) | Önünde 6 metrelik dar yarık, sersemletir ve yavaşlatır | Dizilenleri birlikte vurur | Kaçanı tutar, yana adım atan kurtulur |
| Meydan Okuma (Koruyucu 4) | Yıkılmaz Kale'nin yerine. 6 metre içindekileri üstüne çeker (en çok 4,5 m) ve sendeletir; kendi zehrini ve yavaşlatmasını siler, 6 saniye %40 az hasar alır ve sendelemez | Dağılan sürüyü toplar | Kaçanı ve okçuyu yanına getirir; bloklanabilir, hazırlığı 0,7 sn görünür |
| Uyku Gazı (Simyacı 2) | Şifa İksiri'nin yerine. Çevresindeki 3,6 metreye gaz: 8 hasar, 4 saniye %30 zayıf vurur, %20 yavaş saldırır, %30 yavaş yürür | Yavaşlatır; yaratıklar henüz oyuncuya vurmadığı için gerisi boşta | Üstüne gelen yakın dövüşçüden kurtulma |

**Can dolduran iki yetenek kalktı (31 Aralık 2026):** iksirler eşya olarak taşındığı için Simyacının ve Ustanın iyileştirmesi değişti. Davulcunun Şifa Vuruşu duruyor.
Kasırga ve iki ustalığında yürüme hızı normalin **%90'ı** oldu (önceden %120-130).

Kasırga'da yalnız Savaşçı döner. Her karakterin izi kendine özgüdür: Suikastçı gölge, Koruyucu kalkan ve kale, Usta örs ve kıvılcım, davulcu davul halkası, Büyücü buz ve krater, Avcı ok, Simyacı asit.

| Karakter | Ustalaşan | Seçenek 1 | Seçenek 2 |
| --- | --- | --- | --- |
| Savaşçı | Kasırga | **Kan Kasırgası:** durdurana kadar döner, can yer | **Bitmeyen Kasırga:** durdurana kadar döner, mana yer |
| Koruyucu | Siper | Kale Siperi: daha uzun ve sağlam, ağır yürür | Yürüyen Siper: hızlanır, sendelemez |
| Suikastçı | Gölge Hamlesi | Kan Hamlesi: canla ödenir, çok sert keser | Seri Hamle: neredeyse beklemesiz, çok mana |
| Avcı | Üçlü Ok | Beşli Ok: geniş yelpaze | Delici Üçlü: dar, içinden geçer |
| Büyücü | Buz Halkası | Kar Fırtınası: sürekli, mana yer | Buz Hapsi: neredeyse yerine çiviler |
| Savaş davulcusu | Şifa Vuruşu | Yürüyen Ezgi: yürürken çalar, dostları da hızlandırır | Büyük Şifa: vuruş başına iki kat can, çok mana, ağır yürür |
| Simyacı | Asit Şişesi | Asit Gölü: yerde kalır, zehri tazelenir | Patlayıcı Asit: tek büyük patlama ve zehir |
| Usta | Kıvılcım Bombası | Küme Bombası: dört küçük patlama | Ağır Bomba: geç patlar, savurur |

Hasar, menzil, süre, mana ve beklemeler: `Ayarlar/KarakterYetenekleri.asset`.

## Yeni karakterler (1 Ocak 2027)

Kuralları kodda ve testli; 2 Ocak 2027'den beri **kendi çizimleriyle** görünürler: beden, yetenek kareleri, efektler, simgeler ve portreler. Araf'ın şeytanı ile meleğinin ayrı bedeni vardır. Tasarımlarının `TASARIM_TASLAK.md`'ye ÖNERİ olarak yazılması bekliyor. Ölüm Şövalyesi'nin **görünüşü temsilidir**, tasarımı orada ÖNERİ olarak yazılı.

**Derin Kâhin** mana harcamaz, canıyla öder. Pasif **Kan Borcu**: eksik canı kadar yetenekleri sertleşir (en çok +%30), bedel öldürmez.

| Tuş | Yetenek | Ne yapar |
| --- | --- | --- |
| 1 | Kan Mührü | 8 can. Önünde açılan kısa dalga (70°, 4 m): 12 hasar, 1,5 sn %20 yavaşlatma, değdiği her hedef için +4 can |
| 2 | Yarık | 12 can. 6 hasar ve 0,6 sn sersemletme; kol 6 sn kalır, 1,5 sn'de bir 8 vurur. Sersemletirse bedava bir vuruş |
| 3 | Fısıltı | 15 can. Geniş dalga (100°, 6 m): 10 hasar. Oyuncu 1 sn korkup uzaklaşır, yaratıklar 4 sn birbirine saldırır |
| 4 | Uyuyanı Uyandır | O anki canın %30'u. 10 sn, 5 m girdap: çeker, %20 yavaşlatır, ortasına 2 sn'de bir 15 hasar. Kimseye değmezse son darbesi Kâhin'e iner |
| Ustalık (2) | Ana Kol / Sürü | en yakın düşmanı izleyen tek kol / 12 canlı dört küçük yaratık, saniyede 2 hasar |

Kâhin'in sersemletmesinden ya da korkusundan kurtulan 4 sn ikisine de dayanır.

**Araf** bir **terazi** taşır: şeytan, insan, melek. İsabet eden düz vuruş o an ağır basan yana 5 puan yazar, ortadaki teraziyi kaydırmaz; savaş dışında son kaymadan 3 sn sonra ortaya döner. Pasif **İki Kan**: uca doğru en çok +%10
(şeytana saldırı, meleğe yetenek gücü).

| Tuş | İnsan | Şeytan (24 sn, +%25 saldırı hızı ve gücü, her 3. silah vuruşu +%50) | Melek (24 sn, +%30 yetenek gücü, +%10 zırh) |
| --- | --- | --- | --- |
| 1 | Kızıl Pençe: 16 hasar, 20 şeytana | Parçala: 3 x 7, 4 sn kan izi: o hedefe verilen hasarın %20'si can | Işık Mızrağı: delip geçer, 20 hasar, 4 sn mühür; menzil sonunda patlar (1,2 m, 10 hasar) |
| 2 | Işık Halkası: 8 hasar, 20 kalkan, iter, 20 meleğe | Zincir: 10 hasar, çeker | Yargı Halkası: 18 hasar, mühürlüye +10 |
| 3 | Kanat Hamlesi: 4 m, içinden geçtiğine 10 hasar, 10 ağır basan yana | Çakılma: 16 hasar, yavaşlatır | Göğün İnişi: 14 hasar, mühürlüde mızrak hemen hazır |
| 4 | Hüküm: uçtaysa dönüştürür, değilse 6 sn +%10 güç | | |
| Ustalık (4) | Düşmüş: terazi iki kat hızlı / Başkaldırı: hiç dönüşmez, sürekli güçlü, basınca 10 sn daha güçlü | | |

**Ultinin kurtarması (2 Ocak 2027, istek üzerine):** Hüküm, Düşmüş ve Başkaldırı üstündeki kıymık, yavaşlatma, korku, sendeleme, zehir ve hasar azalmasını siler.
Araf bir alanın içindeyse (Kemik Kafes, Çark Tuzağı, Kar Fırtınası, zehir bulutu, girdap) etki silinir ama alan sıradaki vuruşunda yeniden bırakır; alandan çıkmadan kurtulunmaz.
Sendelerken ya da korkmuşken de basılır ve o zaman hazırlıksız çıkar, mana ve bekleme işler (ÖNERİ). Uyku ve tükenme listede olmadığı için onlardan kurtarmaz.

Meleğin yetenek hasarının %30'u kalkan olur (en çok 25, 4 sn); her yetenekten sonraki ilk silah vuruşu 8 fazla vurur.

**Ölüm Şövalyesi** (F11) hedefe kemik kıymığı biriktirir, sonra onu can olarak çeker. Pasif **Sahipsiz Kemikler**: her seviye +%1 yetenek gücü; kıymıklı düşman ölünce
en çok 4 kıymık 5 m içindeki en yakın düşmana sıçrar. Kıymık hedefte 8 sn kalır, her yenisi süreyi yeniler, en çok 8. Her Ölüm Şövalyesi yalnız kendi kıymığını kullanır.

| Tuş | Yetenek | Ne yapar |
| --- | --- | --- |
| 1 | Kemik Kıymıkları | 15 mana + 6 can. 60 derecelik yelpazede 5 kıymık, 9 m, her biri 4 hasar. Yakındaki hedefe birkaçı birden değebilir |
| 2 | Ruh Çekimi | 25 mana. 7 m'den imlece en yakın düşmana bağlanır, 9 m'de kopar. 3 sn'de 6 vuruş: 2 + kıymık başına 0,5 hasar; %30'u + kıymık başına %5'i can. Her kıymık hedefi %3 yavaşlatır |
| 3 | Dağılış | 20 mana. 0,5 sn'de 4,5 m süzülür, hasar almaz; içinden geçtiğine 2 kıymık. Sonraki 0,25 sn vurulabilir |
| 4 | Kemik Kafes | 50 mana + 15 can. 6 m, 6 sn: içeridekine saniyede 4 hasar ve 1 kıymık, kapanırken kıymık başına 3. Kenarı geçene 8 hasar, 2 kıymık, 1 sn %30 yavaşlatma; dash korumaz. Sahibi içindeyken %10 hızlıdır ve bağı 3 hedefe işler |
| Ustalık (2) | Doymak Bilmez / Ruhu Sök | kıymıklar bitene kadar süren bağ, saniyede 9 mana ve 1 kıymık / bağsız tek darbe: 8 + kıymık başına 4 hasar, %40'ı can |

Konuşulmadan seçilenler (hepsi ÖNERİ):
- Ulaşabileceği kimse yokken Ruh Çekimi tuşu çıkmaz, bedel alınmaz.
- Zehri ve yavaşlatmayı silen Meydan Okuma kıymıkları silmez; Araf'ın ultisi siler (2 Ocak 2027, istek üzerine).
- Dört yeteneği de uzaktan işleyenler gibi kimseyi savaşa zorlamaz.
- Kafesin kenarında titreyene 0,5 sn'de en çok bir kez işler. Kafes, sahibi ölünce kalkar. Bağ duvarın arkasına da uzanır.
- Kıymıkların her birini bloklamak 6 stamina, Ruh Çekimi'ni bloklamak 25 stamina götürür.
- Kafes yaratıklara da işler; yaratıktan gelen can iki ustalıkta da yarımdır.

**Geçici olanlar**
- Pasif ağaç sekiz dilimlik çizildi. Kâhin şimdilik Büyücü'nün, Araf ve Ölüm Şövalyesi Savaşçı'nın dalından başlar (`Guests`); nitelikleri kendilerinindir (7/5/18, 12/8/10 ve 12/5/13, öneri).
- Hareketler (yürüyüş, vuruş, düşüş) Büyücü ile Suikastçı'nın duruşlarından çizildi; kendilerine özgü bir yürüyüşleri yok. Kâhin'in başının üstünde, canı azaldıkça açılan göz hâlâ koddan çizilir.
- Ölüm Şövalyesi için yeni çizim yapılmadı: gövdesi ve portresi Koruyucu'nun boyanmış hali, simgeleri öteki karakterlerinkidir; kıymık bıçak resmiyle uçar, kafes Koruyucu'nun kale izidir (`HaritaKemik.cs`).
- Ölüm Şövalyesi'nin silahı yok: eline eşya alana kadar Koruyucu gibi vurur.
- **KARAR, 2 Ocak 2027:** Ölüm Şövalyesi rakibin taretine, suruna ve binasına da vurur: kıymık mermisi, bağ ve kafes hasar verir, **can gelmez**. Kıymık tarete de sura ve binaya da saplanır. Kendi tarafının taretine, yapısına ve base koruyucusuna hiç dokunmaz.
- **KARAR, 2 Ocak 2027:** bağ, menzilde canlı hedef ya da taret varken sura ve binaya gitmez; yıkılan taretteki kıymıklar başkasına **sıçramaz**. Yapılara da kıymık saplandığı için Doymak Bilmez artık yapıda da kıymık bitene kadar sürer; yıkılan yapıdan kıymığın sıçramaması tareti örnek alır (**ÖNERİ**).
- Sürünün yaratıklarına yalnız yakın silah darbesi işler; yetenek ve mermi değmez.

## AÇIK

- Araf'ın ulti puanı şimdilik hiçbir şeyi büyütmüyor: Hüküm'ün hasarı yok. Dönüşümün süresini mi, gücünü mü artırsın?
- Kâhin ve Araf'ın pasifi seviyeyle büyümüyor; ötekilerinki büyüyor. Büyüsün mü?
- Tecrübe yalnız topu alana gidiyor. Takımda paylaşılsın mı, ölünce bir kısmı yere düşsün mü? "+1 seviye" ve "+5 seviye" deneme düğmeleri duruyor.
- Seviye kazanınca ağaç puanı da gelsin mi?
- Aktif yetenek karakterden mi, eşyadan mı, ikisinden mi gelsin?
- Dost şimdilik "zarar veremediğin oyuncu" demektir: PvP kapalıyken odadaki herkes. Takım kuralları gelince takım arkadaşı olacak.
- Taret kaybolana ya da yıkılana kadar durur, süresi yoktur. Süresi olsun mu?

## Kod

| Yer | İçinde ne var |
| --- | --- |
| `Game/Combat/Sim/AbilitySettings.cs` | bir yeteneğin sayıları ve biçimleri |
| `Game/Combat/Sim/CombatSimAbilities.cs` | mana, bekleme, hazırlık, darbe, etkiler, dinlenme |
| `Game/Skill/Sim/HeroSettings.cs`, `HeroSim.cs` | karakterlerin yetenekleri; seviye, ulti derecesi, ustalık |
| `Game/Combat/Sim/TurretField.cs` | ustanın taretleri: kurulma, hedef seçme, atış, kayma, kızma, onarım |
| `Harita/Kod/HaritaTaret.cs` | taretin ve davulun haritadaki yanı: hasarı iletir, çizer |
| `Game/Combat/Sim/Traits.cs`, `CombatSimTraits.cs` | canla ödenen güç, terazi, dönüşüm, kalkan, izler |
| `Game/Combat/Sim/SummonField.cs` | çağrılan kollar, sürü ve girdap |
| `Harita/Kod/HaritaYeniKlas.cs` | iki yeni karakterin haritadaki yanı: kollar, sürü, girdap, zincir ve ek efektler |
| `Harita/Kod/HaritaBeceri.cs` | tuşlar, ekranın altındaki çubuk, hangi anda hangi görüntünün çıkacağı |
| `Harita/Kod/HaritaBeceriCizim.cs` | karakterin yetenek kareleri, yere serilen ve ayakta duran efektler, mermiler |
| `Harita/Resources/Harita/AtlasBeceri*.png` | her karakterin yetenek kareleri: 4 yetenek, 3 yön, 6 kare |
| `Harita/Resources/Harita/AtlasEfekt.png`, `BeceriSimge.png` | efektler ve mermiler; simgeler |
| `Harita/Resources/Harita/AtlasEfektEk.png`, `AtlasKol.png`, `BeceriSimgeEk.png`, `PortreEk.png` | Kâhin ile Araf'ın efektleri, kolları, simgeleri ve portreleri |
| `Tools/Harita/yetenek_paketle.ps1` | tek tek çizimleri yukarıdaki dokulara dizer |
| `Tools/Harita/yeni_karakter_paketle.mjs` | Kâhin ile Araf'ın çizim sayfalarını dokulara dizer |
| `Tools/Harita/simge_birlestir.ps1` | Uyku Gazı simgesini eldeki efektlerden birleştirir; paketleyiciden sonra çalıştırılır |
| `Tools/Harita/taret_ciz.mjs` | tareti, ultideki büyük davulu ve taretin simgesini çizer (`AtlasTaret.png`) |

**Çizimler:** kareler, efektler ve simgeler yapay zekayla (Higgsfield) üretildi; karakterlerin eldeki çizimleri örnek verildi. Bir çizimi değiştirmek için yenisini aynı adla bir klasöre koyup paketleyiciyi çalıştırın; beklediği adlar dosyanın başında yazar. Ham çizimler depoda değildir. 31 Aralık'ta gelen üç yetenek eldeki çizimleri kullanır: Uyku Gazı şişe fırlatma karelerini, Taret ve Meydan Okuma yerlerine geldikleri yeteneğin karelerini. Derin Kâhin ile Araf'ın bütün çizimleri 2 Ocak'ta ElevenLabs (gpt-image-2.6-sunburst) ile üretildi.

`harita-dene` komutları: `beceri seviye <kaç>`, `beceri ulti`, `beceri usta <0/1>`, `beceri bas <1-4>`, `beceri uzak <metre>`, `beceri kosu`, `beceri bak`.
