# Dövüş: ne var, ne konuşuldu, ne eksik

Bu dosya, yeni bir sistem kurmadan önce gözden geçirilsin diye yazıldı (Kaan ve kullandığı Claude dahil).
Tasarımın tamamı ve gerekçeleri: [TASARIM_TASLAK.md](../TASARIM_TASLAK.md). Harita, karakter ve kasaba kararları: [Harita.md](Harita.md).

**Durum sözcükleri**
- **VAR:** kodda çalışıyor, testleri geçiyor. Oynanışı henüz ekipçe onaylanmadı.
- **KONUŞULDU:** Rol 1 istedi, kodda yok. Kaan'la henüz konuşulmadı.
- **ÖNERİ:** kimse onaylamadı.
- **AÇIK:** karar yok; varsayımla kodlanmaz, sorulur.

Bir şey eklenince ya da karar değişince bu dosya da aynı commit'te güncellenir.

## 1. VAR

| Konu | Kural |
| --- | --- |
| Can ve stamina | İkisi de 100. Atlanan her seviye en çok cana 10 ekler (15. seviyede +140). Her hamle stamina harcar, hiçbiri geri verilmez; yürümek bedava. Dolu stamina yaklaşık 5-6 hamle. |
| Kırılma | Staminası biten 1 sn hiçbir şey yapamaz. O anda yediği darbe bitiricidir (30 hasar). |
| Hafif saldırı | 0,5 sn hazırlık, 0,1 sn darbe, 0,4 sn toparlanma. 12 hasar, 20 stamina. Saldıran baştan sona yerinde durur: WASD ile kaymaz, darbede ileri atılmaz. Bu yüzden yürüyerek uzaklaşan rakip çoğu zaman vuruştan çıkar (0,4 m'den yakında değilse). |
| Yön | Yüzün baktığı yön ve iki 45 derecelik çapraz. Yüz, yürünen yöndür; durunca son yön kalır. |
| Arkaya saldırı ve blok | Olur ama yavaştır: önce gövde döner (0,15 sn). Dönüş tuşa basıldığı anda başlar. WASD ile dönüp basmak her zaman daha hızlıdır. |
| İptal (feint) | Darbe çıkana kadar sağ tıkla iptal. 10 stamina. Kanıp son anda blok basan 0,4 sn açık kalır; iptal eden 0,2 sn blok yapamaz. Üstünlük verir, kesin vuruş vermez. |
| Blok ve savaş duruşu | Sağ tık basılı. Gövde fareyi 180 derece/sn ile izler, yavaş yürünür. Basış 10, karşılanan darbe 25 stamina. Bırakınca 0,2 sn bekleme; darbe karşıladıysa bekleme yok. |
| Savuşturma | Darbeden önceki son 0,2 sn'de basılan blok. Saldıran 15 stamina daha kaybeder. Karşı saldırı da savuşturulabilir. |
| Darbe yemek | Hazırlığı keser, 0,3 sn sendeletir. Çıkmış darbeyi kesmez. |
| Dash (kaçınma) | Boşluk. Yürünen yöne, duruyorsa yüzün baktığı yöne 3 m; yol 0,25 sn'de biter. 25 stamina, ilk 0,25 sn hasar alınmaz. Zıplama, takla ve eğilme kalktı. |
| Atılarak saldırı | Boşluk ile sol tık birlikte (en çok 0,1 sn arayla). Hazırlık yerinde yapılır, tam vururken 3 m ileri atılınır; uzakçılar da atılır. 30 stamina, hafif saldırının hasarı. |
| Dash'ten sonra hızlı saldırı | Dash'in ardından basılan sol tık 0,3 sn hazırlıkla vurur: 10 stamina, %60 hasar. 0,5 sn hazırlık kuralının bilerek istisnasıdır, dash'in yolu uyarı sayılır. Hançerde tam hasar. |
| Çalıda saklanma | Savaşta değilken çalıya giren görünmez olur ve eğilir. Saldırınca, vurulunca ya da ağaç kesince 3 sn görünür; savaş sürerken hep görünür. Deneme rakibi ve yaratıklar gizliyi görmez. |
| Devrilen ağaç | Altındakine boyuna göre 8-60 hasar verir. Bloklanmaz, dash ile kaçılır. |
| Savaş hâli | Yakın temasla başlar, yaratığa yakından vurmak da sayılır; 6 sn temassız kalınca biter. Savaşta koşulmaz: kaçmak yürümek ve dash iledir (31 Aralık 2026, Rol 1; önceden saniyede 10 stamina harcayarak koşulurdu). |
| Eşya modları | Takılı parçalar ve etkin silah yetenek ağacının üstüne bonus verir. Yeni azami can, mana ve stamina hesaplanırken doluluk oranları korunur. [Eşya](Esya.md#nadirlik) |
| İksirler | 5 can, 6 mana. Kullanım başına %20 harcar. Beş saniyede ilk seviyede 30, sonraki her seviyede 5 puan daha yeniler. Aynı tür etkinken tekrar içilmez. Öldürme %1–5 doldurur. Mana harcaması açık. [Esya.md](Esya.md) |
| Silahlar | İki el, X ile 0,5 sn'de geçilir. 63 silah var; 52'si yalnız G panelinde, denenip ayıklanacak. 25 türün her birinin kendi kuralı var. Online'da da çalışır. Eli boş olan karakterinin kendi saldırısıyla vurur. Ayrıntı: [Esya.md](Esya.md). |
| Uzağa nişan | Ok, büyü ve fırlatılan silah atıldığı anda imlecin olduğu yöne dümdüz gider, kendiliğinden dönmez. İmleç bir düşmanın üstündeyse onun durduğu yere atılır. Arkaya atmak önce 0,15 sn döndürür. |
| Taşların yanından geçme | Yürürken ve koşarken önünü taş, kaya ya da ağaç kesince karakter kendiliğinden yanından dolanır. Dash ve atılma dümdüz gider; rakip, yaratık ve bina dolanılmaz. |
| Uzak saldırılar | Ok, büyü topu, davul dalgası ve yerdeki zehir hasar verir. Süren zehir oyuncuya saniyede bir işler. Ok, büyü ve zehir kimseyi savaşa sokmaz, kaçanın koşusunu kesmez. Zehri kalkan durdurmaz. Düz giden oklar ve Zehirli Bıçak gövdeye 0,6 m'den değer (`Arrow` ve `HeavyArrow` Radius); büyü topu ve Alev Topu gibi patlayanlar 0,4 m'den (`Blast Touch`). |
| Pasif ağaç | P ile açılır. Kişiye özel can, hasar, hız, zırh gibi farklar verir (`FighterStats`). Saldırı hızı hazırlığı kısaltmaz, yalnız toparlanmayı. Ayrıntı: [Yetenek.md](Yetenek.md). |
| Yetenekler ve mana | 1-3 yetenek, 4 ulti. Mana harcar (100; her seviye 5 ekler, 15. seviyede 170), seviyeyle açılır. Hasar verenin en az 0,5 sn hazırlığı vardır, iptal edilir ve darbeyle kesilir. Yavaşlatma, zehir, can doldurma gibi süreli etkiler taşır. Ayrıntı: [Beceri.md](Beceri.md). |
| Dinlenme | Savaş dışında saniyede 1 can ve 1 mana dolar. 6 sn hasar alıp vermemek gerekir; ok ve zehir de sayılır. |
| Ekran | İki tarafın canı ve yalnız kendi stamina ve manan görünür. Rakibin yorgunluğu animasyondan (nefes, diz çökme) anlaşılır. "Feint'e kandın" gibi sonuç yazısı **yazılmaz**. |
| Deneme rakibi | Kampın önündeki meydanda (kampa yer yoksa base'in güneyinde) Koruyucu: yaklaşınca saldırır, feint atar, savuşturur, 12 m uzaklaşınca bırakır. |
| Yaratıkların saldırısı | Haritada gezenler, kamptakiler ve düğmesi açıkken deneme alanındakiler saldırır. Gezenlerin ne zaman saldırdığı [Harita.md](Harita.md), "Yaratıklar". Vuracağı yer yerde görünür, dolunca vurur; alandan çıkan ya da o anda dash atan yemez. Düz vuruş bloklanır (12 stamina), yetenek bloklanmaz ve sendeletir. Yaratık darbesi de savaş başlatır. Ayrıntı: [Harita.md](Harita.md), "Kamp". |

## 2. Ağır saldırı (VAR)

- Sol tık basılı tutulursa 0,5 sn'lik hazırlık bitince saldırı ağırlaşır ve 0,4 sn sonra vurur. Daha önce bırakmak hafif saldırıdır; ağırlaştıktan sonra bırakmak değiştirmez.
- 35 stamina, 0,6 sn toparlanma. Son ana kadar iptal edilebilir, savuşturulabilir ve darbeyle kesilir.
- Ağırlaşınca silah havada bekler, yerde daralan bir halka ve ses çıkar. Halka kapanınca vurur. Hafif saldırıya göre basılan erken blok bu yüzden boşa düşebilir.

| Karakter | Ağır saldırısı | Kimin fikri |
| --- | --- | --- |
| Avcı | 14 hasar, 30 stamina götürür, 2,5 m iter | Rol 1 |
| Büyücü | 2,2 m çevreye 16 hasar (hafifi 1,2 m) | Rol 1 |
| Simyacı | şişe atmaz; önüne 1,6 m'lik gaz, 2 sn, 0,5 sn'de bir 6; değdiğini 6 sn zehirler | Rol 1 |
| Savaşçı, Koruyucu, Suikastçı, Usta | 25 hasar; normal blokta 50 stamina götürür | ÖNERİ |
| Davulcu | 3,5 m çevreye 10 hasar, 1,5 m iter | ÖNERİ |

Bloklanan ağır ok itmez. Deneme rakibi saldırılarının bir kısmını ağır yapar.

## 3. KONUŞULDU, kodda yok

**Dövüş**
- Bazı build'lerde durdurulamaz saldırı ve ağır zırh (darbe yese de kesilmeme).
- Son an dengesini bozan yetenekler: bloklanamayan, geciktirilebilen, alan kaplayan. Bedelsiz ve anında çıkan yetenek olmaz.
- Kite hem yakıncı hem uzakçı için olacak. Yalnız düz vuruşla kaçarak ok atan sonunda yakalanır; yetenekler bunu değiştirebilir, karşı yetenekler de olur.
- Sayı üstünlüğü genelde kazanır ama 2'ye 1'de kalan çaresiz değildir.
- Dövüş uzun olabilir ama ağır hissettirmez.
- Koşu ve yürüyüşün farklı duyulma mesafesi; koşan daha uzaktan duyulur.

**Savaşa girmek ve kaçmak**
- Girmemek her zaman mümkün, girdikten sonra kaçmak zor ama imkansız değil; yeni oyuncu ustadan kaçabilmeli.
- Pusu savaşı zorlayabilir. Karşılığı: erken fark etmek, dikkatli yürümek.
- Kaçan güvende sayılmaz: haritadan çıkarken yerinde durmak zorunda, orada yeniden yakalanabilir.

**Eşya, class ve craft**
- Aktif yetenekler eşyadan gelir. **Çakışma (31 Aralık 2026):** her karaktere seviyeyle açılan kendi yetenekleri eklendi, ekip onayı bekliyor ([Beceri.md](Beceri.md)). Rol 1 ayrı yetenek ağacı istememişti; 31 Aralık 2026'da yalnız **pasif** güçlendirme veren bir ağaç eklendi ve ekip onayı bekliyor ([Yetenek.md](Yetenek.md)).
- Class'lar meta gelişimle açılır: güç değil çeşitlilik verir, her birinin kendine özgü bir özelliği vardır.
- Silah yasağı yok, uzmanlık var: her class birden fazla silah türünde iyidir. Uzman olmayan silahın temelinden kötü yararlanır ama yeteneklerini build'ine katabilir.
- En fazla 2 silah elde taşınır. **VAR** ve karar değişti (31 Aralık 2026): iki el arasında savaşta da geçilir, çantadan ele alma yalnız savaş dışında.
- Craft: bir silahın yeteneği sökülüp başkasına takılır, bedeli vardır. Maç içinde, kasabada (geliştirmelerle derinleşir) ya da haritadaki ortak yerlerde yapılır.
- Tezgah ses çıkarır, silahlar tezgahta durur ve **çalınabilir**. Pusu, yem ve nöbet oyunu buradan doğar.
- Silahsız kalan, moblardan ya da cesetlerden zayıf silah bulabilir veya arkadaşından alabilir.

**Harita ve sıra**
- Kaynaklar ve bazı bölgeler (craft yerleri dahil) ileride her maçta değişecek; harita şimdilik sabit.
- Önce her şey tek kişilikte çalışacak, online'a hazırlık sonra. Kurallar yine de birden fazla oyuncu varmış gibi yazılır. (31 Aralık 2026'da istek üzerine online öne alındı, ekip onayı bekliyor: [Online.md](Online.md).)
- Kasabada Kaan'ın sayıları geçerli (bant saniyede 4 hücre, maden 2 sn, bina anında).
- Doğal harita sesleri, arkada hafif müzik. Müzik oynanışı yönetmez.

## 4. ÖNERİ, onay bekliyor

- Her silahın sökülemeyen bir imza yeteneği ve sökülebilir bir yeteneği olur. Sökülen silah yok olur, takılan yetenek yenisinin sökülebilir yeteneğinin yerine geçer ve silahta görünür.
- Craft 45 sn, 3 ortak yer, silah değiştirme 2 sn, tezgahtan çalma 3-4 sn; zayıf silahın yeteneği sökülemez.
- Uzmanlık düz hasar değil davranış verir (örneğin savuşturulunca daha az stamina kaybı).
- Zayıf mobun darbesi normal blokta 25 yerine 5 stamina götürür.
- Bütün dövüş sayıları başlangıç değeridir.

## 5. AÇIK

- Eşit iki oyuncunun dövüşü ne kadar sürsün?
- 2'ye 1'de kalanın elinde hangi araçlar olsun?
- Gizlenen oyuncu, çalının dibine gelen rakibe de görünmez kalsın mı?
- Bir oyuncuda kaç yetenek olsun? (Şimdi üç yetenek ve bir ulti deneniyor; eşyadan da gelirse sayı değişir.)
- Tecrübe topu yalnız alana gidiyor: takımda paylaşılsın mı, ölünce düşsün mü?
- Yaratığın yeteneği son an bloğuyla karşılanabilsin mi? (Şimdi hiç bloklanmıyor.)
- Pasif ağacın puanı nasıl kazanılacak ve ölünce ne olacak? ([Yetenek.md](Yetenek.md))
- Class sistemi, "Avcı bir sınıf değil, seçilen bir yoldur" kararıyla nasıl bir arada durur?
- Saldıran artık yerinde durduğu için yürüyen hedefe yakın dövüşle vurmak zorlaştı: menzil (2 m) uzasın mı, hazırlık (0,5 sn) kısalsın mı?
- Base'in boss'u sahibiyle birlikte dövüşünce savunma çok mu güçlü olur? (Canı 400-1200, saldırıları 14, 20, 16, 22 hasar; kamp boss'unun uyarı süreleri geçerli.)
- İnternet gecikmesinde son an süresi savunanın ekranına göre mi ölçülsün? (Şimdi oda sahibinin saatine göre ölçülüyor.)
- Dosta işleyen yeteneklerde dost kim? (Şimdi davulcununkiler, zarar veremediğin herkese işler: PvP kapalıyken odanın tamamı.)
- Taretin süresi olsun mu, mana bedava olmayınca 3 taret çok mu?
- PvP düğmesi yalnız denemede mi kalsın, savaşın ortasında kapatılabilsin mi? (Şimdi herkes her an değiştirebilir.)

## 6. Konuşma notları

Yeni fikir ve tartışmalar önce buraya tarihle yazılır, netleşince yukarıdaki bölümlere taşınır. En yenisi üstte.

- **2 Ocak 2027** Araf'ın insan halindeki 2. ve 3. yeteneğinin hasarı unutulmuştu; istek üzerine **eklendi**: Işık Halkası 8, Kanat Hamlesi 10 (içinden geçtiği herkese bir kez, bloklanabilir). Hazırlıkları kısa kaldı (0,3 ve 0,15 sn): "hasarlı yetenek en az 0,5 sn hazırlanır" kuralına yalnız bu ikisi için onaylanan istisna. Kanat Hamlesi artık savaş başlatır ve çalıdan çıkarır. Işık Mızrağı'nın menzil sonunda Büyücü'nün temel saldırısı gibi patlaması hata sanılıp kaldırılmıştı; istek üzerine bilerek **geri geldi** (`Blasts At End`). Meydan Okuma, Ölüm Şövalyesi'nin kıymıklarını **silmez** (istek üzerine).
- **2 Ocak 2027** Araf'ın ultisinin (Başkaldırı dahil) kıymık, yavaşlatma, korku, sendeleme, zehir ve hasar azalmasını silmesi istendi, **eklendi**. İlke: alan etkisinden anlık kurtulunur, alanın içinde durdukça etki geri gelir; bütün alanlar için geçerli. Sendelerken basılınca hazırlıksız çıkması ve uykunun dışarıda kalması ÖNERİ.
- **2 Ocak 2027** Ölüm Şövalyesi rakibin taretine, suruna ve binasına da işlesin istendi, **eklendi**: kıymık mermisi, bağ ve kafes hasar verir, can gelmez; kıymık önce yalnız tarete saplanıyordu, sonra sura ve binaya da saplansın istendi, **eklendi**. Yıkılan taretten kıymık sıçramaz, yıkılan yapıdan da sıçramaz (yapı için **ÖNERİ**). Bağın canlıyı ve tareti yapıdan önce seçmesi onaylandı. Kendi tarafına dokunmaması onaylandı ([Beceri.md](Beceri.md)).
- **2 Ocak 2027** Ruhani, paranormal bir karakter istendi (cadı gibi olmasın): yelpaze halinde atılan, hedefte biriken ve canla ödenen bir yetenek ile birikene göre can çeken bir bağ. Önce Medyum, sonra gölge yaratığı Musallat olarak yazıldı; ardından içine ruh girmiş bir iskelet (Hortlak), en son istek üzerine zırhlı bir iskelet oldu: **Ölüm Şövalyesi**, ÖNERİ, istek üzerine **eklendi**, görünüşü temsili (`TASARIM_TASLAK.md`, bölüm 4; `Docs/Beceri.md`). Kemikleri ayrılıp rakibin içinden süzülmesi istendi: 0,5 sn hasar almaz, kıymık bırakır (2 sn çok bulundu). Vazgeçilenler: ultisi Zifiri ve görüşü kapatan karanlık alan (yerine Kemik Kafes), gizleneni görme pasifi, ek hedeflerden yalnız %5 can. Ulti için Ruh Firarı (ruh bedenden çıkıp dolaşır), Ruh Söküğü (rakibin ruhunu söker), Kemik Fırtınası ve Mezar Çağrısı da konuşuldu, Kemik Kafes seçildi. Biriken etki, `s6-karakterler` dalındaki Simyacı zehrine benzer; farkı, birikenin can doldurmaya harcanması. Kendine özgü düz vuruşu olmasın, oyundaki silahlarla vursun istendi; silahı sonraya bırakıldı. Bağ sürerken yarı hızda yürümesi kaldırıldı; Kemik Kafes'ten dash ile bedelsiz çıkma da kalktı (dash'in hasarsız anına bilerek istisna).
- **2 Ocak 2027** Ölümün bedeli **eklendi** (tek kişilik maç): ölünce maç biter, üstündeki her şey kaybolur, lobi sandığı ve blueprint'ler kalır ([TASARIM_TASLAK.md](../TASARIM_TASLAK.md), bölüm 7). Deneme modunda ve odalarda ölen eskisi gibi kalkar.
- **2 Ocak 2027** Araf'ın düz vuruşu terazisini doldurmuyordu, o an daha dolu olan yana puan versin istendi, **eklendi**: isabet eden her silah darbesi ağır basan yana 5 puan yazar (sayı **ÖNERİ**, `Trait.BalanceStrike`). Bir darbe birkaç hedefe değse de bir kez sayılır, yaratıklarda da işler. Rakibin binasına, suruna ve taretine inen düz vuruş da yazsın istendi (taret **ÖNERİ**), **eklendi**. Terazi tam ortadayken ya da dönüşmüşken yazmaz; ilk kaymayı yetenek başlatır.
- **2 Ocak 2027** Base ile Kaan'ın köyü **birleşti**. Karar (Rol 1): bant, kule, mancınık ve ayrı silah ve zırh atölyeleri yok. Savunma koruyucu boss ve yardımcıları, silah ve zırh tek tezgâhta. Kuralları ve testleri depoda durur.
- **2 Ocak 2027** Sekiz boss yerinin dövüşü **eklendi** ([Harita.md](Harita.md), "Boss yerleri"). Kararlar: yenilen boss aynı maçta dönmez, alanında PvP hep açık, düşen eşya ortak (herkes görür, ilk alan alır). Her yaratığın kendi eşya havuzu olacak, **içi belirlenmedi**. Can (kamp boss'unun iki katı), alanın boyu ve 10 saniyede iyileşme **ÖNERİ**. **Bakılacak:** sekizi üç ailenin saldırılarını paylaşıyor, hepsine ayrı saldırı gerekebilir; son vuruşu yapanın ganimette önceliği yok.
- **2 Ocak 2027** Kampın içinde PvP'nin **hep açık** olmasına karar verildi, **eklendi**: aynı kampın çiti içindekiler, odanın PvP'si kapalıyken de birbirine zarar verir, dosta işleyen etkiler (davul, silah desteği) orada birbirlerine işlemez. Biri dışarıdayken düğme geçerlidir. Dalgalı kamplar 23 oldu, ailesi ve gücü bölgesine göre ([Harita.md](Harita.md), "Kamp"). **Bakılacak:** kampta ölen kapının hemen önünde kalkıyor, kapıda bekleyen rakip onu yeniden öldürebilir.
- **2 Ocak 2027** Haritadaki bütün yaratıkların savaşması, ölenlerin ertesi sabah dönmesi ve MMO'lardaki gibi eşya düşürmesi istendi, **eklendi** ([Harita.md](Harita.md), "Yaratıklar"). Hangi türün kendiliğinden saldırdığı, bölgeye göre can ve hasar çarpanları ve düşme ihtimalleri **ÖNERİ**. Sürüyü on vuruşta dağıtma kuralı istek üzerine **kalktı**: baskın ancak hepsi ölünce biter.
- **2 Ocak 2027** Yıkılan base'in zindanı **eklendi**: base'in boss'u 1,5 kat canla ve bir fazla yetenekle kalkar, herkese saldırır. Sayıları ÖNERİ.
- **2 Ocak 2027** Sur yalnız düşmanın oklarını ve büyülerini durdursun, savunanınki geçsin: karar verildi ve **eklendi**. Gaz ve alan saldırıları surun üstünden işler. Kuşatan Boynuzlular artık sura ve ana binaya vurur, boss da onlara karşılık verir.
- **2 Ocak 2027** Base savunması **eklendi** ([Harita.md](Harita.md), "Base"): ateş eden kule yerine base'in kendi boss'u, canı olan sur ve ana bina. Boss yalnız base'in düşmanlarına vurur, seviyeyle yetenek açar, ölünce 2-3,5 dakikada döner. Oyuncuların bütün saldırıları rakip base'in suruna ve binasına da işler.
- **2 Ocak 2027** Araf'ın şeytan ve melek bedeni kısa geldi, süresi iki katına çıksın istendi, **eklendi**: 12 yerine 24 saniye. Dönüşen beden yürürken ve dururken de görünür.
- **2 Ocak 2027** Envanter, modlar ve iksirler; köy binaları ve silah resimleri; Kâhin ve Araf **birleşti** (`b2-birlesik`). Atölyeler base kararıyla haritadan kalktı, güç yalnız takılı eşyanın modlarından gelir. Mana harcaması açık, Kâhin yine canıyla öder.
- **2 Ocak 2027** Derin Kâhin ile Araf, yenilenen sekiz karakterle **birleşti**. Birleşince doğan kural (öneri): Kâhin'in çağırdıkları rakibin taretine de vurur, kendi tarafının taretine dokunmaz.
- **1 Ocak 2027** Zayıf kalan karakterler yenilensin istendi ve **eklendi** ([Beceri.md](Beceri.md)): Simyacının düz vuruşu, 1. yeteneği ve ultisi ayrı zehirler bırakır, zehirler birikir (x3'e kadar). Ustanın 2. yeteneği 50 canlı taret oldu; çekiç onu kaydırıp kızdırır, örs onarıp çoğaltır; yaratıklar ve rakipler tarete saldırabilir. Davulcunun iki davulu aç / kapa oldu, saniyede bir vurur ve her vuruş mana yer; canı ve gücü dostlara da işler. **Bakılacak:** taret ve davul sayıları ilk tahmindir; deneme sürümünde mana gitmediği için davulun bedeli henüz hissedilmez.
- **1 Ocak 2027** Dört yeni karakter önerildi, kodda yok: Arıcı, Mezarcı, Fenerci, Aynacı ([TASARIM_TASLAK.md](../TASARIM_TASLAK.md), bölüm 4). Seçim bekleniyor.
- **1 Ocak 2027** Kunai'nin atılması, dash atan rakibin eski yerine gidiyordu; Rol 1 rakibin son konumuna gitmesini istedi, **eklendi**: atılma sürerken de hedef izlenir, yetişmek için en çok 1,5 kat hızlanır. Atılma menzili 9 m'den 12 m'ye çıktı (8 m'den saplanıp dash ile kaçana yetişsin diye, ÖNERİ). Odaya katılanda atılma hiç çalışmıyordu, hedef artık ona da bildirilir (ağ sürümü 7).
- **1 Ocak 2027** Kalkan türünün kuralı bulundu (Rol 1, **KARAR**), **eklendi**: blokladığın darbenin gücü kalkanda birikir, sıradaki isabetine eklenir; ok ve büyü de biriktirir. İki kalkan geldi: Dikenli Kalkan yakın darbeyi vurana yansıtır, mermiyi yansıtmaz (çok güçlü olurdu); Fırlatılan Kalkan'a sol tıkla zıplanır, iniş alan hasarı verir, kimseye değmesi gerekmez. Işınlanma yerine 0,3 sn'lik zıplama yapıldı: ineceği yer yerde görünür, kaçılabilir. Sayıların hepsi ÖNERİ. Çizimleri arkadaşlar yapacak.
- **1 Ocak 2027** Rol 1 Boşluk'lu iki saldırıyı ve konuşulan bütün silahları istedi, **eklendi**: 50 yeni silah, 24 türün kuralı. İkiz Silah kuralı beğenildi. Hepsi deneniyor; beğenilmeyen birlikte çıkarılacak. Shift yalnız koşu kaldı, bu Kaan'ın tuş seçimini değiştirir.
- **1 Ocak 2027** Atılarak saldırının Shift + sol tıktan **Boşluk + sol tığa** geçmesi istendi (Rol 1); sonradan eklendi. İki ayrı hamle olur: (1) ikisine aynı anda basınca hazırlık yerinde yapılır, tam vururken 3 m ileri atılınır; (2) önce dash, hemen ardından saldırı: hızlı, az hasarlı, az stamina yiyen bir başlangıç vuruşu. ÖNERİ sayılar: birinci 30 stamina ve tam hasar (şimdiki gibi), "aynı anda" iki basış arasında en çok 0,1 sn. İkinci dash'in üstüne 10 stamina, %60 hasar, 0,3 sn hazırlık. **Çakışma:** "hazırlık 0,5 sn'den kısa olamaz" kuralı; dash'in 0,25 sn'lik yolu uyarı sayılırsa toplam 0,55 sn eder. Shift yalnız koşu kalır. Kaan'ın tuş seçimini değiştirir.
- **1 Ocak 2027** Bakıldı: atılarak saldırı hazırlıkta feint ile iptal edilebiliyor, 10 stamina yer ve 3 m'lik atılma menzilindeki bloklayanı da kandırır. Atılma başladıktan sonra iptal edilemez.
- **1 Ocak 2027** Rol 1 türleri gözden geçirdi. Beğenilen: Yay, Tüfek (hızlı ama nişanı görünür), Eldiven (yürürken vurur), Meç, İkiz Silah, Teber, Kamçı, Şişe, Kitap, Çalgı, Havan. Çıkan: Sapan. Kalkan tür olarak duruyor, kuralı AÇIK. Tırpan çok geniş alana, Üfleme Borusu biriken etkiye çevrildi. Yeni: Cirit, hem kesen hem atılan Karma Bıçak (kunai, şuriken, çember bıçak), Kırbaç, İğne ve dört çalgı. Önce kurallar eldeki çizimlerle denenecek, beğenilen özel çizdirilecek. Kodda yok ([Esya.md](Esya.md), bölüm 4).
- **1 Ocak 2027** Rol 1: karakterin kendi saldırısı başlangıç silahı olacak; yeni silahlar açma, üretme ve erişme şartı isteyecek. Ayrıntılar ÖNERİ, kodda yok: düşmeyen sade başlangıç silahı, görevle ya da silahı maçtan çıkararak açılan planlar, tezgah kademeleri ([Esya.md](Esya.md), bölüm 4). "Silah yasağı yok" korunur: şart yapmak içindir, kullanmak için değil. **AÇIK:** tezgah ve bina seviyeleri Kaan'la konuşulacak.
- **1 Ocak 2027** Türler 13'ten 25'e çıktı (Rol 1 istedi): Meç, Tırpan, Kalkan, İkiz Silah, Teber, Kamçı, Şişe, Kitap, Çalgı, Sapan, Üfleme Borusu, Havan. Hepsi ÖNERİ, kodda yok. Eldiven yürürken vurmak, Üfleme Borusu çalıda görünmeden atmak için var olan kurallara istisna ister ([Esya.md](Esya.md), bölüm 4).
- **1 Ocak 2027** Silahlar mesafe, tür ve role göre ağaca dizildi (Rol 1 istedi): 3 mesafe, 13 tür, 7 rol. Boş kutulara 15 yeni fikir üretildi, hiçbiri kodda yok ([Esya.md](Esya.md), bölüm 4).
- **1 Ocak 2027** İkinci silah dalgası önerildi, kodda yok: Kurşun Tokmak, Yalancı Kılıç, Hasat Orağı, Kurmalı Arbalet, Zincir Orak, Devirici, Emanet Asa. Her biri silahların henüz dokunmadığı bir sisteme bağlanır. Eşyanın nereden geleceği de önerildi. Ayrıntı [Esya.md](Esya.md), bölüm 4. Rol 1'in seçimi bekleniyor.

- **31 Aralık 2026** Kamp istendi ve eklendi: kapı F ile açılınca savaş başlar, dört dalga, sonra boss, düşen anahtarla açılan sandık. Boss yere işaretli alan saldırıları yapar, bunlardan dash ile çıkılır. Kapının önünde PvP serbest. Deneme alanındaki yaratıkların saldırısı düğmeyle açılır. Yaratıklar yere tecrübe topu bırakır, en yüksek seviye 50'den 15'e indi. Tasarımda koşu içi seviye yoktu; ekip onayı bekliyor. **Bakılacak:** dalgaların kalabalığı, boss'un canı (900) ve vuruşları yalnız hesapla kuruldu.

- **31 Aralık 2026** İstendi ve eklendi: tutturması zor olan düz mermiler (okçunun vuruşları, Üçlü Ok, Delici Ok ve ustalıkları, Zehirli Bıçak) %50 daha geniş isabet eder (0,4 m yerine 0,6 m), hasarları aynı. Büyük ağaç node'larının bedeli artık can değil. Her seviye +10 en çok can verir. **Bakılacak:** can 50. seviyede altı katına çıkarken hasar bu kadar büyümüyor; yüksek seviyede dövüş uzar, sabit miktarlı iyileştirme ve dinlenme zayıf kalır. **Ekip onayı bekliyor.**
- **31 Aralık 2026** Online denemesinden sonra istendi ve eklendi: zehir oyunculara çok seri ve çok sert vuruyordu; artık saniyede bir, tek sayı olarak ve %70 payla işler, aynı oyuncunun üst üste binen bulutları birikmez. Savaşçı Kasırga'da çok hızlıydı, artık normalin %90'ıyla yürür. Koruyucunun ultisi değişti: Meydan Okuma çevresindekileri üstüne çeker. Simyacının ve Ustanın can dolduran yetenekleri kalktı (Uyku Gazı, Çark Tuzağı geldi), çünkü **iksir (pot) oyuna eşya olarak gelecek**; 2 Ocak 2027’de eklendi. Üç yeni yeteneğin ne olacağı söylenmedi, bunlar denenecek seçimlerdir. **Açık:** iksirin sayısı, içme süresi, savaşta içilip içilmeyeceği; Davulcunun iyileştirmesi kalsın mı? Ekip onayı bekliyor.
- **31 Aralık 2026** Yeni silahlar istendi ve eklendi: Üçleme Hançerleri, Kor Çekici, Gemi Çapası, Mıknatıs Gürz ile Kalabalık, Kanca, Köz, Ters Akıntı, Kutup. Amaç: silah rakibi yerinden oynatsın ya da işaretlesin, yetenek bunun üstüne binsin. Uzak saldırılar imlecin tam yerine dümdüz gidiyor (önceden boy farkı yüzünden 3 dereceye kadar kayıyordu); yürüyen taşın yanından dolanıyor. Bırakılanlar: Ayna Kalkan, Korkuluk Asası, Uzun Yay, Kıvılcım Asası. Ekip onayı bekliyor.
- **31 Aralık 2026** Oduncu Baltası ve Kazma'dan vazgeçildi: kaynak toplamak ve ağaç kesmek alet istemez, herkes elindekiyle yapar. Yarı kesik ağacı sağ tıkla devirmek de baltayla birlikte gitti. Silahlar online'a bağlandı: kın, karşılık, fırlatılan balta ve el değiştirme odada da işler, karara oda sahibi verir.
- **31 Aralık 2026** Online istendi ve eklendi: en çok 4 kişi, oda koduyla ya da aynı ağda; herkes deneme kampında başlar, sağ üstte PvP aç / kapa düğmesi var. PvP kapalıyken darbeler dostun içinden geçer, devrilen ağaç yine herkese vurur. Ayrıntı ve sınırlar [Online.md](Online.md). Y7'nin gecikmeli düello denemesi artık yapılabilir. Ekip onayı bekliyor.
- **31 Aralık 2026** Rol 1 eşya sisteminin tamamını aldı. İlk temel silahlar ve aletler eklendi, Kelle Kılıcı ve Ölü Çağıran Asa sonraya kaldı; ayrıntı ve ekiple konuşulacaklar [Esya.md](Esya.md). Denenip bırakılan fikirler: oltayla rakip çekmek (olta dövüşte yok), dönerek vuran balta (bumerang oldu), obur kılıç (Kelle Kılıcı oldu), arı kovanı.
- **31 Aralık 2026** Koşu çok hızlıydı (sis kapalıyken normalin üç katı) ve savaşta koşulabiliyordu; ikisi de kapatıldı. **Tartışılacak:** savaşta koşu olmayınca "kaçmak zor ama imkansız değil" ilkesi yürümeye ve dash'e kalıyor; yeterli mi, oynanarak bakılacak.
- **31 Aralık 2026** Başka karakterin dalından alınan node boşa gitmesin istendi ve eklendi: zehir node'u herkesin vuruşunu zehirler (hasarın yüzdesi kadar, 4 sn, en çok 5 darbe birikir), öteki hasar ve hız türleri yarı payla geçer. Element dirençleri artık işliyor (buz, yıldırım, ateş). Ayrıntı [Yetenek.md](Yetenek.md). Ekip onayı bekliyor.
- **31 Aralık 2026** Yetenekler karaktere özgü ayrıldı: Suikastçının ultisi Gölge İnfazı, 3. yeteneği görünmezlik veren Duman, Koruyucunun 3. yeteneği Yer Yarığı oldu; Acil Tamir zehri ve yavaşlatmayı siler ([Beceri.md](Beceri.md)). Görünmezlik çalıdakiyle aynı kurala uyar: saldırı ve yetenek bozar. **Açık:** Duman savaşın ortasında da gizliyor; "kaçış bedelsiz olmasın" ilkesine göre süresi ve beklemesi oynanarak ayarlanmalı.
- **31 Aralık 2026** Deneme kampı istendi ve eklendi: base'in yakınında bir ailenin bossu ve sıradan yaratıkları, canları farklı, R ile yenilenir. Zehir ve yavaşlatma onlara da işler. Haritadaki öteki yaratıkların canı hâlâ yok.
- **31 Aralık 2026** Karakter yetenekleri istendi ve eklendi: 1. seviyede pasif, her 2 seviyede yetenek, 10'da ulti, her 10 seviyede ulti puanı, en çok 50 seviye. Yetenekler mana ister; savaş dışında saniyede 1 can ve 1 mana dolar. Savaşçının 3. yeteneği dönerek yürüyen Kasırga; son seviyede canla ya da manayla sınırsız döner, her karaktere buna benzer bir seçim kondu. Ağaç da yetenekleri güçlendirir. **Tartışılacak:** "yetenek eşyadan gelir" kararı ne olacak, seviye nasıl kazanılacak?
- **31 Aralık 2026** Yetenekler rahat denensin diye deneme sürümünde mana harcanmıyor (`DovusAyarlari` > Free Mana). 2 Ocak 2027’de iksirlerle birlikte kapatıldı.
- **31 Aralık 2026** Yetenekler ile yeni harita birleşti (`b1-birlesik`). Kaan: zıplama, takla ve eğilme kalktı, dash Boşluk'ta; Shift ile saldırı birlikte tutulunca atılarak vurulur; çalıya giren görünmez olur, saldırınca ve vurulunca görünür. Birleştirirken yapılan seçimler, itiraz varsa değişir: iyileştiren yetenek çalıdan çıkarmaz, yetenekler yaratıklara hasar verir, ağaçtaki kaçınma mesafesi dash'i de uzatır.
- **31 Aralık 2026** Pasif yetenek ağacı istendi ve eklendi: ortada seçili karakter, her karaktere ayrı başlangıç, 10 puandan sonra komşu karakterin dalı, serbest geri alma, STR / DEX / INT, bedelli büyük node'lar. "Ayrı yetenek ağacı yok" maddesiyle çakıştığı için yalnız pasif yapıldı. **Tartışılacak:** ağaç kalsın mı, puan nasıl kazanılsın, savaşta geri alma serbest mi?
- **31 Aralık 2026** Kaan: saldırırken WASD karakteri kaydırmasın, vururken yerinde dursun; basılı tutunca da. Hazırlık, basılı tutma ve toparlanmada yürüme kapandı (önceden %40 hız). Darbedeki ileri atılma da 0 yapıldı (`LungeDistance` 1,8 ve `HeavyLunge` 2,2 idi; ayar dosyasında duruyor).
- **1 Ocak 2027** Seviye atlayınca can ve mananın artması istendi, miktar bize bırakıldı: can seviye başına +10 olarak kaldı, mana +5 eklendi. Gerekçe: dört yetenek art arda 100-130 mana ister; 1. seviyede hepsi yetmez, 15. seviyede (170) yeter. Mana harcanmayan deneme ayarı (`Free Mana`) açıkken fark yalnız çubukta görünür.
- **30 Aralık 2026** Köy ile dövüş birleşti (`b1-birlesik`). İnşa aracı seçiliyken sol tık inşa eder, sağ tık aracı bırakır; araç yokken sol tık saldırı, sağ tık bloktur. Dövüş ve köy aynı dünya saatinin tikinde ilerler. Binalar dövüşçüleri durdurur; bina, deneme rakibinin üstüne kurulamaz.
- **30 Aralık 2026** Ağır saldırı istendi: basılı tutarak. Okçuda itme ve stamina hasarı, büyücüde daha geniş alan, simyacıda yakına gaz. Eklendi. Yakın dövüşçüler ve davulcu için ne olacağı söylenmedi; bölüm 2'deki ÖNERİ kondu, onay bekliyor.
- **30 Aralık 2026** Karakterlerin ok, büyü topu, zehir ve dalga çizimleri vardı ama rakibe işlemiyordu; hasar eklendi.
- **30 Aralık 2026** Arkaya saldırının da blok gibi "yavaş ama mümkün" olduğu netleşti ve eklendi.
- **Tartışma sürüyor:** Oku bloklamayı ve dodge ile kaçmayı deneyebilmek için ok atan ikinci bir deneme rakibi önerildi, cevap bekleniyor.

## 7. Kod yazmadan önce

**Neresi ne yapar**
- `Assets/RitimOyunu/Game/Combat/Sim`: bütün kurallar. Unity'ye bağlı değil. Yeni kural **buraya**, testi `Tests/EditMode` altına.
- `Assets/RitimOyunu/Harita/Kod/HaritaDovus.cs`: tuş, hareket, animasyon, çubuk, ses ve deneme rakibi. Buraya kural yazılmaz.
- `Assets/RitimOyunu/Harita/Kod/HaritaSaldiri.cs`: mermi, dalga ve bulutun haritadaki yolu. Değdiğini `CombatSim.Report` ile bildirir, sonuca kurallar karar verir.
- `Assets/RitimOyunu/Ayarlar/DovusAyarlari.asset`: bütün sayılar. Play sırasında değiştirilebilir. Ayar sınıfına alan eklenince bu dosyaya da eklenir.

**Uyulacaklar**
- Hareket, mermi ve dövüş dünya saatinin tikinde ilerler (saniyede 60). Kare süresiyle oynanış hesaplanmaz.
- Kurallar metre kullanır: 1 m = 2,617 harita birimi (4,71 birimlik karakter 1,8 m). Kuralda açı 0 = kuzey, 90 = doğu; Z = -y.
- Dövüşçüyü iten ya da taşıyan yeni bir şey `Yuru` üzerinden geçmeli ki çarpışma çalışsın.
- Dövüşçü numarasına göre özel kural yazılmaz; sahibi olan her etki (mermi, bulut) sahibinin numarasını taşır.
- Dururken fareye anında dönme bilerek kaldırıldı: arkaya savunmayı bedava yapıyordu.

**Kaan'dan beklenen çizimler** (şimdilik eldeki kareler kullanılıyor)
- Blok duruşu ve blokla yürüme; arkaya dönüş; ağır saldırının bekleme pozu.
- Sendeleme, açık kalma ve kırılmanın birbirinden ayrılması; yorgun nefes.
- Farklı silahlar gelince her silahın saldırısı. Savaşçı'nın vuruşu 2 Ocak 2027'de silahsız yeniden çizildi (tek el ve çift el); silaha özgü vuruşları Kaan başka bir araçla yapacak.

**Denemek için:** sahne Harita, tuşlar [Harita.md](Harita.md)'de. Testler: `dotnet run --project Tools/TestKosucu -c Release` ya da Unity Test Runner.
