# Status: model Gajah Mada (25 Desember 2026, PC rumah)

Gajah Mada (entri 13 di [DESKRIPSI-KARAKTER.md](../DESKRIPSI-KARAKTER.md)) dibuat dari lembar acuan pemilik `docs/referensi-karakter/referensi-gajah-mada.jpeg` ("MAHAPATIH GAJAH MADA (GRAND COMMANDER)", 2720x1530) dengan metode baku [METODE-MODEL-KARAKTER.md](../METODE-MODEL-KARAKTER.md): bentuk dari irisan siluet, tekstur dari proyeksi foto tiga tampak, rangka 16 tulang, empat animasi.

## Berkas

| Berkas | Isi |
|---|---|
| `docs/referensi-karakter/referensi-gajah-mada.jpeg` | Lembar acuan dari pemilik (tidak diubah). |
| `seni/blender/siapkan_acuan_gajah_mada.py` | Menyiapkan data acuan ke `seni/blender/acuan/gajah_mada/` (`py -3.11 seni/blender/siapkan_acuan_gajah_mada.py`). `diagnostik.png` ikut dibuat, jangan dikomit. |
| `seni/blender/gajah_mada.py` | Salinan `warga.py` dengan data Gajah Mada (titik sendi, pelat warna tim, folder acuan) dan opsi pratinjau `--awalan`, `--anim Nama:bingkai`. |
| `unity/AsSiyadah/Assets/Models/GajahMada/gajah-mada.fbx` | Model penuh, 13,6 ribu segitiga, 3 mesh (badan + 2 pelat tim). |
| `unity/AsSiyadah/Assets/Models/GajahMada/gajah-mada-ringan.fbx` | Model ringan (`--segiempat 2400 --gabung`), 4,8 ribu segitiga, 1 renderer. |
| `docs/grafis/pilot-gajah-mada-*.png` | Pratinjau 5 sudut (depan, depan 3/4, samping, belakang 3/4, atas). |

Perintah ulang:

```
py -3.11 seni/blender/siapkan_acuan_gajah_mada.py
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/gajah_mada.py -- --fbx C:\Project\as-siyadah\unity\AsSiyadah\Assets\Models\GajahMada\gajah-mada.fbx --render C:\Project\as-siyadah\docs\grafis --awalan pilot-gajah-mada
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/gajah_mada.py -- --fbx C:\Project\as-siyadah\unity\AsSiyadah\Assets\Models\GajahMada\gajah-mada-ringan.fbx --segiempat 2400 --gabung
```

## Hasil ukur

- `UKUR zmin=-0.002 zmax=1.801` (penuh) dan `zmin=-0.002 zmax=1.800` (ringan): kaki menapak, tinggi 1,8 m.
- `BOBOT otomatis: grup 17 kosong: [semua 17 grup]` -> **bobot otomatis Blender gagal**, bobot cadangan (jarak ke tulang) dipakai: `BOBOT jarak: grup kosong: ['Akar']` (hanya `Akar`, yang memang tak berbobot).
- Skala acuan 684,3 piksel per meter (tinggi tiap tampak 1233, 1233, 1229 px).
- Segitiga: 13.598 (penuh), 4.800 (ringan).
- FBX penuh diimpor ulang di Blender 4.5: klip `Diam-loop` (49 bingkai), `Jalan-loop` (25), `Serang` (22), `Mati` (26). Pose Jalan (1, 7, 13, 19), Serang (8), Mati (10, 22) dirender dan dilihat.
- Titik sendi (kisi meter di atas `depan.png`/`samping.png`): `LENGAN = (0,22;1,38) (0,37;1,12) (0,43;0,93) (0,47;0,75)`, `LENGAN_R = 0,100 0,072 0,055 0,045`, `LENGAN_Y = -0,05 -0,05 0,04 0,09`, `KAKI = (0,11;0,90) (0,14;0,50) (0,19;0,20)`. Tulang tulang belakang sama dengan Warga (kepala mulai z=1,50 cocok: dagu ±1,55, kumis ±1,60).

## Warna tim

Dua pelat datar `WARNA_TIM` (`BahuTimK`, `BahuTimN`, 13 x 16 cm, tebal 1,4 cm) di atas **pelindung bahu** kiri dan kanan, miring mengikuti permukaan atas pelindung (garis lurus dari mesh yang sudah dihaluskan, ±14 derajat turun ke luar). Alasan: puncak kepala Gajah Mada hanya konde rambut dan ikat kepala berupa pita melingkar, jadi tidak ada bidang atas yang datar; pelindung bahu bidang atas terbesar dan terlihat jelas dari kamera atas. Selempang merah-putih di bahu kiri (kain tenun) tidak dijadikan warna tim: itu aksen desain. Tanpa tekstur.

## Yang tampak benar dibanding lembar

Bentuk: pelindung bahu lebar berukir, ikat kepala dengan hiasan dahi, konde, selempang merah dengan rumbai, medali bintang di dada, sabuk lebar bermedali, kantong pinggang, bracer ukir, rok panjang (jubah pendek) dengan tepi bermotif, celana dan pelindung betis perunggu, sepatu bot. Keris di punggung terlihat dari belakang dan samping. Tekstur dari lembar langsung (wajah, kumis, ukiran).

## Cacat dan batas yang diketahui

- **Rok menjembatani kedua kaki.** Dari pinggang sampai z ≈ 0,5 m (tepi rok) kedua kaki menyatu dalam visual hull; hanya betis ke bawah terpisah. Metode tidak bisa memisahkan paha. Bobot otomatis gagal, bobot cadangan dipakai. Animasi Jalan tetap terbaca (kaki berayun, tidak robek), tetapi rok ikut tertarik dan berkerut/memelar di tepi bawah saat langkah lebar (bingkai 7 dan 19), tanpa mengalir seperti kain. Tidak ada kulit yang robek.
- **Keris di punggung** menjadi tonjolan kotak di belakang pinggang (siluet samping menjorok ±0,27 m ke belakang, hull mengisi selebar badan pada tinggi itu). Terlihat pada sudut belakang 3/4 sebagai papan kecil di belakang sabuk. Gagang dan warna gading keris tetap tertekstur dari lembar.
- Pelat warna tim sedikit menonjol di atas pelindung bahu pada tepi luar; terlihat jelas dari atas dan depan.
- Pada sudut ±45° tampak "tubuh kedua"/wajah kedua (bawaan metode); permukaan atas (bahu, kepala) bertekstur memanjang.
- Ujung kain ikat kepala di belakang kepala dan rumbai selempang menempel pada badan (tipis, tertekstur).
- Pose Serang masih memutar dan menyentak badan, belum membidik; tanpa senjata.
- Senjata/perisai tidak dibuat.

## Pelajaran untuk metode

1. Lembar dengan latar abu-putih gradien dan karakter gelap berbaju zirah bekerja dengan `siapkan_acuan_warga.py` hampir apa adanya (model latar polinomial derajat 6, selisih > 11). Yang diganti hanya kolom `VIEWS`, `BIJI`, celah sampel latar, dan `BARIS_LANTAI` (1190, lantai kisi dimulai lebih tinggi).
2. **Pembukaan 45 piksel di area kaki (`BARIS_SEPATU`) memotong ujung sepatu** pada karakter bersepatu bot tebal dengan moncong tipis; diturunkan ke 15 piksel (serpihan lantai sudah ditangani saringan kecerahan di baris lantai, jadi tidak perlu pembukaan besar).
3. **Jendela x pelindung bahu untuk pelat tim:** jangan mengambil rentang y dari seluruh kolom x tanpa membatasi z (tangan ikut terhitung dan pelat melebar 37 cm). Batasi z > 1,40. Tinggi permukaan atas lebih baik diukur dari mesh yang sudah dihaluskan (bukan dari voxel: percobaan pertama memakai tinggi voxel dan pelat melayang jelas di atas pelindung) lalu dicocokkan garis.
4. Bobot otomatis Blender bisa gagal untuk tubuh berzirah yang sama-sama halus (juga pada karakter ini); bobot cadangan sudah memadai.
