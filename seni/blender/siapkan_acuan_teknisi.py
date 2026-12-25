"""Menyiapkan data dari lembar acuan Teknisi (docs/grafis/referensi-teknisi.png) untuk teknisi.py.

Jalankan dengan Python biasa (butuh Pillow dan numpy; di PC ini `py -3.11`), sekali saja bila gambar acuan berubah:
  py -3.11 seni/blender/siapkan_acuan_teknisi.py

Hasil di seni/blender/acuan/teknisi/: depan.png, samping.png, belakang.png (latar diisi warna tepi supaya tidak bocor
saat diproyeksikan), siluet.npz (topeng biner tiap tampak), metrik.json (skala piksel per meter dan titik acuan).
Tinggi Teknisi dianggap 1,80 m. Kanan Teknisi = kiri gambar pada tampak depan.

Pemisahan latar (beda dari lembar prajurit, karena latar lembar ini gradien kebiruan dengan "cahaya" lebih putih di
tengah dan helm berwarna terang): bukan ambang warna tunggal, melainkan
  1. batas = tepi kuat (gradien > 5, dilebarkan 1 piksel); latar = piksel terang di luar batas yang terhubung ke sudut
     gambar (banjir dari sudut); di bagian lantai (baris >= BARIS_LANTAI) garis kisi lantai tipis dihitung latar
     (terang >= 175) supaya celah antar kaki ikut terbuka;
  2. siluet = bukan latar, dibuka-ditutup 9 piksel (membuang garis pemandu tipis dan label), lalu hanya komponen yang
     memuat biji di badan tiap tampak (membuang judul, label "FRONT VIEW", garis tengah).
"""
import json, os
import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "..", "..", "docs", "grafis", "referensi-teknisi.png")
OUT = os.path.join(HERE, "acuan", "teknisi")
os.makedirs(OUT, exist_ok=True)

BARIS_LANTAI = 1230
BIJI = {"depan": (500, 700), "samping": (1330, 800), "belakang": (2210, 800)}   # (x, y) di badan, piksel asli
TINGGI = 1.80


def komponen(mask, seed):
    """Komponen terhubung (4 tetangga) dari mask bool yang memuat seed (x, y); pengisian per baris, tanpa scipy."""
    H, W = mask.shape
    hasil = np.zeros_like(mask)
    sx, sy = seed
    if not mask[sy, sx]:
        return hasil
    tumpuk = [(sx, sy)]
    while tumpuk:
        x, y = tumpuk.pop()
        if hasil[y, x] or not mask[y, x]:
            continue
        baris = mask[y]
        x0 = x
        while x0 > 0 and baris[x0 - 1] and not hasil[y, x0 - 1]:
            x0 -= 1
        x1 = x
        while x1 < W - 1 and baris[x1 + 1] and not hasil[y, x1 + 1]:
            x1 += 1
        hasil[y, x0:x1 + 1] = True
        for ny in (y - 1, y + 1):
            if 0 <= ny < H:
                nb = mask[ny, x0:x1 + 1] & ~hasil[ny, x0:x1 + 1]
                if nb.any():
                    idx = np.flatnonzero(nb)
                    for k in idx[np.concatenate(([True], np.diff(idx) > 1))]:
                        tumpuk.append((x0 + int(k), ny))
    return hasil


def gradien(ch):
    gy = np.zeros_like(ch)
    gx = np.zeros_like(ch)
    gy[1:-1] = (ch[2:] - ch[:-2]) / 2
    gx[:, 1:-1] = (ch[:, 2:] - ch[:, :-2]) / 2
    return np.hypot(gx, gy)


im = Image.open(SRC).convert("RGB")
a = np.asarray(im).astype(float)
lum = a.mean(2)
g = np.maximum.reduce([gradien(a[..., i]) for i in range(3)])
batas = np.asarray(Image.fromarray(((g > 5) * 255).astype("uint8")).filter(ImageFilter.MaxFilter(3))) > 0
calon = (~batas) & (lum > 190)
calon[BARIS_LANTAI:] = lum[BARIS_LANTAI:] >= 175
latar = komponen(calon, (5, 5))
fg = ~latar
m = Image.fromarray((fg * 255).astype("uint8")).filter(ImageFilter.MinFilter(9)).filter(ImageFilter.MaxFilter(9))
mm = np.asarray(m) > 0
mk = np.zeros_like(mm)
for nama, bj in BIJI.items():
    c = komponen(mm, bj)
    assert c.any(), "biji %s tidak kena badan" % nama
    mk |= c

info = {}
tinggi_px = []
for nama, bj in BIJI.items():
    c = komponen(mm, bj)
    cols = np.where(c.any(0))[0]
    rows = np.where(c.any(1))[0]
    info[nama] = {"c0": int(cols.min()) - 12, "c1": int(cols.max()) + 13, "top": int(rows.min()), "bot": int(rows.max())}
    tinggi_px.append(rows.max() - rows.min())
S = float(np.mean(tinggi_px)) / TINGGI   # piksel per meter, sama untuk semua tampak
print("skala px/m:", round(S, 1), "tinggi px:", tinggi_px)


def isi_latar(rgb, fg_, n=70):
    out = rgb.copy()
    f = fg_.copy()
    for _ in range(n):
        tambah = np.zeros_like(f)
        warna = np.zeros_like(out)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nb_f = np.roll(f, (dy, dx), (0, 1))
            nb_c = np.roll(out, (dy, dx), (0, 1))
            baru = nb_f & ~f & ~tambah
            warna[baru] = nb_c[baru]
            tambah |= baru
        out[tambah] = warna[tambah]
        f |= tambah
        if f.all():
            break
    return out


rgb = np.asarray(im)
npz = {}
for nama in BIJI:
    v = info[nama]
    c0, c1 = v["c0"], v["c1"]
    r0, r1 = v["top"] - 20, v["bot"] + 25
    crop = rgb[r0:r1, c0:c1]
    mask = mk[r0:r1, c0:c1]
    erod = np.asarray(Image.fromarray((mask * 255).astype("uint8")).filter(ImageFilter.MinFilter(11))) > 128
    Image.fromarray(isi_latar(crop, erod)).save(os.path.join(OUT, nama + ".png"))
    npz[nama] = mask
    base = v["bot"] - r0
    zr = [int(base - 0.8 * S), int(base - 0.3 * S)]
    kol = np.where(mask[zr[0]:zr[1]].any(0))[0]
    info[nama].update({"r0": int(r0), "base": int(base), "w": int(c1 - c0), "h": int(r1 - r0),
                       "pusat": float((kol.min() + kol.max()) / 2.0)})
np.savez_compressed(os.path.join(OUT, "siluet.npz"), **npz)
json.dump({"skala": S, "tinggi": TINGGI, "tampak": info}, open(os.path.join(OUT, "metrik.json"), "w"), indent=1)
print(json.dumps(info, indent=1))
