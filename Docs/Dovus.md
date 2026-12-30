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
| Can ve stamina | İkisi de 100. Her hamle stamina harcar, hiçbiri geri verilmez; yürümek bedava. Dolu stamina yaklaşık 5-6 hamle. |
| Kırılma | Staminası biten 1 sn hiçbir şey yapamaz. O anda yediği darbe bitiricidir (30 hasar). |
| Hafif saldırı | 0,5 sn hazırlık, 0,1 sn darbe, 0,4 sn toparlanma. 12 hasar, 20 stamina. Darbede 1,8 m ileri atılır; menzilde başlayan saldırıdan yürüyerek çıkılamaz. |
| Yön | Yüzün baktığı yön ve iki 45 derecelik çapraz. Yüz, yürünen yöndür; durunca son yön kalır. |
| Arkaya saldırı ve blok | Olur ama yavaştır: önce gövde döner (0,15 sn). Dönüş tuşa basıldığı anda başlar. WASD ile dönüp basmak her zaman daha hızlıdır. |
| İptal (feint) | Darbe çıkana kadar sağ tıkla iptal. 10 stamina. Kanıp son anda blok basan 0,4 sn açık kalır; iptal eden 0,2 sn blok yapamaz. Üstünlük verir, kesin vuruş vermez. |
| Blok ve savaş duruşu | Sağ tık basılı. Gövde fareyi 180 derece/sn ile izler, yavaş yürünür. Basış 10, karşılanan darbe 25 stamina. Bırakınca 0,2 sn bekleme; darbe karşıladıysa bekleme yok. |
| Savuşturma | Darbeden önceki son 0,2 sn'de basılan blok. Saldıran 15 stamina daha kaybeder. Karşı saldırı da savuşturulabilir. |
| Darbe yemek | Hazırlığı keser, 0,3 sn sendeletir. Çıkmış darbeyi kesmez. |
| Dodge | R. 3 m, 25 stamina, ilk 0,25 sn hasar alınmaz. |
| Savaş hâli | Yakın temasla başlar, 6 sn temassız kalınca biter. Savaşta koşmak stamina harcar; darbe yiyen 1 sn koşamaz. |
| Uzak saldırılar | Ok, büyü topu, davul dalgası ve yerdeki zehir hasar verir. Ok, büyü ve zehir kimseyi savaşa sokmaz, kaçanın koşusunu kesmez. Zehri kalkan durdurmaz. |
| Ekran | İki tarafın canı ve yalnız kendi staminan görünür. Rakibin yorgunluğu animasyondan (nefes, diz çökme) anlaşılır. "Feint'e kandın" gibi sonuç yazısı **yazılmaz**. |
| Deneme rakibi | Base'in güneyinde Koruyucu: yaklaşınca saldırır, feint atar, savuşturur, 12 m uzaklaşınca bırakır. |

## 2. Sırada: ağır saldırı (yapılıyor)

- Sol tık basılı tutulursa hazırlık uzar ve ağır saldırı çıkar; kısa tıklama hafif saldırıdır.
- **Okçu:** iter ve rakibin staminasını götürür. **Büyücü:** daha geniş alana vurur. **Simyacı:** şişe atmaz, yakınına gaz boşaltır.
- Yakın dövüşçüler (çok hasar, bloğu yorar) ve davulcu (daha geniş dalga, iter) için ÖNERİ.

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
- Gizlenme (çalı, nesne arkası) şimdi yalnız yaratıklara karşı çalışıyor; oyunculara karşı da çalışacak biçimde planlanacak.

**Eşya, class ve craft**
- Yetenekler eşyadan gelir; ayrı yetenek ağacı yok.
- Class'lar meta gelişimle açılır: güç değil çeşitlilik verir, her birinin kendine özgü bir özelliği vardır.
- Silah yasağı yok, uzmanlık var: her class birden fazla silah türünde iyidir. Uzman olmayan silahın temelinden kötü yararlanır ama yeteneklerini build'ine katabilir.
- En fazla 2 silah taşınır. Değiştirme yalnız savaştan önce.
- Craft: bir silahın yeteneği sökülüp başkasına takılır, bedeli vardır. Maç içinde, kasabada (geliştirmelerle derinleşir) ya da haritadaki ortak yerlerde yapılır.
- Tezgah ses çıkarır, silahlar tezgahta durur ve **çalınabilir**. Pusu, yem ve nöbet oyunu buradan doğar.
- Silahsız kalan, moblardan ya da cesetlerden zayıf silah bulabilir veya arkadaşından alabilir.

**Harita ve sıra**
- Kaynaklar ve bazı bölgeler (craft yerleri dahil) ileride her maçta değişecek; harita şimdilik sabit.
- Önce her şey tek kişilikte çalışacak, online'a hazırlık sonra. Kurallar yine de birden fazla oyuncu varmış gibi yazılır.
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
- Gizlenen oyuncu rakibin ekranında ne zaman görünür?
- Bir oyuncuda kaç yetenek olsun?
- Class sistemi, "Avcı bir sınıf değil, seçilen bir yoldur" kararıyla nasıl bir arada durur?
- Davulcu destek karakteri: iyileştirme nasıl çalışacak, şimdiki dalga hasarı kalsın mı?
- Haritada sol tık saldırı, kasabada bina kurma: geçiş nasıl olacak?
- İnternet gecikmesinde son an süresi savunanın ekranına göre mi ölçülsün?

## 6. Kod yazmadan önce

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
- Farklı silahlar gelince her silahın saldırısı.

**Denemek için:** sahne Harita, tuşlar [Harita.md](Harita.md)'de. Testler: `dotnet run --project Tools/TestKosucu -c Release` ya da Unity Test Runner.
