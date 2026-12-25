"""Menyiapkan data dari lembar acuan Roziq (docs/referensi-karakter/referensi-roziq.jpeg) untuk roziq.py.

  py -3.11 seni/blender/siapkan_acuan_roziq.py

Hasil di seni/blender/acuan/roziq/ (diagnostik.png jangan dikomit). Salinan siapkan_acuan_nyai_ageng_pinatih.py;
yang berbeda hanya kolom tampak, biji, dan baris lantai lembar ini.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageFilter, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "..", "..", "docs", "referensi-karakter", "referensi-roziq.jpeg")
OUT = os.path.join(HERE, "acuan", "roziq")
os.makedirs(OUT, exist_ok=True)

# kolom tiap tampak (piksel pada gambar asli 2576x1449) dan biji di badan untuk memisahkan dari garis dan label
VIEWS = {"depan": (200, 850), "samping": (1080, 1430), "belakang": (1730, 2380)}
BIJI = {"depan": (540, 500), "samping": (1280, 500), "belakang": (2052, 500)}
BARIS_TELAPAK_MAKS = 1365          # di bawah ini hanya label dan lantai
AMBANG_KEPALA, BARIS_KEPALA = 8.0, 330
BARIS_LANTAI = 1150                # dari baris ini kisi lantai terang muncul: hanya piksel gelap atau kemerahan dihitung
LUM_LANTAI, RB_LANTAI = 172, 14
BARIS_SEPATU = 1270                # dari baris ini ke bawah: hanya bagian tebal (sepatu bot) yang bertahan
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


# contoh latar: celah antar tampak dan tepi, kecuali baris judul dan lantai (kisi)
ok = np.zeros((H, W), bool)
for c0, c1 in ((0, 190), (860, 1070), (1450, 1720), (2390, W)):
    ok[150:1140, c0:c1] = True
sub = ok[::3, ::3]
F = fitur(u[::3, ::3][sub], v[::3, ::3][sub])
model = np.zeros_like(a)
Fall = fitur(u.reshape(-1), v.reshape(-1))
for k in range(3):
    y = a[::3, ::3, k][sub]
    keep = np.ones(len(y), bool)
    for _ in range(6):                                 # buang pencilan (garis pemandu)
        coef, *_ = np.linalg.lstsq(F[keep], y[keep], rcond=None)
        res = np.abs(F @ coef - y)
        keep = res < max(3.0, 2.5 * res[keep].std())
    model[..., k] = (Fall @ coef).reshape(H, W)
    print("kanal", k, "sisa galat latar:", round(float(res[keep].std()), 2))

selisih = np.abs(a - model).max(2)
fg = selisih > AMBANG
fg[:BARIS_KEPALA, :] = selisih[:BARIS_KEPALA, :] > AMBANG_KEPALA
# dekat lantai: model latar tak berlaku (kisi); karakter = gelap atau kemerahan (krem batik, kulit sepatu)
lum = a.mean(2)
rb = a[..., 0] - a[..., 2]
fg[BARIS_LANTAI:, :] = (lum[BARIS_LANTAI:, :] < LUM_LANTAI) | (rb[BARIS_LANTAI:, :] > RB_LANTAI)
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
kaki = kaki.filter(ImageFilter.MinFilter(25)).filter(ImageFilter.MaxFilter(25))
mk[BARIS_SEPATU:, :] = (np.asarray(kaki) > 128)[BARIS_SEPATU:, :] & mk[BARIS_SEPATU:, :]
# isi lubang di dalam siluet, per tampak dengan tepi kosong (kisi lantai tidak boleh menutup latar jadi "lubang")
for c0, c1 in VIEWS.values():
    p = np.pad(mk[:, c0:c1], 1)
    t = Image.fromarray((p * 255).astype("uint8")).copy()      # .copy(): tanpa ini floodfill tidak menulis (buffer numpy)
    ImageDraw.floodfill(t, (0, 0), 128)
    mk[:, c0:c1] = (np.asarray(t) != 128)[1:-1, 1:-1]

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
    zr = [int(base - 0.8 * S), int(base - 0.3 * S)]
    kol = np.where(mask[zr[0]:zr[1]].any(0))[0]
    vv.update({"r0": int(r0), "base": int(base), "w": int(c1 - c0), "h": int(r1 - r0),
               "pusat": float((kol.min() + kol.max()) / 2.0)})
# samping_badan.png: lengan dihapus dari tampak samping (diisi warna jaket di kiri-kanannya) untuk tekstur sisi badan;
# tanpa ini lengan tercetak dua kali (di lengan dan di rusuk). Poligon dalam piksel gambar asli.
LENGAN_SAMPING = [(1198, 560), (1272, 556), (1296, 640), (1330, 735), (1368, 800), (1366, 872), (1292, 874), (1284, 775),
                  (1250, 695), (1214, 655)]
c0, r0 = info["samping"]["c0"], info["samping"]["r0"]
gbr = np.asarray(Image.open(os.path.join(OUT, "samping.png")).convert("RGB")).astype(float)
# celah latar putih di antara tali tas, gulungan kertas, dan punggung ikut terisi sebagai "badan": warnai seperti jaket
y0, y1, x0, x1 = 600 - r0, 700 - r0, 1150 - c0, 1215 - c0
petak = gbr[y0:y1, x0:x1]
putih = (petak.mean(2) > 215) & (petak.max(2) - petak.min(2) < 14)
petak[putih] = (62, 58, 46)
Image.fromarray(gbr.astype("uint8")).save(os.path.join(OUT, "samping.png"))
hapus = Image.new("L", (gbr.shape[1], gbr.shape[0]), 0)
ImageDraw.Draw(hapus).polygon([(x - c0, y - r0) for x, y in LENGAN_SAMPING], fill=255)
hapus = np.asarray(hapus) > 128
for y in np.where(hapus.any(1))[0]:
    x = np.where(hapus[y])[0]
    kiri, kanan = gbr[y, x.min() - 14:x.min() - 2].mean(0), gbr[y, x.max() + 3:x.max() + 15].mean(0)
    t = ((x - x.min()) / max(1, x.max() - x.min()))[:, None]
    gbr[y, x] = kiri * (1 - t) + kanan * t
    if y + r0 >= 770:                       # setinggi tas: lanjutkan gambar tas di kirinya (cermin), bukan warna rata
        xt = x[x < 1318 - c0]
        gbr[y, xt] = gbr[y, 2 * x.min() - 3 - xt]
# sisi kepala: mata, hidung, dan lensa di depan telinga dihapus (diisi per baris dari pipi), kalau tidak sudut 45 derajat
# memperlihatkan "wajah kedua"
kulit = np.median(gbr[268 - r0:372 - r0, 1302 - c0:1316 - c0], axis=1)     # warna pipi per baris, dihaluskan tegak
kulit = np.stack([np.convolve(np.pad(kulit[:, k], 8, mode="edge"), np.ones(17) / 17, "valid") for k in range(3)], 1)
derau = np.random.default_rng(1).normal(0, 3.5, (len(kulit), 1400 - 1312, 1))
gbr[268 - r0:372 - r0, 1312 - c0:1400 - c0] = np.clip(kulit[:, None, :] + derau, 0, 255)
Image.fromarray(gbr.astype("uint8")).save(os.path.join(OUT, "samping_badan.png"))
np.savez_compressed(os.path.join(OUT, "siluet.npz"), **npz)
json.dump({"skala": S, "tinggi": TINGGI, "tampak": info}, open(os.path.join(OUT, "metrik.json"), "w"), indent=1)

# diagnostik: siluet dan batas di atas gambar asli (untuk dilihat manusia)
diag = im.copy()
edge = mk & ~np.asarray(Image.fromarray((mk * 255).astype("uint8")).filter(ImageFilter.MinFilter(5))).astype(bool)
d_arr = np.asarray(diag).copy()
d_arr[edge] = (255, 0, 0)
Image.fromarray(d_arr).save(os.path.join(OUT, "diagnostik.png"))
print(json.dumps(info, indent=1))
