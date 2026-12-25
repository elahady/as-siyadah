# Status: model Warga (25 Desember 2026, PC rumah)

Warga (entri 1 di [DESKRIPSI-KARAKTER.md](../DESKRIPSI-KARAKTER.md)) dibuat dari lembar acuan pemilik `docs/grafis/referensi-warga.png` ("CIVILIAN FIELD WORKER", 2720x1530) dengan metode baku [METODE-MODEL-KARAKTER.md](../METODE-MODEL-KARAKTER.md): bentuk dari irisan siluet, tekstur dari proyeksi foto tiga tampak, rangka 16 tulang, empat animasi.

## Berkas

| Berkas | Isi |
|---|---|
| `docs/grafis/referensi-warga.png` | Lembar acuan dari pemilik (tidak diubah). |
| `seni/blender/siapkan_acuan_warga.py` | Menyiapkan data acuan ke `seni/blender/acuan/warga/` (`py -3.11 seni/blender/siapkan_acuan_warga.py`). |
| `seni/blender/warga.py` | Salinan `prajurit.py` dengan data Warga (titik sendi, potongan warna tim, folder acuan) dan opsi `--tajam`. |
| `unity/AsSiyadah/Assets/Models/Warga/warga.fbx` | Model penuh, 13,6 ribu segitiga, 4 mesh. |
| `unity/AsSiyadah/Assets/Models/Warga/warga-ringan.fbx` | Model ringan (`--segiempat 2400 --gabung`), 4,8 ribu segitiga, 1 renderer. |
| `docs/grafis/pilot-warga-*.png` | Pratinjau 5 sudut (depan, depan 3/4, samping, belakang 3/4, atas). |

Perintah ulang:

```
py -3.11 seni/blender/siapkan_acuan_warga.py
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/warga.py -- --fbx unity/AsSiyadah/Assets/Models/Warga/warga.fbx --render <folder>
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/warga.py -- --fbx unity/AsSiyadah/Assets/Models/Warga/warga-ringan.fbx --segiempat 2400 --gabung
```

## Hasil ukur

- `UKUR zmin=-0.009 zmax=1.805` (kaki menapak, tinggi 1,8 m). `BOBOT otomatis: grup 17 kosong: []` (bobot otomatis Blender berhasil, cadangan tidak dipakai).
- Skala acuan 677 piksel per meter (karakter setinggi ±1220 piksel pada lembar 2720x1530).
- FBX diimpor ulang di Blender: klip `Diam-loop` (49 bingkai), `Jalan-loop` (25), `Serang` (22), `Mati` (26). Pose Jalan, Serang, Mati dirender dan diperiksa: kaki berayun, badan membungkuk, rebah; tidak ada kulit melar yang mencolok.
- Warna tim (`WARNA_TIM`): garis di puncak helm dan pelat di atas ransel (dua potongan). Tanpa emblem dada, karena dada Warga memuat kartu pengenal dan kantong rompi dari acuan.

## Beda dengan lembar prajurit (yang harus diketahui untuk lembar berikutnya)

1. **Latar:** gradien kebiruan dengan "cahaya" lebih putih di tengah, plus garis pemandu, kisi lantai, dan label. **Helm putih hampir sama terang dengan latar**, jadi ambang lama (`lum > 205` dan `sat < 18`) menghilangkan helm. Ambang "kebiruan" (B-R >= 5) juga gagal di tengah lembar (tampak samping bocor jadi bulatan besar). Yang bekerja: **model latar halus** (polinomial derajat 6 per kanal warna, dicocokkan pada piksel latar di antara tampak, pencilan dibuang berulang), karakter = piksel dengan selisih > 11 dari model (> 5,5 di baris kepala, area helm). Sisa galat model pada latar ±0,6.
2. **Pembersihan:** pembukaan morfologis 7 piksel membuang garis pemandu, `floodfill` dari biji di badan membuang label dan garis lantai, pembukaan 45 piksel di area kaki (baris >= 1300) membuang serpihan bayangan lantai, dan di baris >= 1370 hanya piksel gelap (sepatu, celana) dihitung karena sorot lantai terang.
3. **Jebakan `floodfill`:** `ImageDraw.floodfill` pada gambar hasil `Image.fromarray(...)` **tidak menulis apa-apa** (buffer numpy); panggil `.copy()` dulu. Akibatnya pengisian lubang diam-diam gagal dan siluet jadi seluruh gambar.
4. **Pengisian lubang** dilakukan per tampak dengan tepi kosong (`np.pad`), karena kisi lantai menyambung ketiga tampak dan menutup latar menjadi "lubang".
5. Titik sendi diukur dari gambar depan dan samping dengan **kisi meter** yang digambar di atas potongan acuan (lebih cepat dan tepat daripada menebak): `LENGAN = (0,23;1,40) (0,318;1,12) (0,393;0,88) (0,44;0,74)`, `KAKI = (0,11;0,90) (0,125;0,50) (0,175;0,20)`.

## Cacat yang diketahui (sama dengan prajurit)

- Pada sudut ±45° tampak "tubuh kedua" (foto samping menempel di sisi badan yang datar). `--tajam 24` (dari bawaan 8) menyempitkan zona campur tetapi tidak menghilangkannya; bawaan tidak diubah.
- Permukaan atas (puncak helm, bahu, atas ransel) bertekstur memanjang; potongan warna tim sengaja ditaruh di situ.
- Sarung tangan di sabuk dan kantong pinggang ikut menjadi satu dengan badan (tertekstur dari foto, tidak terpisah).
- Pose Serang masih memutar dan menyentak badan, belum membidik (sama dengan prajurit; Warga tidak bersenjata jadi cukup).

## Belum

- Prefab, `Animator controller`, material `Seragam`/`WARNA_TIM`, dan `WarnaTim` untuk Warga di Unity (`PembangunAset.cs` baru mengenal prajurit); `.meta` FBX dibuat Unity saat Editor dibuka.
- Dilihat di kamera game nyata dan diuji pertempuran; pemilik belum menilai hasilnya.
- Varian laki-laki dan perempuan (pertanyaan terbuka di DESKRIPSI-KARAKTER.md).

## Pembaruan klip Mati (25 Desember 2026)

Klip `Mati` lama menenggelamkan badan (turun -0,2 m dan lengan diayun ke bawah menembus lantai). Diperbaiki di `warga.py` (MATI_TURUN 0,16 dan lengan -30/-40); FBX penuh dan ringan dibangun ulang. Titik terendah mesh pada bingkai 26 sesudah impor FBX kini sekitar 0 (sebelumnya -0,31). Rincian di `docs/METODE-MODEL-KARAKTER.md` bagian 6.
