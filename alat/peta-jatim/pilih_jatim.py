"""Pilih 38 kabupaten/kota Jawa Timur dari GeoJSON batas wilayah Indonesia (geoBoundaries ADM2, sumber BPS,
lisensi CC BY 3.0 IGO) lalu hitung daerah yang bertetangga.

Keluaran (folder data/):
  jatim-38.geojson   : 38 fitur, properti 'kunci' (kunci game) dan 'nama'
  tetangga.json      : {kunci: [kunci tetangga terurut]} untuk daftar tetangga yang berbagi garis batas darat,
                       ditambah jembatan Suramadu (bangkalan <-> surabaya)

Jalankan: python pilih_jatim.py
"""
import json
import os
import sys

from shapely.geometry import shape, mapping

AKAR = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(AKAR, "data")
SUMBER = os.path.join(DATA, "idn-adm2-sederhana.geojson")

# nama di berkas sumber -> kunci game
KUNCI = {
    # kabupaten (29)
    "Bangkalan": "bangkalan", "Banyuwangi": "banyuwangi", "Blitar": "blitar", "Bojonegoro": "bojonegoro",
    "Bondowoso": "bondowoso", "Gresik": "gresik", "Jember": "jember", "Jombang": "jombang", "Kediri": "kediri",
    "Lamongan": "lamongan", "Lumajang": "lumajang", "Madiun": "madiun", "Magetan": "magetan", "Malang": "malang",
    "Mojokerto": "mojokerto", "Nganjuk": "nganjuk", "Ngawi": "ngawi", "Pacitan": "pacitan", "Pamekasan": "pamekasan",
    "Pasuruan": "pasuruan", "Ponorogo": "ponorogo", "Probolinggo": "probolinggo", "Sampang": "sampang",
    "Sidoarjo": "sidoarjo", "Situbondo": "situbondo", "Sumenep": "sumenep", "Trenggalek": "trenggalek",
    "Tuban": "tuban", "Tulungagung": "tulungagung",
    # kota (9)
    "Kota Batu": "kota_batu", "Kota Blitar": "kota_blitar", "Kota Kediri": "kota_kediri", "Kota Madiun": "kota_madiun",
    "Kota Malang": "kota_malang", "Kota Mojokerto": "kota_mojokerto", "Kota Pasuruan": "kota_pasuruan",
    "Kota Probolinggo": "kota_probolinggo", "Kota Surabaya": "surabaya",
}
JEMBATAN = [("bangkalan", "surabaya")]  # Suramadu: satu-satunya penghubung Madura dengan daratan Jawa
# kotak pembatas kasar Jawa Timur (bujur, lintang) untuk membuang nama kembar di provinsi lain
KOTAK = (110.8, -9.0, 117.0, -4.5)


def main():
    g = json.load(open(SUMBER, encoding="utf-8"))
    pilih = {}
    for f in g["features"]:
        nama = f["properties"]["shapeName"]
        if nama not in KUNCI:
            continue
        geo = shape(f["geometry"])
        x0, y0, x1, y1 = geo.bounds
        if x0 < KOTAK[0] or y0 < KOTAK[1] or x1 > KOTAK[2] or y1 > KOTAK[3]:
            print("dilewati (di luar kotak Jatim):", nama, geo.bounds)
            continue
        kunci = KUNCI[nama]
        if kunci in pilih:
            sys.exit("nama kembar di Jatim: " + nama)
        pilih[kunci] = (nama, geo)
    kurang = sorted(set(KUNCI.values()) - set(pilih))
    if kurang:
        sys.exit("tidak ditemukan: %s" % kurang)
    print("terpilih:", len(pilih))

    fitur = [
        {"type": "Feature", "properties": {"kunci": k, "nama": n}, "geometry": mapping(geo)}
        for k, (n, geo) in sorted(pilih.items())
    ]
    json.dump({"type": "FeatureCollection", "features": fitur}, open(os.path.join(DATA, "jatim-38.geojson"), "w", encoding="utf-8"))

    # tetangga: garis batas bersinggungan sepanjang minimal ~1 km (0.01 derajat), atau jarak antartepi sangat kecil
    tetangga = {k: set() for k in pilih}
    kunci = sorted(pilih)
    for i, a in enumerate(kunci):
        for b in kunci[i + 1:]:
            ga, gb = pilih[a][1], pilih[b][1]
            if ga.distance(gb) > 0.004:
                continue
            panjang = ga.buffer(0.004).intersection(gb.buffer(0.004)).length
            if panjang >= 0.01:
                tetangga[a].add(b)
                tetangga[b].add(a)
    for a, b in JEMBATAN:
        tetangga[a].add(b)
        tetangga[b].add(a)
    hasil = {k: sorted(v) for k, v in tetangga.items()}
    json.dump(hasil, open(os.path.join(DATA, "tetangga.json"), "w", encoding="utf-8"), indent=1)
    sepi = [k for k, v in hasil.items() if not v]
    print("tanpa tetangga:", sepi)
    for k in sorted(hasil):
        print("%-17s %s" % (k, ", ".join(hasil[k])))


if __name__ == "__main__":
    main()
