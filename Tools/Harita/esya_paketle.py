"""Eşya çizimlerini oyunun dokularına dizer.

Kullanım: python3 Tools/Harita/esya_paketle.py <çizimler> [<çıktı>]
<çizimler>/<id>.png: saydam zeminli tek eşya; uç yukarıda, sap aşağıda (YATAY listesindekiler sağa bakar).
Çıktı (Assets/RitimOyunu/Harita/Resources/Harita):
  AtlasEsya.png   8x8 hücre, hücre 256 px: haritada uçan, yere düşen, dikilen eşya. Hepsinin ucu yukarı bakar. Renk önceden saydamlıkla çarpılmış.
  EsyaSimge.png   8x8 hücre, hücre 128 px: çantadaki küçük resim.
  EsyaVeri.json   hücre sırası (eşya id'leri) ve elde duruş: boy (karakter boyuna oranı), tutx, tuty (hücrede tutulan yer, soldan ve üstten pay), aci (uç yukarıdan saat yönüne).
"""
import json, os, sys
import numpy as np, cv2
from PIL import Image

KAYNAK = sys.argv[1]; CIKTI = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(__file__), '../../Assets/RitimOyunu/Harita/Resources/Harita')
YATAY = set('kurmali-arbalet kazik-arbaleti siperli-arbalet geri-tepen agizdan-dolma tekrarli-tufek'.split())
# elde duruş: boy (karakter boyuna oranı), tut (tutulan yer, alttan pay), aci (0 ucu yukarı, saat yönünde derece)
V={}
def e(ids,boy,tut,aci,**k):
    for a in ids.split(): V[a]=dict(boy=boy,tut=tut,aci=aci,**k)
e('kinli-kilic kelle-kilici yemin-kilici',.62,.16,142)
e('yalanci-kilic mezar-tasi',.84,.14,142)
e('duello-meci',.72,.11,120)
e('igne',.72,.12,120)
e('ates-ve-buz',.60,.18,142)
e('ucleme-hanceri kalabalik yankesici',.34,.19,125)
e('cali-bicagi',.38,.2,125)
e('kunai',.32,.34,120)
e('sacilan-bicaklar',.30,.16,75)
e('devirici cellat-baltasi',.78,.34,38)
e('donen-balta kanca',.52,.24,38)
e('kor-cekici koz miknatis-gurz kutup',.66,.24,38)
e('kursun-tokmak',.68,.26,38)
e('gemi-capasi',.86,.36,38)
e('ters-akinti',.84,.28,38)
e('uc-mizragi sancak-mizragi',1.24,.33,8)
e('kapi-bekcisi',1.2,.33,8)
e('av-ciriti',.95,.42,20)
e('ekin-tirpani',1.08,.52,6)
e('olta',1.05,.14,32)
e('olu-cagiran emanet-asa susturan-asa',1.08,.46,4)
e('run-eldiveni kapan-eldiveni',.235,.72,180,eldiven=1)
e('hasat-oragi',.52,.34,40)
e('zincir-orak',.50,.47,40)
e('donen-zincir',.44,.22,35)
e('terbiyeci kirbac',.62,.14,35)
e('seken-yay cingirakli-yay',.86,.50,8,yay=1)
e('igneli-yay',.92,.50,8,yay=1)
e('kurmali-arbalet kazik-arbaleti siperli-arbalet',.50,0,20,yatay=1,tx=.44,ty=.72)
e('geri-tepen',.50,0,20,yatay=1,tx=.33,ty=.72)
e('agizdan-dolma',.90,0,20,yatay=1,tx=.165,ty=.74)
e('tekrarli-tufek',.68,0,20,yatay=1,tx=.22,ty=.74)
e('uyku-dikeni felc-dikeni',.80,.34,48)
e('suriken',.22,.5,0,tx=.5)
e('cember-bicak',.27,.14,0,tx=.72)
e('yag-tulumu',.28,.90,0,tx=.42)
e('fener',.28,.93,0,tx=.5)
e('uc-sayfa',.25,.18,0,tx=.5)
e('tas-davul',.27,.45,0,tx=.9)
e('ninni-flutu',.40,.22,40)
e('savas-borusu',.27,.35,0,tx=.78)
e('kosu-zili',.32,.18,30)
e('catlak-keman',.46,.14,30)
e('kusatma-havani',.30,.50,0,tx=.06)
# son hücre: tek atılan bıçak
SIRA = '''kinli-kilic donen-balta ucleme-hanceri kor-cekici gemi-capasi miknatis-gurz kalabalik kanca koz ters-akinti kutup olta fener kelle-kilici yemin-kilici yalanci-kilic mezar-tasi devirici cellat-baltasi cali-bicagi yankesici kursun-tokmak run-eldiveni kapan-eldiveni duello-meci igne ekin-tirpani ates-ve-buz sancak-mizragi uc-mizragi hasat-oragi zincir-orak donen-zincir olu-cagiran emanet-asa susturan-asa kapi-bekcisi terbiyeci kirbac yag-tulumu uc-sayfa ninni-flutu savas-borusu kosu-zili tas-davul catlak-keman sacilan-bicaklar cember-bicak suriken kunai seken-yay igneli-yay cingirakli-yay kurmali-arbalet kazik-arbaleti siperli-arbalet agizdan-dolma tekrarli-tufek geri-tepen uyku-dikeni felc-dikeni kusatma-havani av-ciriti tek-bicak'''.split()


def kucult(im, k):
    im = im.convert('RGBa'); return im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)


atlas = Image.new('RGBa', (2048, 2048)); simge = Image.new('RGBa', (1024, 1024)); veri = []
for i, ad in enumerate(SIRA):
    im = Image.open(f'{KAYNAK}/{ad}.png').convert('RGBA'); w, h = im.size; v = V.get(ad, dict(boy=.3, tut=.2, aci=0))
    if ad in YATAY: tx, ty = v['tx'], v['ty']
    else:
        ty = 1 - v['tut']; sat = np.where(np.array(im.getchannel('A'))[min(h - 1, int(ty * h))] > 60)[0]
        tx = v['tx'] if 'tx' in v else .8 if v.get('yay') else sat.mean() / w if len(sat) else .5
    if ad in YATAY: im = im.transpose(Image.ROTATE_90); tx, ty = ty, 1 - tx; w, h = h, w
    k = 246 / max(w, h); o = kucult(im, k); x, y = i % 8 * 256 + (256 - o.width) // 2, i // 8 * 256 + (256 - o.height) // 2; atlas.paste(o, (x, y))
    # boy: hücrenin (256 px) karakter boyuna oranı
    veri.append(dict(id=ad, boy=round(v['boy'] * 256 / (h * k), 3), tutx=round(((256 - o.width) / 2 + tx * o.width) / 256, 3), tuty=round(((256 - o.height) / 2 + ty * o.height) / 256, 3),
                     aci=v['aci'] + (90 if ad in YATAY else 0)))
    s = im.convert('RGBa')
    if ad in YATAY or max(w, h) > 1.8 * min(w, h): s = s.rotate(-45, Image.BICUBIC, expand=True)
    s = s.crop(s.getchannel('a').point(lambda q: 255 * (q > 30)).getbbox()); s = s.resize([max(1, round(q * 114 / max(s.size))) for q in s.size], Image.LANCZOS)
    t = Image.new('RGBa', (128, 128)); t.paste(s, ((128 - s.width) // 2, (128 - s.height) // 2)); a = np.array(t).astype(np.float32); A = a[..., 3] / 255
    hale = cv2.GaussianBlur(cv2.dilate(A, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5))), (0, 0), .7) * .75   # koyu eşya koyu kutuda kaybolmasın
    a[..., :3] += np.array([214, 190, 146], np.float32) * (hale * (1 - A))[..., None]; a[..., 3] = (A + hale * (1 - A)) * 255
    simge.paste(Image.frombytes('RGBa', (128, 128), np.clip(a, 0, 255).astype(np.uint8).tobytes()), (i % 8 * 128, i // 8 * 128))
Image.frombytes('RGBA', atlas.size, atlas.tobytes()).save(f'{CIKTI}/AtlasEsya.png', optimize=True); simge.convert('RGBA').save(f'{CIKTI}/EsyaSimge.png', optimize=True)
json.dump(dict(esyalar=veri), open(f'{CIKTI}/EsyaVeri.json', 'w'), indent=0); print(len(veri), 'eşya')
