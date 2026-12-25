# Peta Jawa Timur 38 daerah (geometri dan tampilan)

Status: selesai di cabang `unity-jatim-geo`. Menggantikan peta enam daerah buatan tangan.

## Yang dibuat

| Berkas | Isi |
|---|---|
| `alat/peta-jatim/data/jatim-38.geojson` | 38 fitur (properti `kunci`, `nama`) dari geoBoundaries ADM2 (BPS), CC BY 3.0 IGO |
| `alat/peta-jatim/pilih_jatim.py` | memilih 38 daerah dari GeoJSON Indonesia (sumber mentah 10 MB di-gitignore) dan mendeteksi tetangga awal |
| `alat/peta-jatim/tetangga.py` | audit tetangga: tabel koreksi (HAPUS/TAMBAH + alasan), pemeriksaan graf, tulis `Scripts/Inti/TetanggaJatim.cs` |
| `alat/peta-jatim/buat_peta.py` | pipeline poligon, tulis `Scripts/Kampanye/DataPetaJatim.cs` (dan memanggil `tetangga.py`) |
| `alat/peta-jatim/pratinjau.py` | pratinjau PNG cepat dengan PIL |
| `Scripts/Kampanye/GeometriPeta.cs` | API geometri: `Kunci`, `Titik`, `Cincin`, `Poligon`, `Segitiga`, `Ruas`, `Pusat`, `Jari`, `LebarMendatar`, `Transformasi`, `DaerahDi` |
| `Scripts/Kampanye/GambarPeta.cs` | gambar uGUI, label, klik |
| `Assets/Tests/Peradaban/UjiPetaJatim.cs` | uji geometri, graf tetangga, klik, label |
| `Assets/Tests/Tampilan/TangkapanPeta.cs` | tangkapan layar (`[Explicit]`) |
| `docs/grafis/unity-peta-jatim-*.png` | hasil tangkapan layar |

## Membuat ulang data

```
python alat/peta-jatim/buat_peta.py      # butuh shapely >= 2.1 dan numpy
python alat/peta-jatim/pratinjau.py keluaran.png 1800
```

Jika `jatim-38.geojson` perlu dibuat ulang: unduh GeoJSON ADM2 Indonesia (API geoBoundaries `gbOpen/IDN/ADM2`, `simplifiedGeometryGeoJSON`) ke `data/idn-adm2-sederhana.geojson`, lalu `python pilih_jatim.py`.

## Keputusan

- **Daratan utama saja.** Tiap daerah hanya bagian terluasnya; Bawean, Kangean, Masalembu, pulau kecil Sumenep/Probolinggo/Jember/Malang/Banyuwangi dibuang. Pulau Madura (daratan Sumenep) tetap. Lubang yang tidak ditempati daerah lain (bagian terpisah Kota Madiun seluas 0,3 km2 yang ikut terbuang) diisi lagi oleh induknya, supaya tidak ada celah.
- **Proyeksi** persamaan-persegi dengan koreksi cos(-7,6 derajat); lebar peta 2000 satuan, tinggi 1103,3, y ke bawah, koordinat dari pojok kiri atas (kode game).
- **Penyederhanaan topologis**: `shapely.coverage_simplify` (toleransi 3,4 satuan) menyederhanakan garis batas bersama sekali, jadi dua daerah bertetangga memakai garis yang persis sama; dibulatkan ke 0,1 satuan lalu `coverage_is_valid` diperiksa lagi. Hasil: 3.238 titik (rata-rata 85 per daerah).
- **Enklaf = lubang.** Kota Blitar, Kota Kediri, Kota Malang, dan Kota Mojokerto adalah lubang di kabupaten induknya (cincin kedua). Isian memakai segitiga constrained Delaunay dari generator (`shapely.constrained_delaunay_triangles`), jadi pemotongan telinga tidak dipakai lagi (`Triangulasi` dihapus). Klik memakai segitiga: lubang tidak mengembalikan induknya. Kota Madiun menyentuh Kab. Magetan (1,1 km), jadi bukan lubang.
- **Kota kecil** (jari-jari terdalam di bawah 11 piksel layar): penanda titik di tengahnya, label "Kota X" di sampingnya (kanan, kiri, bawah, atas; yang pertama bebas tumpukan), dan klik dalam lingkaran 11 piksel di sekitar pusatnya mengembalikan kota itu (mengalahkan induk dan laut).
- **Label**: titik terdalam poligon (polylabel, hormati lubang), bukan rata-rata sudut. Nama di dalam daerah bila muat (huruf 9 sampai 30); ditata serakus (terpilih, daerah besar, kota kecil); label yang bertumpuk dengan yang lebih penting disembunyikan, yang terpilih selalu tampil. Awalan "Kab. " dari `Data.Daerah` dibuang di peta.
- **Warna isian**: milikmu merah, bisa diserang kuning jingga, terkunci abu-abu kebiruan, ditambah 6 sampai 10 persen warna daerah dari `Data.Daerah`; terpilih lebih terang dan bergaris putih; batas dalam gelap tipis, pantai terang.
- Peta mengisi 97 persen ruangnya (`IsiRuang`), di tengah, rasio terjaga.

## Audit tetangga

Deteksi geometri menghasilkan 71 pasang. Koreksi (di `tetangga.py`, dengan alasan):

- **Dihapus**: `kota_mojokerto`-`sidoarjo` (Kota Mojokerto dikelilingi Kab. Mojokerto; sentuhan 0,4 km hanya efek penyederhanaan).
- **Ditambah**: `bangkalan`-`surabaya` (Jembatan Suramadu, satu-satunya penghubung non-darat).
- **Dipertahankan walau pendek** (batas kecamatan nyata): kota_madiun-magetan, bojonegoro-jombang, malang-mojokerto, bondowoso-probolinggo, kota_batu-pasuruan, jombang-malang, lamongan-mojokerto, malang-probolinggo, nganjuk-ponorogo, nganjuk-tulungagung. Semuanya diuji tetap berbatasan di peta (lebih dari 4 satuan).

Hasil: 70 pasang, simetris, satu komponen, tanpa daerah sepi. Uji `UjiPetaJatim` juga memastikan tidak ada pasangan yang berbagi garis batas tetapi tidak terdaftar.

## Keterbatasan

- Batas disederhanakan (toleransi sekitar 0,7 km); bukan peta survei. Garis pantai kasar di selatan Banyuwangi dan Trenggalek.
- Pulau-pulau dibuang: Bawean (Gresik) dan kepulauan Sumenep tidak muncul. Tidak ada wilayah laut atau Pulau Jawa di luar Jatim.
- Di jendela 1000x640 (kanvas 1600x1024 satuan) peta mengecil dan huruf terkecil (9 satuan kanvas) hanya sekitar 6 piksel; sebagian label kota kecil tersembunyi sampai dipilih. Uji klik memakai lingkaran 11 piksel untuk kota kecil sehingga tetap bisa dibidik.
- Kota Madiun tidak selalu berlabel (bertabrakan dengan "Madiun"); muncul bila dipilih.
- Panjang batas bersama terpendek di peta untuk tetangga darat: 5,7 satuan (kota_madiun-magetan).

## Temuan sampingan

`GambarPeta` (Graphic buatan sendiri) tidak mendapat `CanvasRenderer` otomatis di Unity 6000.7 lewat `AddComponent`, sehingga peta tidak tergambar sama sekali dan konsol penuh `MissingComponentException ... CanvasRenderer ... PetaDaerah` (catatan lama di CLAUDE.md). Kini `GambarPeta` memakai `[RequireComponent(typeof(CanvasRenderer))]` dan menambahkannya sendiri di `Awake`. Graphic buatan sendiri lain perlu perlakuan sama.
