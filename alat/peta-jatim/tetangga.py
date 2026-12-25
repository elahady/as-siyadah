"""Audit dan pembuatan daftar tetangga 38 kabupaten/kota Jawa Timur -> Scripts/Inti/TetanggaJatim.cs.

Langkah: (1) deteksi dari geometri (tetangga.json hasil pilih_jatim.py), (2) terapkan tabel koreksi di bawah
(hasil audit dengan pengetahuan geografi), (3) periksa graf (simetris, satu komponen, tidak ada yang sepi), (4) tulis C#.
"""
import json
import os

AKAR = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(AKAR, "data")
KELUAR_CS = os.path.normpath(os.path.join(AKAR, "..", "..", "unity", "AsSiyadah", "Assets", "Scripts", "Inti", "TetanggaJatim.cs"))

# ---- tabel koreksi (hasil audit) ------------------------------------------------------------------------------
# HAPUS: pasangan yang terdeteksi karena data batas disederhanakan, padahal di dunia nyata tidak berbatasan darat.
HAPUS = [
    # Kota Mojokerto dikelilingi seluruhnya oleh Kab. Mojokerto; "sentuhan" 0,4 km dengan Sidoarjo hanya efek penyederhanaan.
    ("kota_mojokerto", "sidoarjo", "Kota Mojokerto adalah enklaf Kab. Mojokerto; kontak 0,4 km ke Sidoarjo palsu"),
]
# TAMBAH: pasangan nyata yang tidak terdeteksi (jembatan dan lain-lain).
TAMBAH = [
    ("bangkalan", "surabaya", "Jembatan Suramadu: satu-satunya penghubung Madura dengan daratan Jawa"),
]
# DIPERTAHANKAN walau pendek (diperiksa dengan pengetahuan geografi, batas kecamatan nyata):
#   kota_madiun-magetan (2 km, barat Kota Madiun berbatasan dengan Kec. Maospati/Sukomoro, Magetan),
#   bojonegoro-jombang (3 km), malang-mojokerto (4 km), bondowoso-probolinggo (4 km), kota_batu-pasuruan (5 km),
#   jombang-malang (5,5 km, Wonosalam-Ngantang), lamongan-mojokerto (5 km), malang-probolinggo (5 km),
#   nganjuk-ponorogo (7 km), nganjuk-tulungagung (2 km, sekitar lereng Gunung Wilis).
# Syarat tambahan: pasangan ini harus tetap berbatasan di poligon peta akhir (diuji di UjiPetaJatim).

KUNCI = None  # diisi dari tetangga.json


def bangun():
    mentah = json.load(open(os.path.join(DATA, "tetangga.json"), encoding="utf-8"))
    pasangan = set()
    for a, v in mentah.items():
        for b in v:
            pasangan.add(tuple(sorted((a, b))))
    for a, b, _ in HAPUS:
        pasangan.discard(tuple(sorted((a, b))))
    for a, b, _ in TAMBAH:
        pasangan.add(tuple(sorted((a, b))))
    hasil = {k: set() for k in mentah}
    for a, b in pasangan:
        hasil[a].add(b)
        hasil[b].add(a)
    hasil = {k: sorted(v) for k, v in sorted(hasil.items())}
    periksa(hasil)
    return hasil


def periksa(h):
    assert len(h) == 38, len(h)
    for a, v in h.items():
        assert v, "tanpa tetangga: " + a
        for b in v:
            assert a in h[b], "tidak simetris %s-%s" % (a, b)
            assert a != b
    awal = next(iter(h))
    lihat, antre = {awal}, [awal]
    while antre:
        for t in h[antre.pop()]:
            if t not in lihat:
                lihat.add(t)
                antre.append(t)
    assert len(lihat) == 38, "graf tidak terhubung: " + str(sorted(set(h) - lihat))


KEPALA = """// DIBUAT OLEH alat/peta-jatim (buat_peta.py / tetangga.py), jangan disunting tangan.
// Batas wilayah: geoBoundaries ADM2 (sumber BPS), lisensi CC BY 3.0 IGO. https://www.geoboundaries.org/
using System.Collections.Generic;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Daftar tetangga 38 kabupaten/kota Jawa Timur: berbagi garis batas darat, ditambah jembatan Suramadu (bangkalan-surabaya).
    /// Hasil audit: deteksi geometri + tabel koreksi di alat/peta-jatim/tetangga.py. Graf simetris dan terhubung.
    /// </summary>
    public static class TetanggaJatim
    {
        public static readonly IReadOnlyDictionary<string, string[]> Daftar = new Dictionary<string, string[]>
        {
"""
EKOR = """        };

        public static string[] Untuk(string kunci) => Daftar[kunci];
    }
}
"""


def tulis_cs(h, jalur=KELUAR_CS):
    baris = [KEPALA]
    for k, v in h.items():
        baris.append('            { "%s", new[] { %s } },\n' % (k, ", ".join('"%s"' % t for t in v)))
    baris.append(EKOR)
    with open(jalur, "w", encoding="utf-8", newline="\n") as f:
        f.write("".join(baris))


if __name__ == "__main__":
    h = bangun()
    tulis_cs(h)
    print("tetangga ditulis:", sum(len(v) for v in h.values()) // 2, "pasang")
