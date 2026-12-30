# Adı henüz seçilmemiş oyun

Kasaba kurma ve extraction oyunu. Unity 6.7 LTS ile yapılıyor. Klasör, menü ve repo adlarındaki "Ritim Oyunu" eski
çalışma adıdır; ritim mekaniği 30 Aralık 2026'da oyundan kalktı, yeni ad sonra seçilecek.

**Şu anki aşama:** ilk denemeler. Oyun, sekiz karakterle gezilen açık haritada geçiyor; oyuncu istediği yere bir kez
ana bina kurup çevresinde maden ve bantla köyünü işletiyor (geçici çizimlerle). Can, stamina, blok ve savuşturmalı
dövüş var; şimdilik bir deneme rakibine karşı oynanıyor. Yaratıkların canı ve extraction kuralları henüz yok.

## Oyunu açmak

1. Unity Hub'dan **6000.7.1f1** sürümünü kurun.
2. Repoyu indirin ve denenecek dala geçin. Onay bekleyen iş `main`'de değil, kendi dalındadır:
   ```
   git clone https://github.com/KaanKahramanGit/ritim-oyunu.git
   cd ritim-oyunu
   git switch b1-birlesik
   ```
3. Klasörü Unity Hub'da **Add project from disk** ile açın. İlk açılış birkaç dakika sürebilir.
4. Bir sahne açıp Play'e basın:
   - Kasaba (yalnız kural denemesi): `Assets/RitimOyunu/Scenes/Kasaba.unity`. WASD ya da ok tuşlarıyla yürünür; alttaki menüden bina seçilip
     fareyle konur. Bant sürüklenerek döşenir, tık ya da tekerlekle çevrilir.
   - Harita ve köy: menüden **Ritim Oyunu > Harita sahnesini aç**. Ayrıntılar: [Docs/Harita.md](Docs/Harita.md)

## Çalışma düzeni

- `main` yalnızca ekibin onayladığı işi içerir.
- Her görev kendi dalında yapılır, örneğin `k8-koy` ya da `y3-dovus`.
- Bağımsız test raporu ve ekip onayı olmadan dal birleştirilmez.

## Kim ne yaptı?

**[İş günlüğü](../../blob/is-gunlugu/GUNLUK.md)** her push'tan sonra kendiliğinden yazılır: kim, ne zaman, oyunun
hangi bölümünü değiştirdi. Commit'leri sıraya koymanız ya da özel bir biçimde yazmanız gerekmez. Mesaj belirsizse
("update", "fix" gibi) günlük, değişen dosyalara bakarak hangi bölümlere dokunulduğunu yazar.

Kimsenin commit'i değiştirilmez. Bunu yapan betik: `Tools/IsGunlugu`.

## Klasörler

| Klasör | İçinde ne var |
| --- | --- |
| `Assets/RitimOyunu/Game/Sim` | Ortak kurallar: dünya saati, hücre doluluğu, yürüyüş (Unity'ye bağlı değil) |
| `Assets/RitimOyunu/Game/Town` | Kasaba: `Sim` kurallar, `Unity` girdi ve görüntü, `Tests` testler |
| `Docs/Dovus.md` | Dövüşte olanlar, konuşulup eklenmeyenler ve açık sorular; yeni sistemden önce okunur |
| `Assets/RitimOyunu/Game/Combat` | Dövüş: `Sim` kurallar, `Unity` ayar dosyası, `Tests` testler |
| `Assets/RitimOyunu/Game/Koy` | Köyün haritaya oturması: `Sim` yer seçimi, ana bina, cevher; `Unity` görüntü ve çizim klasörü; `Tests` testler |
| `Assets/RitimOyunu/Scenes` | Kasaba sahnesi ve malzemesi |
| `Assets/RitimOyunu/Harita` | Açık dünya haritası ve sekiz karakter |
| `Assets/RitimOyunu/Game/Tests` | Ortak kuralların otomatik testleri |
| `Assets/RitimOyunu/Araclar` | Unity editöründe komut çalıştıran yardımcılar |
| `Tools/TestKosucu` | Testleri Unity'siz çalıştırır |
| `Tools/Harita` | Karakter animasyonlarını dokuya çeviren betik, haritanın tarayıcı önizlemesi |
| `Tools/IsGunlugu` | İş günlüğünü yazar |

Oyun klasörleri görev dalındadır; onaylandıkça `main`'e gelir.

## Testler (Unity gerekmez, .NET 8 yeter)

Görev dalındayken:

```
dotnet run --project Tools/TestKosucu -c Release
```
