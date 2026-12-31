#!/usr/bin/env python3
"""uret.py'nin ürettiği haritaya ağaç ekler ve odun yığınlarını farklı büyüklükte yapar.

Kullanım (proje kökünden):  python3 Tools/Harita/orman.py
uret.py yeniden çalıştırılıp çıktısı projeye kopyalanınca bir kez daha çalıştırılmalıdır. İkinci kez çalıştırmak
zarar vermez: işlenmiş haritayı tanır ve dokunmaz. Var olan hiçbir ağaç, nesne ya da yer değişmez; yalnız ekler.

Yeni ağaç, sık bir ormandaki bir ağacın yanına aynı türden dikilir. Yola, suya, yokuşa, binalara, kaynaklara, çalılara
ve açıklıklara dikilmez. Açıklık: ormanın içinde zaten seyrek olan, base sığacak yer.
"""
import json, math, os, sys
import numpy as np

K = sys.argv[1] if len(sys.argv) > 1 else 'Assets/RitimOyunu/Harita/Resources/Harita'
N, TOHUM = 2400, 20261231
ORAN = .16                    # ormanlara eklenecek ağaç payı
SIK = 9                       # 16 birim çevresinde en az bu kadar ağaç varsa orası ormandır
ACIKLIK_R, ACIKLIK_N = 13, 3  # bu yarıçapta en çok bu kadar ağaç varsa açıklıktır, dolmasın
KATI = {0: .042, 1: .042, 2: .042, 3: .042, 4: .052, 5: .052, 6: .052, 14: .052, 7: .034, 8: .034, 9: .052, 15: .052, 10: .105, 11: .105, 12: .045, 13: .045}
# Odun yığınının boyu: pay, parça başına odun, çizim katı
YIGIN = ((.5, 2, .8), (.35, 3, 1.), (.15, 5, 1.3))
F = '<f4'


class Izgara:
    """Yakındaki noktaları hızlı bulur."""
    def __init__(s, pts, h=16):
        s.h, s.d = h, {}
        for p in pts: s.ekle(p)

    def ekle(s, p): s.d.setdefault((int(p[0] // s.h), int(p[1] // s.h)), []).append(p)

    def yakin(s, x, y, r):
        for j in range(int((y - r) // s.h), int((y + r) // s.h) + 1):
            for i in range(int((x - r) // s.h), int((x + r) // s.h) + 1):
                for p in s.d.get((i, j), ()):
                    q = math.hypot(p[0] - x, p[1] - y)
                    if q < r: yield p, q


def main():
    yol = lambda a: os.path.join(K, a)
    with open(yol('HaritaVeri.json'), encoding='utf-8', newline='') as f: ham = f.read()
    V = json.loads(ham)
    if any('ver' in d for d in V['dugum']): print('Bu harita zaten işlenmiş, dokunulmadı.'); return
    R = np.random.default_rng(TOHUM)
    aga = np.fromfile(yol('agaclar.bytes'), F).reshape(-1, 6)
    eng = np.fromfile(yol('engeller.bytes'), F).reshape(-1, 4)
    kural = np.fromfile(yol('kurallar.bytes'), np.uint8).reshape(N, N, 3)
    zemin = np.fromfile(yol('zemin.bytes'), np.uint8).reshape(N, N, 4)
    H = np.fromfile(yol('yukseklik.bytes'), F).reshape(N, N)
    zem, dag, yolM = kural[..., 0], kural[..., 1], zemin[..., 1]
    uygun = (zem > 0) & (zem != 6) & (zem != 10) & (zem != 18) & (dag < 8) & (yolM < 40)

    def yuk(x, y):
        a, b = min(max(x - .5, 0), N - 2), min(max(y - .5, 0), N - 2)
        i, j = int(a), int(b); f, g = a - i, b - j
        return (H[j, i] * (1 - f) + H[j, i + 1] * f) * (1 - g) + (H[j + 1, i] * (1 - f) + H[j + 1, i + 1] * f) * g

    agac = Izgara([(float(a[0]), float(a[1]), float(a[3])) for a in aga])
    engel = Izgara([(float(e[0]), float(e[1]), float(e[2])) for e in eng])
    yer = [(p['x'], p['y'], p['r'] + 4) for p in V['poi']] + [(p['x'], p['y'], p['r'] + 2.5) for p in V['dugum']]
    yer += [(p['x'], p['y'], 5) for p in V['sakla']] + [(p['hx'], p['hy'], 9) for p in V['mob']] + [(p['x'], p['y'], 6) for p in V['mob']]
    try:
        with open(yol('YapiVeri.json'), encoding='utf-8') as f:
            yer += [(p['x'], p['y'], p['en'] * .5 + 7) for p in json.load(f)['yapilar']]
    except FileNotFoundError: pass
    if os.path.exists(yol('BolgeNesne.bytes')):  # bölgeye özel nesneler: önleri kapanmasın
        yer += [(float(b[0]), float(b[1]), abs(float(b[3])) * .3 + 2) for b in np.fromfile(yol('BolgeNesne.bytes'), F).reshape(-1, 6)]
    enb = max(r for *_, r in yer); yerler = Izgara(yer, 32)
    sergi = [(1140, 1325, 1232, 1555), (1150, 975, 1218, 1033)]  # uret.py SERGI: düz kalır

    sik = lambda x, y: sum(1 for _ in agac.yakin(x, y, 16))
    orman = [a for a in aga if sik(float(a[0]), float(a[1])) >= SIK]
    hedef, ek, ekEng = int(len(orman) * ORAN), [], []
    print(f'{len(aga)} ağacın {len(orman)} tanesi ormanda, hedef +{hedef}')
    seyrek = {}

    def aciklik(x, y):
        """Nokta, base sığacak bir açıklığın içinde mi? Açıklıklar ekleme başlamadan önceki hâle göredir."""
        for ox, oy in ((0, 0), (7, 0), (-7, 0), (0, 7), (0, -7)):
            k = (int((x + ox) // 4), int((y + oy) // 4))
            if k not in seyrek: seyrek[k] = sum(1 for _ in ilk.yakin(k[0] * 4 + 2, k[1] * 4 + 2, ACIKLIK_R)) <= ACIKLIK_N
            if seyrek[k]: return True
        return False

    ilk = Izgara([(float(a[0]), float(a[1])) for a in aga])
    for _ in range(hedef * 60):
        if len(ek) >= hedef: break
        a = orman[int(R.integers(len(orman)))]; u = R.random(5)
        aci, uz = u[0] * 2 * math.pi, 3.6 + u[1] * 6
        x, y = float(a[0]) + math.cos(aci) * uz, float(a[1]) + math.sin(aci) * uz
        c = int(a[4]); boy = float(a[3]) * (.8 + .35 * u[2])
        if c in (10, 11): boy = min(boy, 32)
        if not (6 < x < N - 6 and 6 < y < N - 6): continue
        i, j = int(x), int(y)
        if not uygun[j - 2:j + 3, i - 2:i + 3].all() or zem[j, i] != zem[int(a[1]), int(a[0])]: continue
        if any(x0 - 3 < x < x1 + 3 and y0 - 3 < y < y1 + 3 for x0, y0, x1, y1 in sergi): continue
        r = KATI[c] * boy
        # Yürünecek ara kalsın: gövdeler arasında karakterin eninden (1,2) fazlası
        if any(q < max(3.4, .2 * min(boy, p[2]) + 1.6) for p, q in agac.yakin(x, y, 12)): continue
        if any(q < p[2] + r + 1.7 for p, q in engel.yakin(x, y - .1, 8)): continue
        if any(q < p[2] + r for p, q in yerler.yakin(x, y, enb + r)): continue
        if aciklik(x, y): continue
        z = yuk(x, y); en = .1 * boy; z = min(z, yuk(x - en, y), yuk(x + en, y))
        if abs(yuk(x - 1.5, y) - yuk(x + 1.5, y)) > 1.5 or abs(yuk(x, y - 1.5) - yuk(x, y + 1.5)) > 1.5: continue
        ek.append((x, y, z, boy, c, float(u[3] < .5))); ekEng.append((x, y - .1, r, 1. if boy >= 3.2 else 0.))
        agac.ekle((x, y, boy)); engel.ekle((x, y - .1, r))

    say = [0, 0, 0]
    for d in V['dugum']:
        if d['t'] != 'odun': continue
        q = R.random(); s = 0 if q < YIGIN[0][0] else 1 if q < YIGIN[0][0] + YIGIN[1][0] else 2; say[s] += 1
        d['ver'] = YIGIN[s][1]
        for p in d['yer']: p['s'] = round(p['s'] * YIGIN[s][2], 3)

    np.vstack([aga, np.array(ek, F)]).astype(F).tofile(yol('agaclar.bytes'))
    np.vstack([eng, np.array(ekEng, F)]).astype(F).tofile(yol('engeller.bytes'))
    with open(yol('HaritaVeri.json'), 'w', encoding='utf-8', newline='') as f: json.dump(V, f, ensure_ascii=False, indent=0)
    print(f'+{len(ek)} ağaç, toplam {len(aga) + len(ek)}. Odun yığını: {say[0]} az, {say[1]} orta, {say[2]} bol')


main()
