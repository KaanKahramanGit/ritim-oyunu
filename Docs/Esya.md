# Eşyalar: silahlar, aletler, çanta

Eşya sisteminin sahibi Rol 1 (Rauniee): silah, alet, yemek, tarif, iksir. Silahlara takılacak support gemleri onursüt tasarlıyor.
Durum sözcükleri [Dovus.md](Dovus.md) dosyasındakilerle aynıdır.

## 1. Karakter ve silah nasıl bir arada durur

- Karakterin yetenekleri (1-3 ve ulti) kalır. Silah **düz vuruşu** belirler: eli boş olan karakterinin kendi saldırısıyla, elinde
  silah olan o silahla vurur. Avcı kılıç alırsa ok atmaz, kılıç sallar. **VAR**
- Silahlarda support yuvası olacak, support'lar karakterin yeteneklerini güçlendirecek (PoE2'deki gibi). Yuva sayısı sonra.
  **KONUŞULDU**
- Ağaçtaki yakın dövüş hasarı, saldırı hızı ve zehir silaha da işler. Hiçbir silahın hazırlığı 0,5 sn'den kısa olamaz.

## 2. Temel eşyalar (VAR)

| Eşya | Dövüşte | Aletken | Bedeli |
| --- | --- | --- | --- |
| Kınlı Kılıç | 9 hasar, 2 m. 2 sn vurmayınca kın dolar: ilk darbe 22 hasar, 3,5 m, 60 derece | | tezgâhtan rastgele |
| Dönen Balta | 11 hasar. Ağır saldırıda 8 m uçar (7 m/sn) ve kendi döner, her geçişte 18 | | tezgâhtan rastgele |
| Üçleme Hançerleri | 7 hasar (ağırı 14). Aynı kişiye üst üste 3. isabet 24 hasar | | tezgâhtan rastgele |
| Kor Çekici | 10 hasar (ağırı 20), 0,6 sn hazırlık. Blokla ısınır, 3 ısıda ağır saldırısı 1,8 m çevreye 28 hasarla patlar | | tezgâhtan rastgele |
| Gemi Çapası | 12 hasar (ağırı 22), 2,2 m, 0,7 sn hazırlık. Ağır saldırısı sahibini 6 m ileri çeker, 8 sn'de bir | | blueprint'i açılınca tezgâhtan |
| Mıknatıs Gürz | 10 hasar (ağırı 20). Vurduğunu 6 sn işaretler, ağır saldırısı işaretlileri birbirine çarptırır | | blueprint'i açılınca tezgâhtan |
| Olta | yok | balık tutar | 15 odun |
| Fener | yok | gece görüşünü açar | 5 odun, 10 taş |

Oduncu Baltası ve Kazma **iptal** (31 Aralık 2026): kaynak toplamak ve ağaç kesmek alet istemez, F ile herkes yapar; karakter ağacı kendi
saldırısıyla keser.

**Kınlı Kılıç**
- Çıkan her darbe ve kaldırılan her blok kını boşaltır. Feint boşaltmaz.
- Kın doluyken basılan blok, son 0,2 sn'ye denk gelirse kından 22 hasarla karşılık verir. Erken basılan blok kını boşa harcar;
  rakibin feint'i bu yüzden işe yarar. Ok ve büyü yalnız savuşturulur, karşılık çıkmaz.
- Kın dolunca ses gelir ve ayağın altında altın halka yanar.
- Atılarak saldırı kından çıkar ama uzun menzili kullanmaz (3 m + 3,5 m fazla olurdu).

**Dönen Balta**
- Yere, taşa ya da binaya çarpınca erken döner; dönerken engel tanımaz. Gidişte ve dönüşte bir kişiye birer kez vurur, bloklanır.
- Havadayken yumrukla dövüşülür (4 hasar) ve el değiştirilemez. Sahibi ölürse balta geri gelir.
- Menzilin tam ucunda duran yalnız bir kez vurulur.

**Üçleme Hançerleri**
- Iska, blok yemek, başka birine vurmak ya da 5 sn beklemek seriyi sıfırlar.

**Kor Çekici**
- Karşılanan darbe 1, savuşturulan 2 ısı verir. 4 sn temas olmazsa ısı birer birer düşer. Ayağın altındaki turuncu halka ısıyı
  gösterir, rakip de görür. Patlama ısıyı bitirir; bloklayana hasar vermez.
- Yaratıkların bloklanan vuruşu da ısıtır; boss'un yerde işaretli saldırısı bloklanmadığı için ısıtmaz.
- **Bakılacak:** hazırlık 1 sn sürdüğü için kampta çevresi sarılan patlatmaya fırsat bulamayabilir.

**Gemi Çapası**
- Yolundakilere 14 hasar verip 1 m iter. Beklemesi dolmadan ağır saldırı yerinde vurur.

**Mıknatıs Gürz**
- İki işaretli varken ağır saldırı: ortada buluşurlar, ikisine de 12 hasar. Tek işaretli varsa sana 3 m çekilir, hasar almaz.
  İşaretli yoksa sıradan ağır darbedir. Erişimi 6 m. Çarpışma hasarı çekilme başlarken işler.

**Fener**
- Çalıdakini göstermez. Çalıya girince kendiliğinden söner. Yanarken yaratıklar seni gece de gündüzki uzaklıktan görür.

**Olta**
- Bantlar kalkınca cevher aşırma da kalktı. Balığın kullanımı yemeklerle gelecek.

### Unique silahlar (VAR)

Aşağıdaki özel silahlar sabit modlarının yanında temel silahın kuralını da değiştirir. Haritada nereden düşecekleri henüz belli değil.

| Unique | Temeli | Farkı |
| --- | --- | --- |
| Kalabalık | Üçleme Hançerleri | Seri hedef değişince bozulmaz: 3. isabet kime gelirse gelsin 18 hasar |
| Kanca | Dönen Balta | Giderken kimseye değmez; dönerken vurur ve ilk değdiğini 2 m sana sürükler |
| Köz | Kor Çekici | Patlama 18'e iner, yerde 3 sn yanan kor kalır (0,5 sn'de bir 3) |
| Ters Akıntı | Gemi Çapası | Sen gitmezsin: çapa 6 m uçar, ilk değdiğini yanına çeker (14 hasar). Bloklayan çekilmez |
| Kutup | Mıknatıs Gürz | Ağacı, kayayı ve binayı da işaretler, rakip ona çarpar. İşaret 4 sn |

### 52 yeni silah (VAR, yalnız G panelinde; 1 Ocak 2027)

Denemek için şartsız verilir: yapılmaz, düşmez. Beğenilmeyen birlikte oynayıp çıkarılacak.
Tür kuralları aşağıda, "Silah türleri" bölümünde; on bir eski silah da kendi türünün kuralını aldı, öbür sayıları aynı kaldı.

| Silah | Tür | Kuralı |
| --- | --- | --- |
| Kelle Kılıcı | Kılıç | Öldürdükçe güçlenir: küçük 1, orta 3, elit 15, oyuncu 20, boss 40 puan. Ölünce sıfırlanır. |
| Yemin Kılıcı | Kılıç | Savaşta ilk vurduğun yeminlin olur: ona %20 çok, başkasına %20 az vurursun. |
| Yalancı Kılıç | Büyük Kılıç | Yavaş ve ağır. Sağ tıkla iptal ucuzdur; iptalden sonraki 2 sn içinde başlayan saldırı çok daha çabuk gelir. |
| Mezar Taşı | Büyük Kılıç | Hazırlığı hafif darbeyle kesilmez, ama iptal de edilemez. |
| Devirici | Balta | Ağır saldırı yakındaki ağacı imlecin yönüne devirir, 12 sn'de bir. |
| Cellat Baltası | Balta | Yavaşlamış, sendelemiş ya da yorulmuş hedefe yarı yarıya fazla vurur. |
| Çalı Bıçağı | Hançer | Çalıdan çıktıktan sonraki 2 sn içinde ilk isabet 22 vurur. |
| Yankesici | Hançer | Arkadan isabet, rakibin çantasından bir şey aşırır. 10 sn'de bir. |
| Kurşun Tokmak | Gürz | Canı değil nefesi bitirir: isabet 20, ağır isabet 35 stamina götürür. |
| Rün Eldiveni | Eldiven | Yürürken vurur. Yetenekten sonraki 4 sn vuruşlar onun elementini taşır; aynı hedefte ateş ile buz buluşunca +14. |
| Kapan Eldiveni | Eldiven | Yürürken vurur. Son anda savuşturduğun rakibi tutup 2 m arkana savurursun. |
| Düello Meçi | Meç | Dar ve uzun. Atılarak isabetten sonraki 1,5 sn içinde ilk hafif isabet +5. |
| İğne | Meç | İsabet rakipte iğne bırakır, en çok 4. Atılarak saldırı hepsini söker, her biri 6 hasar. |
| Ekin Tırpanı | Tırpan | Çevreni tümüyle biçer. Öldürdüğün her yaratık 10 sn %5 hız verir, en çok 3 kat. |
| Ateş ve Buz | İkiz Silah | Her saldırı iki kez vurur: ilki yavaşlatır, ikincisi yavaşlamışa +4. Son an bloğu yalnız ilkini savuşturur. |
| Sancak Mızrağı | Mızrak | Ucu sert, dibi zayıf. Ağır saldırı mızrağı yere diker: 4 m içindeki dostların staminası %30 hızlı dolar, 10 sn. Rakip söküp atabilir. |
| Uç Mızrağı | Mızrak | Ucu sert, dibi zayıf. Ağır saldırının ucu 1 m iter. |
| Hasat Orağı | Zincirli | Ağır isabet, hedefteki zehrin kalanını bir anda işletir. |
| Zincir Orak | Zincirli | Ağır isabet ikinizi 4 sn zincirler: 5 m'den fazla ayrılamazsınız. Dash zinciri koparır ama iki kat stamina yer. |
| Dönen Zincir | Zincirli | Blok önden gelen ok ve mermiyi bedelsiz düşürür, yakın darbeyi karşılamak iki kat stamina yer. |
| Ölü Çağıran Asa | Asa | Vurmaz. Yakındaki ölü yaratığı kaldırır: en çok 3, 60 sn senin için dövüşür. |
| Emanet Asa | Asa | Ağır saldırı asayı 8 m'ye kadar yere diker; sıradaki yetenek ondan çıkar. Dikiliyken yumrukla dövüşürsün. |
| Susturan Asa | Asa | İsabet, hedefin süren yetenek beklemelerine 1 sn ekler. |
| Kapı Bekçisi | Teber | Basılı tutarsan ağır saldırı 1,5 sn'ye kadar havada bekler; beklerken önüne giren kendiliğinden vurulur. |
| Terbiyeci | Kamçı | Vurduğun yaratık 5 sn en yakınındaki yaratığa saldırır. Boss'a işlemez. |
| Kırbaç | Kamçı | Her isabet rakibin bloğunu 4 sn 5 stamina pahalılaştırır, en çok 3 kat. |
| Yağ Tulumu | Şişe | Yere atılır, yavaşlatan yağ bırakır. Ateş değince 3 sn yanar. |
| Üç Sayfa | Kitap | Atışlar sırayla ateş, buz, yıldırım olur; sağ tıkla iptal sayfayı çevirir. Üçü de aynı hedefe değerse +14. |
| Ninni Flütü | Çalgı | Çevredeki rakipler 4 sn %20 zayıf vurur. |
| Savaş Borusu | Çalgı | Çalınca sen ve 3,5 m içindeki dostlar 6 sn: sonraki 3 isabet %15 güçlü. Silah değiştirince sürer. |
| Koşu Zili | Çalgı | Çalınca sen ve 3,5 m içindeki dostlar 6 sn %15 hızlı yürür. |
| Taş Davul | Çalgı | Çalınca sen ve 3,5 m içindeki dostlar 6 sn: yenen ilk darbe %40 az vurur. |
| Çatlak Keman | Çalgı | Güç vermez: 8 m'lik dar bir çizgiye vurur. |
| Saçılan Bıçaklar | Karma Bıçak | Yakında keser, uzağa fırlatır. Atılan yerde kalır; üstünden geçip alınca sonraki atış 12 vurur. 3 bıçak. |
| Çember Bıçak | Karma Bıçak | Yakında keser, uzağa fırlatır. En yakındaki 2 kişiye daha seker, sonra döner; dönene kadar yumruk. |
| Şuriken | Karma Bıçak | Yakında keser, uzağa üçlü yelpaze atar, her biri 4 hasar. |
| Kunai | Karma Bıçak | Yakında keser, uzağa fırlatır. Saplandıktan sonraki 3 sn içinde ağır saldırı seni hedefin yanına atar. |
| Seken Yay | Yay | Basılı tuttukça gerilir. Ok taştan ve binadan bir kez seker, seken ok daha sert vurur. |
| İğneli Yay | Yay | Basılı tuttukça gerilir. Ok saplı kalır, en çok 4; öteki eldeki yakın silahla vurunca sökülür, her biri 6 hasar. |
| Çıngıraklı Yay | Yay | Basılı tuttukça gerilir. Vurulan 8 sn çalıda gizlenemez. |
| Kurmalı Arbalet | Arbalet | Tek ok. Yalnız yerinde dururken kurulur, darbe yemek kurmayı sıfırlar. |
| Kazık Arbaleti | Arbalet | 2,5 m iter; arkasında ağaç, kaya ya da bina varsa 1 sn oraya çivilenir. Yerinde dururken kurulur. |
| Siperli Arbalet | Arbalet | Yerinde kurarken önden gelen ilk darbeyi kendisi karşılar. |
| Ağızdan Dolma | Tüfek | Uzun nişan, çizgisi yerde görünür, çok sert vurur. 4 sn yerinde durarak dolar. |
| Tekrarlı Tüfek | Tüfek | Üst üste 3 atış, çizgisi yerde görünür. Sonra 2,5 sn dolar. |
| Geri Tepen | Tüfek | 5 m'lik koniye vurur ve seni 3 m geri fırlatır. 2 sn dolar. |
| Uyku Dikeni | Üfleme Borusu | 6 sn içindeki 3. isabet 1 sn uyutur. Hasar uyandırır. |
| Felç Dikeni | Üfleme Borusu | 6 sn içindeki 3. isabetten sonra hedef 1,5 sn dash atamaz. |
| Kuşatma Havanı | Havan | Engelin üstünden 6-20 m'ye atar. Düşeceği yer 1,2 sn önceden görünür. 2,5 sn dolar. |
| Av Ciriti | Cirit | Yakında saplar, ağır saldırı fırlatır; değdiği 2 sn %30 yavaşlar. 3 cirit taşırsın, atılanı yerden alırsın. |
| Dikenli Kalkan | Kalkan | Blokladığın yakın darbenin yarısı vurana döner, son anda bloklarsan hepsi. Ok ve büyü dönmez: gücü birikir, sıradaki isabetine eklenir. |
| Fırlatılan Kalkan | Kalkan | Blokladığın güç birikir. Ağır saldırı kalkanı 8 m'ye fırlatır; 3 sn içinde sol tıkla ona zıplar, inişte çevrene vurursun. Kalkan elinde değilken blok yok. |

Kodlarken seçilen sayılar (ÖNERİ, oynayınca değişir): yay 0,8 sn'de tam gerilir ve 1,5 kat uzağa ve serte gider; arbalet okunu bloklamak
25 stamina; aşırma 10 sn'de bir; havan 2,5 sn'de dolar; karma bıçakta 3 bıçak; yağ 6 sn durur, yanarken 0,5 sn'de bir 4 hasar; eldivenle
vururken hız 0,7 katı; kaldırılan ölü 6 vurur; asa yerde 12 sn kalır; yerdeki cirit ve bıçak 25 sn sonra kendi döner.

### Çizimler (VAR, 1 Ocak 2027, Kaan istedi)

- 61 silahın, oltanın ve fenerin her birinin kendi çizimi ve çanta resmi var. Çantada, elde, yapım listesinde ve G panelinde resim görünür;
  fırlatılan, yere düşen ve dikilen silah haritada kendi çizimiyle durur.
- **Karakterin elinde görünür (2 Ocak 2027, şimdilik yalnız Savaşçı):** kareleri silahsız çizildi, oyun eline ne takılıysa onu çizer. Eli boşsa kendi
  kılıcını tutar. Öteki yedi karakterin kendi silahı hâlâ karelerine çizili; onlara da eli boş kareler gerekir. Yeteneklerin kareleri Savaşçı'da da eskidir,
  yetenek atarken eski kılıcı görünür.
- **Tutuş (Kaan'ın kararı):** küçük silah tek elle; büyük balta, çekiç, gürz, çapa, mızrak, teber ve tırpan çift elle; Büyük Kılıç yerde sürüklenir, vururken
  iki elle kalkar. Mızraklar %30 küçüldü. Yay, arbalet, tüfek, üfleme borusu, havan, eldiven ve ikiz silah kendi duruşunu bekliyor, şimdilik tek elde durur.
- **Yeni silah eklemek** kod istemez: çizimi dokuya, satırı `EsyaVeri.json` dosyasına girer. `boy` karakterin boyuna oranı, `tutx`/`tuty` tutulan yer,
  `tutus` 0 tek el, 1 çift el, 2 sürüklenir; `ek` fazladan açı; `dik` hep dik durur. Kalkan için blok duruşu ve öteki elin yeri ayrıca gerekecek.
- Çizimler yapay zekayla (ElevenLabs) üretildi. Terbiyeci, Kırbaç, Hasat Orağı, Zincir Orak, Ağızdan Dolma, Tekrarlı Tüfek ve Felç Dikeni öteki
  çizimlerin parçalarından ve kodla kuruldu. Dokulara `Tools/Harita/esya_paketle.py` dizer; ham çizimler depoda değildir.
- Aşağıdaki "beğenilen silaha özel çizim yaptırılır" kararından (Rol 1) önce hepsi çizilmiş oldu; Rol 1 ile konuşulmalı.

### Nadirlik

| Kademe | Renk | Ek mod |
| --- | --- | --- |
| Normal | Beyaz | Yok |
| Magic | Mavi | 2 |
| Rare | Sarı | 3–6 |
| Unique | Turuncu | Eşya kimliğine göre sabit 4 mod ve değer |

Silah, miğfer, gövdelik, çizme, eldiven, kemer, yüzük ve kolye bu kuralları kullanır. İksirler, olta ve fener mod almaz. Silahın temel saldırısı ve kendi özel davranışı ek mod sayılmaz.

- Yapım ve deneme eşyaları için ilk dağılım %45 Normal, %35 Magic, %18 Rare, %2 Unique. Katalogdaki özel silahlar hep Unique kalır. G paneli silahın temel sürümünü verir.

#### Mod havuzları (KARAR, 2 Ocak 2027, Rol 1; kodda, oynanıp onaylanmadı)

Her eşya tipinin kendi havuzu vardır; takımın tamamı karakterin açıklarını kapatır. Modlar yalnız sayı artırır, kural değiştirmez. Parantezdeki modlar yarım ağırlıkla gelen, çoğu zaman istenmeyenlerdir.

| Parça | Havuz |
| --- | --- |
| Başlık | mana, mana yenilenmesi, büyü hızı, bekleme süresi, ateş/soğuk/yıldırım direnci, (çıkış hızı, sis görüşü) |
| Gövdelik | can, hasar azaltma, blok bedeli, stamina, can yenilenmesi, kalkan gücü, (zehir direnci) |
| Eldiven | saldırı hızı, büyü hızı, yakın dövüş, ok, stamina hasarı, tükenmişe hasar, ağır saldırı (orta ağırlık), (toplama hızı) |
| Çizme | hareket hızı, atılma mesafesi, atılma bedeli, savaş dışı hız, stamina yenilenmesi, (zehir direnci) |
| Kemer | stamina, can, iksir gücü, iksir dolumu, sendeleme süresi, (yapım hızı, taşınan altın sınırı) |
| Kolye | büyü hasarı, alan, güçlendirme süresi, mana bedeli, iyileştirme, güçlendirme, (mana) |
| Yüzük | yakın/ok/büyü/zehir hasarı, yaratıklara hasar, nadir eşya şansı, öldürünce can, (çıkış hızı) |
| Yakın dövüş silahı | yakın dövüş, saldırı hızı, stamina hasarı, tükenmişe hasar, atılma mesafesi, (blok bedeli, ok) |
| Menzilli silah | ok, saldırı hızı, tükenmişe hasar, zehir, atılma mesafesi, (blok bedeli, yakın dövüş) |
| Büyü silahı | büyü hasarı, alan, büyü hızı, mana bedeli, saldırı hızı, (yakın dövüş, blok bedeli) |
| Kalkan | blok bedeli, yakın dövüş, stamina hasarı, hasar azaltma, can, (ok) |

- **Üst üste binme:** aynı mod bir eşyada en çok 3 kez gelir, değerleri toplanır. Unique'in 4 modu tekrar etmez. Takımın toplamına sınır **yoktur**: böyle eşyaya ulaşmak zaten çok zordur.
- **Kusursuz mod:** yalnız haritada bulunan eşyada, her mod için %3 ihtimalle 1,5 kat güçlü gelir ve ★ ile görünür. Tezgâhtan çıkmaz: en iyi eşya dışarıdadır.
- **Büyü hızı** yalnız toparlanmayı kısaltır, hazırlığı değil; rakibin tepki payı korunur.
- **Nadir eşya şansı** yaratığı öldürenin ve kamp sandığını açanındır; Rare ve Unique ağırlığını çarpar. Boss ganimetine işlemez.
- Sayılar, ağırlıklar ve sınırlar `EsyaAyarlari.asset` > `Modifiers` alanındadır. Havuz değişince eldeki eşyaların modları da değişir, çünkü eşya modlarını değil çekiliş tohumunu taşır.
- Üretilen kopyanın nadirliği ve çekiliş tohumu korunur. Çantada taşıma, takıp çıkarma, el değiştirme ve aşırma modları yenilemez. Silahın yalnız etkin eldeki modları uygulanır. Diğer yuvalarda takılı parçalar birlikte işler.
- Önceki Common, Uncommon ve Artifact taslakları aktif nadirlik sisteminin dışındadır. Kelle Kılıcı'nın maç içinde büyümesi kendi silah kuralıdır.

## 3. Çanta ve yapım (VAR)

- I ile açılan 12 × 5 hücrelik çanta ve iki silah eli. Kaynaklar göz tutmaz. Olta ve fener çantadayken de iş görür.
- X öteki ele geçer: 0,5 sn, savaşta da olur; bu sırada saldırı bekler, blok, dash ve yürüyüş serbesttir. Çantadan ele alma
  yalnız savaş dışında. (Önceki karar "silah değiştirme yalnız savaştan önce"ydi.)
- **Tezgâh** (I, sonra "Tezgâh, depo"), bitmiş base'in yanında: 15 odun ve 20 taşa (3. seviyede 10 altın da) rastgele bir eşya yapar, anında biter. Önce tip eşit şansla seçilir (silah, miğfer, gövdelik, çizme, eldiven, yüzük, kolye, kemer), sonra o tipten bir eşya. Seçilemez; silah blueprint'i
  açık olanlardan gelir. 0. seviyede yalnız silah çıkar, çünkü modsuz zırh ve takı bir şey vermez. Nadirliğini base'in seviyesi belirler: Normal, Magic, Rare, Rare; 3. seviyede %5 unique. Rare 3-6 modludur (eski karar 3'tü, ekibin mod sistemi geçerli). Olta ve fener seçilerek yapılır.
- **Blueprint:** elindeki ve çantandaki silahlarla haritadan çıkınca açılır, bilgisayarında saklanır.
- **Depo** (aynı yerde ikinci sayfa): 10, 20, 30, 40 göz. Bir göz bir eşya ya da 50 kaynak alır. Göze tıklayınca çantaya geçer; çantadaki eşyada "Depoya koy" çıkar. Kaynaklar topluca ya da tür tür bırakılır.
- Bedeller önce base'in deposundan, yetmezse çantadan ödenir.
- Çıkışta çantanın tamamı çıkar: eşyalar oyuncuda kalır, kaynaklar "haritadan çıkardığın" olarak ayrı birikir. Base'in deposunda kalan kaybolur.
- **Yere bırakma ve alma (VAR, 2 Ocak 2027, Kaan istedi):** envanterde panelin dışına sürüklenen ya da seçilip **Yere bırak** denen eşya yere bırakılır, kendi çizimiyle durur, yanına gelip F ile alınır. Savaş
  dışında ve seçili el boşsa ele, yoksa çantaya girer. Savaşta eldeki bırakılmaz. Yerdeki eşya maç boyunca kalır.
- Lif, kil ve şifalı ot oyundan kalktı: harita dosyasında duruyorlar, yüklenirken atlanıyorlar.

### Giyinme ve yerleşim

- Yüzük 1 × 1, kılıç 1 × 3, gövdelik 2 × 3, büyük kılıç 2 × 4 yer kaplar. Sürüklerken yeşil uygun, kırmızı geçersiz hedefi gösterir. Sağ tık sürüklemeyi iptal eder.
- Çift tık ilk uygun boş yuvayı seçer. İki el doluysa seçili eli, iki yüzük doluysa ilk yüzüğü değiştirir. Takılı parçaya çift tıklamak çantada yer arar. Çıkan eşya sığmazsa işlem iptal edilir.
- Deneme için Kaya miğferi, gövdeliği, eldivenleri, çizmeleri, kemer, kolye ve iki yüzük çantada başlar. Takılan parçalar yuvalarda görünür. Zırh ve takılar karakterin çizimini değiştirmez. Savaşçı haritada eline takılan silahı tutar, öteki karakterler sırada; envanter önizlemesi silahsız durur.

### Can ve mana iksirleri

- İkisi de tam dolu ve takılı başlar. 5 canı, 6 manayı yeniler. Göstergeye tıklamak da aynı komutu verir. %20 harcanır. 1. seviyede 5 saniyede 30 puan, sonraki her seviyede 5 puan daha verir. Miktar içildiği andaki seviyeye göre sabittir.
- Aynı iksir etkinken tekrar basmak süreyi uzatmaz, yük harcamaz. Can ve mana bağımsızdır. Dolu değer için içilmez. Savaşta içilebilir. Çıkarma veya tekrar takma yük kazandırmaz. Kişisel iksir atılmaz veya aşırılmaz.
- Öldüren oyuncunun iki haznesi de yaratık türüne göre 1–5 yüzde puanı kazanır. Üst sınır %100.
- Tüketim ve etki `DovusAyarlari` içindeki Flask alanlarından, türlerin yüzdeleri `YaratikAyarlari` içindeki Flask Refill dizisinden ayarlanır. [Görseller ve istemleri](EnvanterGorselleri.md).

### Online'da

- Kın, karşılık, fırlatılan balta, el değiştirme ve fener odada da çalışır. Karara oda sahibi verir; sen kendi hamleni beklemeden görürsün.
- Odaya elindekilerle ve çantanla girersin. Yapım ve toplama odada da çalışır: bedeli oda sahibi harcar, eşya kendi çantana girer. Silah ayrıca G panelinden ya da çantadaki deneme düğmesinden alınır.
- Yankesici'nin aşırdığını kurbanın kendi bilgisayarı seçer, oda sahibi hırsıza iletir. Deneme rakibinin çantası yoktur: 3 odun çıkar.
- Elindeki silahı kendi bilgisayarın bildirir, oda sahibi çantanı denetlemez. Eşya düşürme ve çalma gelmeden önce çanta da oda sahibine geçmeli.
- Savaşçı oynayan rakibin elindeki silah görünür, ötekilerinki henüz görünmez. Kınının dolduğu da görünmez.
- Yere bırakılan eşya odada ortaktır: herkes görür, ilk alan alır.

## 4. Sırada

| Ne | Kararlar |
| --- | --- |
| Kelle Kılıcı (**Artifact**) | Maç içindeki büyümesi VAR; rekorun kazınması ve sahibine bağlanması yok. 9 hasarla başlar, bonus yüzde 4 x karekök(puan). Puan sınırsız: küçük 1, orta 3, elit 15, oyuncu 20, boss 40. Ölünce sıfırlanır, sahibine bağlıdır, her maç 0'dan başlar; rekor kılıcın üstüne kazınır. |
| Yemek ve tarif | Her biri ayrı güçlendirme verir. |
| İksir | İki türü var. İleride üretim tarifi olup olmayacağı açık. |

### Başlangıç silahları (KONUŞULDU, 1 Ocak 2027; kodda yok)

Rol 1: karakterin şimdiki kendi saldırısı, çantada görünen gerçek başlangıç silahı olsun.

| Karakter | Başlangıç silahı | Tür |
| --- | --- | --- |
| Savaşçı | Asker Kılıcı | Kılıç |
| Koruyucu | Nöbetçi Topuzu | Gürz |
| Suikastçı | Eğri Hançer | Hançer |
| Avcı | Av Yayı | Yay |
| Büyücü | Buz Asası | Asa |
| Savaş davulcusu | Kabile Davulu | Çalgı |
| Simyacı | Zehir Şişesi | Şişe |
| Usta | Ocak Çekici | Gürz |

ÖNERİ olan ayrıntılar:
- Sayıları ve ağır saldırıları bugünküyle aynıdır. Tür kuralını taşımaz: sade ve öğrenmesi kolaydır, yeni silahlar kuralıyla öne geçer.
- Bedava, açma şartı yok. Düşmez, çalınmaz, sökülmez, satılmaz, yıpranmaz; çantada göz tutmaz. Karakter hiç silahsız kalmaz.
- Başka karakter onu kullanamaz.

### Yeni silahların şartları (KONUŞULDU: açma, üretme ve erişme şartı olacak; ayrıntılar ÖNERİ, 1 Ocak 2027; kodda yok)

Üç ayrı kapı var:

| Kapı | Ne zaman | Soru |
| --- | --- | --- |
| **Açma** | kalıcı, maçlar arası | Bu silahın planını biliyor musun? |
| **Erişme** | maç içinde | Köyünde onu yapacak tezgah var mı? |
| **Üretme** | maç içinde | Malzemen var mı? |

- Plan iki yoldan açılır: **görevi yap** ya da o silahı **bulup maçtan çıkar**. İkincisi kaçışı değerli yapar.
- Şart yalnız **yapmak** içindir. Yerde bulduğunu ya da arkadaşının verdiğini planın olmasa da kullanırsın ("silah yasağı yok" kararı korunur).
- Plan güç vermez, seçenek açar (taslaktaki meta kararıyla aynı).
- Karakter kendi başlangıç türünün görevini yapılmış sayar.

Aşağıdaki eski tezgâh taslağı aktif nadirlik dağılımını belirlemez.

| Kademe | Açma | Erişme | Üretme |
| --- | --- | --- | --- |
| Common | türün görevi (aşağıda) | ana bina | odun, taş |
| Uncommon | o türle 30 yaratık öldür | Silah Tezgahı | odun, taş, cevher |
| Rare | o türle bir kamp boss'unu yen | Silah Tezgahı 2 | cevher ve boss parçası |
| Unique, Artifact | yok | yapılmaz | yalnız bulunur |

Ortak tezgahlar (taslaktaki harita craft yerleri) Silah Tezgahı 2 yerine geçer: köyünü büyütmeden de rare yapılır ama yerin belli olur.
Türün common silahı yoksa görev, türün en düşük kademeli silahını açar; o silah yine kendi kademesinin tezgahını ve malzemesini ister.

**Tür görevleri:** her biri o türün istediği beceriyi önceden öğretir.

| Tür | Görev |
| --- | --- |
| Kılıç | 3 darbeyi savuştur |
| Büyük Kılıç | Bir saldırını iptal et, 2 sn içinde isabet ettir; 10 kez |
| Balta | 10 ağaç devir |
| Hançer | Dash'ten hemen sonra 10 isabet |
| Gürz | Bir oyuncunun ya da deneme rakibinin staminasını bitir |
| Eldiven | Bir maçta kampın 8 kutusunu kır |
| Meç | Atılarak saldırıyla 15 isabet |
| Tırpan | Tek darbede 3 yaratığa vur |
| Kalkan | 25 darbe karşıla |
| İkiz Silah | Aynı savaşta iki elindeki silahla da isabet ettir; 10 kez |
| Mızrak | Hücum eden Tosvuran'a 5 kez vur |
| Zincirli | Oltayla 5 balık tut |
| Fırlatılan | Devirdiğin ağaçla bir yaratığa hasar ver |
| Asa | Yeteneklerinle 30 isabet |
| Teber | 15 ağır saldırı isabeti |
| Kamçı | 20 Yavru öldür |
| Şişe | Zehirliyken 10 yaratık öldür |
| Kitap | 10. seviyeye çıkıp ultini aç |
| Çalgı | Odada en az bir arkadaşınla bir kampı bitir |
| Yay | 3 Dikenli öldür |
| Arbalet | Bir kamp dalgasını hasar almadan bitir |
| Tüfek | Köyünde 100 cevher üret |
| Cirit | Kaçan bir yaratığı 5 kez vur |
| Karma Bıçak | Aynı yaratığa önce uzaktan, sonra yakından vur; 5 kez |
| Üfleme Borusu | Yavaşlamış 10 yaratık öldür |
| Havan | Köyüne gelen bir baskını dağıt |

**Kodda eksik olanlar:** maçlar arası kalıcı kayıt, görev sayacı, Silah Tezgahı (ana binanın şimdi yalnız 0. seviyesi var), yaratık ve boss
parçası, sandıktan silah düşmesi. Tezgah ve bina seviyeleri Rol 2'nin alanı, Kaan'la konuşulacak.

### Silah ağacı (ÖNERİ, 1 Ocak 2027)

Rol 1 istedi: önce **mesafe**, sonra **tür**, sonra **rol**; fikirler bu kutulara üretilir. Yakın 2,6 m'ye kadar, orta 3-8 m, uzak 10 m ve üstü.
Roller: **Çevre** (ağaç, kaya, çalı, ceset, zemin), **Kombo** (sırayla yapılınca güçlenen), **Debuff**, **Buff**, **Ham hasar**. Öneri olarak iki
rol eklendi: **Konum** (çeken, iten, bağlayan) ve **Savunma** (blok ve savuşturmadan güç alan), çünkü eldeki silahların çoğu bunlara düşüyor.

**Kalın** kodda var, düz yazı önceden konuşulan, *eğik* 1 Ocak 2027'de üretilen. Boş kutu kalabilir, hepsi dolmak zorunda değil.

| Mesafe | Tür | Çevre | Kombo | Debuff | Buff | Ham hasar | Konum | Savunma |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Yakın | Kılıç |  |  |  | Kelle Kılıcı, *Yemin Kılıcı* |  |  | **Kınlı Kılıç** |
| Yakın | Büyük Kılıç |  | Yalancı Kılıç |  |  | *Mezar Taşı* |  |  |
| Yakın | Balta | Devirici |  |  |  | Cellat Baltası |  |  |
| Yakın | Hançer | *Çalı Bıçağı* | **Üçleme Hançerleri**, **Kalabalık** | Yankesici |  |  |  |  |
| Yakın | Gürz | **Köz**, **Kutup** |  | Kurşun Tokmak |  |  | **Mıknatıs Gürz** | **Kor Çekici** |
| Yakın | Eldiven |  |  |  | Rün Eldiveni |  |  | *Kapan Eldiveni* |
| Yakın | Meç |  | *Düello Meçi*, *İğne* |  |  |  |  |  |
| Yakın | Tırpan |  |  |  | *Ekin Tırpanı* |  |  |  |
| Yakın | Kalkan |  |  |  |  |  | *Fırlatılan Kalkan* | *Dikenli Kalkan* |
| Yakın | İkiz Silah |  |  | *Ateş ve Buz* |  |  |  |  |
| Orta | Mızrak |  |  |  | *Sancak Mızrağı* | Uç Mızrağı |  |  |
| Orta | Zincirli |  |  | Hasat Orağı |  |  | **Gemi Çapası**, **Ters Akıntı**, Zincir Orak | *Dönen Zincir* |
| Orta | Fırlatılan |  |  |  |  | **Dönen Balta** | **Kanca** |  |
| Orta | Asa | Ölü Çağıran Asa | Emanet Asa | *Susturan Asa* |  |  |  |  |
| Orta | Teber |  |  |  |  | *Kapı Bekçisi* |  |  |
| Orta | Kamçı | *Terbiyeci* |  | *Kırbaç* |  |  |  |  |
| Orta | Şişe | *Yağ Tulumu* |  |  |  |  |  |  |
| Orta | Kitap |  | *Üç Sayfa* |  |  |  |  |  |
| Orta | Çalgı |  |  | *Ninni Flütü* | *Savaş Borusu*, *Koşu Zili*, *Taş Davul* | *Çatlak Keman* |  |  |
| Orta | Karma Bıçak |  | *Saçılan Bıçaklar*, *Çember Bıçak* |  |  | *Şuriken* | *Kunai* |  |
| Uzak | Yay | *Seken Yay* | *İğneli Yay* | *Çıngıraklı Yay* |  |  |  |  |
| Uzak | Arbalet |  |  |  |  | Kurmalı Arbalet | *Kazık Arbaleti* | *Siperli Arbalet* |
| Uzak | Tüfek |  |  |  |  | *Ağızdan Dolma*, *Tekrarlı Tüfek* | *Geri Tepen* |  |
| Uzak | Üfleme Borusu |  |  | *Uyku Dikeni*, *Felç Dikeni* |  |  |  |  |
| Uzak | Havan |  |  |  |  | *Kuşatma Havanı* |  |  |
| Uzak | Cirit |  |  |  |  | *Av Ciriti* |  |  |

**Bu turda üretilenler (kodda yok; sayılar başlangıç değeri)**

| Silah | Kuralı | Zayıf yanı |
| --- | --- | --- |
| Seken Yay | Ok taştan ve binadan bir kez seker; seken ok 10 yerine 16 vurur | Açık alanda sıradan |
| İğneli Yay | Ok 6 vurur ve saplı kalır (en çok 4). Öteki eldeki yakın silahla vurunca hepsi sökülür, her biri 6 hasar | Yakına girmek gerekir |
| Çıngıraklı Yay | 8 hasar. Vurulan 8 sn çalıda gizlenemez, yürüdükçe çıngırağı duyulur | Hasarı düşük |
| Kazık Arbaleti | 14 hasar, 2,5 m iter. Arkasında ağaç, kaya ya da bina varsa 1 sn oraya çivilenir | Arkası boşsa yalnız iter |
| Siperli Arbalet | 15 hasar. Yerinde kurarken önden gelen ilk darbeyi kendisi karşılar | Arkası açık |
| Ağızdan Dolma | 40 hasar, 18 m. 1,2 sn nişan alır, çizgisi yerde görünür | 4 sn durarak dolar, sesi uzaktan duyulur |
| Geri Tepen | 5 m'lik kısa koni, 22 hasar. Ateş edeni 3 m geri fırlatır | Uzak türün en kısası; arkan duvarsa kaçamazsın |
| Sancak Mızrağı | Ağırı mızrağı yere diker: 4 m içindeki dostların staminası %30 hızlı dolar, 10 sn | Dikiliyken yumrukla dövüşülür, rakip söküp atabilir |
| Saçılan Bıçaklar | Karma Bıçak türünde. Atılan bıçak yerde kalır. Üstünden geçince geri alınır ve sonraki atış 7 yerine 12 vurur | Bıçaklar rakibin arkasında kalır |
| Susturan Asa | 7 hasar. İsabet, hedefin yeteneklerinin beklemesine 1 sn ekler | Yetenek kullanmayana karşı zayıf |
| Dönen Zincir | Blok tutulurken zincir döner, önden gelen okları düşürür | Yakın darbeyi karşılamak iki kat stamina yer |
| Kapan Eldiveni | Savuşturduğun rakibi tutup 2 m arkana savurur | Menzili en kısa silah |
| Yemin Kılıcı | Savaşta ilk vurduğun kişi yeminlin olur: ona %20 çok, başkasına %20 az vurursun | Kalabalıkta kötü |
| Mezar Taşı | Ağırı 40 hasar, hazırlığı hafif darbeyle kesilmez | Feint atılamaz |
| Çalı Bıçağı | Çalıdan çıktıktan sonraki 2 sn'de ilk vuruş 7 yerine 22 | Çalı yoksa sıradan |

### Silah türleri (VAR, 1 Ocak 2027)

Rol 1: özelleştirmeden önce türler netleşsin; büyük kılıç ve arbalet birer tür olsun. Tür, sayıları ve tek bir **tür kuralını** belirler.
Aynı türdeki silahlar bu kuralı paylaşır, her silah üstüne kendi özelliğini ekler.

| Tür | Hazırlık | Hafif / ağır hasar | Menzil | Tür kuralı | Silahlar |
| --- | --- | --- | --- | --- | --- |
| Kılıç | 0,5 sn | 9 / 20 | 2 m | Savuşturunca sonraki saldırı 10 stamina ucuz | Kınlı Kılıç |
| Büyük Kılıç | 0,8 sn | 18 / 34 | 2,6 m | Feint ucuz (5), ardından gelen saldırının hazırlığı 0,55 sn | Yalancı Kılıç |
| Hançer | 0,5 sn | 7 / 14 | 1,6 m | Dash'ten sonraki saldırı tam hasar verir | Üçleme, Yankesici |
| Balta | 0,6 sn | 11 / 22 | 2 m | Geniş savurur (150 derece), birden çok kişiye vurur | Cellat, Devirici |
| Gürz | 0,6 sn | 10 / 20 | 2 m | Bloklanan darbesi 25 yerine 40 stamina götürür | Kor Çekici, Mıknatıs Gürz, Kurşun Tokmak |
| Mızrak | 0,6 sn | 16 uçta, 4 içeride | 3 m | Ucuyla vurmak sert, dibi zayıf | Uç Mızrağı |
| Fırlatılan | 0,5 sn | 11 / 18 | 8 m | Silah elden çıkar ve geri dönmesi gerekir | Dönen Balta, Kanca |
| Zincirli | 0,7 sn | 9-12 / 22 | 2,2 m | Ağırı yer değiştirir: çeker, çekilir ya da bağlar | Gemi Çapası, Zincir Orak, Hasat Orağı |
| Arbalet | 0,5 sn | 20 | 14 m | Yalnız yerinde dururken kurulur. Yürümek kurmayı bekletir, darbe yemek sıfırlar | Kurmalı Arbalet |
| Asa | 0,5 sn | 7 / - | 2 m | Ağırı vurmaz, yetenekle ya da çağırmayla ilgili bir iş yapar | Emanet Asa, Ölü Çağıran Asa |

**İkinci tur: yeni türler (VAR, 1 Ocak 2027)**

Rol 1 baktı. **Beğenildi (KONUŞULDU):** Yay, Tüfek, Eldiven, Meç, İkiz Silah, Teber, Kamçı, Şişe, Kitap, Çalgı ve Havan'ın kuralları; Düello Meçi,
Ateş ve Buz, Kapı Bekçisi, Terbiyeci, Yağ Tulumu, Üç Sayfa, Uyku Dikeni, Kuşatma Havanı. **Yeniden yazıldı:** Tırpan, Üfleme
Borusu. **Sonradan kuralı bulundu (KONUŞULDU):** Kalkan. **Çıktı:** Sapan. **Yeni (Rol 1 istedi, sayıları ÖNERİ):** Cirit ve Karma Bıçak.

Ölçü: tür, oyuncudan ötekilerin istemediği bir şey istemeli; yalnız görünüşü farklıysa yeni tür değil, yeni silahtır.

| Tür | Tür kuralı | İlk silahı | Zayıf yanı |
| --- | --- | --- | --- |
| Yay | Gerdikçe uzağa ve sert gider; gererken yavaş yürünür | (ağaçta) | Yakında geremez |
| Tüfek | Hızlı ateş eder ama nişan çizgisi yerde görünür | Tekrarlı Tüfek: 3 atış üst üste (8'er hasar, aralarında 0,35 sn), sonra 2,5 sn dolar. Ağızdan Dolma yavaş istisnadır | Nereye sıkacağı belli |
| Eldiven | 1,4 m. Yürürken vurabilen tek tür ("saldıran yerinde durur" kuralının bilerek istisnası) | (ağaçta) | En kısa menzil |
| Meç | Dar (30 derece), 2,6 m. Atılarak saldırısı 30 yerine 20 stamina | Düello Meçi: atılarak isabetten sonraki 1,5 sn'de ilk hafif +5 | Yana adım atan kurtulur |
| Tırpan | Çok geniş biçer: 360 derece, 3,5 m (öteki yakın türler 2 m). 0,8 sn hazırlık | Ekin Tırpanı: öldürdüğü her yaratık 10 sn %5 hız verir, en çok 3 kez | En yavaş yakın türlerden, hasarı orta (12) |
| Kalkan | Blokladığı darbenin hasarının yarısı birikir (en çok 20, 6 sn), sıradaki yakın isabete eklenir. Ok, büyü ve yaratık darbesi de biriktirir. Blok yine aynı staminayı yer. Biriken güç karakterin çevresindeki altın halkada görünür | Dikenli Kalkan (8 / 16): yakın darbenin %50'si, son an bloğunda %100'ü vurana döner; mermi dönmez, birikir. Fırlatılan Kalkan (10): ağırı 8 m'ye fırlatır, sol tık ona zıplatır (0,3 sn, en çok 12 m), iniş 2 m'ye 14 + biriken güç | Feint ya da beklemek gücü boşa düşürür. Fırlatılan elde değilken blok yok |
| İkiz Silah | Her saldırı iki kez vurur (5 + 5). Son an bloğu yalnız birincisini savuşturur | Ateş ve Buz: ilki yavaşlatır, ikincisi yavaşlamışa +4 | Normal blok ikisini de durdurur |
| Teber | 3 m, 16 / 32 hasar (temel hasarı yüksek tür). Ağırlaşan saldırı 1,5 sn'ye kadar havada bekletilir, bırakınca iner | Kapı Bekçisi: bekletirken önüne giren kendiliğinden vurulur | Beklerken saniyede 10 stamina gider |
| Kamçı | 4 m, 6 hasar. Hazırlıktaki rakibe değerse sendelemesi 0,3 yerine 0,6 sn | Terbiyeci: vurduğu yaratık 5 sn en yakındaki rakibine saldırır, boss'a işlemez | Hasarı düşük, erken vuran bir şey kazanmaz |
| Şişe | Kişiye değil yere atılır, 2 m'lik zemin bırakır; iki ayrı zemin birleşince tepki verir | Yağ Tulumu: yavaşlatan yağ, ateş değince 3 sn yanar | Zeminden çıkan kurtulur |
| Kitap | Vuruşlar sırayla ateş, buz, yıldırım olur. İptal etmek (feint) sayfayı çevirir | Üç Sayfa: üçü de aynı kişiye değerse +14 | Sıradaki elementi rakip de görür |
| Çalgı | Çalınca 3,5 m'deki dostlar **ve çalan** 6 sn güçlenir; silah değiştirince sürer. Dalganın hasarı azdır | Savaş Borusu: sonraki 3 vuruş %15 güçlü | Çalarken açık kalınır |
| Üfleme Borusu | 3 hasar. İsabetler birikir, 6 sn içinde 3.'sü dolar ve silahın etkisi başlar | Uyku Dikeni: 1 sn uyutur, hasar uyandırır | Blok ve dash birikmeyi keser |
| Havan | Engelin üstünden aşar, 6-20 m. Düşeceği yer 1,2 sn önceden görünür | Kuşatma Havanı: 2 m çevreye 30 hasar | 6 m'den yakına atamaz |

| Cirit (uzak) | Mızrağın fırlatılanı: 3 tane taşınır, yakında saplar (3 m), ağırı 12 m fırlatır. Atılan, yerden ya da hedeften geri alınır | Av Ciriti: 18 hasar, saplandığı kişi 2 sn %30 yavaşlar | Üçü de atılınca yumruk kalır |
| Karma Bıçak (orta) | Aynı tuş iki iş görür: imleçteki rakip 2 m içindeyse keser, uzaktaysa 8 m'ye kadar fırlatır | Kunai (aşağıda) | İki işte de uzmanından zayıf |

**Bu türlere eklenen silahlar (VAR, 1 Ocak 2027)**

| Silah | Tür | Kuralı |
| --- | --- | --- |
| Kunai | Karma Bıçak | 8 hasar. Saplandıktan sonraki 3 sn'de ağır saldırı seni onun yanına atar (en çok 12 m). Atılırken kaçarsa son yerine gidersin |
| Şuriken | Karma Bıçak | 3'lü yelpaze, her biri 4 hasar: yakında üçü de değer, uzakta biri |
| Çember Bıçak | Karma Bıçak | 9 hasar. En yakındaki 2 kişiye daha seker, sonra döner; dönene kadar yumruk |
| Kırbaç | Kamçı | 6 hasar. Her isabet rakibin bloğunu 4 sn 5 stamina pahalılaştırır, en çok 3 kez |
| İğne | Meç | İsabet rakipte iğne bırakır, en çok 4. Atılarak saldırı hepsini söker, her biri 6 hasar (İğneli Yay'ın fikri) |
| Koşu Zili | Çalgı | Buff: 6 sn %15 hızlı yürürsünüz |
| Taş Davul | Çalgı | Buff: yediğiniz sonraki darbe %40 az vurur |
| Ninni Flütü | Çalgı (istisna) | Çevredeki rakipler 4 sn %20 zayıf vurur |
| Çatlak Keman | Çalgı (istisna) | Buff vermez: 8 m'lik dar çizgi, 14 hasar |
| Felç Dikeni | Üfleme Borusu | Dolunca 1,5 sn dash atılamaz |
| Tekrarlı Tüfek | Tüfek | Yukarıda |

Çalgı, tek başına oynayana da yarar: ikinci elde taşınır, çalınır, X ile asıl silaha geçilir ve güç onunla sürer.

**Çakışma ve açık konular:**
- Çalgı çalana da işler, tek kişilikte hemen denenir. "Dosta işlesin mi?" sorusu [Dovus.md](Dovus.md)'de hâlâ **AÇIK**.
- Tekrarlı Tüfek'in 2. ve 3. atışı 0,5 sn hazırlık kuralından kısadır; uyarı, hiç kaybolmayan nişan çizgisidir.
- Teber'in beklemesi, konuşulan "geciktirilebilen saldırı" fikrini karşılar.
- **Çizim:** önce kurallar yazılır ve eldeki çizimlerle denenir; beğenilen silaha özel çizim yaptırılır (Rol 1, KARAR).

- Büyük Kılıç'ta feint'e kanan 0,4 sn açık kalır, sonraki darbe en erken 0,55 sn'de gelir: kesin vuruş çıkmaz, üstünlük verir.
- Uzun Yay yine bırakılmış durumda, geri gelen yalnız yay türü.

**Başka oyunlardan bakılanlar**

| Oyun | Orada ne var | Bizde |
| --- | --- | --- |
| Mordhau | Her hazırlık iptal edilebilir, feint 10 stamina | Aynısı zaten var; Büyük Kılıç'ta 5'e iner |
| Dark and Darker, PoE2 | Arbaletin kurulması yavaşlatır ya da yerine çiviler (kaynaklar sayıda ayrışıyor) | Arbalet yalnız dururken kurulur |
| V Rising | Büyük kılıcın iki yeteneği de yaklaştırır: ileri atılıp savurma ve sıçrama | Yavaş silah atılarak saldırıyla yaklaşır |
| Elden Ring | Koşu ve takla sonrası saldırılar ayrı; büyük silahlar daha ağır sendeletir | Dash sonrası saldırı |
| Albion | Silah yetenekleri belirler, mızrak en uzun yakın menzil | Mızrak 3 m |

### İkinci silah dalgası (VAR, 1 Ocak 2027)

Var olan altı silahın dokunmadığı sistemlere birer silah: stamina, feint, zehir, dash, kaçış, ağaç, yetenek. Hazırlıklar en az 0,5 sn.

| Silah | Sistemi | Kuralı | Zayıf yanı |
| --- | --- | --- | --- |
| Kurşun Tokmak (common) | stamina | 5 hasar ama isabet 20 stamina götürür (ağırı 10 hasar, 35 stamina). Canı değil nefesi bitirir, öldüren kırılma bitiricisidir | Staminası olmayan yaratığa karşı zayıf |
| Yalancı Kılıç (uncommon) | feint | Büyük Kılıç türünün ilk silahı oldu (Rol 1, 1 Ocak 2027). İptal bedeli 10 yerine 5; iptalden sonraki 2 sn içinde başlayan saldırının hazırlığı 0,8 yerine 0,55 sn | Kanmayan rakibe karşı yavaş ve pahalı |
| Hasat Orağı (uncommon) | zehir | 8 hasar. Ağırı hedefte kalan zehrin tamamını bir anda işletir ve zehri bitirir | Zehir yoksa ağırı yalnız 14 |
| Kurmalı Arbalet (uncommon) | konum | Arbalet türünün ilk silahı oldu (Rol 1, 1 Ocak 2027). Tek ok: 20 hasar, 14 m. Yalnız **yerinde dururken** kurulur, 1,5 sn | Attıktan sonra uzaklaşıp durmak gerekir |
| Zincir Orak (rare) | kaçış | 9 hasar. Ağırı isabet ederse 4 sn zincirler: ikiniz de 5 m'den fazla ayrılamazsınız. Dash zinciri koparır ama o dash iki kat stamina yer | Sen de kaçamazsın |
| Devirici (rare) | ağaç | 12 hasar. Ağırı ağaca gelirse ağacı imlecin yönüne devirir (8-60 hasar), 12 sn'de bir | Ağaçsız yerde sıradan |
| Emanet Asa (rare) | yetenek | 7 hasar. Ağırı asayı 8 m'ye kadar yere diker; sıradaki yetenek senden değil asadan çıkar | Asa dikiliyken yumrukla dövüşülür (4) |

Kodlaması en zor olan Emanet Asa'dır, çünkü yeteneklerin çıkış yeri değişir. Bu dalganın unique'leri temelleri oynandıktan sonra tasarlanır.

### Eşya nereden gelir (ÖNERİ, 1 Ocak 2027; kodda yok)

Çapa, Gürz ve bütün unique'ler "bulunur" diye yazılı ama kampın sandığı şimdi yalnız tecrübe veriyor.

| Kaynak | Verdiği |
| --- | --- |
| Ana bina, Silah Tezgahı | planı açılmış common, uncommon ve rare, yapılır ("Yeni silahların şartları") |
| Kamp sandığı | 1 silah: %60 uncommon, %33 rare, %7 unique |
| Büyük boss'lar (8 yer) | 1 rare kesin, %25 unique, %2 Artifact |
| Ölen oyuncu | üstündekilerin hepsi (TASARIM_TASLAK'ta karar, kodda yok; önce çanta oda sahibine geçmeli) |

### Zırh seti yetenekleri (ÖNERİ, 1 Ocak 2027, kodda yok)

İstek: zırhlarda bir tane savunma yeteneği olsun ya da support gem mantığıyla ilerlesin. Öneri ikisini birleştirir:

- Üç parça: başlık, gövdelik, ayakkabı. Yeteneği yalnız **gövdelik** verir, tek tuştur. Bedeli stamina ve bekleme süresidir.
- Aynı setten 3 parça, gövdeliğin yeteneğine hazır takılı bir support gibi işler. Support gemler gelince aynı yere takılır.

| Set | Gövdeliğin yeteneği | 3 parça |
| --- | --- | --- |
| Kaya | 1,5 sn darbeyle kesilmez, hasarı tam yer | Yediği her darbe sonraki ağır saldırıya +5 (en çok +15) |
| Borç | 3 sn alınan hasar ertelenir, sonra 6 sn'de ödenir | Ödeme sürerken her isabet kalan borçtan 6 siler |
| Yankı | Yere iz bırakır; 4 sn içinde yeniden basınca oraya döner | Dönünce izin çevresindekiler 2 m itilir |
| Yılan Derisi | Derisini bırakıp 3 m çekilir, zehri ve yavaşlatmayı siler | Kalan deri 1 sn sonra zehir bulutu olur |
| Paratoner | 2 sn gelen ok ve büyüyü tutar (en çok 3) | Tutulan her biri sonraki vuruşa +5 |

## 5. Ekiple konuşulacak

- **Çıkışta bütün çanta:** taslaktaki "çekirdek seviyesi yükseldikçe çıkarılabilecek eşya artar" kararının yerine geçiyor.
- **Savaşta koşu yok:** taslaktaki "savaşta koşu saniyede 10 stamina" kararının yerine geçiyor (`DovusAyarlari` > Run In Fight).
- **Zırhçı ve silahçı:** ileri seviyede altın verip rastgele unique almak. Unique sayıyı değil kuralı değiştirsin (ÖNERİ).
- **Tüccar:** haritada, malı değişen bir satıcı.
- Ölünce yalnız taşınan altın düşer, çantanın kalanı şimdilik düşmez.
- Kından karşılık neredeyse kesin vuruştur, çünkü savuşturulan saldıran toparlanmadadır. İlke "savuşturma saldıranı açık bırakmaz"
  idi; burada bilerek istisna.
- Elde silah çizimi yok: karakter kendi saldırı kareleriyle sallıyor, iz silahın gerçek menzilini gösteriyor.

## 6. Kod

- `Game/Combat/Sim`: `WeaponSettings` (silahın sayıları), `CombatSimWeapons` (kın, karşılık, el değiştirme), `ThrownWeapons` (uçuş).
- `Game/Esya`: envanter, yapım, tezgâh (`Bench`), depo (`Stash`), olta kuralları ve testleri (`BenchTests`). Sayılar: `Harita/Resources/Harita/EsyaAyarlari.asset`.
- `Vault`: maçlar arasında kalan lobi sandığı: ayır, yanında götür, çıkar, kaybet; metne yazılır. Testleri: `VaultTests`. Ekranı `Harita/Kod/HaritaMac.cs`.
- `WeaponRules` (tür kurallarının sayıları), `CombatSimArsenal` ve `WeaponTouch` (isabetin sonucu), `WeaponField` (mermi, yağ, dikilen silah, ceset).
- `Game/Esya/Sim/WeaponCatalog`: 52 silahın listesi. `CreatureSim.Arsenal`: yaratığa uyku, büyülenme, zincir. Testleri: `ArsenalTests`.
- `Harita/Kod/HaritaSilahlar.cs`: bunların haritadaki yanı, çizimi ve G paneli.
- `MagnetMarks` (işaret ve çarpıştırma) da orada. Testleri: `NewWeaponTests`.
- `Harita/Kod/HaritaEsya.cs`: haritaya bağlandığı yer ve ekranı. `HaritaElde.cs`: eldeki ve yerdeki eşyanın çizimi. Her karede elin yeri `KlasVeri.json` (`el`).
- `GroundItems`: yerdeki eşyalar. Testleri: `GroundItemTests`. Eli boş kareleri `Tools/Harita/elde_kes.py`, `elde_doku.py` ve `elde_veri.py` paketler.
- `harita-dene` komutları: `esya ver <kimlik>`, `esya panel`, `esya hepsi`, `esya al <göz> <el>`, `esya cikar <el>`, `esya birak <el>`, `esya topla`, `esya yap <no>`, `esya silah` (tezgâh), `esya bosalt` (kaynakları depoya), `esya depola <göz>`, `esya depodan <göz>`, `esya sayfa depo|tezgah`, `esya altin <n>`, `esya degis`, `esya fener`,
  `esya kaynak <n>`, `esya olta`, `esya su`, `esya canta`, `esya bak`.
