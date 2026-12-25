# Status: model Penembak Jitu (25 Desember 2026, PC rumah)

Penembak Jitu (entri 7 di [DESKRIPSI-KARAKTER.md](../DESKRIPSI-KARAKTER.md)) dibuat dari lembar acuan pemilik `docs/referensi-karakter/referensi-penembak-jitu.jpeg` ("CONCEALED SCOUT (SLENDER)", 2720x1530) dengan metode baku [METODE-MODEL-KARAKTER.md](../METODE-MODEL-KARAKTER.md): bentuk dari irisan siluet, tekstur dari proyeksi foto tiga tampak, rangka 16 tulang, empat animasi. Senapan ("SEPARATE RIFLE", keempat benda di kanan lembar) **tidak dibuat**.

## Berkas

| Berkas | Isi |
|---|---|
| `docs/referensi-karakter/referensi-penembak-jitu.jpeg` | Lembar acuan dari pemilik (tidak diubah). |
| `seni/blender/siapkan_acuan_penembak_jitu.py` | Menyiapkan data acuan ke `seni/blender/acuan/penembak_jitu/` (`py -3.11 seni/blender/siapkan_acuan_penembak_jitu.py`). `diagnostik.png` di folder itu hanya untuk dilihat, jangan dikomit. |
| `seni/blender/penembak_jitu.py` | Salinan `teknisi.py` dengan data Penembak Jitu (titik sendi, potongan warna tim, folder acuan); punya opsi `--awalan` dan `--anim Nama:bingkai`. |
| `unity/AsSiyadah/Assets/Models/PenembakJitu/penembak-jitu.fbx` | Model penuh, 13,6 ribu segitiga. |
| `unity/AsSiyadah/Assets/Models/PenembakJitu/penembak-jitu-ringan.fbx` | Model ringan (`--segiempat 2400 --gabung`), 4,8 ribu segitiga. |
| `docs/grafis/pilot-penembak-jitu-{depan34,depan,samping,belakang34,atas}.png` | Pratinjau 5 sudut. |

Perintah ulang (jalur `--fbx` dan `--render` WAJIB absolut):

```
py -3.11 seni/blender/siapkan_acuan_penembak_jitu.py
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/penembak_jitu.py -- --fbx C:/Project/as-siyadah/unity/AsSiyadah/Assets/Models/PenembakJitu/penembak-jitu.fbx --render C:/Project/as-siyadah/docs/grafis
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/penembak_jitu.py -- --fbx C:/Project/as-siyadah/unity/AsSiyadah/Assets/Models/PenembakJitu/penembak-jitu-ringan.fbx --segiempat 2400 --gabung
```

## Hasil ukur

- `UKUR zmin=-0.007 zmax=1.807` (kaki menapak, tinggi 1,8 m). Segitiga badan 13.600 (penuh) dan 4.800 (ringan).
- **`BOBOT otomatis: grup 17 kosong: [semua 17]`**: bobot otomatis Blender GAGAL (semua grup kosong), skrip memakai bobot cadangan berbasis jarak; `BOBOT jarak: grup kosong: ['Akar']` (Akar memang tanpa bobot). Model bergerak normal.
- Skala acuan 676,5 piksel per meter (karakter setinggi ±1219 piksel; puncak topi baris 207, telapak baris 1426).
- FBX diimpor ulang di Blender: klip `Diam-loop` (49 bingkai), `Jalan-loop` (25), `Serang` (22), `Mati` (26). Pose Jalan (1, 7, 13, 19), Serang (8), Mati (10, 22) dirender: kaki berayun, badan memutar, rebah. Tidak ada kulit robek; satu cacat kecil, lihat di bawah.
- Warna tim (`WARNA_TIM`, tanpa tekstur, tiga potongan): `TopiPuncakTim` (puncak topi), `RanselAtasTim` (atas ransel), `RanselTutupTim` (tutup ransel di punggung, menimpa bidang biru di foto).

## Hal khusus lembar ini

1. **Segmentasi:** pakai model latar polinomial seperti Warga (galat latar ±0,63; ambang 11, 7 di baris kepala). Lembar punya empat benda; senapan di kanan terbuang otomatis karena tidak diberi biji. Kolom: depan 130-940, samping 940-1480, belakang 1480-2290. Siluet bersih, satu bagian, topi dan kerudung utuh.
2. **Lantai dan sepatu:** salinan angka Warga (pembukaan 45 piksel di kaki, lantai mulai baris 1370) MENGIRIS ujung sepatu samping dan meninggalkan kotak; sebaliknya tanpa pembukaan ada serpihan bayangan lantai di antara baris 1320 dan 1370 (abu-abu muda). Yang bekerja: filter luminans < 160 mulai baris 1290 (`BARIS_LANTAI, LUM_LANTAI`), plus pembukaan hanya 21 piksel. Sepatu coklat gelap aman, lantai terbuang (dilihat di diagnostik.png).
3. **Garis pemandu menyentuh puncak topi** (baris ±208 sama dengan puncak topi di tampak depan dan samping); tidak jadi masalah, pembukaan 5 piksel membuang garis dan topi tetap utuh (`top`=207).
4. Titik sendi diukur dengan kisi meter: `LENGAN = (0,21;1,37) (0,34;1,10) (0,40;0,97) (0,43;0,82)`, `LENGAN_Y = -0,075 -0,115 -0,015 0,06` (lengan lebih ke belakang daripada Teknisi karena siku ditekuk dan ransel menarik bahu), `KAKI = (0,11;0,90) (0,14;0,48) (0,16;0,21)`. Tubuh lebih ramping dari Teknisi, titik tulang sedikit berbeda.
5. **Potongan tim di puncak topi:** hull bagian atas topi (sesudah Laplacian 28 putaran dan Decimate) tidak datar dan titik tertinggi diambil dari serat yang menjorok, sehingga kotak tim yang ditaruh di titik tertinggi tampak melayang sebesar 1-2 cm. Hasil kompromi: pusat kotak 9 mm di bawah titik tertinggi (`penembak_jitu.py`, ukuran 0,085 x 0,14 x 0,02). Dari atas dan belakang tampak merah, dari depan sebagian masih tampak biru dari foto (bidang biru lembar di puncak topi). Bila dibutuhkan, `WARNA_TIM` di topi sebaiknya diganti pemotongan UV dan bukan kotak.

## Cacat yang diketahui

- Kerudung penyamar compang-camping tipis (jaring, rumbai, dan serat topi): bagian yang lebih tipis dari ±1-2 cm hilang atau menyatu dengan badan; rumbai di tepi topi dan bahu tampak sebagai tepi kasar. Sengaja tidak ditambal. Jaring di bahu menjadi bidang tebal bertekstur jaring, bukan lubang-lubang.
- Sudut ±45° tampak "tubuh kedua" (foto samping menempel di sisi badan yang datar); bawaan metode.
- Permukaan atas topi, bahu, dan atas ransel bertekstur memanjang; bawaan metode.
- Jalan bingkai 19: kantong sabuk pinggang kiri tertarik keluar ketika paha kiri terangkat (bobot cadangan, kantong menempel di badan). Tidak robek, hanya melembung.
- Serang masih memutar dan menyentak badan, belum membidik; senapan tidak dibuat.
- Kantong sabuk, pelindung siku dan lutut menjadi satu dengan badan (tertekstur dari foto).

## Belum

- Prefab, `Animator controller`, material `Seragam`/`WARNA_TIM`, dan `WarnaTim` Unity (`PembangunAset.cs` baru mengenal prajurit); `.meta` FBX dibuat Unity saat Editor dibuka.
- Dilihat di kamera game nyata; pemilik belum menilai.
- Senapan jitu dari "SEPARATE RIFLE" (lembar terpisah, metode belum ada).
