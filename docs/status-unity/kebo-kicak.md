# Status: model Kebo Kicak (25 Desember 2026, PC rumah)

Kebo Kicak (pahlawan Jombang, entri 18 di [DESKRIPSI-KARAKTER.md](../DESKRIPSI-KARAKTER.md)) dibuat dari lembar acuan pemilik `docs/referensi-karakter/referensi-kebo-kicak.jpeg` ("KEBO KICAK (BRUTE WARRIOR)", 2720x1530) dengan metode baku [METODE-MODEL-KARAKTER.md](../METODE-MODEL-KARAKTER.md): bentuk dari irisan siluet, tekstur dari proyeksi foto tiga tampak, rangka 16 tulang, empat animasi.

## Berkas

| Berkas | Isi |
|---|---|
| `docs/referensi-karakter/referensi-kebo-kicak.jpeg` | Lembar acuan dari pemilik (tidak diubah). |
| `seni/blender/siapkan_acuan_kebo_kicak.py` | Menyiapkan data ke `seni/blender/acuan/kebo_kicak/` (`py -3.11 seni/blender/siapkan_acuan_kebo_kicak.py`). `diagnostik.png` jangan dikomit. |
| `seni/blender/kebo_kicak.py` | Salinan `teknisi.py` (opsi `--awalan`, `--anim Nama:bingkai`) dengan data Kebo Kicak. |
| `unity/AsSiyadah/Assets/Models/KeboKicak/kebo-kicak.fbx` | Model penuh, 13,6 ribu segitiga badan (+2 potongan warna tim). |
| `unity/AsSiyadah/Assets/Models/KeboKicak/kebo-kicak-ringan.fbx` | `--segiempat 2400 --gabung`, 4,8 ribu segitiga, satu renderer. |
| `docs/grafis/pilot-kebo-kicak-{depan34,depan,samping,belakang34,atas}.png` | Pratinjau 5 sudut. |

Perintah ulang (jalur absolut untuk `--fbx` dan `--render`):

```
py -3.11 seni/blender/siapkan_acuan_kebo_kicak.py
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/kebo_kicak.py -- --fbx C:\Project\as-siyadah\unity\AsSiyadah\Assets\Models\KeboKicak\kebo-kicak.fbx --render C:\Project\as-siyadah\docs\grafis
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/kebo_kicak.py -- --fbx C:\Project\as-siyadah\unity\AsSiyadah\Assets\Models\KeboKicak\kebo-kicak-ringan.fbx --segiempat 2400 --gabung
```

## Hasil ukur

- `UKUR zmin=-0.003 zmax=1.795` (kaki menapak, tinggi 1,8 m). `MODEL segitiga: 13600` (penuh), 4800 (ringan).
- `BOBOT otomatis: grup 17 kosong: []`: bobot otomatis Blender berhasil, cadangan tidak dipakai. Catatan: tulang `Akar` memang tanpa bobot langsung (hanya induk); skrip kini mengabaikan `Akar` saat memeriksa grup kosong (sebelumnya `kosong = ['Akar']` memicu bobot cadangan yang malah mengosongkan `Panggul`).
- Skala acuan 677,8 piksel per meter (karakter setinggi ±1220 piksel pada lembar 2720x1530).
- FBX penuh diimpor ulang di Blender: klip `Diam-loop` (49 bingkai), `Jalan-loop` (25), `Serang` (22), `Mati` (26). Pose Jalan (1, 7, 13, 19), Serang (8), Mati (10, 22) dirender dan dilihat dari samping dan depan: kaki terpisah dan berayun, badan membungkuk, rebah. Tidak ada kulit melar atau robek yang mencolok.
- Kotak voxel diperlebar menjadi x ±0,70 m (bawaan ±0,60; lengan dan pelindung lengan mencapai ±0,54 m, bahu bertanduk ±0,45). y ±0,45 m cukup (badan y -0,30..+0,33).

## Warna tim

`WARNA_TIM`: dua pelat datar kecil (10x20 cm, tebal 1,4 cm) di puncak pelindung bahu kanan dan kiri (`BahuTimK`, `BahuTimN`, z≈1,54, pusat x ±0,30, y -0,09, di sisi dalam tanduk). Alasan: pelindung bahu adalah bagian paling lebar dan paling tinggi yang terlihat dari kamera atas; ikat kepala hanya pita tipis di bawah rambut (dari atas yang terlihat rambut), jadi tidak ada puncak kepala datar. Keduanya diberi bobot tulang `LenganAtas_K`/`_N` (bukan `Dada`) supaya ikut bahu saat lengan mengayun. Tanpa tekstur.

## Titik sendi (diukur dengan kisi meter pada `depan.png` dan `samping.png`)

- `LENGAN = (0,30;1,38) (0,42;1,12) (0,47;0,90) (0,46;0,72)`; `LENGAN_R = 0,115 0,095 0,085 0,085`; `LENGAN_Y = -0,10 -0,10 -0,03 0,03`.
- `ZONA_R = 0,14 0,13 0,11 0,10` (baru): jari-jari zona lengan pada bidang x-z (lengan jauh lebih tebal dari karakter lain; bawaan 0,115 memotong lengan). Pengecualian badan di zona lengan: |x| > 0,255 (torso ±0,24).
- `KAKI = (0,13;0,90) (0,18;0,50) (0,225;0,20)`: kaki membuka lebar (sepatu bot di x ±0,23). Tulang belakang: Panggul 0,90-1,03, Perut 1,03-1,24, Dada 1,24-1,48, Kepala 1,48-1,82.

## Hal khusus lembar ini (pelajaran baru untuk metode)

1. **Lembar terang, karakter gelap:** latar gradien keputihan, model latar polinomial derajat 6 dari `siapkan_acuan_warga.py` langsung bekerja tanpa ambang khusus kepala (`BARIS_KEPALA = 0`). Siluet bersih, satu bagian; garis pemandu tipis yang menyentuh tubuh terbuang pembukaan 7 piksel. Kolom tampak (asli): depan 90-1000, samping 1090-1660, belakang 1740-2640; biji (528,549), (1352,549), (2196,591).
2. **Bahu bertanduk menjadi papan tebal bila memakai irisan murni:** di tinggi bahu, siluet samping lebar (kepala dan rambut), jadi irisan depan∩belakang∩samping membuat pelindung bahu dan tanduk setebal kepala (±45 cm). Perbaikan di skrip (`BAHU`): untuk |x| > 0,255 dan z > 1,30 ketebalan y dibatasi memakai ukuran dari tampak samping (pelindung y -0,26..0,09; tanduk di atas z 1,50 menipis dari ±6 cm menjadi ±1,5 cm di sekitar y -0,10). Ini bukan geometri karangan, hanya batas kedalaman seperti yang dipakai untuk lengan.
3. **Badan lebar:** zona lengan dan pengecualian badan (0,235 pada Warga) harus dilebarkan (lihat atas); kotak voxel x harus ±0,70 untuk karakter selebar ini.
4. **Cek `BOBOT` jangan menganggap `Akar` kosong sebagai kegagalan** (lihat di atas); gejala bobot cadangan: `Panggul` kosong.
5. Tinggi puncak pelindung bahu diambil dari profil siluet per kolom x (±0,27-0,34 → z 1,54); jendela lebih ke dalam (x 0,22-0,30) menangkap rambut/leher (z 1,59) dan pelat warna tim melayang.

## Cacat dan batas yang diketahui

- Sudut ±45°: "tubuh kedua" (kepala dan bahu foto samping tampak di sisi badan) cukup mencolok pada karakter selebar ini; bawaan metode. Tekstur permukaan atas (rambut, puncak pelindung bahu) memanjang.
- Tanduk bahu: kini tipis dan ikut siluet depan (melengkung keluar), tetapi ujungnya kasar bersudut (resolusi voxel 1 cm); lengkungan halus tidak terjaga.
- Kain cawat depan, rumbai tipis, dan gagang pedang punggung (hanya tonjolan kecil di siluet) menyatu dengan badan atau hilang; pedang di punggung hanya tekstur, bukan geometri.
- Celah kaki: kaki terpisah (tidak ada kain yang menjembatani) sehingga animasi Jalan baik. Kain cawat di antara paha di atas lutut ikut menjadi satu massa dengan paha.
- Tekstur paha bagian dalam tampak memanjang saat kaki terbuka lebar pada animasi Jalan (proyeksi depan ditarik); tidak merobek.
- Pose Serang masih memutar dan menyentak badan (sama dengan model lain); Kebo Kicak tanpa senjata di tangan jadi cukup.
- Ujung sepatu belakang di tampak samping berlekuk kecil di siluet (bayangan lantai); tidak mengganggu.

## Belum

- Prefab, Animator, material `Seragam`/`WARNA_TIM`, skala pahlawan (diatur kemudian), uji di kamera game.
- Pedang punggung sebagai benda terpisah (senjata dibuat dari lembar terpisah).
