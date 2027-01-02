# Adı henüz seçilmemiş oyun

Açık haritada geçen, köy kurma ve gerçek zamanlı dövüş üzerine bir extraction oyunu. Unity 6.7 LTS ile yapılıyor.

> **Ritim oyundan tamamen kalktı (30 Aralık 2026).** Ritim, tempo, metronom ve ızgarada adım yok. Klasör, menü ve repo
> adlarındaki "Ritim Oyunu" yalnız eski çalışma adıdır; yeni ad sonra seçilecek.

## Güncel dal: `b3-birlesik`

Herkesin işi bu dalda birleşti; `s1-skill-tree`, `s2-agac-kamp-menu`, `s3-online`, `s4-kamp`, `s5-sinematik`, `s6-karakterler`, `e2-esya-online`, `e3-silahlar`, `k9-kahin-araf`, `b1-birlesik`, `b2-birlesik` ve `envanter-ekipman` da içindedir. **Yeni işlere buradan dal açın.**
Öteki dallardan (`s1`-`s6`, `e2`, `e3`, `k9`, `b1`, `b2`, `envanter-ekipman`, `h1-harita`, `k7-dunya-saati`, `k8-koy`, `y3-dovus`) devam etmeyin; `k4-hareket`, `k6-kasaba` ve
`h1-harita` silinen ritim kodunu hâlâ içerir.

`main` dalında oyun kodu yoktur; ekip onaylayınca gelecek.

## Şu an oyunda ne var?

| Bölüm | Durum |
| --- | --- |
| Harita | 2400 x 2400 açık dünya, 42 bölge: ortada yeşil topraklar, çevresinde buz, yıldırım, ateş ve karanlık, aralarında karışımları. Gün döngüsü, kaynak toplama, çıkışlar, kamplar, mağara kapıları. Şimdi test modunda: sis kapalı, ışınlanma açık |
| Ağaçlar | F basılı tutunca kesilir, devrilir, odun verir; yeri boşalır ve bina kurulabilir. Yedi tür, üç boy. Devrilen ağaç altındakine vurur |
| Yaratıklar | Üç aile, 12 tür, her birinin kendi davranışı. Dikenli kesilmezse köyü bulup sürüsünü getirir. Haritada yalnız Dikenli ölür; deneme kampındakilerin hepsinin canı var |
| Saklanma | Çalıya giren görünmez olur; saldırınca, vurulunca ya da savaştayken görünür |
| Karakterler | On karakter, her birinin kendi saldırısı. Derin Kâhin ile Araf'ın da kendi çizimleri var |
| Dövüş | Can, stamina, hafif ve ağır saldırı, atılarak saldırı, saldırıyı iptal, blok, savuşturma, dash. Şimdilik bir deneme rakibine karşı |
| Yetenek ağacı | P ile açılan ortak pasif ağaç: her karakter başka yerden başlar, 10 puandan sonra komşu karaktere geçilir. STR, DEX, INT. Ekip onayı bekliyor; puan şimdilik deneme düğmesinden |
| Online | En çok 4 kişilik oda, deneme kampında başlar, PvP düğmesi. Base, depo, kaynaklar, maden, ağaçlar ve ganimet ortaktır; oda başına bir base vardır. Ekip onayı bekliyor |
| Menü | Yükleme ekranı, ana menü, karakter seçme, ayarlar, tuş listesi, Esc menüsü |
| Yetenekler | Her karaktere seviyeyle açılan bir pasif, üç yetenek ve ulti; mana harcar. En yüksek seviye olan 15'te bir yetenek iki halden birine dönüşür. Ekip onayı bekliyor; seviye şimdilik deneme düğmesinden |
| Base | Oyuncu seçtiği yere **bir kez** ana bina kurar: 4 seviye, depo, tezgâh, sur, kapı ve koruyucu boss. Yıkılınca yeri zindan olur. Altın yatağına maden binası kurulur, çıkan altın içinde birikir ve gidip alınır. Taşıma bandı, okçu kulesi, mancınık ve atölyeler haritadan kalktı. Kaan'ın onayı bekliyor |
| Maç döngüsü | Ana menü > **Oyna**: lobi, sandık, maç, canlı çıkış ya da ölüm, sonuç ekranı. Yalnız tek kişilikte. Eski test hâli **Deneme modu** |
| Ana bina çizimleri | 8 karakter için 4'er seviye. Şimdilik yalnız sergide (B tuşu); köydeki bina yer tutucudur |
| Henüz yok | Haritada dolaşan yaratıkların (Dikenli dışında) canı ve oyuncuya hasarı, bölgelerin hasar ve dirençleri, mağaraların içi, çekirdekle çıkış, takımlar, online'da maç döngüsü |

## Son değişiklikler (2 Ocak 2027)

En yenisi üstte. Tek tek commit'ler [iş günlüğünde](../../blob/is-gunlugu/GUNLUK.md).

- **Yeni karakter, Ölüm Şövalyesi (F11):** kemik kıymıkları saplar, kıymıklı hedeften can çeker, kemikleri ayrılıp süzülür, kafes kurar.
  Görünüşü temsili. Oda sürümü **13** oldu, eski sürümle aynı odaya girilmez. Ayrıntı `Docs/Beceri.md`.
- **Yeni birleşik sürüm (`b3-birlesik`):** maç döngüsü, yeni base, 23 kamp, boss'lar, bölge zorluğu ve ganimet tek sürümde. Oda sürümü **11** oldu, eski sürümle aynı odaya girilmez.
- **Base odada çalışıyor:** base, depo, tezgâh, sur, kaynaklar, ağaçlar ve yerdeki eşyalar ortaktır. PvP açılınca base yalnız kuranındır. Ayrıntı `Docs/Online.md`.
- **Maden binası:** altın yatağının yanında 20 odun ve 10 taşla kurulur, çıkan altın içinde birikir, F ile alınır. Conveyor kalktı.
- **Araf'ın düz vuruşu** terazinin o an dolu olan tarafını doldurur.
- **Herkesin işi yeniden tek sürümde:** yeni envanter, eşya modları ve iksirler; altın, köy binaları ve silah resimleri; yeni çizilen Kâhin ve Araf.
  Oda sürümü **10** oldu, eski sürümle aynı odaya girilmez.
- **İki yeni karakter:** Derin Kâhin (F9) yeteneklerini canıyla öder; kol, sürü ve girdap çağırır. Araf (F10) terazisini doldurunca şeytana ya da
  meleğe dönüşür. Bedenleri, yetenek efektleri, simgeleri ve portreleri çizildi; şeytan ve melek bedeni 24 saniye sürer. Odadaki herkeste aynı sürüm olmalı. Ayrıntı `Docs/Beceri.md`.
- **Eşya modları** beyaz Normal, mavi Magic, sarı Rare ve turuncu Unique renkleriyle ayrılır. Modları görmek için fareyi eşyanın üzerinde tut. [Nadirlik kuralları](Docs/Esya.md#nadirlik).
- **Envanter** sağda I ile açılır. Eşyaları 12 × 5 çantada taşı, sürükleyerek veya çift tıklayarak takıp çıkar. 5 ve 6 ile can ve mana iksirlerini kullan. Her yudum %20 harcar, 5 saniyede etki eder. Yaratık öldürdükçe ikisi de dolar. Ayrıntılar [eşya belgesinde](Docs/Esya.md).
- **Üç karakter güçlendi (1 Ocak 2027):** Simyacının düz vuruşu, 1. yeteneği ve ultisi üst üste biriken zehir bırakır (x3'e kadar).
  Usta yere taret kurar; çekiciyle vurunca taret kayıp kızar, örsü onu onarır ve çoğaltır. Davulcunun 1 ve 2'si sen durdurana kadar
  her saniye çalar, canı ve gücü dostlara da gider. Odadaki herkeste aynı sürüm olmalı. Ayrıntı `Docs/Beceri.md`.
- **Altın değişti (1 Ocak 2027):** beklemekle artmaz. Haritadaki noktalardan F ile toplanır, 69 sınırlı madenden conveyor ile çekilir,
  yaratık, boss ve sandıktan düşer. Ölen, üstündeki altının hepsini düşürür; ana binaya F ile bırakılan güvendedir. Ekip denemesi bekliyor.
  Odadaki herkeste aynı sürüm olmalı.
- **Köy binaları geldi:** oduncu kampı, taş ocağı ve depo kaynak toplar; sur, kapı, okçu kulesi ve mancınık korur; silah ve zırh
  atölyesi güçlendirir. Odun ve taş kurar, altın yükseltir. Baskına gelen sürü binaları kırar. Yataklar sınırlıdır. Ekip denemesi bekliyor.
- **Silahların resmi var:** 61 silah, olta ve fener çantada, elde, yapım listesinde ve G panelinde kendi resmiyle görünür. Uçan, yere düşen ve dikilen silahlar haritada da çizimiyle durur.
- **50 yeni silah, 24 silah türü:** her türün kendi kuralı var. Şimdilik yalnız G panelinden alınıp denenir, beğenilmeyen çıkarılacak.
  Ayrıntı `Docs/Esya.md`. Odadaki herkeste aynı sürüm olmalı.
- **Atılarak saldırı Boşluk + sol tık oldu;** dash'in ardından basılan sol tık hızlı ve hafif vurur. Shift yalnız koşu.
- **Kamp:** N ile kapısının önüne gidilir, F ile açılınca savaş başlar. Dört dalga yaratık, sonra boss gelir; düşürdüğü anahtar arkadaki
  sandığı açar. Boss'un vuracağı yer kızıl alanla görünür, çıkarak ya da dash atarak kurtulunur. Kapının önünde oyuncular dövüşebilir.
- **Tecrübe:** yaratıklar yere sarı ışık topu bırakır, üstünden geçince alınır. En yüksek seviye 50'den 15'e indi.
- **Deneme alanındaki yaratıklar** düğmeyle saldırmaya başlar. Odadaki herkeste aynı sürüm olmalı.
- **İsabet, ağaç ve seviye canı:** düz giden oklar ve Zehirli Bıçak daha kolay isabet eder. Büyük ağaç node'ları artık can götürmez.
  Her seviye en çok cana 10, en çok manaya 5 ekler.
- **Yetenek dengesi:** zehir oyunculara saniyede bir ve daha zayıf işler, üst üste binen bulutlar birikmez. Kasırga'da yürüme yavaşladı.
  Koruyucunun ultisi Meydan Okuma (çevresindekileri üstüne çeker), Simyacının 2. yeteneği Uyku Gazı, Ustanınki Çark Tuzağı oldu.
  Can ve mana iksirleri artık eşya olarak taşınır. Odadaki herkeste aynı sürüm olmalı.
- **Online denemesi:** ana menüde "Arkadaşınla oyna". En çok 4 kişi aynı kampta oynar, sağ üstteki düğme PvP'yi açıp kapatır. Oda
  internette bir kodla ya da aynı ağda adresle kurulur. Ayrıntı `Docs/Online.md`. Ekip onayı bekliyor.
- **Silahlar, aletler ve çanta** geldi (artık I). Kınlı Kılıç, Dönen Balta, Olta ve Fener; ana binanın yanında odun ve taşla yapılır. Silahlar
  online'da da çalışır, G ile denenir. Eli boş olan yine karakterinin kendi saldırısıyla vurur. Ayrıntı `Docs/Esya.md`.
- **Kaynaklar değişti:** lif, kil ve şifalı ot kalktı.
- **Savaşçı eline takılanı tutuyor:** küçük silah tek elde, büyükler çift elde, Büyük Kılıç yerde sürüklenir. Öteki yedi karakter sırada.
- **Eşya yere bırakılır ve alınır:** envanterde eşyayı panelin dışına sürükle ya da seçip **Yere bırak**, F ile al. Odada ilk alan alır.
- **Koşu düzeldi:** test modundaki aşırı hız kalktı, savaşta koşulmaz.
- **Açılış filmi** geldi: kâğıttan bir orman ayağa kalkar, kâğıt güneş dağların ardından doğar, ufuk öteki yaratıkların kaleleriyle dolar, Koca Boynuz kalesinin önünde kükrer, kamera tepedeki sekiz karaktere çekilir.
  Oyuna her girişte oynar, herhangi bir tuş geçer; oyundan ana menüye dönünce oynamaz. Son görüntüsü ana menünün arkasında hareketli durur. Müziği geçici.
- **Ana menü, ayarlar ve yükleme ekranı** geldi. Oyun artık menüyle açılır; Esc oyunun içinde menüyü açar. Karakter menüden seçilir ve
  hatırlanır. Ses, görüntü ve yazı boyu ayarlanır. Oyunun adı seçilmediği için menüde "Adsız Oyun" yazar.
- **Deneme kampı:** base'in yakınında bir boss ve beş yaratık durur. N götürür, R yeniler; hasar sayıları ve saniyedeki hasar görünür.
- **Yetenekler ayrıştı:** her karakterin izi ve efekti kendine özgü. Suikastçının ultisi artık Gölge İnfazı, Duman onu görünmez yapar;
  Koruyucu yeri yarar. Yetenek adları ve sayıları `Docs/Beceri.md` dosyasında.
- **Yetenek ağacı büyüdü ve yeniden çizildi:** 784 node, 32 resimli büyük node, ortada karakterin portresi. Başka karakterin
  dalından alınan her şey işe yarar: zehir alan Suikastçı'nın her vuruşu zehirler.

- **Yetenekler ile yeni harita birleşti.** Yetenekler yaratıklara da hasar verir. Saldıran yetenek çalıdakini görünür yapar,
  iyileştiren yapmaz. Ağaçtaki hasar ve kaçınma mesafesi güçlendirmeleri yaratıklarda ve yeni dash'te de geçerlidir.
- **Harita büyüdü:** dört element bölgesi, karışımları ve iki özel yer; yeni yapılar, kamplar, mağara kapıları. Bölgeler
  şimdilik yalnız görüntü ve havadır.
- **Ağaç kesme** eklendi (F basılı).
- **Yaratıklar** canlandı: Boynuzlular, Kayıplar, Taşkanlar. Y tuşuyla hepsi yan yana görülür.
- **Hareket değişti:** zıplama, takla ve eğilme kalktı, Boşluk dash oldu. Boşluk ile sol tığa birlikte basınca karakter
  atılarak vurur. Çalıya giren kendiliğinden eğilir ve görünmez olur.
- **Karakter yetenekleri** eklendi: 1-3 yetenek, 4 ulti, mana çubuğu ve ekranın altında yetenek çubuğu. Karakter seçimi F1-F8 oldu. Savaş dışında can ve mana yavaşça dolar. Her yeteneğin kendi hareket kareleri, efekti ve simgesi var. Mana harcaması açık. Ayrıntı `Docs/Beceri.md`.
- **Pasif yetenek ağacı** eklendi (P): büyük ve bedelli node'lar, serbest geri alma. Ayrıntı `Docs/Yetenek.md`.
- **Saldıran yerinde durur.** Vururken ya da ağır saldırıyı basılı tutarken WASD karakteri kaydırmaz.
- **Ana bina çizimleri** eklendi: 32 bina, haritada B tuşuyla gezilir.
- **Dövüş ile köy birleşti.** Tek dünya saati var. İnşa aracı seçiliyken sol tık inşa eder, sağ tık aracı bırakır; araç
  yokken sol tık saldırı, sağ tık bloktur.
- **Dövüş** geldi (Rauniee): stamina, blok, savuşturma, ağır saldırı, uzak saldırıların hasarı, deneme rakibi.
- **Köy ana haritaya taşındı.** Ayrı kasaba haritası yok; ana binanın yerini oyuncu seçer.
- **Objeler hep ön yüzünü gösterir** (Don't Starve gibi), harita dönse de. Bantlar yere yatıktır.
- **Ritim silindi.** Maden ve bant artık sabit dünya saatiyle işler: bant saniyede 4 hücre, maden 2 saniyede 1 cevher.
- **Açık harita ve sekiz karakter** eklendi.

## Oyunu açmak

1. Unity Hub'dan **6000.7.1f1** sürümünü kurun.
2. Repoyu indirip güncel dala geçin:
   ```
   git clone https://github.com/KaanKahramanGit/ritim-oyunu.git
   cd ritim-oyunu
   git switch b3-birlesik
   ```
3. Klasörü Unity Hub'da **Add project from disk** ile açın. İlk açılış birkaç dakika sürebilir.
4. Menüden **Ritim Oyunu > Harita sahnesini aç** deyip Play'e basın. Oyun budur; ana menüden **Oyna** (maç) ya da **Deneme modu**.

`Assets/RitimOyunu/Scenes/Kasaba.unity` yalnız maden ve bant kurallarını denemek içindir.

| Tuş | İş |
| --- | --- |
| WASD, Shift | yürü, koş |
| Sol tık (basılı tut) | saldırı (ağır saldırı) |
| Sağ tık | blok; saldırı hazırlığında iptal |
| Boşluk | dash |
| I, X, L | envanter ve yapım, öteki eldeki silah, fener |
| 5, 6 | can ve mana iksirleri |
| Tab | bilgi paneli |
| Boşluk + sol tık | atılarak saldırı; dash'in ardından hızlı vuruş |
| G | silah deneme paneli |
| Sağ alttaki menü | ana bina, sur, kapı, yık, yükselt |
| F | yerdeki eşyayı al, kaynak topla, çıkış yap; ağacın yanında basılı tutunca kes |
| M, T | büyük harita ve ışınlanma, farenin olduğu yere ışınlan (test) |
| B, Y | ana bina sergisi, yaratık sergisi; tekrar basınca base'e dön |
| Q, E, tekerlek | kamerayı döndür, yakınlaş |
| P | yetenek ağacı |
| 1, 2, 3, 4 | yetenekler; 4 ulti |
| N, R | deneme kampına git, kampı yenile |
| Esc | geri, menü |
| F1-F11 | karakter seç (deneme) |

## Belgeler

| Dosya | İçinde ne var |
| --- | --- |
| `Docs/Harita.md` | Harita, karakter ve köyün kuralları; Kaan'ın kararları |
| `Docs/Dovus.md` | Dövüşte olanlar, konuşulup eklenmeyenler, açık sorular |
| `Docs/Esya.md` | Silahlar, aletler, çanta, yapım; sıradaki eşyalar |
| `Docs/Beceri.md` | Karakter yetenekleri, seviye, mana, ustalık |
| `Docs/Yetenek.md` | Pasif yetenek ağacı: kurallar, sayılar, açık sorular |
| `TASARIM_TASLAK.md` | Oyunun bütün tasarımı (taslak) |
| `CLAUDE.md` | Projede çalışan Claude oturumlarının kuralları |

## Çalışma düzeni

- Her iş kendi dalında yapılır, güncel daldan açılır.
- `main` yalnızca ekibin onayladığı işi içerir. Bağımsız test ve ekip onayı olmadan birleştirilmez.
- **Commit mesajı:** ilk satır neyin değiştiğini oyuncunun anlayacağı dille söyler ("Maden artık yaratığın üstüne
  konmuyor"). Gerekirse altına neden ve bilinmesi gerekenler yazılır. "update", "fix" gibi mesaj yazılmaz.
- Oyunda görünen bir şeyi değiştiren her push, yukarıdaki "Son değişiklikler" bölümünü de günceller.
- Unity projesine aynı anda tek kişi ya da tek sohbet yazar.

**[İş günlüğü](../../blob/is-gunlugu/GUNLUK.md)** her push'tan sonra kendiliğinden yazılır: kim, ne zaman, oyunun hangi
bölümünü değiştirdi. Bunu yapan betik: `Tools/IsGunlugu`.

## Klasörler

| Klasör | İçinde ne var |
| --- | --- |
| `Assets/RitimOyunu/Harita` | Açık harita, karakterler; dövüşün ve köyün haritaya bağlandığı yer |
| `Assets/RitimOyunu/Game/Combat` | Dövüş kuralları ve testleri |
| `Assets/RitimOyunu/Game/Skill` | Pasif yetenek ağacı kuralları ve testleri |
| `Assets/RitimOyunu/Game/Yaratik` | Yaratıkların davranış kuralları ve testleri |
| `Assets/RitimOyunu/Game/Online` | Aynı odada oynama: paketler, hat ve testleri |
| `Assets/RitimOyunu/Game/Agac` | Ağaç kesme kuralları ve testleri |
| `Assets/RitimOyunu/Game/Koy` | Köy: yer seçimi, ana bina, çizimler ve testleri |
| `Assets/RitimOyunu/Game/Town` | Maden, bant ve altın kuralları, testleri |
| `Assets/RitimOyunu/Game/Sim` | Ortak: dünya saati, hücre doluluğu, yürüyüş |
| `Assets/RitimOyunu/Ayarlar` | Dövüş, yetenek ve yaratık sayıları, görüntü ayarları |
| `Assets/RitimOyunu/Araclar` | Unity editöründe komut çalıştıran yardımcılar |
| `Tools/TestKosucu` | Testleri Unity'siz çalıştırır |
| `Tools/Harita` | Haritayı üreten ve çizimleri paketleyen betikler |
| `Tools/Sinematik` | Açılış filmini ve menü döngüsünü çeken sahne |
| `Tools/IsGunlugu` | İş günlüğü betiği |

## Testler (Unity gerekmez, .NET 8 yeter)

```
dotnet run --project Tools/TestKosucu -c Release
```
