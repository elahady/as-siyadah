"""Menyiapkan data dari lembar acuan Nyai Ageng Pinatih (docs/referensi-karakter/referensi-nyai-ageng-pinatih.jpeg)
untuk nyai_ageng_pinatih.py.

Jalankan dengan Python biasa (butuh Pillow dan numpy; di PC ini `py -3.11`), sekali saja bila gambar acuan berubah:
  py -3.11 seni/blender/siapkan_acuan_nyai_ageng_pinatih.py

Hasil di seni/blender/acuan/nyai_ageng_pinatih/: depan.png, samping.png, belakang.png (latar diisi warna tepi supaya
tidak bocor saat diproyeksikan), siluet.npz (topeng biner tiap tampak), metrik.json (skala piksel per meter dan titik
acuan), diagnostik.png (tepi siluet merah di atas lembar; jangan dikomit). Tinggi karakter dianggap 1,80 m (sampai
puncak sanggul; tusuk konde yang menjorok tipis dibuang pembukaan morfologis). Kanan karakter = kiri gambar pada
tampak depan.

Sama dengan siapkan_acuan_warga.py (latar gradien dimodelkan polinomial derajat 6 per kanal; karakter = selisih dari
model), dengan dua penyesuaian untuk lembar ini: (1) di baris lantai (kisi lantai terang) karakter ditentukan oleh
piksel gelap atau kemerahan (krem batik di tepi kain), bukan oleh model latar; (2) kain panjang menutup kaki sampai
±0,2 m dari tanah, jadi kaki hanya terpisah di bagian sepatu bot.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageFilter, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "..", "..", "docs", "referensi-karakter", "referensi-nyai-ageng-pinatih.jpeg")
OUT = os.path.join(HERE, "acuan", "nyai_ageng_pinatih")
os.makedirs(OUT, exist_ok=True)

# kolom tiap tampak (piksel pada gambar asli 2720x1530) dan biji di badan untuk memisahkan dari garis dan label
VIEWS = {"depan": (110, 1010), "samping": (1100, 1700), "belakang": (1800, 2700)}
BIJI = {"depan": (520, 600), "samping": (1370, 640), "belakang": (2215, 600)}
BARIS_TELAPAK_MAKS = 1434          # di bawah ini hanya label dan lantai
AMBANG_KEPALA, BARIS_KEPALA = 8.0, 330   # ambang lebih peka di area kepala (garis pemandu tipis dibuang pembukaan)
BARIS_LANTAI = 1215                # dari baris ini kisi lantai terang muncul: hanya piksel gelap atau kemerahan dihitung
LUM_LANTAI, RB_LANTAI = 172, 7
BARIS_SEPATU = 1320                # dari baris ini ke bawah: hanya bagian tebal (sepatu bot) yang bertahan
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
for c0, c1 in ((0, 150), (860, 1190), (1560, 1760), (2560, W)):
    ok[170:1205, c0:c1] = True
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
np.savez_compressed(os.path.join(OUT, "siluet.npz"), **npz)
json.dump({"skala": S, "tinggi": TINGGI, "tampak": info}, open(os.path.join(OUT, "metrik.json"), "w"), indent=1)

# diagnostik: siluet dan batas di atas gambar asli (untuk dilihat manusia)
diag = im.copy()
edge = mk & ~np.asarray(Image.fromarray((mk * 255).astype("uint8")).filter(ImageFilter.MinFilter(5))).astype(bool)
d_arr = np.asarray(diag).copy()
d_arr[edge] = (255, 0, 0)
Image.fromarray(d_arr).save(os.path.join(OUT, "diagnostik.png"))
print(json.dumps(info, indent=1))
