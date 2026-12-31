# Pasif yetenek ağacı

**Durum:** kodda var (`s1-skill-tree` dalı), testleri geçiyor. **Ekip onayı bekliyor:** Rol 1'in "ayrı yetenek ağacı yok" ve
"class güç değil çeşitlilik verir" istekleriyle konuşulmalı. Ağaç yalnız **pasif** güçlendirme verir; aktif yetenekler
seviyeyle gelir ([Beceri.md](Beceri.md)), ağaç onları da güçlendirir. Bütün sayılar başlangıç değeridir.

## Kurallar

- Ağaç **P** ile açılır. Dünya durmaz; karakter ağaç açıkken yürümez ve saldırmaz.
- Tek ortak ağaç, sekiz dilim. Ortada seçili karakter durur; her karakter kendi diliminden başlar.
- Sıra (tepeden saat yönünde): Koruyucu, Savaşçı, Suikastçı, Avcı, Simyacı, Büyücü, Savaş davulcusu, Usta. Sonuncu ilkine komşudur.
- Komşu dilime geçit **10. puandadır**, 11. puan komşunun dalına girer. Başka bir karakterin başlangıcından geçilmez.
- Her karakterin puanı ve ağacı ayrıdır; karakter değişince kaybolmaz.
- Geri alma bedava ve her zaman serbesttir. Tek node, başka alınanları koparmıyorsa geri alınır; "Hepsini geri al" her şeyi açar.
- Can ve staminanın **doluluk oranı** korunur: node alıp vererek can dolmaz.

| Node | Verdiği |
| --- | --- |
| Küçük | tek özellikten az (örneğin +%2 saldırı hızı, +3 can, +3 STR) |
| Orta | adı vardır; bir özellikten çok, bir özellikten az |
| Büyük (24 tane) | çok verir, **bedeli vardır**. Başlangıçtan en az 13 puan uzakta. Örnek: Cam Hançer +%40 yakın dövüş, +%40 bitirici, -35 can |

## STR, DEX, INT

Eşya gereksinimleri bunlara bakacak. Toplam başlangıç hep 30'dur.

| Karakter | STR | DEX | INT |
| --- | --- | --- | --- |
| Koruyucu | 20 | 5 | 5 |
| Savaşçı | 15 | 10 | 5 |
| Suikastçı | 5 | 20 | 5 |
| Avcı | 7 | 18 | 5 |
| Simyacı | 5 | 12 | 13 |
| Büyücü | 5 | 5 | 20 |
| Savaş davulcusu | 10 | 5 | 15 |
| Usta | 14 | 5 | 11 |

Kendiliğinden verdikleri azdır: 1 STR = 0,2 can, 1 INT = 1 mana, 1 DEX = %0,1 saldırı hızı.

## Ne çalışıyor?

| Çalışıyor | Ağaçta var ama henüz etkisiz |
| --- | --- |
| can, stamina, stamina dolma hızı, saldırı ve büyü hızı, hareket hızı, bütün hasarlar, bitirici, rakibin stamina kaybı, etki alanı, zırh, zehir direnci, blok tasarrufu, kaçınma mesafesi, çıkış ve toplama hızı, mana, can basma, yetenek gücü ve bekleme hızı, ulti gücü, dostlara güçlendirme (şimdilik yalnız kendine) | ateş / soğuk / yıldırım direnci, craft hızı, eşya gereksinimi |

Etkisiz olanların ipucunda "henüz etkisiz" yazar. Sistemi gelince `SkillRules.Use` içindeki satır kaldırılır ve `SkillTotals` değeri bağlanır.

- **Saldırı hızı hazırlığı kısaltmaz.** Rakibin tepki payı (0,5 sn) korunur; bütün farkı toparlanma öder ve toparlanma 0,1 sn'nin altına inmez.
- Büyücü, davulcu ve simyacı saldırı hızından değil **büyü hızından** yararlanır.
- Hasar güçlendirmesi yalnız kendi türüne işler: ok hasarı Avcı'ya, zehir Simyacı'ya, büyü Büyücü ve davulcuya.
- Zırh zehri azaltmaz, zehir direnci azaltır.
- Her özelliğin toplamda bir alt ve üst sınırı vardır (örneğin zırh en çok %40, hareket hızı en çok %25).

## AÇIK

- Puan nasıl kazanılacak? Şimdilik **"+10 puan (deneme)"** düğmesi var. Yaratıkların canı ve deneyim puanı henüz yok.
- Ölünce ağaç sıfırlansın mı? ("Ölen karakter yatırımını kaybeder" KARAR'dır; puan kuralı gelince uygulanmalı.)
- Savaşın ortasında geri alma serbest kalsın mı? Şimdi serbest.
- En çok kaç puan olacak? Buna göre iki komşu dilim arası denge değişir.

## Kod

| Yer | İçinde ne var |
| --- | --- |
| `Game/Skill/Sim/SkillSettings.cs` | sayılar, adlar, karakterlerin dilimleri |
| `Game/Skill/Sim/SkillTree.cs` | ağacın biçimi |
| `Game/Skill/Sim/SkillBuild.cs`, `SkillSim.cs` | puan harcama, geri alma, komutlar |
| `Game/Combat/Sim/FighterStats.cs` | ağacın dövüşe işleyen kısmı; ileride eşya da bunu kullanabilir |
| `Harita/Kod/HaritaYetenek.cs` | ekran ve oyuna bağlantı |
| `Ayarlar/YetenekAyarlari.asset` | değiştirilecek sayılar. Oyun yeniden başlayınca geçerli olur |

`harita-dene` komutları: `yetenek ac`, `yetenek puan`, `yetenek bul <ad>`, `yetenek al <no>`, `yetenek geri <no>`, `yetenek sifirla`,
`yetenek bak <yakınlık> <x> <y>`, `yetenek durum`.
