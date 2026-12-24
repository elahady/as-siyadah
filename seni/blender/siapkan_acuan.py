"""Menyiapkan data dari lembar acuan (docs/grafis/referensi-prajurit-modern.jpg) untuk prajurit.py.

Jalankan dengan Python biasa (butuh Pillow dan numpy), sekali saja bila gambar acuan berubah:
  python seni/blender/siapkan_acuan.py

Hasil di seni/blender/acuan/: depan.png, samping.png, belakang.png (latar diisi warna tepi supaya tidak bocor
saat diproyeksikan), siluet.npz (topeng biner tiap tampak), metrik.json (skala piksel per meter dan titik acuan).
Tinggi prajurit dianggap 1,80 m. Kanan prajurit = kiri gambar pada tampak depan.
"""
import json, os
import numpy as np
from PIL import Image, ImageFilter, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "..", "..", "docs", "grafis", "referensi-prajurit-modern.jpg")
OUT = os.path.join(HERE, "acuan")
os.makedirs(OUT, exist_ok=True)

im = Image.open(SRC).convert("RGB")
a = np.asarray(im).astype(float)
lum = a.mean(2)
sat = a.max(2) - a.min(2)
bg = (lum > 205) & (sat < 18)
m = Image.fromarray(((~bg) * 255).astype("uint8"))
m = m.filter(ImageFilter.MinFilter(5)).filter(ImageFilter.MaxFilter(5))      # buang garis tipis
m = m.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))      # tutup celah kecil
ImageDraw.floodfill(m, (0, 0), 128)                                          # isi lubang di dalam siluet
mk = np.asarray(m) != 128
mk[:205, :] = False                                                         # judul tampak

VIEWS = {"depan": (150, 900), "samping": (1040, 1480), "belakang": (1690, 2430)}
TINGGI = 1.80
info = {}
tinggi_px = []
for nama, (c0, c1) in VIEWS.items():
    sub = mk[:, c0:c1]
    rows = np.where(sub.any(1))[0]
    info[nama] = {"c0": c0, "c1": c1, "top": int(rows.min()), "bot": int(rows.max())}
    tinggi_px.append(rows.max() - rows.min())
S = float(np.mean(tinggi_px)) / TINGGI   # piksel per meter, sama untuk semua tampak
print("skala px/m:", round(S, 1))

# pengisian latar dengan warna tepi (dilatasi berulang)
def isi_latar(rgb, fg, n=70):
    out = rgb.copy()
    f = fg.copy()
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
for nama, (c0, c1) in VIEWS.items():
    v = info[nama]
    r0, r1 = v["top"] - 20, v["bot"] + 25
    crop = rgb[r0:r1, c0:c1]
    mask = mk[r0:r1, c0:c1]
    # tepi siluet digeser ke dalam 5 piksel supaya halo latar putih tidak ikut
    erod = np.asarray(Image.fromarray((mask * 255).astype("uint8")).filter(ImageFilter.MinFilter(11))) > 128
    diisi = isi_latar(crop, erod)
    Image.fromarray(diisi).save(os.path.join(OUT, nama + ".png"))
    npz[nama] = mask
    base = v["bot"] - r0                       # baris telapak sepatu di potongan
    # pusat: tengah kotak pembatas kaki (z antara 0,3 dan 0,8 m)
    zr = [int(base - 0.8 * S), int(base - 0.3 * S)]
    kol = np.where(mask[zr[0]:zr[1]].any(0))[0]
    info[nama].update({"r0": int(r0), "base": int(base), "w": int(c1 - c0), "h": int(r1 - r0),
                       "pusat": float((kol.min() + kol.max()) / 2.0)})
np.savez_compressed(os.path.join(OUT, "siluet.npz"), **npz)
json.dump({"skala": S, "tinggi": TINGGI, "tampak": info}, open(os.path.join(OUT, "metrik.json"), "w"), indent=1)
print(json.dumps(info, indent=1))
