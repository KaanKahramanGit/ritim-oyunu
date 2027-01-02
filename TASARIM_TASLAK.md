# Oyun Tasarımı: ritimsiz ve ızgarasız taslak

Bu bir taslaktır; ritimli eski `TASARIM.md` artık geçerli değildir ve yalnız eski dallarda durur. Harita, karakter ve kasaba kararları için `Docs/Harita.md` dosyasına da bakılır.

**Etiketler**
- **KARAR:** Ekip onayladı. Değiştirmek için ekibe sorulur.
- **YENİ:** Rol 1 bu yönü istedi. Kaan onaylayınca KARAR olur.
- **ÖNERİ:** Denenmedi veya onaylanmadı. Sayıların hepsi başlangıç değeridir.
- **AÇIK:** Henüz cevap yok. Varsayımla kodlanmaz.

## 1. Oyunun özü

**YENİ:** Yetenek tabanlı dövüş, kasaba/fabrika kurma ve kule savunmasını birleştiren online PvPvE extraction oyunu.

**KARAR:** Oyuncular haritaya aynı anda girer, kasaba kurarak veya karakterini geliştirerek güçlenir ve ganimetle kaçmaya çalışır. Kaçmak için kasabanın çekirdeği sökülür; kasaba patlar ve başkaları için zindana dönüşür.

**Oyunu farklı kılan (YENİ):** Ürettikçe ses çıkarırsın, ses avcıları çeker, kaçarken kasabanı patlatırsın.

**İlkeler (KARAR)**
1. Oyun ihaneti yasaklamaz, duyurur. Rol yapma özgürlüğü önceliklidir.
2. Moblar build'e counter olmaz, oyuncular olur.
3. Nefes aralığını oyun vermez, iyi savunma kazandırır.
4. Her savaşın ve kararın okunabilir bir riski vardır.
5. Çeşitlilik hem içerikten hem sistemlerin birbiriyle etkileşiminden gelir.

## 2. Neden değişti (YENİ)

- Hücreli haritada ritimle gezmek denendi. Ne hareket ne animasyonlar beğenildi.
- **Kalktı:** ritim, metronom, Perfect, ritimle kazanılan momentum, hücre hücre yürüyüş, altıgen ve kare ızgara, müziğin oynanışı yönetmesi.
- **Kaldı:** görünmez sabit saat. Kasaba, moblar ve hasar sabit aralıklarla hesaplanır; oyuncu bunu hissetmez.

## 3. Hareket ve ses

**YENİ**
- Harita serbesttir, ızgara yoktur. Karakter WASD ile her yöne serbest yürür.
- Koşu vardır. Hızlıdır ama ayak sesi daha uzaktan duyulur.
- Ses ortamı haritanın doğal sesleridir. Arkada hafif bir müzik olabilir, oynanışa bilgi vermez.

**ÖNERİ**
- Kamera tepeden eğiktir ve karakteri izler.
- Koşu, dövüşle aynı staminayı harcar. Dövüşte hasar alınca kısa süre koşulamaz; dövüşe girmemiş oyuncu serbestçe koşar.
- Hız: yürüyüş 4 m/sn, koşu 6,5 m/sn, bant üstünde durunca bandın hızı (saniyede 4 birim), at 9 m/sn.
- Duyulma mesafesi: yavaş yürüyüş 5 m, yürüyüş 12 m, koşu 30 m.
- İsteğe bağlı bir ayarla sesin yönü ekranda da gösterilebilir, işitme engelli oyuncu da oynayabilir. Eski belgedeki "ekran kenarı efekti yok" kararıyla çeliştiği için ekip onayı ister.

## 4. Dövüş ve build'ler

**YENİ**
- Dövüş iki örneği birleştirir. Albion Online'dan: tepeden bakış, eşyadan gelen yetenekler, konum alma. Soulslike oyunlardan: ağırlığı olan saldırılar, stamina, zamanlama.
- Ustalık rakibi okumaktan, doğru anı beklemekten ve staminayı yönetmekten gelir.
- Panik cezalandırılır: tuşlara basıp duran oyuncu staminasını bitirir ve açıkta kalır.
- **Her hamle stamina harcar, hiçbiri geri gelmez.** Ustalık, staminayı boşa harcamamak ve rakibe boşa harcatmaktır.
- **Son an ilkesi:** son anda yapılan hamle (blok, kaçınma, iptal) daha çok kazandırır ama her zaman doğru seçim değildir. Saldırının feint olup olmayacağı belli değildir; bazı yetenekler de beklemeyi cezalandırır.
- Arkadan gelen saldırı da görülür; erken fark eden yürüyerek veya arkaya blok basarak karşılık verebilir.
- Yetenekler de aynı kurallara uyar; bedelsiz ve anında çıkan yetenek yoktur.
- Feint vardır: saldıran, saldırıyı son ana kadar iptal edebilir. Kandırmak **üstünlük** kazandırır, kesin vuruş kazandırmaz. Kesin vuruş birden fazla hamlelik bir akışla kurulur.
- **Darbe hafif saldırıyı keser.** Bazı build'ler bunu bozar: durdurulamaz saldırı veya ağır zırhla kesilmeme.
- **Staminaya saldırmak ayrı bir yoldur.** Staminası biten rakibe ağır bir bitirici vuruş yapılabilir.
- **Yürüyerek saldırıdan çıkılmaz**, ama mesafe oyunu (kite) hem yakıncı hem uzakçı için vardır.
- Dövüş uzun sürebilir ama ağır hissettirmez; hızlı kararlar üzerine kuruludur.
- **Stamina:** oyuncu kendininkini görür, rakibinkini yalnızca animasyondan anlar. Ekranda hamle sonucu yazmaz.
- **Sayı üstünlüğü genelde kazanır**, ama 2'ye 1'de kalan çaresiz değildir; farklı bir stratejiyle karşılık verebilir.
- **Savaşa girmemek serbest, girdikten sonra çıkmak zordur.** Zor ama imkansız değildir; yeni oyuncu ustadan kaçabilir. Pusu, girmeme seçeneğini kaldırabilir. Bir dövüşten kaçan güvende sayılmaz: haritadan çıkarken yerinde durmak zorundadır ve orada yeniden dövüşe zorlanabilir.
- **Pusunun karşılığı vardır:** erken fark etmek, dikkatli yürümek, tehlikeli yere adım atmamak.
- **Savaş üç durumda başlar:** oyuncu saldırınca veya karşılık verince; yakın dövüşte darbe yiyince ya da bloklayınca; pusuya düşünce.
- **Uzakçı kimseyi savaşa zorlayamaz.** Ok hasar verir ve anlık sendeletir ama savaşı başlatmaz. Atan da yayı gererken yavaşlar; ıskalarsa rakibi elinden kaçırabilir. Kaçan oyuncu oku dodge ile boşa çıkarabilir; birden fazla uzakçıya karşı da cevap budur. Uzakçının zayıflığı, ondan rahat kaçılabilmesidir.
- **Yetenekler eşyadan gelir**, ayrı bir yetenek ağacı yoktur. (**ÖNERİ, 31 Aralık 2026:** yalnız pasif güçlendirme veren ağaç kodda denenebilir, onay bekliyor: [Docs/Yetenek.md](Docs/Yetenek.md))
- **ÖNERİ, 2 Ocak 2027: Ölüm Şövalyesi (yeni karakter, kodda; görünüşü temsili).** Ölmüş bir şövalyenin iskeletine bir ruh girmiş ve onu zırhıyla birlikte ayağa kaldırmıştır. Zırhı paslı ve kırık, pelerini yırtıktır; göğsündeki yarıktan kaburgası ve içinde yanan soluk ruh ateşi görünür, miğferin göz yarığından da aynı ışık sızar. Ateş can çektikçe büyür, canı azaldıkça söner. Kemik kıymıkları hedefe saplanır, ruh bağı kıymık sayısına göre hasar verip can doldurur. Sayılar hesapla kuruldu, oynanmadı. Kodda konuşulmadan seçilenler: [Docs/Beceri.md](Docs/Beceri.md), "Yeni karakterler".
  - **Pasif, Sahipsiz Kemikler:** her seviye +%1 yetenek gücü. Üstünde kıymık olan düşman ölünce en çok 4 kıymık 5 m içindeki en yakın düşmana saplanır.
  - **1, Kemik Kıymıkları:** 15 mana + 6 can, 5 sn bekleme, 0,5 sn hazırlık. 15'er derece arayla 5 kıymık (60°), 9 m, kıymık başına 4 hasar. Değen 8 sn saplı kalır, yenisi süreyi tazeler, hedef başına en çok 8. Bloklanan saplanmaz. Can bedeli öldürmez.
  - **2, Ruh Çekimi:** 25 mana, 12 sn bekleme, 0,5 sn hazırlık. 7 m'den bağlanır, 9 m'de kopar; 3 sn'de 6 vuruş. Vuruş 2 + kıymık başına 0,5 hasar; hasarın %30'u + kıymık başına %5'i can olur (0 kıymık: 12 hasar, 4 can; 8 kıymık: 36 hasar, 25 can). Bağ tamamlanınca kıymıklar düşer. Bağ sürerken Ölüm Şövalyesi normal hızda yürür, sendelemesi bağı koparır. Her kıymık bağ süresince hedefi %3 yavaşlatır (en çok %24). Yalnız kurulduğu anda bloklanır. Yarıda koparsa kıymıklar kalan süreleri kadar durur. Yaratıktan yarım can gelir.
  - **3, Dağılış:** 20 mana, 14 sn bekleme. 0,25 sn hazırlık, sonra zırhı ve kemikleri ayrılıp 0,5 sn'de 4,5 m süzülür; bu 0,5 sn hasar almaz, 0,25 sn'de toplanır ve toplanırken vurulabilir. İçinden geçtiği her düşmana bir kez 2 kıymık saplar, hasar vermez, bloklanmaz.
  - **4, Kemik Kafes:** 50 mana + 15 can, 60 sn bekleme, 0,8 sn hazırlık (yeri görünür). Diz çöküp yumruğunu yere vurur. Yerden çıkan dev kaburgalar 6 m yarıçaplı alanı 6 sn kapatır. İçerideki düşmana saniyede 1 kıymık ve 4 hasar; kapanırken kıymık başına 3 hasar. Kaburgaların arasından geçen düşman, yürüsün ya da dash atsın, 8 hasar ve 2 kıymık alır, 1 sn %30 yavaşlar; dash'in hasarsız anı bunu engellemez. İçinde Ruh Çekimi 3 hedefe bağlanır; asıl hedeften normal, ek hedeflerden yarım can gelir (üçünde de 8 kıymık varsa toplam 50). Ölüm Şövalyesi alanın içindeyken %10 hızlı yürür.
  - **Ustalık (2):** Doymak Bilmez: kıymıklar bitene kadar sürer, saniyede 9 mana ve 1 kıymık yer. Ruhu Sök: bağ kurmadan bütün kıymıkları söken tek darbe, 8 + kıymık başına 4 hasar, %40'ı can.
  - **Düz vuruş:** kendine özgü saldırısı yoktur, elindeki silahla vurur (`Docs/Esya.md`). Silah kıymık bırakmaz, kıymık yalnız yeteneklerden gelir. Silahı sonra konuşulacak.
- **2 Ocak 2027 · Ekipman.** Normal modsuz, Magic 2, Rare 3–6, Unique sabit modlu. Zırhlar ve takılar karakterin görünüşünü değiştirmez. Savaşçı eline takılan silahı tutar, öteki karakterler sırada. [Ayrıntı](Docs/Esya.md#nadirlik).
- **2 Ocak 2027 · İksirler.** Can ve mana iksirleri takılır, savaşta da kullanılabilir. Her yudum %20 harcar, 5 saniyeye yayılır. Aynı iksir etkinken tekrar çalışmaz. Öldürülen yaratığın türü %1–5 dolum sağlar. [Ayrıntı](Docs/Esya.md).
- **ÖNERİ, 31 Aralık 2026: kamp.** Kapısı açılınca dalga dalga yaratık gelen, sonunda boss'u, anahtarı ve sandığı olan kamp kodda denenebilir ([Docs/Harita.md](Docs/Harita.md), "Kamp"). Seviye, yaratıkların yere bıraktığı tecrübe toplarıyla kazanılır, en çok 15. 2 Ocak 2027: haritada 23 kamp var, sandıktan havuzdan rastgele bir silah çıkar, biten kamp o maçta açılmaz, kampın içinde PvP hep açıktır ([Docs/HaritaPlani.md](Docs/HaritaPlani.md), H3).
- **KARAR, 2 Ocak 2027 (Rol 1, Kaan'ın onayı bekliyor):** taşıma bantları kalktı. Maden binası kalır: yatağı kazar, çıkanı **kendi içinde** saklar, oyuncu gidip oradan alır. Silah ve zırh atölyeleri tek tezgâhta birleşti. Okçu kulesi ve mancınığın yerine ordu sistemi; kodda şimdilik koruyucu boss ve yardımcıları var, oyuncunun ordusu **AÇIK**.
- **KARAR, 2 Ocak 2027 (Rol 1):** boss'tan düşen eşya ortaktır: bütün oyuncular görür, biri alınca başkası alamaz. Yenilen boss aynı maçta geri gelmez, alanında PvP hep açıktır. Her yaratığın kendi eşya havuzu olacak; eşyaların türü ve olasılığı **AÇIK** ([Docs/HaritaPlani.md](Docs/HaritaPlani.md), H4).
- **ÖNERİ, 1 Ocak 2027: dört yeni karakter.** Hiçbiri kodda yok, seçim bekliyor. Her biri eldeki sekizin boş bıraktığı bir işi alır:
  - **Arıcı** (sürü): pasif, arılar son vurduğuna gider. 1 Sürüyü Sal: arılar hedefi kovalar, her sokuş ayrı birikir. 2 Bal Peteği: yapışkan bal; rakibi yavaşlatır, dosta can verir. 3 Tütsü: dumanın içindekini yaratıklar hedef almaz. Ulti Kraliçe: 8 saniye alanı arı basar, ölen her yaratıktan yeni sürü çıkar.
  - **Mezarcı** (PvE ordusu): pasif, yakında ölen her şey bir ruh bırakır. 1 Kürek: toprak savurur, kör eder (menzili kısalır). 2 Mezar Kaz: çukur açar; basan içine düşer, kendisi girerse saklanır. 3 Tabut: önüne diker, mermileri keser, kırılınca patlar. Ulti Ayaklan: biriken ruh kadar yaratık 12 saniye onun için savaşır. (Eşya tarafındaki Ölü Çağıran Asa ile çakışmamalı.)
  - **Fenerci** (görüş ve destek): pasif, yakınındaki gizlenenler belli olur, gece güçlenir. 1 Işık Huzmesi: dar ve uzun, değdiğini açığa çıkarır ve yavaşlatır. 2 Fener Dik: ışığındaki dostlar can ve stamina toplar; kırılabilir. 3 Söndür: bütün ışıkları söndürür, dostlarıyla 3 saniye görünmez olur. Ulti Şafak: alan gün gibi aydınlanır, rakipler kör olur, dostlar etkilerden arınır.
  - **Aynacı** (uzakçıya karşı): pasif, son an bloğu mermiyi sahibine yollar. 1 Cam Kırığı: yelpaze cam, kanama birikir. 2 Yansıma: bir kopya bırakır; yeniden basınca kopyayla yer değiştirir. 3 Ayna Perde: 3 saniye, değen mermi ve büyü geri döner. Ulti Ayna Odası: rakip dört kopya görür, yanlış kopyaya vuran hasarı kendi yer.
- **Class sistemi olacak.** Class'lar meta gelişimle açılır; güç katmaz, çeşitlilik sunar. Her class'ın kendine özgü bir özelliği vardır.
- **Silah yasağı yok, uzmanlık var.** Herkes her silahı kullanabilir; her class birden fazla silah türünde avantajlıdır. Uzman olmayan, silahın temel özelliklerinden kötü yararlanır ama yeteneklerini build'ine katarak o silahla da build kurabilir.
- **Silah değiştirme:** savaşa girmeden önce yapılabilir, savaş sırasında yapılamaz.
- **Craft:** bir silahın yeteneği sökülüp başka silaha takılabilir, ama bir bedeli vardır. Maç içinde, iki yerde yapılır:
  - **Kasabada:** belirli geliştirmelerle açılır, her geliştirme craft'ı derinleştirir.
  - **Haritadaki ortak hazır yerlerde:** herkese açıktır, savaş çıkma riski vardır.
- **Craft sırasında silahlar tezgahta kalır** ve çalınabilir. Tezgah ses çıkarır, çevredekiler craft yapıldığını bilir. Pusu kurmak, silahını yem olarak bırakmak ve arkadaşına nöbet tutturmak bu yüzden mümkündür.
- **Silahsız kalan çaresiz değildir:** craft bölgesindeki moblardan veya cesetlerden zayıf silah bulabilir, ya da arkadaşı ona kendi silahlarından birini verebilir. Aynı anda 2'den fazla silah taşınamaz.
- **Üç yön:** saldırı ve yetenek karakterin yüzünün baktığı yöne ve onun sağ ve sol çaprazına hemen yapılır; fare bu üçünden birini seçer. Blok da bu üç yönde hemen korur.
- **Arkaya blok ve saldırı:** ikisi de mümkündür ama önden yavaştır. Saldırıda dönüş süresi hazırlığa eklenir (0,5 yerine 0,65 sn); dönerken de iptal edilebilir. Öne başlayan saldırı sonradan arkaya çevrilemez. Dönüş basıldığı anda başlar ve gözle görülür; tuş hiçbir zaman karşılıksız kalmaz. Hızlı yol, önce WASD ile yüzünü çevirip sonra bloğa ya da saldırıya basmaktır; öne blok anında çıkar.

**KARAR (önceki belgeden, geçerli)**
- Güç build çeşitliliğinden gelir, build'ler birbirine counter olur. Arkadan vuruş vardır.
- Savaştan kaçmak zordur. Savaşa hiç girmemek ise her zaman mümkündür (pusu hariç).
- Avcı bir sınıf değil, seçilen bir yoldur. Tamamen karaktere, tamamen savunmaya veya karmaya yatırım yapılabilir.
- Tek yönlü build kaçmaya yeter. Geç oyunda altın, odun ve etin sinerjisi gerekir. Ekip bunu paylaşabilir, avcı eksiğini çalarak kapatır.

**ÖNERİ**
- Eşyaların verdiği yetenekler:

| Eşya | Verdiği |
|---|---|
| Silah | Temel saldırı ve saldırı yetenekleri |
| Zırh | Savunma |
| Ayakkabı | Hareket (kaçınma, atılma) |
| Alet | Yardımcı yetenek |

- Herkesin tek tuşlu bir bloğu vardır; zırh ve silah onu değiştirebilir.
- **Tek stamina:** saldırı, yetenek, iptal, blok, kaçınma ve koşu aynı çubuktan yer. Yürümek bedavadır. Kısa bir an hamle yapmayınca dolar.
- **Stamina bitince:** oyuncu kırılır; 1 saniye saldıramaz, kaçınamaz, blok yapamaz, koşamaz. Bitirici vuruş bu anda yapılır.
- **Üç aşama:** her saldırı ve yetenek hazırlık (görülür), vuruş ve toparlanmadan oluşur. Güçlü olanın hazırlığı ve toparlanması uzundur.
- **İptal ve feint:** hazırlık, darbe çıkana kadar iptal edilebilir ve saldırının yarısı kadar stamina harcar. Rakip kandıysa hem kendi staminasını boşa harcamış hem kısa süre açık kalmış olur; ödül budur. Toparlanma iptal edilemez.
- **Başlangıç bedelleri (100 üzerinden):** saldırı 20, iptal 10, son an blok 10, kaçınma 25, normal blokta karşılanan darbe 25. Dolu stamina yaklaşık 5-6 hamle taşır; test sonuçlarına göre değişecek.
- **Blok basışı:** her basış 10 harcar; son an olmazsa karşılanan darbe ayrıca 25 harcar. Böylece bloğa basıp durmak da staminayı bitirir.
- **Beklemeyi bozan yetenekler:** yetenekler son an dengesini birçok yolla kırabilir. Hangileri olacağı build'ler tasarlanırken belirlenir; bloklanamayan, geciktirilebilen ve alan kaplayan saldırılar yalnızca ilk örneklerdir.
- **Haritadaki ölçü:** 4,71 birimlik karakter 1,8 m sayılır; yürüyüş 2,6-3,7, koşu 5,4-6,5 m/sn (Kaan'ın hızları). Yukarıdaki 4 ve 6,5 m/sn eski tahmindir.
- **Darbe yiyenin sendelemesi:** 0,3 sn. Kırılmış rakibe bitirici vuruş 30 hasar.
- **Uzak saldırılar (başlangıç sayıları):** ok 10 hasar; büyü topu patladığı yerin 1,2 m çevresine 10; davul dalgası 2,5 m çevreye 8; zehir şişesi yerde 3,2 sn kalır, 1 m içinde durana saniyede bir 5,6 (yaratığa 0,5 sn'de bir 4). Ok, büyü ve davul 0,15 sn sendeletir ve bloklanabilir (10-15 stamina, son anda basılırsa bedava). Zehri kalkan durdurmaz, içinden çıkmak gerekir. Dodge'un başında hiçbiri değmez.
- **Ağır saldırı:** sol tık basılı tutulunca. Kuralları ve sayıları [Docs/Dovus.md](Docs/Dovus.md) bölüm 2'de.
- **Savaşı başlatma:** ok, büyü ve zehir savaşı başlatmaz ve kaçanın koşusunu kesmez. Davul dalgası yakın mesafede olduğu için başlatır.
- **Savaşta koşu:** yoktur (31 Aralık 2026, Rol 1; ekip onayı bekliyor). Önceki karar: saniyede 10 stamina; bitince kırılmaz, yalnız koşu kesilir.
- **Bakış yönü:** yüzü WASD döndürür, karakter gittiği yöne bakar. Saldırı sırasında yüz kilitlidir. Blok basılıyken savaş duruşu geçerlidir. Dururken son yürüdüğü yöne bakar.
- **Saldırırken yürüme:** hazırlıkta yavaşça yürünür; darbe karakteri ileri atar, o an yön değişmez.
- **Blok açısı:** seçilen yönün çevresinde yaklaşık 90 derece, çaprazlar 45 derecede. Blok basılıyken çapraz değiştirmek 0,25 sn sürer. Arkaya blok, dönüş bitince korumaya başlar. Süresi sabit değildir: yön tuşuyla dönme ve iki tuşa basma sürelerinin uzun olanı + küçük bir ceza. Yani elle dönüp bloklamak her zaman daha hızlıdır. Kesin sayı, yürüyüşün dönüş hızı ve oynayış testiyle belirlenir. Bloğu basılı tutup fareyi arkaya çevirmek yavaştır (tam dönüş 1 sn).
- **Tek basış hafızası:** oyun yalnızca son basılan tuşu ve en çok 0,2 saniye hatırlar. Tuş ezmek istenmeyen saldırı sırası oluşturmaz.
- **Normal blok:** hasarı staminadan yer. Basılıyken stamina çok yavaş dolar.
- **Son an blok:** darbeden önceki son 0,2 sn içinde basılır. Normal bloktan ucuzdur ve savuşturma sayılır. Saldıran iptal ederse basan feint'e kanmış olur.
- **Tepki payı:** hiçbir saldırının hazırlığı 0,5 sn'den kısa olmaz. İnsan tepkisi 0,25 sn, gecikme 0,15 sn, yüzünü çevirme 0,1 sn sayılmıştır. Seri'nin ilk darbeden sonrakileri istisnadır.
- Kaçınmanın başındaki kısa sürede (0,25 sn) hasar alınmaz. Erken basan hareketin sonunda yakalanır.
- Bekleme süresi yalnızca güçlü yeteneklerde vardır; asıl sınır staminadır.
- **Savaş duruşu:** blok basılıyken karakter fareyi sınırlı hızla (180 derece/sn) izler ve her yöne yavaş yürür. Bırakınca yüz 0,25 sn yerinde kalır.
- **Blok beklemesi:** bırakılan blok 0,2 sn yeniden kalkmaz. Darbe karşıladıysa bekleme yoktur. Bekleme sırasında basılırsa kalkan süre dolunca kalkar.
- **Savuşturma:** son an blok saldıranı açık bırakmaz, staminasından 15 götürür. Karşı saldırı da savuşturulabilir; zincir staminası biten kırılınca sona erer.
- **Feint sonucu:** kanan 0,4 sn açık kalır (kesin vuruşa yetmez), iptal eden 0,2 sn blok yapamaz.
- **İleri atılma:** temel saldırı 1,8 m ileri götürür; menzilde (2 m) başlayan saldırıdan yürüyerek çıkılamaz. 1,2 m denendi, yetmedi. Koşarak çıkmak stamina harcar.
- **Kite:** yakıncı, rakibin menziline girip çıkarak onu boşa saldırtır. Uzakçı nişan alırken yavaşlar ve her atışta stamina harcar; durmadan düz vuruşla kite yapan sonunda yakalanır. Yetenekler bunu avantaja çevirebilir, karşı tarafta da yakalayan yetenekler olur.
- **Zayıf mob darbesi** normal blokta 25 değil 5 stamina götürür.
- **İmza ve sökülebilir yetenek:** her silahın iki yeteneği vardır. İmza yeteneği sökülemez; onu isteyen o silahı eline almalıdır. Diğeri sökülebilir.
- **Sökmenin bedeli:** kaynak silah yok olur. Takılan yetenek, yeni silahın sökülebilir yeteneğinin yerine geçer; toplam yetenek sayısı artmaz. Takılan yetenek silahın görünüşünden anlaşılır.
- Silah döngüsü: Balyoz > Siper > Seri > Balyoz. Sonra Kancacı ve Mühendis.
- Thrust atılmalı bir silah yeteneğine dönüşür.
- 1'e 1 dövüşün hedef süresi yeniden belirlenecek; eski 8-15 saniye 100 can ve 12 hasara uymuyor.
- Mutasyon: etle alınan 2-3 pasif, maç içinde. Keşif tahtası: meta, yalnızca yeni seçenek açar.

## 5. Kaynaklar ve kasaba

**KARAR (geçerli)**
- **YENİ (1 Ocak 2027):** altın beklemekle artmaz. Haritadan toplanır, sınırlı madenlerden bantla çekilir, ölenin üstünden düşer.
- Altın: otomasyon ve bina seviyeleri. Odun: kule ve duvar. Et: karakter gelişimi. Etin ana kaynağı Elitler ve zindanlar; avcı kulübesi yavaş ama güvenli miktar verir.
- Kasabanın yerini oyuncu seçer. Yapılar kaynak taşındıkça büyür.
- Riskli ve değerli kaynaklar herkese benzer uzaklıkta, ortadadır. **YENİ (2 Ocak 2027, Rol 1, Kaan'ın onayı bekleniyor):** ortada değil, zor bölgelerde, kenarlardadır; kod böyle ([Docs/HaritaPlani.md](Docs/HaritaPlani.md)).
- Bant iki nesne arasında kurulur, oyuncuyu taşır ama savunmasız bırakır. Üstünden atılmak taşınan malı kırar.
- Hafif düşmanlar banttan etkilenir, ağırlar etkilenmez. Bantlar zehir gibi maddeler taşır; zehir kulede birikir veya yere yayılır. Rezonans modülü bandı silaha çevirir.
- Merkez tamamen kapatılırsa moblar duvar kırar. Barakadan at alınır.
- Her makinenin kendi sesi vardır; dinleyen, kasabanın durumunu anlar.

**YENİ**
- Kasaba görünmez sabit saatle çalışır. Kuleler, madenler ve bantlar bu saate bağlıdır.
- **KARAR (2 Ocak 2027, Rol 1 ve Kaan; kodda, oynanıp onaylanmadı):** base tek bir seviyedir (0-3). Crafting bench, boss, stash ve sur onunla birlikte yükselir. Hedef: seviye 1 yaklaşık 4., seviye 2 9., seviye 3 15. dakikada. Bedel: seviye 1 odun ve altın, seviye 2 aynılarının fazlası, seviye 3 daha da fazlası ve taş. Boss parçası istenmez: yalnız base'de oynamak da bir seçenek olarak kalır. Nasıl oynandığı ve bütün sayılar: [Docs/Harita.md](Docs/Harita.md), "Base".
  - **Altın kaynağı:** haritada hazır durur, base kurulunca yanında çıkmaz; base ona göre stratejik bir yere kurulur. **Bant kalktı, maden binası kaldı** (altını kendi içinde biriktirir). Oyuncu altını kazıp sınırlı miktarda elle taşır. Yatak tükenir ve aynı yatağı birden çok oyuncu kullanabilir. Taş altından daha yaygındır. Yukarıdaki bantlı KARAR maddeleri (oyuncu taşıma, zehir taşıma, rezonans modülü) ve Yağmacıların bant hedefi bu yüzden sahipsiz kaldı: **AÇIK**.
  - **Crafting bench:** seviye 0 beyaz (modsuz), 1 mavi (2 rastgele mod), 2 üç rastgele mod, 3 üç rastgele mod ve %5 unique (seviye 2'den tek farkı unique şansıdır). Çıkan silah seçilmez, blueprint'i açık silahlardan rastgele gelir.
  - **Blueprint:** bir silahla haritadan çıkış yapınca açılır. Unique için de gerekir; açık unique blueprint'i yoksa sıradan silah çıkar. Yalnız base'de oynayan yeni blueprint alamaz, bu bilerek dışarı çıkmaya teşvik eder. Baştan açık silahlar: Kınlı Kılıç, Üçleme Hançerleri, Dönen Balta, Kor Çekici. Ban sistemi şimdilik yalnız fikir: oyuncu belli sayıda silahı havuzundan çıkarır, baştan açık olanlar banlanamaz, havuzda en az 8 silah kalır.
  - **Boss:** ateş eden kulenin yerine geçer. Her base'in kendi boss'u vardır, yalnız savunur, saldırıya gönderilemez. Hangi boss'un geleceğini base'in kurulduğu bölge belirler, hepsi aynı güçtedir. Seviye atladıkça yeni özellik açılır, 2. seviyeden sonra yardımcıları gelir. Ölünce bekleme süresinden sonra geri gelir.
  - **Sur:** base'e girmek için yıkılır. Oyuncu parça parça çizer. Canı vardır, hasar zamanla kendiliğinden onarılır. Seviye atlayınca can dolmaz, yalnız artan miktar eklenir.
  - **Stash:** 10 gözle başlar, her seviyede 10 artar; kaynak ve ekipman aynı gözleri paylaşır. Yalnız o maçın deposudur, çıkarılacak eşya envantere alınmalıdır. Base yıkılınca yağmalanır.
  - **Enchantmaster (kodda yok):** lobide durur, eşyanın boş slotuna mod ekler; mod sayısı arttığı için nadirliği de yükselir. Malzeme ister, eklenen mod rastgeledir, seçim yoktur (şimdilik). Unique'lere de mod eklenebilir. Mod yalnız sayı artırır, kural değiştirmez. Mod listesi henüz yok: eşya şimdilik yalnız mod sayısını taşır, modların etkisi yoktur.

**KARAR (base'in ayrıntıları, 2 Ocak 2027, Rol 1; kodda, sayılar oynanarak ayarlanacak)**
- Taşınan altın en çok 50'dir ve ölünce olduğu yere düşer. Öteki kaynakların taşıma sınırı yok.
- Üç altın yatağı: zengin olan zor bölgelerde, kenardadır ve daha hızlı kazılır (YENİ, onay bekliyor). Küçük yatak da seviye 3'e yeter, yalnız daha geç.
- Ana binanın canı vardır (800, 1200, 1700, 2400). Biterse base yıkılır, yeri zindan olur, o maçta yenisi kurulamaz.
- Yıkılan sur parçası kendiliğinden gelmez, 2 odunla yeniden çizilir. Kapıdan yalnız sahibi ve takımı geçer, canı surun yarısıdır.
- Sur ve binalar yalnız düşmanın oklarını ve büyülerini durdurur; savunanınkiler içinden geçer.
- Kuşatan Boynuzlular yollarını kesen sura, sonra ana binaya vurur; base'i yıkabilirler. Boss ve yardımcıları yakında rakip oyuncu yoksa onlara vurur. Kuşatma sürerken tezgâh çalışmaz.
- Haritadan çıkınca maç biter: base ve depo sıfırlanır, yataklar dolar. Çıkarılan kaynaklar ayrı durur ve maçta harcanamaz.
- Tezgâhın bedeli her silahta aynıdır (15 odun, 20 taş), hangisinin çıkacağı önceden belli olmadığı için. 3. seviyede 10 altın da ister.
- Depoya kaynaklar topluca ya da tek tek bırakılır.

**KARAR (grup ve zindan, 2 Ocak 2027, Rol 1; Kaan'a da sorulacak)**
- Grup başına bir base vardır; yalnız oynayan tek kişilik gruptur. Seviye, sur, boss ve depo grubundur, tezgâhtan herkes kendi blueprint'leriyle silah yapar. (Dört base'i tek alanda birleştirme fikri bunun için bırakıldı.)
- Yükseltmenin bedeli her ek oyuncuyla %60 artar: 4 kişi 2,8 katını öder, kişi başına %70'ini. Her ek oyuncu depoya 5 göz ekler. Silah bedeli, sur ve boss değişmez. (Kural kodda; oda desteği gelene kadar herkes tek kişi sayılır.)
- Grup maçtan önce odada kurulur, maçta değişmez.
- Yıkılan base'in yeri zindan olur: o base'in kendi boss'u daha güçlü hâliyle bekler. Base'i yıkılan oyuncu maçta kalır, zindana girip eşyasını geri almayı deneyebilir.

**ÖNERİ (zindanın sayıları; kodda, onay bekliyor):** boss 6 saniye sonra 1,5 kat canla, bir fazla yetenekle ve 2 fazla yardımcıyla kalkar; herkese, eski sahibine de saldırır; ölünce geri gelmez. Sandığı o ölünce açılır: içinde deponun tamamı, yükseltmelere harcananın yarısı ve 30 altın vardır.

**Kodda (2 Ocak 2027):** base odada ortaktır, oda başına bir tane ([Docs/Online.md](Docs/Online.md)). **SIRADA:** takımlar ve takım başına base. Modların etkisi sonraya kaldı.

**ÖNERİ**
- Binalar istenen yere ve açıya konur. Bantlar serbest çizilir, ucu makinenin giriş veya çıkış noktasına yaklaşınca oraya oturur. Kaan'ın bant kodunda akış ve üretim kuralları korunur, yerleşim ve yön kısmı yeniden yazılır.
- İnşa artık zamanlama istemez; tıklayınca kurulur.
- Duvarlar can yerine darbe sayısıyla dayanır (**DEĞİŞTİ**, 1 Ocak 2027: canı var, yukarıda). Kule geliştirmesi hızı değil hasarı veya etkiyi artırır.
- Zehir, elektrik, soğuk ve yağ bantta, kulede, zeminde ve silahta farklı davranır, birleşince tepkime verir. İlk sürümde yalnızca zehir ve elektrik.

## 6. Düşmanlar, zindanlar ve harita

**KARAR (geçerli)**
- Moblar her yönden, sürekli gelir. Süre ve gürültü arttıkça güçlenir, yoğunluk gelgit gibi değişir.
- Yağmacılar bantlara saldırır, oyuncu yaklaşırsa ona döner. Kuşatmacılar yalnızca merkeze gider. Ağır Elitler önlerindeki sürüyü iter.
- Tehdit güçten çok sayıdan gelir.
- Merkezi yıkılan kasaba zindana dönüşür. Gücü ve ganimeti kasabanın gelişimine bağlıdır.
- Baştan zindanlar vardır: Elit yuvası (et), terk edilmiş fabrika (malzeme), ortadaki mühürlü mahzen (nadir ekipman ve tek bir çekirdek).
- Harita her maçta değişir: kaya, asit, uçurum.
- **YENİ:** kaynakların ve bazı bölgelerin (ortak craft yerleri dahil) yeri de her maçta değişir, Age of Empires'taki gibi. Harita şimdilik sabittir, bu ilerleyen süreçte yapılacak.

**ÖNERİ**
- Moblar birbirini iter, iç içe geçmez, oyuncunun etrafını sarar. Oyuncunun ekranında aynı anda 30-60 mob.
- Kenarlarda mobun ve değerli eşyanın az olduğu alanlar vardır. Süre ilerledikçe buralar da tehlikeli olur; iyi savunulan kasaba sonunda kenardan güvenlidir.

## 7. Kaçış, ekip, ölüm, meta

**KARAR (geçerli)**
- Kaçmak için çekirdek gerekir: kendi kasabandan, yıktığın kasabanın zindanından veya mahzenden.
- Sökme en az 1 dakika sürer ve duyulur. Çatışma sayacı durdurur. Moblar durdurmaz ama çekirdeğe ulaşırsa engel olur.
- Çekirdek seviyesi yükseldikçe çıkarılabilecek eşya artar. **DEĞİŞTİ (31 Aralık 2026, Rol 1; ekip onayı bekliyor):** çantanın tamamı çıkar ([Docs/Esya.md](Docs/Esya.md)).
- Ekipler 1, 2 veya 3 kişilik. Çekirdeğin yanındaki herkes kaçar, herkes kendi envanterinden seçer.
- Kaçışı tek kişi başlatabilir, yani ekibine ihanet edebilir.
- Ölen, üzerindeki her şeyi ve karakter yatırımını kaybeder. Eşyaların hepsi düşer; yıpranmış eşya düşerken kırılabilir.
- Ölen arkadaşın eşyasını çıkaran kendi yuvasını harcar ve eşya onun olur. Geri vermek için sonraki maçta kendi giriş yuvasından feda eder.
- Eşyaların kondisyonu vardır. Amaç, en güçlü build'in sürekli kullanılmasını önlemek.
- Çıkarılan eşya depolanır, satılır veya sonraki maça sokulur. Depo sınırlıdır, meta ile genişler. Geliştirme malzemeleri ayrı ve sınırlı bir çantadadır.
- Meta başarımlarla açılır; güç değil, yeni build ve açılış seçeneği verir. Meta gelişim ve gerekli bina varsa diriltme mümkündür.
- Rahat bir ping sistemi olacak.

**VAR, ilk oynanabilir sürüm (2 Ocak 2027, Rol 1 istedi; ekip onayı bekliyor, yalnız tek kişilik)**
- Lobi → maç → sonuç ekranı → lobi. Maça iksirlerle ve lobide yanına ayırdığın eşyalarla girilir; harita kapalı başlar.
- **Ölüm maçı bitirir:** getirdiğin ve bulduğun her şey kaybolur, lobi sandığı ve blueprint'ler kalır. Maçı bırakmak da ölmek gibidir.
  Oyun maç ortasında kapanırsa (çökme, elektrik) yanında getirdiklerin sandığa döner, bulduklarınsa kaybolur.
- **Çıkış geçici olarak çekirdeksiz:** açık çıkışta F. Yukarıdaki çekirdek kararı durur, bu sürümde kodda yok.
- Ölenin eşyaları şimdilik yere düşmez, silinir; düşmesi odalı maçla birlikte gelecek.

**ÖNERİ**
- Maçın başında çıkışlar ve en yakın kamp haritada bilinir; soldaki panel yapılacakları ve en yakın kamp, altın ve çıkışı metreyle gösterir.
- Lobi sandığı şimdilik sınırsız. Çıkarılan kaynaklar sandıkta sayılır ama henüz harcanacak yeri yok (Enchantmaster bekleniyor).
- Maç 20-25 dakika. 12 oyuncu, 400x400 metre.
- Çekirdek ilk 8-10 dakikada sökülemez. Mahzenin açılması gibi olaylar belirli sürelerde gerçekleşir ve tehlikeyi artırır.
- Kaçış süresi 64 / 80 / 96 / 120 sn, çıkarılan eşya 1 / 2 / 3 / 4 + 1.
- İhaneti başlatan, ekibine karşı hasar alabilir hale gelir.
- Kondisyon: her maça girişte -25. Düşerken kırılma: 70+ %0, 40-69 %20, 40 altı %50. Her tamir en yüksek kondisyonu 15 düşürür. Başlangıç seti yıpranmaz.

## 8. Açık sorular (AÇIK)

**Önce cevap bekleyenler**
1. Son an süresi savunanın ekranına göre mi ölçülsün? Öneri: evet, sunucu sınırlı bir pay tanısın. (Y7)
2. Kaçınma ve blok herkeste mi olsun, eşyaya mı bağlı olsun? Öneri: temel hali herkeste, eşya değiştirir. (Y4)
3. Bantlar serbest mi çizilsin, yalnızca makineden makineye düz mü gitsin? (Y13)

**Dövüş için cevap bekleyenler**
- Tezgahtaki silahı almak ne kadar sürer? Öneri: 3-4 sn, sesli.
- Bulunan zayıf silahın yeteneği sökülebilir mi? Öneri: hayır, yoksa bedava craft malzemesi olur.
- Kaç ortak craft yeri olur? Öneri: 3. (Craft süresi şimdilik 45 sn, testle netleşir.)
- Silah değiştirmek ne kadar sürsün? Öneri: 2 sn, görülür ve duyulur.
- Uzmanlık avantajı ne olsun? Öneri: düz hasar değil, davranış (örneğin savuşturulunca daha az stamina kaybetmek).
- Eski karardaki "Avcı bir sınıf değil, seçilen bir yoldur" class sistemiyle nasıl bir arada durur? Öneri: class rolü kilitlemez, her class avcı veya kasabacı olabilir.
- Savaş ne zaman biter? Öneri: 6 sn boyunca kimse kimseye dokunmazsa.
- Gizlenme (çalı, nesne arkası) Kaan'ın haritasında yaratıklara karşı çalışıyor. Oyunculara karşı da çalışacak biçimde planlanacak: gizlenen oyuncu rakibin ekranında ne zaman görünür?
- Eşit iki oyuncunun dövüşü ne kadar sürsün?
- 2'ye 1'de kalan hangi araçlara sahip olsun?

**Sonraya kalabilenler**
4. Bir oyuncuda kaç yetenek olsun? Build'ler tasarlanırken karar verilecek. (Y5)
5. En sık yaşanmasını istediğimiz an: kuşatmaya dayanmak mı, avlamak mı, ihanet mi?
6. Kasabacı kasabasında savaşan biri mi, yöneten biri mi?
7. Oyuncular birbirini sahte sesle kandırabilsin mi?
8. Zindan boss'u eski sahibinin yankısı olsun mu, sahibi geri dönebilsin mi?
9. Farklı ekipten biri aynı çekirdekle kaçabilsin mi?
10. Maçın zorunlu sonu olsun mu?
11. Görsel tema ve hikaye.

## 9. Kartlar

Eski K kartlarıyla karışmaması için yeni kartlar **Y** ile başlar. Sayılar ÖNERİ'dir ve ayar dosyasından değiştirilebilir olmalıdır.

**YENİ:** önce her şey tek kişilikte düzgün işler, online'a hazırlık ondan sonra yapılır. Kurallar yine de birden fazla oyuncu varmış gibi yazılır.

### Aşama 1: Yürümek iyi hissettiriyor mu?

**Y1. Serbest yürüyüş ve kamera.** WASD ile her yöne yürüyüş, karakter gittiği yöne bakar, kısa hızlanma ve yavaşlama, engele çarpınca yanından kayma. Kamera tepeden eğik. *Bitti: engellerin arasında takılmadan, istediğin yerde durarak gezilebiliyor.*

**Y2. Koşu ve ses.** Koşu, stamina, yürüyüş ve koşu için farklı duyulma mesafesi. Test için duyulma alanı yerde çizilir; alandaki deneme mobu sese döner. *Bitti: oyuncu koşup koşmamayı düşünerek seçiyor.*

> **DUR:** Aşama 1 bir insan tarafından oynanıp onaylanmadan Aşama 2'ye geçilmez.

### Aşama 2: Dövüş

**Y3. Temel saldırı ve stamina.** Oyuncu canı 100, stamina 100. Saldırı: 0,5 sn hazırlık, 0,1 sn vuruş, 0,4 sn toparlanma, 12 hasar, 20 stamina. Hedef: hareketsiz ve saldıran kukla. **Durum:** Y3 ve Y4'ün kuralları haritada oynanabilir, oynayıp onaylamanız bekleniyor. Uzak saldırılar da hasar verir. Blok animasyonu yoktur. *Bitti: tuş ezen, bekleyip vurandan daha kötü sonuç alıyor.*

**Y4. Kaçınma ve blok.** Kaçınma 3 m, 25 stamina. Üç yönlü blok; normal ve son an blok farkı. *Bitti: ölen oyuncu neden öldüğünü söyleyebiliyor.*

**Y5. Yetenekler.** Aynı üç aşama, yerde etki alanı, feint. İlk yetenek atılmalı Thrust: 4 m, 20 hasar, 30 stamina.

**Y6. Üç silah.** Balyoz: 0,8 sn hazırlık, 30 hasar, normal bloğu kırar, son an blok onu durdurur. Seri: hızlı ve düşük hasar, kalıbını bozabilir. Siper: son an bloktan sonra 20 karşı hasar.

**Y7. Online 1'e 1 düello.** 100-150 ms gecikmeyle test edilir. Adil ve eğlenceli değilse PvP yeniden düşünülür. **Durum:** istek üzerine öne alındı, en çok 4 kişilik oda ve PvP düğmesi eklendi (`Docs/Online.md`); ekip onayı ve gecikmeli düelloyu sizin oynamanız bekleniyor.

> **DUR:** Düello onaylanmadan Aşama 3'e geçilmez.

### Aşama 3: Moblar ve kasaba

**Y8. Kalabalık ve Yağmacı.** 60 mob birbirini iterek yürür. Yağmacı en yakın banda saldırır, oyuncu 4 m'ye girerse ona döner, banttan 8 m uzaklaşınca bırakır.

**Y9. Kuşatmacı.** Yavaş ve dayanıklı, yalnızca merkeze gider.

**Y10. Elit.** Önündeki sürüyü iter. Arkadan vuruş x3 hasar. 3 et düşürür.

**Y11. Harita.** Seed ile engel ve kaynak. Her kaynağa yol olduğu doğrulanır. Mobların doğacağı yer 3 sn önceden dumanla belli olur.

**Y12. Merkez.** Yerini oyuncu seçer, gelen kaynakla büyür. Yıkılınca patlar; zindan sonra eklenir.

**Y13. Sondaj ve bant.** Kaan'ın mevcut kodu ritimden ayrılıp sabit saate bağlanır. Sondaj 2 sn'de 1 mal, bant saniyede 4 birim (Kaan'ın sayıları).

**Y14. Kule.** 0,8 sn'de bir ateş, menzil 5 m, 10 hasar. Bantla gelen 1 odun = 8 atış. Cephanesi bitince susar.

**Y15. Duvar.** 8 darbe dayanır.

**Y16. Zehir.** Thrust kısa ömürlü bir iz bırakır. İz banda değerse o noktadaki malı zehirler. Kulede birikir, 5. yükte patlar.

### Sonra
Çekirdek ve kaçış, zindan, ekipman, mutasyon, kondisyon, depo, meta, tam maç.

## 10. En büyük riskler

1. Son an blok ve hasarsız kaçınma çok kısa zaman aralıklarına dayanır. İnternet gecikmesinde "kaçmıştım" hissi doğabilir; Y7 bunu erkenden sınar.
2. Ritim kalkınca dövüş benzer oyunlardan yeterince ayrılıyor mu? Farkı kasaba, ses ve ihanet taşımalı.
3. 60 mobun arasında yavaş ve ağır saldırılar çaresizlik yaratır mı? Zayıf moblar tek vuruşta ölmeli veya savrulmalı.
4. Çok eşyayla giren deneyimli oyuncular yenileri ezer mi?
5. Bu kadar sistem küçük bir ekip için fazla mı?
6. Maçları dolduracak kadar oyuncu bulunur mu?
7. Serbest hareket eden kalabalık online'da sorunsuz çalışır mı? Hücreli sisteme göre daha zordur.
