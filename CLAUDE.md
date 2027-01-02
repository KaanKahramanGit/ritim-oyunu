# Proje kuralları

Unity ile geliştirilen, gerçek zamanlı online PvPvE extraction oyunu. Ritim ve ızgara 30 Aralık 2026'da oyundan kalktı. Tasarım `TASARIM_TASLAK.md`, harita ve kararlar `Docs/Harita.md` dosyasında. Her oturumda önce bunları oku.

**Yeni bir sistem kurmadan önce `Docs/Dovus.md` dosyasını oku:** dövüşte neyin kodda olduğu, neyin konuşulup eklenmediği ve neyin hâlâ açık olduğu orada. Yeni sistem oradaki bir maddeyle çelişiyorsa kodlamadan önce sor; bir madde eklenince ya da değişince dosyayı aynı commit'te güncelle. Dövüşle ilgili konuşulan her fikri, kodlanmasa bile, sormadan oraya not et: eklenenler, eklenmeyenler ve süren tartışmalar.

Bizimle Türkçe konuş. Kod içindeki adlar İngilizce olsun.

## Çalışma biçimi
- Her seferinde tek kart yap (`TASARIM_TASLAK.md`, bölüm 9). Kartta olmayan özellik ekleme.
- KARAR etiketli bir kuralı sormadan değiştirme. AÇIK konularda varsayım yapma, sor.
- Kart bitince: derle, testleri çalıştır, konsolda hata olmadığını doğrula, ne test etmemiz gerektiğini 1-3 maddeyle yaz.
- Oyunun hissini sen ölçemezsin. "İyi hissettiriyor" deme, bizden oynamamızı iste.
- Yeni fikirleri koda değil, `TASARIM_TASLAK.md` dosyasına ÖNERİ olarak ekle ve bize haber ver.

## Mimari
- **Zaman:** Tek kaynak dünya saatidir (`Game/Sim/WorldClock`, saniyede 60 tik). Kurallar tikte ilerler; kare süresiyle oynanış hesaplanmaz. Müzik oynanışı yönetmez.
- **Girdi:** Tuşlar komuta çevrilir ve sıradaki tikte işlenir (`CombatCommand`).
- **Mantık ve görsel ayrı:** Oyun mantığı Unity'ye bağlı olmayan saf C# olsun (`Sim` klasörleri). `Update` yalnızca görseli yumuşatır.
- **Tik sırası:** yetenek ağacı komutları, oyuncu hareketi, rakip hareketi, köy (inşaat, maden, bant), dövüş kuralları (komutlar, iptaller, evreler ve dönüş, darbeler, stamina), sonra görünüş. Aynı tikteki darbeler birlikte uygulanır; oyuncu numarası kimseye üstünlük vermez.
- **Sayılar:** Hepsi ScriptableObject'te dursun, koda gömülmesin.
- **Online'a hazırlık:** Girdiler komut olsun ve tik numarası taşısın. Rastgelelik seed'den gelsin. Hiçbir sistem tek oyuncu varsaymasın, oyuncuya singleton ile erişme. Ağdan geçecek yeni bir durum eklenince `Docs/Online.md` ile paketler de güncellenir ve `OnlineRules.Version` artar.
- **Ağ yapısı (ekip onayı bekliyor):** kararı odayı kuranın bilgisayarı verir, misafir kendi karakterini önceden oynatır; paketler Unity Transport ile gider (`Docs/Online.md`). Ayrı sunucu hâlâ bir öneridir.
- Çok sayıda üretilen nesneler için havuz kullan.

## Klasörler
```
Assets/RitimOyunu/
  Game/Sim/     dünya saati, hücre doluluğu, yürüyüş (ortak)
  Game/Combat/  dövüş kuralları, ayarları ve testleri (Rol 1)
  Game/Skill/   pasif yetenek ağacı: kurallar, ayarlar, testler; haritaya bağlandığı yer Kod/HaritaYetenek.cs
  Game/Yaratik/ yaratıkların davranışı: kurallar, ayarlar, testler; haritaya bağlandığı yer Kod/HaritaYaratik.cs
  Game/Agac/    ağaç kesme: kurallar, ayarlar, testler; haritaya bağlandığı yer Kod/HaritaAgac.cs
  Game/Online/  aynı odada oynama: paketler, tamponlar, testler, hat; haritaya bağlandığı yer Kod/HaritaOnline.cs
  Game/Esya/    eşyalar, çanta, yapım, olta: kurallar, ayarlar, testler; haritaya bağlandığı yer Kod/HaritaEsya.cs
  Game/Ganimet/ bölge zorluğu ve yaratıktan düşenler: kurallar, ayarlar, testler; haritaya bağlandığı yer Kod/HaritaGanimet.cs
  Game/Town/    kasaba: maden, bant, ekonomi (Rol 2)
  Game/Koy/     köyün haritaya oturması: yer seçimi, ana bina, çizimler (Rol 2); haritaya bağlandığı yer Kod/HaritaKoy.cs
  Harita/       açık harita ve sekiz karakter; dövüşün haritaya bağlandığı yer Kod/HaritaDovus.cs
  Ayarlar/      sayıların durduğu ayar dosyaları
```
Mantık kodunun EditMode testleri olsun. Herkes kendi test sahnesinde çalışır.

## Git
- `main` dalına doğrudan commit atma. Her kart için ayrı dal aç.
- Her `.meta` dosyasını ait olduğu dosyayla birlikte commit et. `Library/`, `Temp/`, `obj/`, `Logs/` ve `Build/` commit edilmez.
- Sormadan push yapma, geçmişi yeniden yazma, dosya veya dal silme.
