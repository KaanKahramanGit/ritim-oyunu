# Açılış filmi

17,5 saniyelik açılış filmi ve ana menünün arkasında dönen 12 saniyelik döngü. Kâğıt maket (papercraft) tarzında, tarayıcıda
three.js ile kurulur ve kare kare çekilir. Ağaçlar, yaratıklar, binalar ve karakterler oyunun kendi atlaslarından kesilir:
oyundaki çizim değişince film yeniden çekilerek güncellenir.

| Saniye | Ne olur |
|---|---|
| 0-3,5 | karanlık orman; fener, kuyu, maden arabası gibi oyun nesneleri ve ağaçlar peş peşe ayağa kalkar |
| 3,5-7,5 | gecenin üstüne kızıl kâğıtlar açılır, taramalı kâğıt güneş dağların ardından döne döne doğar, dağlar yükselir; Koca Boynuz'un kalesi, surları, kampları ve yaratıkları açılır. Ufuktaki dağlarda Kök (sol) ve Taş (sağ) yaratıklarının kaleleri, kuleleri ve patronları, yamaçlarda çam kümeleri durur |
| 7,5-11,5 | alt yaratıklar, sonra Koca Boynuz kükrer; dalgası ağaçları yatırır |
| 11,5-17,5 | kamera ormanın üstünden geri çekilir, tepede yan yana duran sekiz karakterin arkasında durur |
| sonraki 12 | menü döngüsü: karakterler bekleme hareketinde, sonu başına bağlanır |

## Yeniden çekmek
Node 22+, Chrome ve ffmpeg gerekir. Çıktı `Tools/Sinematik/cikti` klasörüne yazılır (git'e girmez; `CIKTI` değişkeniyle değişir).

```
node Tools/Sinematik/cek.mjs an 3,12,20     tek kareler, denemek için
node Tools/Sinematik/cek.mjs film           bütün film, GTX 1050 ile 3-4 dakika
node Tools/Sinematik/ses.mjs                ses karışımı
node Tools/Sinematik/paketle.mjs            oyunun okuduğu dosyalar
```

- `sahne.js`: sahnenin tamamı. Zamanlar `when` ve `KEYS` (kamera) içinde, sahne saniyesiyle yazılır.
- `zaman.js`: filmin süresi ve ilk bölümün hızı; sahne ile ses aynı saati kullanır.
- `ses/dal-1..3.ogg` (kırılan dallar), `orman.ogg` (kuşlu orman), `tas-kayma`, `tas-dusme`, `moloz` (kale), `agir-adim`, `teke-1..2`, `hirilti` (yaratıkların gelişi): BigSoundBank, Joseph Sardin, CC0; ses numaraları sırayla 1299, 1300, 1301, 0100, 0580, 1022, 1634, 0085, 1380, 1381, 0486.
- `ses/kukreme.mp3`: yaratıkların sesi; küçükler inceltilir, patron kalınlaştırılır. Şu anki dosya başka bir oyundan (Roblox DOORS, Figure) alınmış geçici sestir: oyun yayımlanmadan değiştirilecek.
- `ses/muzik.mp3` konursa film müziği o olur (ilk 17,5 sn film, sonraki 12 sn menü). Şu an yok: müzik `ses.mjs` içinde koddan çalınan geçici ezgidir.
- `gok.js`: gece, ay, şafak, güneş, bulutlar ve kuzgunlar. Güneş on iki dilimlidir, menü döngüsünde tam bir dilim döner; kale kalkınca söner ve bulanıklaşır ki göz kaleye ve karakterlere gitsin.
- `papercraft/`: https://github.com/xikhar/papercraft (MIT; `lib/paperkit-3d.js` içinde iki küçük değişiklik var, "ritim-oyunu" diye işaretli: çıplak göğün bulanıklığı ve pusu ayrı ayarlanır), `three/`: three.js r187 (MIT). Lisansları klasörlerinde.
