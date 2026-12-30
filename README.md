# Ritim oyunu (çalışma adı)

Ritim dövüşü, kasaba kurma ve extraction oyunu. Unity 6.7 LTS ile yapılıyor.

**Şu anki aşama:** ilk denemeler. Üç deneme var: müziğin vuruşunu tutan saat, ritme bağlı hareket ve düşmansız kasaba.
Dövüş ve extraction henüz yok.

## Oyunu açmak

1. Unity Hub'dan **6000.7.1f1** sürümünü kurun.
2. Repoyu indirin ve denenecek dala geçin. Onay bekleyen iş `main`'de değil, kendi dalındadır:
   ```
   git clone https://github.com/KaanKahramanGit/ritim-oyunu.git
   cd ritim-oyunu
   git switch k4-hareket
   ```
3. Klasörü Unity Hub'da **Add project from disk** ile açın. İlk açılış birkaç dakika sürebilir.
4. `Assets/RitimOyunu/Scenes` içinden bir sahne açıp Play'e basın:
   - `VurusSaati`: metronom, basış testi, gecikme ayarı ve kayma testi
   - `Hareket`: ızgarada ritme bağlı hareket (WASD ya da ok tuşları)
   - `Kasaba`: fareyle inşa, maden ve bant. Sahne ilk kez menüden kurulur: **Ritim Oyunu > Kasaba sahnesini oluştur**
   - Harita: dalı `h1-harita`, menüden **Ritim Oyunu > Harita sahnesini aç**. Ayrıntılar: [Docs/Harita.md](Docs/Harita.md)

## Çalışma düzeni

- `main` yalnızca ekibin onayladığı işi içerir.
- Her görev kendi dalında yapılır, örneğin `k4-hareket`.
- Bağımsız test raporu ve ekip onayı olmadan dal birleştirilmez.

## Kim ne yaptı?

**[İş günlüğü](../../blob/is-gunlugu/GUNLUK.md)** her push'tan sonra kendiliğinden yazılır: kim, ne zaman, oyunun
hangi bölümünü değiştirdi. Commit'leri sıraya koymanız ya da özel bir biçimde yazmanız gerekmez. Mesaj belirsizse
("update", "fix" gibi) günlük, değişen dosyalara bakarak hangi bölümlere dokunulduğunu yazar.

Kimsenin commit'i değiştirilmez. Bunu yapan betik: `Tools/IsGunlugu`.

## Klasörler

| Klasör | İçinde ne var |
| --- | --- |
| `Assets/RitimOyunu/Sim` | Vuruş, tempo ve gecikme kuralları (Unity'ye bağlı değil) |
| `Assets/RitimOyunu/Unity` | Metronom ve vuruş saati deneme ekranı |
| `Assets/RitimOyunu/Game/Sim` | Izgara hareketinin kuralları (Unity'ye bağlı değil) |
| `Assets/RitimOyunu/Game/Unity` | Tuşlar ve hareket deneme ekranı |
| `Assets/RitimOyunu/Game/Town` | Kasaba: `Sim` kurallar, `Unity` fare ve görüntü, `Tests` testler |
| `Assets/RitimOyunu/Harita` | Açık dünya haritası ve sekiz karakter |
| `Assets/RitimOyunu/Tests`, `Game/Tests` | Otomatik testler |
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
