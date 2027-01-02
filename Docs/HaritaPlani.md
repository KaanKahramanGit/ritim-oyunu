# Harita planı

Haritaya yapılması planlanan her şey, iş kartlarına bölünmüş hâliyle. 2 Ocak 2027'de `TASARIM_TASLAK.md`, [Harita.md](Harita.md),
[Dovus.md](Dovus.md), [Esya.md](Esya.md), [Online.md](Online.md) ve base konuşmasından toplandı. Burada yeni bir kural uydurulmadı;
yeni olan her öneri **ÖNERİ** diye yazılı. Bugün neyin nasıl çalıştığı `Harita.md` dosyasındadır, burası yalnız yapılacaklardır.

**Etiketler** taslaktakilerle aynıdır: **KARAR** ekip onayladı, **YENİ** Rol 1 istedi, **ÖNERİ** onay bekliyor, **AÇIK** cevap yok,
sorulmadan kodlanmaz.

**Durum:** `[ ]` başlanmadı, `[~]` sürüyor, `[x]` bitti ve oynanıp onaylandı.

## Haritada bugün ne var, ne eksik

Sayılar `HaritaVeri.json` dosyasından. Yerlerin çoğu çizili ve büyük haritada işaretli, ama içlerinde oynanış yok.

| Yer | Sayı | Bugün | Eksik | Kart |
| --- | --- | --- | --- | --- |
| Başlangıç kampı | 6 | çalışıyor | | |
| Altın yatağı | 86 | kazılır ve tükenir; zengin olan zor bölgede | | H1 |
| Taş, odun | 196, 206 | toplanır, yapımda harcanır | | |
| Kömür, demir, yankı kristali | var | toplanır | hiçbir yerde harcanmıyor | H10 |
| Yaratık kampı | 361 | yaratıklar dolaşır, savaşır, ölür, eşya düşürür, baskın yapar | sandığı | H2, H3 |
| Dalgalı kamp | 23 | çalışıyor, sandığı silah verir | denenmesi, Kaan'ın onayı | H3 |
| Boss yeri | 8 | dövüşü ve ortak ganimeti çalışıyor | kendi çizimleri, eşya havuzları | H4 |
| Ortak çıkış | 10 | 8 sn bekleyip çıkılır, 4 saatte bir değişir | zindan çekirdeğiyle kaçışa dönüşmesi | H5, H7 |
| Mağara kapısı | 156 | yalnız kapı | içi | H7 |
| Bölge | 42 | yalnız görüntü | zorluk, hasar, direnç, yavaşlatma | H8 |
| Kule | 21 | yaklaşınca çevreyi haritada açar | | |
| Taş çemberi | 12 | yalnız görüntü | bir işi yok | H10 |
| Harabe | 24 | yalnız görüntü | bir işi yok | H10 |

Yıkılan base'in zindana dönüşmesi (H6), ortak craft yerleri (H9), ses (H11), zamanla artan tehlike (H12) ve her maçta değişen
harita (H14) ise haritada hiç yok.

## Yeni kararlar (2 Ocak 2027, Rol 1)

Hepsi **YENİ**: Kaan onaylayınca KARAR olur ve `TASARIM_TASLAK.md` dosyasına geçer.

1. Haritadaki bütün yaratıklar savaşır, ölenler ertesi sabah yenilenir. (H2)
2. Yaratıklar MMO'lardaki gibi belli eşyaları belli şanslarla düşürür. (H2)
3. Bölgelerin zorluğu farklıdır, **değerli kaynaklar ortada değil zor bölgelerde, kenarlardadır**. Taslaktaki "riskli ve değerli kaynaklar
   ortadadır" KARAR'ının yerine geçer. (H1, H8)
4. Kamp sayısı çok olur, zorluk kamptan kampa değişir. Sandık ödülü havuzdan rastgele gelir, zorluk arttıkça nadirliği artar. (H3)
5. Kaçış çekirdekle olur, 1 dakika sürer (eski 8 saniye kalktı) ve çekirdeğin bütün kaynakları çalışır: kendi base'in, hazır zindanlar, yıktığın base'in zindanı. (H5, H6, H7)
6. Bir maçta 4'ten fazla oyuncu olur. En az kaç kişi olacağı haritanın boyuna, kaynaklara ve içeriğe göre sonra belirlenir. (H13)

## Önerilen sıra (ÖNERİ)

| Sıra | Kart | Neden burada |
| --- | --- | --- |
| 1 | H1 Altın, base, sur, boss | kodda, denenecek |
| 2 | H2 Yaratıklar savaşır, eşya düşürür; H8'in zorluk tablosu | kodda, denenecek |
| 3 | H3 Kamplar ve sandık | kodda, denenecek |
| 4 | H4 Boss yerleri | kodda, denenecek |
| 5 | H5 Çekirdek ve kaçış | maçın sonu; kazandığını çıkarmak |
| 6 | H6 Yıkılan base zindan olur | H1 ve H5 gerekir; ikinci kaçış yolu |
| 7 | H7 Hazır zindanlar ve mahzen | kalan kaçış yolları |
| 8 | H8'in etkileri, H9 - H12 | çekirdek döngü oynandıktan sonra |
| 9 | H13 Online paylaşımı | her kart bitince kendi payı, kalanı burada |
| 10 | H14 Her maçta değişen harita | KARAR: "ilerleyen süreçte"; yerlerin kuralı oturmadan yapılmaz |

## Kartlar

### [~] H1. Altın yatakları, base seviyeleri, sur, depo ve base boss'u

Dal `e4-base`. Kaan'la 1 Ocak 2027'de konuşuldu, kodu yazıldı (72b126b), denenmesi bekleniyor; kuralların kendisi `TASARIM_TASLAK.md` bölüm 5'te.
Haritayı ilgilendiren kısmı:

- **YENİ:** altın haritada hazır durur; base ona göre kurulur, yanında kendiliğinden altın çıkmaz. Yatak paylaşılır ve **tükenir**.
- **YENİ:** bantlar kalkar. Altın elle, sınırlı miktarda taşınır. ÖNERİ: en çok 50, ölünce düşer.
- **YENİ:** base'in boss'unu kurulduğu bölge belirler. Başlangıçta orta Koca Boynuz, batı (karanlık) Çağıran, güney (ateş) Ocakkalp;
  kuzey ve doğu kendi boss'u çizilene kadar bu üçünden birini kullanır.
- **YENİ, değişti:** üç yatak: küçük, orta, zengin; **zengin olan zor bölgelerde, kenarda**. ÖNERİ: küçük yatak da seviye 3'e yeter, yalnız daha geç.
  Yatağın boyu bölgenin zorluğundan gelir (H8'deki tablo); eski "ortaya yakın olan zengindir" kuralı `e5-yaratik-ganimet` dalında kalktı.

*Bitti: oyuncu base yerini altına ve boss'a bakarak seçiyor; dört seviye, sur, depo ve boss haritada oynanabiliyor.*

### [~] H2. Haritadaki yaratıklar savaşır, ölür ve eşya düşürür

Dal `e5-yaratik-ganimet`, kodu yazıldı, denenmesi bekleniyor. Nasıl çalıştığı [Harita.md](Harita.md), "Yaratıklar" bölümünde.

- **YENİ:** kamptaki can, saldırı, yerde görünen uyarı ve tecrübe kuralları haritadaki 12 türe de gelir. Ölen ertesi sabah kampında yenilenir.
- **YENİ:** her türün bir ganimet tablosu olur: hangi eşya, hangi şansla.
- KARAR: tehdit güçten çok sayıdan gelir; yaratık build'e karşı değildir.
- İş iki parçadır: önce savaşmaları ve ölmeleri, sonra ganimet. Şanslar ayar dosyasında durur, zar seed'den atılır.

**Ganimet tablosu (ÖNERİ, başlangıç değerleri).** Her satır ayrı zardır, yani bir yaratık ikisini de düşürebilir.

| Rol | Boynuzlular | Kayıplar | Taşkanlar | Aile malzemesi | Silah |
| --- | --- | --- | --- | --- | --- |
| Sürü | Yavru | Sürünen | Çakıl | %10 | %0,5 |
| Dövüşçü | Tosvuran | Nöbetçi | Yontuk | %20 | %1 |
| Özel | Dikenli | Fenerci | Oyucu | %35 | %3 |
| Lider | Koca Boynuz | Çağıran | Ocakkalp | %100 | %10 |

- Düşen silahın nadirliği, yaratığın kampının zorluğuna göre H3'teki tablodan gelir.
- ÖNERİ: aile malzemesi üç tanedir: boynuz, yankı tozu, kor taşı. Koda böyle girdi. Enchantmaster'ın istediği malzeme bunlar olabilir; o gelene kadar biriktirilir.
- KARAR'daki **et** liderlerden de düşsün mü: **AÇIK**, çünkü etle ne yapılacağı henüz yok.
- **AÇIK:** düşen eşyayı kim alır: ilk alan mı, öldüren mi? ÖNERİ: ilk alan; oyun ihaneti yasaklamaz. Şimdi ilk alan alır.
- **YENİ:** sürü artık on vuruşta dağılmaz, baskın ancak hepsi ölünce biter.

*Bitti: karşılaşılan her yaratık can götürebiliyor, ölüyor, tecrübe ve şansına göre eşya bırakıyor; ertesi sabah geri geliyor.*

### [~] H3. Dalgalı kamplar ve sandık

Dal `e6-kamplar`. Kodu 2 Ocak 2027'de yazıldı, oynanıp denenmesi bekleniyor. Nasıl çalıştığı `Harita.md`, "Kamp".

- **YENİ:** dalgalı kamp haritada çok sayıda olur, zorluğu kamptan kampa değişir, ailesi bölgesine göredir.
- **YENİ:** sandık rastgele bir eşya verir (önceden yalnız silahtı). Kamp zorlaştıkça nadir gelme şansı artar.
- Zorluk H8'deki bölge tablosundan okunur; verideki eski zorluk kullanılmıyor.

**Sandığın nadirlik şansı (ÖNERİ, başlangıç değerleri).** Nadirlik mod sayısıdır, havuzlar `Esya.md` içinde. Sandık, boss ve yaratık artık her tipten eşya verir (2 Ocak 2027); beyaz kademede yalnız silah çıkar.

| Kamp zorluğu | Beyaz (modsuz) | Mavi (2 mod) | 3 mod | Unique |
| --- | --- | --- | --- | --- |
| 1 | %80 | %20 | | |
| 2 | %55 | %40 | %5 | |
| 3 | %30 | %50 | %19 | %1 |
| 4 | %10 | %50 | %37 | %3 |
| 5 | | %40 | %54 | %6 |

- **KARAR (Rol 1, 2 Ocak 2027):** dalgalı kamp 20-25 tane olur (şimdi 23), 361 yaratık kampının hepsi değil; kalanlar H2'deki gibi dolaşan kamplardır.
- ÖNERİ: havuzda blueprint'i kapalı silahlar da bulunsun. Blueprint o silahla **çıkış yapınca** açıldığı için dışarıda oynamanın asıl kazancı bu olur.
- **KARAR (Rol 1, 2 Ocak 2027):** biten kamp o maçta yeniden açılmaz, yoksa aynı sandık tekrar tekrar toplanır.
- **KARAR (Rol 1, 2 Ocak 2027):** kampın içinde PvP hep açıktır, odanın düğmesi kapalıyken de.
- Silah ortak ganimettir: herkes görür, ilk alan alır (H4).

*Bitti: farklı zorlukta ve ailede kamplar oynanıyor, sandıklar tablodaki şanslarla silah veriyor.*

### [~] H4. Boss yerleri

Dal `e7-bosslar`. Kodu 2 Ocak 2027'de yazıldı, oynanıp denenmesi bekleniyor. Nasıl çalıştığı `Harita.md`, "Boss yerleri".

| Yer | Merkeze uzaklık (birim) |
| --- | --- |
| Boynuzlu Kral'ın halkası | 306 |
| Bakır taç | 941 |
| Buzun altındaki | 979 |
| Kül Devi'nin arenası | 1061 |
| Fırtına çukurunun dibi | 1064 |
| Donmuş yanardağın kalbi | 1069 |
| Şimşek yutan | 1181 |
| Külün bekçisi | 1191 |

- Kamp boss'u gibi geniş alana vuran, saldırısı yerde görünen dövüş.
- **KARAR (Rol 1, 2 Ocak 2027):** sekizi birden yapılır, yenilen aynı maçta geri gelmez, alanında PvP hep açıktır.
- **KARAR (Rol 1, 2 Ocak 2027):** boss'tan düşenler ortaktır: herkes görür, biri alınca başkası alamaz.
- **KARAR (Rol 1, 2 Ocak 2027):** her yaratığın kendi eşya havuzu olacak. **AÇIK:** havuzlardaki eşyaların türü ve olasılığı; o belirlenene
  kadar boss'tan geçici olarak tek silah düşer.
- **AÇIK:** sekizinin de kendi çizimi mi olacak? Şimdi üç ailenin boss'larını ve saldırılarını kullanıyorlar.

*Bitti: sekiz halkada da başı, sonu ve ödülü olan bir dövüş var.*

### [ ] H5. Çekirdek ve kaçış

- KARAR: kaçmak için çekirdek gerekir. **YENİ:** aşağıdaki yolların hepsi çalışır.

| Çekirdek nereden | Nasıl | Bağlı olduğu kart |
| --- | --- | --- |
| Kendi base'in | sökersin, base patlar ve zindana dönüşür | H1 |
| Başkasının base'i | surunu aş, base'i patlat, yerine çıkan zindanı temizle | H6 |
| Hazır zindan | temizle, sonundaki çekirdeği al | H7 |
| Mühürlü mahzen | tek bir çekirdek, herkes ister | H7 |

- KARAR: çatışma sayacı durdurur; yaratıklar durdurmaz ama çekirdeğe ulaşırsa engel olur. Çekirdeğin yanındaki herkes kaçar.
- Bugün: 10 ortak çıkıştan açık olana gidilir, 8 saniye beklenir, çekirdek gerekmez. Bir anda 3 ya da 4 çıkış açıktır.
- **YENİ:** 8 saniyelik bekleme kalkar, çıkış **1 dakika** sürer. KARAR'daki "en az 1 dakika sürer ve duyulur" ile uyumludur.
- **YENİ:** ortak çıkış ayrı bir kapı değildir; herkese açık zindanların çekirdeğiyle kaçmaktır. 1 dakika çekirdeğin başında geçer, ayrıca bir
  çıkışa yürünmez.
- Haritada çizili 10 çıkış kapısı bu yüzden bugünkü işini kaybeder. ÖNERİ: yerleri hazır zindanların girişi olsun (H7).
- ÖNERİ: kendi base'inle başlanır; öteki yollar kartları bitince eklenir.

*Bitti: bir maç baştan sona oynanabiliyor: gir, güçlen, çekirdeği al, kaç ya da öl.*

### [ ] H6. Yıkılan base zindan olur

- KARAR: merkezi yıkılan ya da çekirdeği sökülen base patlar ve zindana dönüşür. Gücü ve ganimeti base'in gelişimine bağlıdır.
- YENİ: base yıkılınca deposu yağmalanır.
- **AÇIK:** zindanın boss'u eski sahibinin yankısı mı, base'in kendi boss'u mu? Sahibi geri dönebilir mi?

*Bitti: seviye 3 bir base'in kalıntısı, seviye 0 olandan hem daha zor hem daha kazançlı.*

### [ ] H7. Mağaraların ve hazır zindanların içi

- KARAR: baştan zindanlar vardır: Elit yuvası (et), terk edilmiş fabrika (malzeme), ortadaki **mühürlü mahzen** (nadir ekipman ve tek bir çekirdek).
- 156 mağara kapısı çizili, hiçbirinin içi yok.
- **YENİ:** hazır zindanların sonunda çekirdek vardır, herkes onunla kaçabilir (H5). Taslaktaki KARAR hazır çekirdeği yalnız mahzene veriyordu.
- **AÇIK:** içerisi ayrı bir yer mi, haritanın üstünde mi? Kaç kapı gerçekten açılsın?
  ÖNERİ: 156'sının hepsi değil; önce mahzen, sonra iki zindan türü.

*Bitti: mahzene girilip tek çekirdek alınabiliyor.*

### [ ] H8. Bölgelerin zorluğu ve etkisi

- **YENİ:** her bölgenin bir zorluğu vardır; yaratıkların gücü, kampların zorluğu ve kaynakların değeri bundan gelir.

**Zorluk dağılımı (ÖNERİ)**

| Zorluk | Bölgeler | Altın yatağı |
| --- | --- | --- |
| 1-2 | orta, yeşil (başlangıç kamplarının çevresi) | küçük |
| 3 | kuzey buz, doğu yıldırım, güney ateş, batı karanlık | küçük |
| 4 | aynı dört yönün zor bölgeleri, köşelerin içe bakan parçaları | orta |
| 5 | köşelerdeki karışımlar, Donmuş yanardağ, Fırtına çukuru | zengin |

Tablonun haritadaki karşılığı, zorluk 1'den 5'e:

| | 1 | 2 | 3 | 4 | 5 |
| --- | --- | --- | --- | --- | --- |
| Yaratık kampı | 36 | 16 | 42 | 101 | 166 |
| Altın yatağı | 10 | 1 | 27 | 19 | 29 |
| Mağara kapısı | 16 | 4 | 31 | 46 | 59 |

**YENİ:** her başlangıç kampına yaklaşık 80 birim uzağa bir küçük yatak eklendi; ilk base için zor bölgeye gitmek gerekmez.

- H1, H2 ve H3 bu tabloyu kullanır. Bu yüzden tablo ve veriye işlenmesi H2 ile birlikte yapılır, aşağıdaki etkiler sonraya kalır.
- Buz, yıldırım, ateş ve karanlığın zemini bugün yalnız görüntüdür, seçkin yaratıkları elementini taşır. Planlanan: hasar, direnç ve yavaşlatma.
- KARAR: haritada kaya, asit, uçurum gibi tehlikeler olur.
- **AÇIK:** hangi bölge ne yapsın? Etki sürekli mi, yalnız belirli yerlerde mi? Direnç nereden gelsin?
  ÖNERİ: bölge durduğun için can götürmesin; tehlike yerde görünen yerlerden gelsin ("her riskin okunabilir olması" ilkesi).

**Bölge tehlikeleri (ÖNERİ, 2 Ocak 2027, Rol 1 ile konuşuldu; kodda yok).** Bölge, durduğun için can götürmez; tehlike yerde görülür. Her bölgede dört tehlike vardır:

| Bölge | 1. Sık gelen | 2. Yerde duran | 3. Zorlayan | 4. Büyük olay |
| --- | --- | --- | --- | --- |
| Buz | Sarkıt düşmesi: gölgesi büyür, düşer | Çatlayan buz: 1,5 sn durursan kırılır, donarsın | Kaygan zemin: durunca kayarsın | Tipi (20 sn): görüş daralır, üşüme birikir; ateş başı ve yapı arkası korur |
| Yıldırım | Yıldırım: işaretten 1,2 sn sonra düşer, stamina da götürür | Yüklü taş: yakınında dövüşülünce dolar, boşalır | Top yıldırım: yavaşça sana süzülür, yaklaşınca patlar; rakibin üstüne çekilebilir | Fırtına (15 sn): yıldırımlar yürüyen bir hat hâlinde gelir |
| Ateş | Alev fışkırması: çatlak parlar, patlar | Kor zemin: üstünde kaldıkça yakar | Gaz cebi: ateş, büyü ya da alev değince patlar | Kül yağmuru (20 sn): açıkta iksir yarı etkili, yeni korlar çıkar |
| Karanlık | Gölge eli: yerden uzanır, 1 sn tutar; dash kurtarır | Lanetli çember: can yenilenmez, verdiğin hasar %20 artar | Fısıltı: ışıksız 10 sn kalınca gölgeler sana yönelir, yaratıklar uzaktan fark eder | Karartı (15 sn): ışıklar söner, gölgeler avlanır; fener korur |

- Zorluk 3'te ilk ikisi, 4'te üçüncüsü, 5'te dördüncüsü de çıkar. Yeşil bölge güvenlidir, base'in içinde tehlike çıkmaz.
- Karışık bölge iki elementin tehlikelerini daha seyrek taşır ve birleştirir: yıldırım buzda yayılır, gaz cebini patlatır; kor zemin karanlıkta ışık verir; karanlıkta çatlayan buz yalnız ışıkta görünür.
- Her tehlike en az 1 sn, büyük olay 10 sn önce haber verir. Aynı anda tek büyük olay olur, arası en az 3 dakikadır. Bir tehlike canın en çok %30'unu alır, aynısı 2 sn içinde iki kez vurmaz.
- Direnç hasarı ve süreyi azaltır, en çok %75. Yaratıklar da etkilenir; son vuran oyuncu yoksa eşya düşmez. **İkisi de onay bekliyor.**
- Yapım sırası: altyapı, yıldırım, alev fışkırması; sonra yerde duranlar ve gaz cebi; sonra top yıldırım, sarkıt, fısıltı; sonra büyük olaylar; en son birleşimler, gölge eli, kaygan zemin.

**Bölge laneti ve yaratık modları (ÖNERİ, 2 Ocak 2027).** PoE haritaları ve benzer oyunlar örnek alındı.

*Bölge laneti:* maç başında her bölge, elementinin üç lanetinden birini çeker (zorluk 5: iki). Bölgeye girince ve büyük haritada yazar. Can götürmez, alışkanlık bozar.

| Bölge | Lanetler |
| --- | --- |
| Buz | stamina %25 yavaş dolar / dash %25 pahalı / yavaşlatmalar iki kat uzun |
| Yıldırım | yetenek beklemesi %20 uzun / yaratıklar %20 hızlı saldırır / yaratık mermileri ikiye bölünür |
| Ateş | iksir %40 az dolar / ölen yaratık yerde kor bırakır / alınan ateş hasarı %25 fazla |
| Karanlık | alınan iyileşme %40 az / yaratıklar ışıksız oyuncuya %20 sert vurur / canın yarısının üstü kendiliğinden dolmaz |

**Seçkinlerin ilk sekiz modu kodda (2 Ocak 2027, oynanıp onaylanmadı):** Buz İzi, Kırılgan, Fırtına Çağıran, Kalkanlı, Alev İzi, Erimiş, Ruh Yiyen, Kan Emen ([Harita.md](Harita.md), "Seçkin yaratıklar"). Öteki sekiz mod, lanetler ve bölge tehlikeleri kodda yok.

*Yaratık modları:* seçkin yaratık, bölgesinden 1 (zorluk 3), 2 (4) ya da 3 (5) mod taşır; adı ve rengi modunu söyler. Oran: zorluk 3'te %5, 4'te %8, 5'te %12.

| Bölge | 1 | 2 | 3 | 4 |
| --- | --- | --- | --- | --- |
| Buz | Buz İzi: geçtiği yer yavaşlatır | Buz Hapsi: çevrene buz duvarı örer, bir yanı açık | Kırılgan: ölünce 1,5 sn sonra buz patlar | Don Zırhı: ilk 3 darbeyi yarıya indirir |
| Yıldırım | Fırtına Çağıran: sana işaretli yıldırım indirir | Yüklü: vurdukça kıvılcım saçar | Işınlanan: arkana geçer, yeri önce parlar | Kalkanlı: canının yarısı kalkandır, vurulmazsa dolar |
| Ateş | Alev İzi: geçtiği yer yanar | Magma Zırhı: zırhı kırılınca patlar | Erimiş: öldükten 3 sn sonra patlar | Kül Nefesi: yakınında iksir içilmez |
| Karanlık | Ruh Yiyen: yakınında ölen her yaratıkla güçlenir | Ruh Bağı: ölünce yakınındaki iki ölüyü kaldırır | Örten: çevresindekileri gizler | Kan Emen: verdiği hasarla iyileşir |

- Ödül tehlikeyle artar: bölgedeki her lanet +%15, yaratığın her modu +%30 nadir eşya şansı; seçkin yaratığın düşürme ihtimali üç kat.
- Yasak birleşimler: Işınlanan + Buz Hapsi, Kalkanlı + Don Zırhı, Erimiş + Kırılgan. Hasarı geri yansıtan mod yoktur.

*Bitti: oyuncu daha zor bölgeye, daha değerli kaynak için bilerek gidiyor.*

### [ ] H9. Ortak craft yerleri ve tüccar

- KONUŞULDU: haritada herkese açık hazır craft yerleri. Silahlar işlem boyunca tezgahta durur, tezgah ses çıkarır, silah çalınabilir.
  Craft, bir silahın yeteneğini söküp ötekine takmaktır.
- KONUŞULDU: malı değişen gezgin ya da sabit bir **tüccar**.
- ÖNERİ (`Dovus.md`): 3 yer, 45 saniye, çalmak 3-4 saniye.
- **AÇIK:** base'deki crafting bench rastgele silah çıkarır; ortak yer yetenek söküp takar. İkisi ayrı iş olarak kalsın mı?
  Tüccar neyle ödenir?

*Bitti: craft yapan oyuncu duyuluyor ve silahı elinden alınabiliyor.*

### [ ] H10. Boşta kalan yerler ve kaynaklar

- Kömür, demir, yankı kristali; 12 taş çemberi; 24 harabe. Hepsi haritada duruyor, hiçbirinin işi yok.
- **AÇIK:** iş mi verilsin, kaldırılsın mı? Lif, kil ve şifalı ot işi olmadığı için 31 Aralık 2026'da kaldırılmıştı.
  ÖNERİ: enchantmaster malzeme istiyor; yankı kristali o malzeme olabilir.

*Bitti: haritada toplanan her şeyin harcandığı bir yer var.*

### [ ] H11. Ses ve duyulma

- YENİ: koşu yürüyüşten uzaktan duyulur. ÖNERİ: yavaş yürüyüş 5 m, yürüyüş 12 m, koşu 30 m.
- KARAR: her makinenin kendi sesi vardır. YENİ: üretmek ses çıkarır, ses avcıları çeker.
- **AÇIK:** bant ve maden kalkınca base'de ne ses çıkaracak? ÖNERİ: crafting bench ve çekirdek sökme.

*Bitti: oyuncu koşup koşmamayı düşünerek seçiyor (taslaktaki Y2 kartı).*

### [ ] H12. Zamanla artan tehlike

- KARAR: yaratıklar her yönden, sürekli gelir; süre ve gürültü arttıkça güçlenir, yoğunluk gelgit gibi değişir.
- ÖNERİ: Maç 20-25 dakika; çekirdek ilk 8-10 dakikada sökülemez; mahzen belirli bir sürede açılır.
- Taslaktaki "kenarlar sakindir" önerisi geçersiz: kenarlar artık en zor ve en değerli yerler.
- **Değişmesi gereken:** Yağmacılar **bantlara** saldırıyordu (Y8), bantlar kalktı. **AÇIK:** yeni hedefleri ne? ÖNERİ: altın taşıyan oyuncu ve sur.

*Bitti: 5. dakikayla 20. dakika arasındaki fark oyuncuya söylenmeden anlaşılıyor.*

### [~] H13. Haritanın odada paylaşılması

2 Ocak 2027: kaynak toplama, çıkış, ağaç kesme, base, depo, tezgâh, maden ve yaratık ganimeti odada paylaşılıyor ([Online.md](Online.md), protokol 11).
Kalan: çantanın oda sahibine geçmesi, maç döngüsünün odada işlemesi, takımlar ve 4'ten fazla oyuncu. Çanta herkesin kendi bilgisayarında durur.

- Yeni kartların her biri kendi durumunu paketlere ekler, `Online.md` dosyasını günceller ve `OnlineRules.Version` değerini artırır.
- Çanta oda sahibine geçmeden eşya düşürme ve çalma açılmaz.
- **YENİ:** maçta 4'ten fazla oyuncu olur; oda bugün en çok 4 kişi alır. En az kaç kişi olacağı harita boyu, kaynak ve içerik oturunca belirlenir.

*Bitti: iki bilgisayar aynı yatağı kazıyor, aynı suru görüyor, aynı çıkıştan çıkıyor.*

### [ ] H14. Her maçta değişen harita

- KARAR: kaya, asit ve uçurum her maçta değişir. YENİ: kaynaklar ve craft yerleri dahil bazı bölgeler de. Harita şimdilik sabit.
- Rastgelelik seed'den gelir; her kaynağa yol olduğu doğrulanır (taslaktaki Y11 kartı).
- ÖNERİ: zemin ve dağlar sabit kalsın; değişen yalnız yataklar, kamplar, açık mağaralar ve craft yerleri olsun. Zemin, yükseklik ve engel
  verisi yaklaşık 65 MB'lık hazır dosyalardır, her maçta yeniden üretmek ayrı ve büyük bir iştir.

*Bitti: aynı seed aynı haritayı, başka seed başka yatak dağılımını veriyor ve her kaynağa yürünebiliyor.*

## Çelişkiler

Kodlamadan önce bilinmesi gerekenler.

1. **Ortadaki mahzen:** KARAR, nadir ekipmanlı mahzeni ortaya koyuyor; orta artık en kolay yer. Mahzen zor bir bölgeye mi taşınsın, ortada tek
   zor yer olarak mı kalsın: **AÇIK**. Ortadaki Boynuzlu Kral da bu yüzden en kolay boss olmalı. (H4, H7)
2. **Bantlar kalktı** ama taslaktaki eski KARAR maddeleri hâlâ bantlı: bandın oyuncuyu taşıması, zehir taşıması, rezonans modülü, Yağmacılar;
   ayrıca Y8, Y13 ve Y16 kartları. (H1, H12)
3. **Harita boyu.** ÖNERİ 400 x 400 metre ve 12 oyuncu. Bugünkü harita 2400 birim, yani yaklaşık 917 metre; kenardan kenara koşmak
   dümdüz yolda 2,5 dakikaya yakın sürer. Oyuncu sayısı buna göre seçilecek. (H13)

## Ekipten beklenen cevaplar

Sıradaki kartları açanlar. Ötekiler kendi kartında yazıyor.

| No | Soru | Öneri | Kart |
| --- | --- | --- | --- |
| 1 | Kaan yeni altı kararı onaylıyor mu? 3. karar eski bir KARAR'ı değiştiriyor | | hepsi |
| 2 | Ganimet ve sandık tablolarındaki şanslar başlangıç için uygun mu? | uygun, oynadıkça değişir | H2, H3 |
| 3 | Her yaratığın eşya havuzunda ne olsun, hangi olasılıkla? | boss ve sandık dolunca gezenlere geçilsin | H4 |

## Çalışma biçimi

- Her kart ayrı dal. Kart bitince bu dosyadaki işareti ve `Harita.md` aynı commit'te güncellenir.
- Cevabı gelen soru buradan silinir, karar `TASARIM_TASLAK.md` dosyasına yazılır.
- Yeni harita fikri önce buraya ÖNERİ olarak girer.
