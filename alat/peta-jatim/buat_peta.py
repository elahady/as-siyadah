"""Membuat bentuk peta kampanye 38 kabupaten/kota Jawa Timur dari data/jatim-38.geojson (geoBoundaries ADM2, sumber BPS,
CC BY 3.0 IGO) -> Scripts/Kampanye/DataPetaJatim.cs, lalu daftar tetangga (tetangga.py) -> Scripts/Inti/TetanggaJatim.cs.

Langkah:
  1. Ambil hanya daratan utama tiap daerah (bagian terluas): pulau-pulau terpencil dibuang supaya peta tidak melebar
     (Bawean, Kangean, Masalembu, pulau kecil Sumenep/Probolinggo/Jember/Malang, dan lain-lain). Pulau Madura tetap ada.
  2. Proyeksi persamaan-persegi dengan koreksi cos(lintang tengah -7,6 derajat); lebar peta 2000 satuan (x dari -1000 ke 1000),
     tinggi mengikuti rasio asli, sumbu y ke bawah. Koordinat peta dalam kode game dimulai dari 0 (x + 1000).
  3. Penyederhanaan TOPOLOGIS: shapely.coverage_simplify menyederhanakan garis batas bersama sekali saja, jadi dua daerah
     bertetangga memakai garis yang persis sama (tanpa celah atau tumpang tindih). Dibulatkan ke 0,1 satuan lalu diperiksa ulang.
  4. Segitiga isian dari constrained Delaunay (menangani lubang = enklaf: Kota Blitar, Kota Kediri, Kota Madiun, Kota Malang,
     Kota Mojokerto berada di dalam kabupaten induknya). Klik memakai segitiga, jadi kota enklaf tidak bocor ke induknya.
  5. Titik label: titik terdalam poligon (polylabel, memperhitungkan lubang), jari-jari lingkaran terbesar, dan lebar tali
     mendatar di titik itu.
  6. Audit tetangga (tetangga.py) dan periksa bahwa setiap pasangan tetangga benar-benar berbatasan di peta.

Jalankan: python buat_peta.py   (butuh shapely >= 2.1, numpy)
"""
import json
import math
import os
import sys

sys.dont_write_bytecode = True

import numpy as np
import shapely
from shapely.geometry import LineString, Polygon, shape
from shapely.ops import polylabel

AKAR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AKAR)
import tetangga  # noqa: E402
DATA = os.path.join(AKAR, "data")
ASSETS = os.path.normpath(os.path.join(AKAR, "..", "..", "unity", "AsSiyadah", "Assets"))
KELUAR_CS = os.path.join(ASSETS, "Scripts", "Kampanye", "DataPetaJatim.cs")

LINTANG_TENGAH = -7.6
LEBAR_PETA = 2000.0
TOLERANSI = 3.4     # satuan peta; menentukan jumlah titik (target total <= ~3500)
PEMBULATAN = 1      # desimal koordinat peta (0,1 satuan ~ 20 m)


def muat():
    g = json.load(open(os.path.join(DATA, "jatim-38.geojson"), encoding="utf-8"))
    geo, nama = {}, {}
    for f in g["features"]:
        s = shape(f["geometry"])
        bagian = list(s.geoms) if hasattr(s, "geoms") else [s]
        k = f["properties"]["kunci"]
        geo[k] = max(bagian, key=lambda p: p.area)   # daratan utama saja
        nama[k] = f["properties"]["nama"]
    assert len(geo) == 38
    isi_lubang_kosong(geo)
    return geo, nama


def isi_lubang_kosong(geo):
    """Lubang yang tidak ditempati daerah lain (mis. bagian terpisah Kota Madiun yang dibuang bersama pulau) diisi lagi oleh induknya,
    supaya tidak ada celah di peta. Lubang yang berisi daerah lain (enklaf kota) dipertahankan."""
    kunci = sorted(geo)
    for k in kunci:
        p = geo[k]
        if not p.interiors:
            continue
        lain = shapely.union_all([geo[j] for j in kunci if j != k])
        tetap = []
        for cincin in p.interiors:
            lubang = Polygon(cincin)
            if lubang.intersection(lain).area > 0.5 * lubang.area:
                tetap.append(cincin)
            else:
                print("lubang kosong diisi:", k, "(%.1f km2)" % (lubang.area * 111.0 * 111.0 * 0.99))
        geo[k] = Polygon(p.exterior, tetap)


def proyeksi(geo):
    batas = shapely.union_all(list(geo.values())).bounds
    minx, miny, maxx, maxy = batas
    c = math.cos(math.radians(LINTANG_TENGAH))
    skala = LEBAR_PETA / ((maxx - minx) * c)
    tinggi = (maxy - miny) * skala

    def f(a):
        return np.column_stack(((a[:, 0] - minx) * c * skala, (maxy - a[:, 1]) * skala))   # x dari 0, y ke bawah

    return {k: shapely.transform(p, f) for k, p in geo.items()}, tinggi


def bulatkan(p):
    return shapely.transform(p, lambda a: np.round(a, PEMBULATAN))


def cincin_titik(p):
    """Semua cincin (luar dulu, lalu lubang) tanpa titik penutup. Luar berlawanan arah jarum jam, lubang searah."""
    p = shapely.geometry.polygon.orient(p, 1.0)
    hasil = [list(p.exterior.coords)[:-1]]
    for i in p.interiors:
        hasil.append(list(i.coords)[:-1])
    return hasil


def segitiga(p, indeks):
    tri = shapely.constrained_delaunay_triangles(p)
    hasil = []
    luas = 0.0
    for t in tri.geoms:
        ks = list(t.exterior.coords)[:-1]
        assert len(ks) == 3
        hasil.extend(indeks[(round(x, 3), round(y, 3))] for x, y in ks)
        luas += t.area
    assert abs(luas - p.area) < 1e-3 * max(1.0, p.area), (luas, p.area)
    return hasil


def titik_label(p):
    pusat = polylabel(p, tolerance=0.05)
    jari = p.boundary.distance(pusat)
    garis = LineString([(pusat.x - 4000, pusat.y), (pusat.x + 4000, pusat.y)]).intersection(p)
    kiri, kanan = 0.0, 0.0
    bagian = list(garis.geoms) if hasattr(garis, "geoms") else [garis]
    for b in bagian:
        if b.is_empty or b.length == 0:
            continue
        x0, _, x1, _ = b.bounds
        if x0 - 1e-6 <= pusat.x <= x1 + 1e-6:
            kiri, kanan = pusat.x - x0, x1 - pusat.x
    return pusat.x, pusat.y, jari, kiri, kanan


def panjang_bersama(a, b):
    return a.boundary.intersection(b.boundary).length


def periksa_tetangga(poli, h):
    """Setiap pasangan tetangga harus berbatasan di peta (kecuali Suramadu); dan tidak ada batas bersama yang tidak terdaftar."""
    masalah = []
    kunci = sorted(poli)
    min_bersama = 1e9
    for i, a in enumerate(kunci):
        for b in kunci[i + 1:]:
            pj = panjang_bersama(poli[a], poli[b]) if poli[a].distance(poli[b]) < 1e-6 else 0.0
            terdaftar = b in h[a]
            if terdaftar and (a, b) != ("bangkalan", "surabaya"):
                min_bersama = min(min_bersama, pj)
                if pj < 4.0:
                    masalah.append("tetangga terlalu pendek di peta (%.2f satuan): %s-%s" % (pj, a, b))
            elif not terdaftar and pj > 0.5:
                masalah.append("berbatasan di peta tetapi tidak terdaftar (%.2f satuan): %s-%s" % (pj, a, b))
    return masalah, min_bersama


def f(x):
    s = ("%." + str(PEMBULATAN) + "f") % x
    if s.endswith(".0"):
        s = s[:-2]
    if s in ("-0", ""):
        s = "0"
    return s + "f"


KEPALA = """// DIBUAT OLEH alat/peta-jatim (buat_peta.py), jangan disunting tangan.
// Batas wilayah: geoBoundaries ADM2 (sumber BPS), lisensi CC BY 3.0 IGO. https://www.geoboundaries.org/
// Daratan utama saja (pulau terpencil dibuang), disederhanakan secara topologis (garis batas bersama persis berimpit),
// proyeksi persamaan-persegi, lebar %(lebar)s satuan, y ke bawah. Koordinat dimulai dari pojok kiri atas peta.
using System.Collections.Generic;

namespace AsSiyadah.Kampanye
{
    /// <summary>Bentuk satu kabupaten/kota: titik semua cincin, segitiga isian, dan letak label.</summary>
    public sealed class BentukDaerah
    {
        public readonly string Nama;
        /// <summary>x,y datar semua cincin berurutan (cincin pertama = luar, sisanya lubang/enklaf), tanpa titik penutup.</summary>
        public readonly float[] Titik;
        /// <summary>Jumlah titik tiap cincin.</summary>
        public readonly int[] Cincin;
        /// <summary>Indeks titik (bukan indeks float) tiga-tiga: segitiga isian (menghormati lubang).</summary>
        public readonly int[] Segitiga;
        /// <summary>Titik terdalam poligon (letak label), jari-jari lingkaran terbesar, dan jarak ke tepi kiri/kanan sepanjang garis mendatar.</summary>
        public readonly float PusatX, PusatY, Jari, KiriMendatar, KananMendatar;

        public BentukDaerah(string nama, float[] titik, int[] cincin, int[] segitiga, float pusatX, float pusatY, float jari, float kiri, float kanan)
        {
            Nama = nama; Titik = titik; Cincin = cincin; Segitiga = segitiga;
            PusatX = pusatX; PusatY = pusatY; Jari = jari; KiriMendatar = kiri; KananMendatar = kanan;
        }
    }

    public static class DataPetaJatim
    {
        public const float Lebar = %(lebar)sf;
        public const float Tinggi = %(tinggi)sf;

        public static readonly IReadOnlyDictionary<string, BentukDaerah> Daerah = Buat();

        private static Dictionary<string, BentukDaerah> Buat()
        {
            var d = new Dictionary<string, BentukDaerah>();
"""
EKOR = """            return d;
        }
    }
}
"""


def tulis_cs(poli, nama, tinggi, jalur=KELUAR_CS):
    baris = [KEPALA % {"lebar": f(LEBAR_PETA)[:-1], "tinggi": f(round(tinggi, 1))[:-1]}]
    total_titik = 0
    info = {}
    for k in sorted(poli):
        cinc = cincin_titik(poli[k])
        titik = [pt for c in cinc for pt in c]
        indeks = {(round(x, 3), round(y, 3)): i for i, (x, y) in enumerate(titik)}
        assert len(indeks) == len(titik), "titik kembar dalam " + k
        tri = segitiga(shapely.geometry.polygon.orient(poli[k], 1.0), indeks)
        px, py, jari, kiri, kanan = titik_label(poli[k])
        total_titik += len(titik)
        info[k] = (len(titik), len(tri) // 3, jari)
        baris.append(
            '            d["%s"] = new BentukDaerah("%s",\n'
            '                new[] { %s },\n'
            '                new[] { %s },\n'
            '                new[] { %s },\n'
            '                %s, %s, %s, %s, %s);\n'
            % (k, nama[k], ", ".join(f(v) for pt in titik for v in pt), ", ".join(str(len(c)) for c in cinc),
               ", ".join(str(i) for i in tri), f(px), f(py), f(jari), f(kiri), f(kanan))
        )
    baris.append(EKOR)
    with open(jalur, "w", encoding="utf-8", newline="\n") as fh:
        fh.write("".join(baris))
    return total_titik, info


def bangun(tol=TOLERANSI, tulis=True):
    geo, nama = muat()
    poli, tinggi = proyeksi(geo)
    kunci = sorted(poli)
    hasil = shapely.coverage_simplify([poli[k] for k in kunci], tol)
    hasil = [bulatkan(p) for p in hasil]
    assert shapely.coverage_is_valid(hasil), "coverage tidak valid setelah pembulatan"
    poli = dict(zip(kunci, hasil))
    for k, p in poli.items():
        assert p.geom_type == "Polygon" and p.is_valid and p.area > 1.0, k
    h = tetangga.bangun()
    masalah, min_b = periksa_tetangga(poli, h)
    print("titik total:", sum(len(cincin_titik(p)[0]) + sum(len(c) for c in cincin_titik(p)[1:]) for p in poli.values()),
          "| batas bersama terpendek (tetangga darat): %.1f satuan" % min_b)
    for m in masalah:
        print("MASALAH:", m)
    if tulis:
        tetangga.tulis_cs(h)
        total, info = tulis_cs(poli, nama, tinggi)
        print("DataPetaJatim.cs ditulis: %d titik, %d segitiga, tinggi %.1f" % (total, sum(v[1] for v in info.values()), tinggi))
        for k, v in sorted(info.items(), key=lambda kv: kv[1][0]):
            print("  %-17s titik=%3d segitiga=%3d jari=%.1f" % (k, v[0], v[1], v[2]))
    return poli, tinggi, nama, masalah


if __name__ == "__main__":
    poli, tinggi, nama, masalah = bangun()
    sys.exit(1 if masalah else 0)
