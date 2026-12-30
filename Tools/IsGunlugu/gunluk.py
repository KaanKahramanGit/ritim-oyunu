"""Repoya gelen her push'u sade Türkçe bir günlük kaydına çevirir.

GitHub Actions çalıştırır (.github/workflows/is-gunlugu.yml). Kimsenin commit'ini değiştirmez;
kaydı ayrı duran is-gunlugu dalındaki GUNLUK.md dosyasının en üstüne ekler.

Kullanım: python gunluk.py GUNLUK.md
Ortam: BEFORE, AFTER, DAL, ANA_DAL, KISI, REPO_URL
"""
import os
import re
import subprocess
import sys
from datetime import datetime, timezone
from pathlib import Path
from zoneinfo import ZoneInfo

BASLIK = "# İş günlüğü\n\nEn yeni kayıt en üsttedir. Bu dosyayı her push'tan sonra GitHub yazar; elle düzenlemeyin.\n"
EN_COK_COMMIT = 50

# İlk eşleşen kazanır; özel klasörler genel olanlardan önce gelir.
BOLUMLER = [
    ("Assets/RitimOyunu/Game/Koy/", "Köy"),
    ("Assets/RitimOyunu/Game/Town/", "Kasaba"),
    ("Assets/RitimOyunu/Game/Tests/", "Ortak dünya testleri"),
    ("Assets/RitimOyunu/Game/Sim/", "Ortak dünya kuralları"),
    ("Assets/RitimOyunu/Game/", "Oyun kodu"),
    ("Assets/RitimOyunu/Harita/", "Harita ve karakterler"),
    # Silinen ritim klasörleri; eski commit'ler için durur.
    ("Assets/RitimOyunu/Tests/", "Ritim testleri"),
    ("Assets/RitimOyunu/Sim/", "Ritim ve tempo kuralları"),
    ("Assets/RitimOyunu/Unity/", "Ritim deneme ekranı"),
    ("Assets/RitimOyunu/Scenes/", "Sahneler"),
    ("Assets/RitimOyunu/Araclar/", "Unity editör araçları"),
    ("Assets/RitimOyunu/Ayarlar/", "Görüntü ayarları"),
    ("Assets/", "Oyun varlıkları"),
    ("ProjectSettings/", "Unity proje ayarları"),
    ("Packages/", "Unity paketleri"),
    ("Tools/", "Yardımcı araçlar"),
    (".github/", "GitHub otomasyonu"),
    ("README", "README"),
]
DURUMLAR = {"A": "yeni", "M": "değişti", "D": "silindi", "R": "taşındı", "T": "değişti", "C": "yeni"}
BELIRSIZ = re.compile(
    r"^(update|updates|fix|fixes|wip|test|deneme|degisiklik|değişiklik|güncelleme|guncelleme|commit|save|"
    r"changes|son|yeni|asd\w*|add files via upload|(update|create|delete|add) \S+|\W*|\w{1,3})[.!]*$", re.IGNORECASE)


def git(*args):
    return subprocess.run(["git", *args], check=True, capture_output=True, text=True, encoding="utf-8").stdout


def var_mi(sha):
    return subprocess.run(["git", "cat-file", "-e", sha + "^{commit}"], capture_output=True).returncode == 0


def temiz(metin):
    """Commit'ten gelen yazı günlüğün biçimini bozamasın."""
    metin = re.sub(r"\s+", " ", metin).strip()
    return re.sub(r"([\\`*_\[\]<>|#])", r"\\\1", metin)


def bolum(yol):
    return next((ad for on_ek, ad in BOLUMLER if yol.startswith(on_ek)), "Diğer dosyalar")


def degisenler(sha):
    """Bölüm -> durum -> dosya sayısı. Unity'nin .meta dosyaları sayılmaz."""
    parca = git("diff-tree", "--root", "--no-commit-id", "--name-status", "-r", "-M", "-z", sha).split("\0")
    sonuc, i = {}, 0
    while i < len(parca) and parca[i]:
        durum = parca[i][0]
        adim = 3 if durum in "RC" else 2
        yol = parca[i + adim - 1]
        i += adim
        if yol.endswith(".meta"):
            continue
        sayac = sonuc.setdefault(bolum(yol), {})
        ad = DURUMLAR.get(durum, "değişti")
        sayac[ad] = sayac.get(ad, 0) + 1
    return sonuc


def yaz(bolumler):
    return "; ".join(
        f"{ad} ({', '.join(f'{n} dosya {d}' for d, n in sayac.items())})" for ad, sayac in bolumler.items())


def commitler(before, after, dal, ana_dal):
    if set(before) != {"0"} and var_mi(before):
        aralik = [f"{before}..{after}"]
    elif dal != ana_dal and var_mi(f"origin/{ana_dal}"):
        aralik = [after, f"^origin/{ana_dal}"]  # Yeni dal: ana daldan farkı
    else:
        aralik = [after]
    return git("rev-list", "--topo-order", *aralik).split()


def kayit(before, after, dal, ana_dal, kisi, url):
    liste = commitler(before, after, dal, ana_dal)
    zaman = datetime.now(timezone.utc).astimezone(ZoneInfo("Europe/Istanbul"))
    satirlar = [f"## {zaman:%d.%m.%Y %H:%M} · {temiz(kisi)} · {temiz(dal)}", ""]
    if not liste:
        return "\n".join(satirlar + ["Yeni commit yok (dal açıldı ya da geri alındı).", ""])

    toplam, ayrinti = {}, []
    for sha in liste:
        d = degisenler(sha)
        for ad, sayac in d.items():
            hedef = toplam.setdefault(ad, {})
            for durum, n in sayac.items():
                hedef[durum] = hedef.get(durum, 0) + n
        if len(ayrinti) >= EN_COK_COMMIT:
            continue
        yazar, konu = git("show", "-s", "--format=%an%x00%s", sha).rstrip("\n").split("\0", 1)
        metin = temiz(konu)
        if BELIRSIZ.match(konu.strip()):
            metin = (yaz(d) or "Dosya değişikliği yok") + (f' (yazılan mesaj: "{metin}")' if metin else "")
        ayrinti.append(f"- [{sha[:7]}]({url}/commit/{sha}) {metin} · {temiz(yazar)}")

    satirlar += [f"**Değişen yerler:** {yaz(toplam) or 'dosya değişikliği yok'}", "",
                 f"**{len(liste)} commit** (yeniden eskiye):", "", *ayrinti]
    if len(liste) > EN_COK_COMMIT:
        satirlar.append(f"- … ve {len(liste) - EN_COK_COMMIT} commit daha")
    return "\n".join(satirlar + [""])


def main():
    dosya = Path(sys.argv[1])
    e = os.environ
    yeni = kayit(e["BEFORE"], e["AFTER"], e["DAL"], e["ANA_DAL"], e["KISI"], e["REPO_URL"])
    eski = dosya.read_text(encoding="utf-8") if dosya.exists() else BASLIK
    govde = eski[len(BASLIK):] if eski.startswith(BASLIK) else "\n" + eski
    dosya.write_text(BASLIK + "\n" + yeni + govde, encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
