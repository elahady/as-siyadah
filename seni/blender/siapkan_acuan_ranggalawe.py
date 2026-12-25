"""Menyiapkan data dari lembar acuan Ranggalawe (docs/referensi-karakter/referensi-ranggalawe.jpeg) untuk ranggalawe.py.

Jalankan dengan Python biasa (butuh Pillow dan numpy; di PC ini `py -3.11`), sekali saja bila gambar acuan berubah:
  py -3.11 seni/blender/siapkan_acuan_ranggalawe.py

Hasil di seni/blender/acuan/ranggalawe/: depan.png, samping.png, belakang.png (latar diisi warna tepi supaya tidak bocor
saat diproyeksikan), siluet.npz (topeng biner tiap tampak), metrik.json (skala piksel per meter dan titik acuan).
Tinggi Ranggalawe dianggap 1,80 m. Kanan Ranggalawe = kiri gambar pada tampak depan.

Beda dengan lembar prajurit: latarnya gradien kebiruan dengan "cahaya" lebih putih di tengah, dan helmnya putih, jadi
ambang tunggal (terang dan tak berwarna = latar) gagal. Di sini latar dimodelkan sebagai permukaan halus (polinomial
per kanal warna) yang dicocokkan pada piksel latar di antara ketiga tampak; karakter = piksel yang jauh dari model itu.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageFilter, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "..", "..", "docs", "referensi-karakter", "referensi-ranggalawe.jpeg")
OUT = os.path.join(HERE, "acuan", "ranggalawe")
os.makedirs(OUT, exist_ok=True)

# kolom tiap tampak (piksel pada gambar asli 2720x1530) dan biji di badan untuk memisahkan dari garis dan label
VIEWS = {"depan": (110, 910), "samping": (1010, 1650), "belakang": (1800, 2620)}
BIJI = {"depan": (500, 550), "samping": (1362, 590), "belakang": (2218, 630)}
BARIS_TELAPAK_MAKS = 1445          # di bawah ini hanya label dan lantai
AMBANG_KEPALA, BARIS_KEPALA = 5.5, 330   # ambang lebih peka di area kepala (garis pemandu tipis dibuang pembukaan)
BARIS_SEPATU = 1300               # dari baris ini ke bawah: hanya bagian tebal (betis, sepatu) yang bertahan
BARIS_LANTAI, LUM_LANTAI = 1370, 175   # mulai baris ini, hanya piksel gelap (sepatu, celana) dihitung
TINGGI = 1.80
AMBANG = 11.0                      # selisih warna (maks. antar kanal) dari model latar

im = Image.open(SRC).convert("RGB")
a = np.asarray(im).astype(float)
H, W, _ = a.shape

# ---------------------------------------------------------------- model latar
yy, xx = np.mgrid[0:H, 0:W]
u = (xx / (W - 1)) * 2 - 1
v = (yy / (H - 1)) * 2 - 1
DERAJAT = 6


def fitur(u_, v_):
    kol = []
    for i in range(DERAJAT + 1):
        for j in range(DERAJAT + 1 - i):
            kol.append((u_ ** i) * (v_ ** j))
    return np.stack(kol, -1)


# contoh latar: celah antar tampak dan tepi, kecuali baris judul dan label
ok = np.zeros((H, W), bool)
for c0, c1 in ((0, 110), (820, 1000), (1580, 1790), (2640, W)):
    ok[160:1440, c0:c1] = True
ok[:, :] &= True
sub = ok[::3, ::3]
F = fitur(u[::3, ::3][sub], v[::3, ::3][sub])
model = np.zeros_like(a)
Fall = fitur(u.reshape(-1), v.reshape(-1))
for k in range(3):
    y = a[::3, ::3, k][sub]
    keep = np.ones(len(y), bool)
    for _ in range(6):                                 # buang pencilan (garis pemandu, grid lantai)
        coef, *_ = np.linalg.lstsq(F[keep], y[keep], rcond=None)
        res = np.abs(F @ coef - y)
        keep = res < max(3.0, 2.5 * res[keep].std())
    model[..., k] = (Fall @ coef).reshape(H, W)
    print("kanal", k, "sisa galat latar:", round(float(res[keep].std()), 2))

selisih = np.abs(a - model).max(2)
fg = selisih > AMBANG
fg[:BARIS_KEPALA, :] = selisih[:BARIS_KEPALA, :] > AMBANG_KEPALA   # helm putih hampir sama terang dengan latar
# dekat lantai: sorot dan garis kisi berwarna terang, sepatu dan kaki celana gelap
lum = a.mean(2)
fg[BARIS_LANTAI:, :] &= lum[BARIS_LANTAI:, :] < LUM_LANTAI
m = Image.fromarray((fg * 255).astype("uint8"))
m = m.filter(ImageFilter.MinFilter(7)).filter(ImageFilter.MaxFilter(7))        # buang garis tipis dan titik
m = m.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.MinFilter(7))        # tutup celah kecil

mk = np.zeros((H, W), bool)
for nama, (x, y) in BIJI.items():
    t = m.copy()
    if t.getpixel((x, y)) != 255:
        sys.exit("biji %s tidak di dalam siluet" % nama)
    ImageDraw.floodfill(t, (x, y), 128)
    mk |= np.asarray(t) == 128
mk[BARIS_TELAPAK_MAKS:, :] = False
# serpihan bayangan lantai di samping sepatu: pembukaan besar hanya di area kaki (sepatu tebal, serpihan tipis)
kaki = Image.fromarray((mk * 255).astype("uint8")).copy()
kaki = kaki.filter(ImageFilter.MinFilter(45)).filter(ImageFilter.MaxFilter(45))
mk[BARIS_SEPATU:, :] = (np.asarray(kaki) > 128)[BARIS_SEPATU:, :] & mk[BARIS_SEPATU:, :]
# isi lubang di dalam siluet, per tampak dengan tepi kosong (kisi lantai tidak boleh menutup latar jadi "lubang")
for c0, c1 in VIEWS.values():
    p = np.pad(mk[:, c0:c1], 1)
    t = Image.fromarray((p * 255).astype("uint8")).copy()      # .copy(): tanpa ini floodfill tidak menulis (buffer numpy)
    ImageDraw.floodfill(t, (0, 0), 128)
    mk[:, c0:c1] = (np.asarray(t) != 128)[1:-1, 1:-1]

# ---- Khusus Ranggalawe: sarung pedang di tampak samping menjorok jauh ke belakang (ujungnya ~0,5 m di belakang badan) dan gagangnya
# ke depan sabuk. Irisan siluet akan membuatnya lempengan selebar kaki/badan. Sarung "menempel di badan": potong siluet SAMPING
# pada kedalaman badan (tampak depan/belakang tetap utuh, sarung tetap terlihat di tekstur). Koordinat piksel gambar asli.
CLIP_BELAKANG = (1225, 590, 1165)     # x terjauh ke belakang (kiri gambar), baris atas, baris bawah
CLIP_DEPAN = (1484, 634, 845)         # x terjauh ke depan (kanan gambar), baris atas, baris bawah
xb, ra, rb = CLIP_BELAKANG
c0s, c1s = VIEWS["samping"]
mk[ra:rb, c0s:xb] = False
xf, ra2, rb2 = CLIP_DEPAN
mk[ra2:rb2, xf:c1s] = False
t = Image.fromarray((mk[:, c0s:c1s] * 255).astype("uint8")).copy()     # buang serpihan yang terputus dari badan
ImageDraw.floodfill(t, (BIJI["samping"][0] - c0s, BIJI["samping"][1]), 128)
mk[:, c0s:c1s] = np.asarray(t) == 128

info = {}
tinggi_px = []
for nama, (c0, c1) in VIEWS.items():
    rows = np.where(mk[:, c0:c1].any(1))[0]
    info[nama] = {"c0": c0, "c1": c1, "top": int(rows.min()), "bot": int(rows.max())}
    tinggi_px.append(rows.max() - rows.min())
S = float(np.mean(tinggi_px)) / TINGGI
print("tinggi px tiap tampak:", tinggi_px, "skala px/m:", round(S, 1))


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
for nama, (c0, c1) in VIEWS.items():
    vv = info[nama]
    r0, r1 = vv["top"] - 20, vv["bot"] + 25
    crop = rgb[r0:r1, c0:c1]
    mask = mk[r0:r1, c0:c1]
    erod = np.asarray(Image.fromarray((mask * 255).astype("uint8")).filter(ImageFilter.MinFilter(11))) > 128
    Image.fromarray(isi_latar(crop, erod)).save(os.path.join(OUT, nama + ".png"))
    npz[nama] = mask
    base = vv["bot"] - r0
    zr = [int(base - 0.35 * S), int(base - 0.05 * S)]     # tungkai bawah: sarung (ujungnya di z~0,4) tak boleh menggeser pusat
    kol = np.where(mask[zr[0]:zr[1]].any(0))[0]
    vv.update({"r0": int(r0), "base": int(base), "w": int(c1 - c0), "h": int(r1 - r0),
               "pusat": float((kol.min() + kol.max()) / 2.0)})
np.savez_compressed(os.path.join(OUT, "siluet.npz"), **npz)
json.dump({"skala": S, "tinggi": TINGGI, "tampak": info}, open(os.path.join(OUT, "metrik.json"), "w"), indent=1)

# diagnostik: siluet dan batas di atas gambar asli (untuk dilihat manusia)
diag = im.copy()
edge = mk & ~np.asarray(Image.fromarray((mk * 255).astype("uint8")).filter(ImageFilter.MinFilter(5))).astype(bool)
d_arr = np.asarray(diag).copy()
d_arr[edge] = (255, 0, 0)
Image.fromarray(d_arr).save(os.path.join(OUT, "diagnostik.png"))
print(json.dumps(info, indent=1))
