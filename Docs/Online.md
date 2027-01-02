# Online

Kullanıcı isteğiyle 31 Aralık 2026'da eklendi; **ekip onayı bekliyor**. Tasarımda önce tek kişilik bitecekti
(`TASARIM_TASLAK.md`, bölüm 9), bu sıra böylece öne alındı.

## Nasıl oynanır?

Ana menü > **Arkadaşınla oyna**. En çok 4 kişi. Herkes kampın kapısının önünde, seçtiği karakterle ve 1. seviyeden başlar.

| Yol | Ne lazım |
| --- | --- |
| İnternette oda kur | Bir kod çıkar, arkadaşın kodu yazıp katılır. Modem ayarı istemez. Proje Unity Cloud'daki `ritim-oyunu` projesine bağlıdır (`suttonur` organizasyonu); bağ `ProjectSettings.asset` içindedir, ekip ayrıca bir şey yapmaz |
| Aynı ağda oda kur | Kod yerine odayı kuranın adresi yazılır. Windows güvenlik duvarı sorarsa izin verilir. UDP 7787 |

- **PvP düğmesi** küçük haritanın solundadır, kapalı başlar, odadaki herkes açıp kapatabilir. Kapalıyken oyuncular birbirine zarar
  veremez, vuruşlar dostun içinden geçer. Yaratıklara herkes vurur. **Kampın ve boss halkasının içinde PvP hep açıktır**, düğme kapalıyken de.
- Kamplar ortaktır: kapı, dalgalar, boss, anahtar, sandık ve tecrübe topları herkeste aynıdır. Boss'lar da ortaktır.
  Misafire en yakın kampının bütün hâli, ötekilerin yalnız bitip bitmediği gider (`CampState`).
- Boss'tan ve kamp sandığından düşen eşya ortaktır: herkes görür, ilk alan alır. Misafir `RoomAction.TakeDrop` ile ister, kimin aldığını oda
  sahibi söyler (`NoteKind.Loot`); eşya alanın kendi çantasına girer. Yenilen boss'lar ve yerdekiler her durumla gider (sürüm 10).
- Tecrübe topunu, altını ve anahtarı üstünden geçen alır.
- Deneme alanının ailesi, yenilenmesi (R) ve yaratıkların saldırı düğmesi de ortaktır.
- Ölen 3 saniye sonra kampın kapısının önünde kalkar.
- Odayı kuran çıkarsa oda kapanır.
- Herkesin oyun sürümü ve yetenek ayarları aynı olmalıdır; değilse oyun söyler.

## Ne paylaşılıyor, ne paylaşılmıyor?

| Paylaşılıyor | Henüz değil |
| --- | --- |
| Oyuncuların yeri, hareketi, karakteri, seviyesi, tecrübesi | Maç döngüsü (lobi, sandık, sonuç ekranı): yalnız tek kişilikte |
| Saldırı, blok, dash, yetenekler, can, stamina, etkiler, iksir tüketimi ve dolumu | Çanta: herkesinki kendi bilgisayarında durur |
| Eldeki silahlar, kın, karşılık, uçan balta, mermiler, yağ, dikilen silahlar, zincir, aşırma, yanan fener ([Esya.md](Esya.md)) | Savaş sisi, "hep gündüz" gibi görünüş ayarları: herkesin kendisinindir |
| Bütün haritadaki yaratıklar, saldırıları, kamp, hasar sayıları | Başkasının bir ağaca vurduğu vuruşlar: devrilince görünür |
| Ustanın taretleri (kurar, ateş eder, hasar yer: karar oda sahibinde), davulcunun dostlara verdiği can, yaratıklardaki zehir sayısı | |
| Saat ve gün | |
| **Base:** ana bina, seviye, sur, kapı, depo, tezgâh, koruyucu boss ve yardımcıları, yıkılınca zindan ve sandığı | |
| **Kaynaklar:** toplama noktaları, altın yatakları, maden binaları, kesilen ağaçlar, yerdeki yığınlar | |
| **Ganimet:** yaratıktan düşen ve yere bırakılan her şey; herkes görür, ilk alan alır | |
| Çıkış: çıkan kaynağını kurtarır, kapıda yeniden başlar, oda sürer | |

## Base ve dünya odada · protokol 11

- **Bir odada bir base vardır**, kuran kişi sahibidir. PvP kapalıyken herkes takımdır: depo, tezgâh, sur ve maden ortaktır. PvP açılınca base
  yalnız sahibinindir; koruyucusu ötekilere saldırır, kapı onlara kapanır, sur ve ana bina vurulabilir. Takımlar ve takım başına base **AÇIK**.
- Sahibi odadan çıkarsa base kalır ve odayı kurana geçer. Geri dönen eski sahip de geri alamaz (**ÖNERİ**).
- Oyuncu sayısı yükseltme bedelini ve depo gözünü büyütür (`BaseSettings`).
- Misafir isteğini yollar (`RoomAction.FoundBase`, `BuildWall`, `Gather`, `TakeMine`...), oda sahibi uzaklığı ve bedeli denetler, sonucu
  `RoomNote` ile bildirir. Bedele çantasından kattığını önce uzatır (`Offer`), harcanmayan geri gelir.
- Ortak dünya ayrı bir pakettir (`WorldState`, `PacketKind.World`): yalnız değişince, en çok saniyede 10 kez yazılır, alındığı girdi paketinde
  bildirilene kadar yinelenir. Değişmeyen hiçbir şey taşımaz: dokunulmamış yatak, dolu nokta, ayakta ağaç yazılmaz. Sonradan giren de bununla öğrenir.
- Koruyucular durum paketinde 1000000'dan başlayan numarayla gider, çünkü yaratık listesindeki yerleri her bilgisayarda farklıdır.
- Odaya girince kaynak çantan boşalır, ağaçlar ve kaynaklar yenilenir; herkes aynı dünyayla başlar.

## Nasıl çalışır?

- **Kararı odayı kuranın bilgisayarı verir.** Bütün kurallar onda işler. Misafir girdilerini tik numarasıyla yollar.
- **Misafir kendi karakterini beklemez.** Aynı kuralları kendi dövüşçüsü için hemen işletir. Saniyede 30 kez gelen durumla
  karşılaştırılır; gelen durumun üstüne, oda sahibinin henüz görmediği tikler yeniden oynanır (`CombatSim.Restore`, `Replay`).
- **Ötekiler 5 tik geriden** gösterilir ki geciken paket görüntüyü tekletmesin.
- **Kayıp paket beklenmez.** Her paket, karşının henüz aldığını bildirmediği her şeyi yeniden taşır: girdiler ve olaylar kaybolmaz.
- Her bilgisayarda kendi oyuncusu 0 numaradır; numaralar paket gelince çevrilir (`Snapshot.MakeLocal`).

| Yer | İş |
| --- | --- |
| `Game/Online/Sim` | paketlerin biçimi, girdi sırası, görüntü tamponu; saf C#, testli |
| `Game/Online/Unity` | hat (Unity Transport) ve kodla girilen oda |
| `Game/Combat/Sim/CombatSimOnline.cs` | odaya giriş çıkış, durumu alıp koyma, misafir tarafı |
| `Game/Yaratik/Sim/CreatureSim.Online.cs` | yaratıkların görünen durumu |
| `Harita/Kod/HaritaOnline.cs`, `HaritaOda.cs`, `HaritaOdaBase.cs` | haritaya bağlandığı yer, menü sayfası ve PvP düğmesi |

Unity Netcode kullanılmadı: kurallar zaten tikte ve Unity'den bağımsız işliyor, kendi durumunu geri alıp yeniden oynatmak için
yalnız paket taşıyan bir hat yetti.

## Bilinen sınırlar

- **Sürüm 8** (Kâhin ve Araf ile yenilenen Simyacı, Usta, Davulcu aynı oyunda): dövüşçünün durumuna beden (insan, şeytan, melek), terazi ve kalkan eklendi; odadaki herkeste aynı sürüm olmalı. Çağrılan kol, sürü ve girdap ayrı
  paketle gitmez: her bilgisayar yetenek çıkınca kendi kopyasını yürütür, hasarı oda sahibi verir. Sürünün yeri iki ekranda biraz farklı olabilir. İki bilgisayarla denenmedi.
- **Sürüm 10** (2 Ocak 2027): 8 ile 9 birleşti; dövüşçünün durumunda hem beden, terazi ve kalkan hem de ekipman ve iksirler var. 7, 8 ve 9 bu sürümle aynı odaya giremez. İki bilgisayarla denenmedi.
- **Sürüm 11** (2 Ocak 2027): base, depo, kaynaklar, maden ve ağaçlar paylaşılır. Eski sürümlerle aynı odaya girilemez.
- **Sürüm 12** (2 Ocak 2027, Ölüm Şövalyesi): dövüşçünün durumuna bağlı olduğu hedefler ve ayaktaki kafesi, yaratığın durumuna onu alan oyuncunun kıymık sayısı eklendi; oyuncudaki
  kıymık süren bir etki olarak gider. Bağı ve kafesi yalnız oda sahibi yürütür (`BoneField`). Eski sürümlerle aynı odaya girilemez. İki bilgisayarla denenmedi.
- **Sürüm 14** (2 Ocak 2027): duruma, onu alan oyuncunun surlara ve binalara saplı kıymıkları eklendi (hedef numarası ve sayısı). Eski sürümlerle aynı odaya girilemez. İki bilgisayarla denenmedi.
- **Sürüm 13** (2 Ocak 2027): taretin durumuna, onu alan oyuncunun saplı kıymıkları eklendi. Surun hedef numarası artık hücresinden gelir, iki bilgisayarda aynıdır. Eski sürümlerle aynı odaya girilemez. İki bilgisayarla denenmedi.
- Çantadaki kaynağı ve eşyayı oda sahibi bilmez: misafirin "elimde var" dediğine güvenir.
- **Gecikme telafisi yok.** Darbe, oda sahibinin o andaki dünyasına göre ölçülür; misafir hareketli hedefi biraz ilerisinden vurur.
- **Son an blok** da oda sahibinin saatine göre ölçülür. Savunanın ekranına göre mi ölçülsün, hâlâ açık (`Dovus.md`, bölüm 5).
- Misafirin yerine güvenilir ve gizlenenin yeri rakibe de yollanır: hileye karşı koruma yok.
- Odayı kuranın gecikmesi yoktur, bu bir üstünlüktür. Ayrı sunucu bunu kaldırır.

## Deneme

Geliştirme derlemesi `-dene <klasör>` ile açılınca klasördeki `komut.txt` satırlarını çalıştırır (`HaritaDene.cs`); aynı bilgisayarda
birkaç oyuncu böyle denenir. `online kotu <gecikme ms> <oynama ms> <kayıp %>` kötü internet taklit eder, yalnız o tarafın gönderdiğine uygulanır.

2 Ocak 2027: protokol 11 aynı bilgisayarda iki oyunla denendi (60-100 ms gecikme, %8 kayıpla da): base'i misafirin ve oda sahibinin kurması, sur, kapı, tezgâh, depo,
maden, kazma, toplama, ağaç, ortak ganimet, sonradan katılma, çıkış ve base'in yıkılması. İki ayrı bilgisayarla ve internetten denenmedi.

## Ekipman ve iksirler · protokol 10

Çantayı oyuncu yönetir. Girdi kareleri iksir yuvalarını bitlerle, on ekipman yuvasını katalog numarası, nadirlik ve tohumla bildirir. Aynı pakette değişmeyen yuvalar grubu tekrar yazılmaz. Oda sahibi modları kendi kataloğundan hesaplar. Aşırma aynı eşya kodunu aktarır. Oda sahibi iki iksirin doluluğunu, kalan tikini ve tik başına miktarını yalnız sahibine gönderir. İçme komutuna oda sahibi karar verir. Tekrar oynatma, o tikteki ekipmanı kullanır. Yaratık ölümü doğrudan vuranın veya öldüren süreli etkiyi uygulayanın iki haznesini doldurur. Çantadaki sahiplik hâlâ yereldir. Odada aynı sürümle oynanır.
