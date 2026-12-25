# Status: model Joko Tingkir (25 Desember 2026, PC rumah)

Joko Tingkir (entri 14 di [DESKRIPSI-KARAKTER.md](../DESKRIPSI-KARAKTER.md)) dibuat dari lembar acuan pemilik `docs/referensi-karakter/referensi-joko-tingkir.jpeg` ("JOKO TINGKIR (YOUNG WARRIOR)", 2720x1530) dengan metode baku [METODE-MODEL-KARAKTER.md](../METODE-MODEL-KARAKTER.md): bentuk dari irisan siluet, tekstur dari proyeksi foto tiga tampak, rangka 16 tulang, empat animasi.

## Berkas

| Berkas | Isi |
|---|---|
| `docs/referensi-karakter/referensi-joko-tingkir.jpeg` | Lembar acuan dari pemilik (tidak diubah). |
| `seni/blender/siapkan_acuan_joko_tingkir.py` | Menyiapkan data acuan ke `seni/blender/acuan/joko_tingkir/` (`py -3.11 seni/blender/siapkan_acuan_joko_tingkir.py`); juga membuat `diagnostik.png` (jangan dikomit). |
| `seni/blender/joko_tingkir.py` | Salinan `teknisi.py` dengan data Joko Tingkir (titik sendi, potongan warna tim, folder acuan); punya opsi pratinjau `--awalan` dan `--anim Nama:bingkai`. |
| `unity/AsSiyadah/Assets/Models/JokoTingkir/joko-tingkir.fbx` | Model penuh, 13,6 ribu segitiga badan (+ satu kotak warna tim). |
| `unity/AsSiyadah/Assets/Models/JokoTingkir/joko-tingkir-ringan.fbx` | Model ringan (`--segiempat 2400 --gabung`), 4,8 ribu segitiga, satu renderer. |
| `docs/grafis/pilot-joko-tingkir-*.png` | Pratinjau 5 sudut (depan, depan 3/4, samping, belakang 3/4, atas). |

Perintah ulang (jalur absolut wajib untuk `--fbx` dan `--render`):

```
py -3.11 seni/blender/siapkan_acuan_joko_tingkir.py
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/joko_tingkir.py -- --fbx C:\Project\as-siyadah\unity\AsSiyadah\Assets\Models\JokoTingkir\joko-tingkir.fbx --render <folder absolut>
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/joko_tingkir.py -- --fbx C:\Project\as-siyadah\unity\AsSiyadah\Assets\Models\JokoTingkir\joko-tingkir-ringan.fbx --segiempat 2400 --gabung
```

## Hasil ukur

- `UKUR zmin=-0.008 zmax=1.801` (kaki menapak, tinggi 1,8 m). Ringan: `zmin=-0.007 zmax=1.801`. `BOBOT otomatis: grup 17 kosong: []` pada keduanya (bobot otomatis Blender berhasil, cadangan tidak dipakai).
- Segitiga badan: 13.598 (penuh), 4.800 (ringan). Voxel terisi 182.797.
- Skala acuan 676,5 piksel per meter (karakter setinggi ±1220 piksel pada lembar 2720x1530).
- FBX penuh diimpor ulang di Blender: klip `Diam-loop` (49 bingkai), `Jalan-loop` (25), `Serang` (22), `Mati` (26), berawalan `Rangka|Rangka|`.
- Pose dirender dan dilihat dari samping dan depan: Jalan (bingkai 1, 7, 13, 19), Serang (8), Mati (10, 22).

## Apa yang tampak benar dibanding lembar

- Ikat kepala biru tua bermotif, wajah, baju hitam lengan digulung, selempang batik parang/awan diagonal, pelindung dada kulit di bawahnya, sabuk kain lebar dengan simpul dan ujung menjuntai, gelang kain di pergelangan, celana hitam lebar, sepatu krem: semuanya ikut dari lembar dan terbaca jelas pada pratinjau depan.
- Sarung pedang di punggung ikut siluet: di tampak belakang tampak sebagai sarung cokelat diagonal; di tampak samping sebagai tiang tipis di belakang punggung; di tampak depan gagang pedang muncul di atas bahu kanan (kiri gambar).
- Kaki terpisah (celana lebar tetapi ada celah antar kaki di tampak depan), jadi metode ini tidak terbentur batas "kain menjembatani kaki"; animasi Jalan menggerakkan dua kaki secara terpisah tanpa robek.

## Warna tim (pilihan dan alasan)

Satu kotak datar `IkatKepalaPuncakTim` (material `WARNA_TIM`, tanpa tekstur; 0,10 x ±0,15 m, tebal 2 cm) di puncak ikat kepala. Lembar ini tidak punya helm atau ransel, dan bahu tertutup selempang dan bahu berlengan, jadi puncak ikat kepala adalah satu-satunya bidang atas yang terlihat dari kamera atas. Tinggi kotak dipatok pada titik tertinggi mesh yang sudah dihaluskan (`z_mesh`), bukan pada voxel (voxel 1 cm lebih rendah dari mesh di tengah, sehingga kotak tertutup dan tampil sebagai bingkai berlubang pada percobaan pertama). Kotak ini ikut tulang `Kepala`.

## Siluet (beda dengan lembar Warga/Teknisi)

1. Latar gradien kebiruan seperti Warga; model latar polinomial derajat 6 (galat sisa 0,6 per kanal) cocok. Pakaian hitam dan ikat kepala biru tua kontras kuat, jadi ambang kepala tak perlu diperkecil (`BARIS_KEPALA = 0`).
2. Kolom: depan 150-1000, samping 1080-1640, belakang 1850-2650; contoh latar di celah 0-140, 830-1190, 1520-1900, 2520-akhir. Biji: depan (507,591), samping (1362,591), belakang (2207,739). Baris telapak maksimum 1458 (label tampak mulai ±1462).
3. **Bayangan lantai di samping sepatu** (abu-abu netral, lum 205-220) tadinya ikut menjadi gumpalan di dekat kaki kiri gambar pada ketiga tampak. Sepatu di sini krem terang (lum ±150-225) sehingga ambang terang saja memotong ujung sepatu. Yang bekerja: dari baris 1290 ke bawah piksel dihitung hanya bila `lum < 192` **atau** hangat (`R-B > 14`); bayangan dan kisi lantai netral atau kebiruan, sepatu hangat. Pembukaan sepatu diperkecil dari 45 ke 31 piksel supaya ujung sepatu samping tidak terpotong.
4. Ujung sepatu samping yang sangat pucat masih terpotong ±1 cm (batas piksel krem dan latar).
5. Gagang pedang di atas bahu (tampak depan) dan tiang pedang (tampak samping) bertahan sebagai bagian siluet (tidak terbuka oleh pembukaan 7 piksel).

## Titik sendi (kisi meter di atas lembar asli, bukan `depan.png`)

Catatan: `depan.png` hasil `siapkan_acuan` memiliki latar yang diisi memanjang di luar siluet (70 piksel), sehingga kisi meter di atasnya menyesatkan di tepi lengan dan kaki. Kisi digambar di atas potongan lembar asli (sama koordinatnya: `c0`, `r0`, `pusat`, `base`, `skala`).

- `LENGAN = (0,20;1,38) (0,32;1,10) (0,35;0,93) (0,345;0,74)`, `LENGAN_R = 0,085 0,070 0,050 0,045`, `LENGAN_Y = -0,05 -0,06 -0,01 0,04`.
- `KAKI = (0,11;0,90) (0,125;0,50) (0,17;0,20)`; telapak ke ujung (0,20; y 0,15; z 0,03).
- Bobot cadangan: pengaruh lengan dibatasi ke luar |x| > 0,20 (separuh lebar badan).

## Cacat dan batas

- Sudut ±45° tampak "tubuh kedua" (foto samping menempel di sisi badan; bawaan metode). Permukaan atas (puncak ikat kepala, bahu) bertekstur memanjang.
- **Pedang di punggung dan ujung kain terlalu tipis untuk hull:** gagang di atas bahu menjadi benjolan cokelat runcing, tiang pedang samping menyatu dengan punggung. Pada animasi **Serang dan Mati pedang tampak melengkung/melar** seperti ekor di belakang punggung (tipis, bobotnya bercampur Dada, Kepala dan lengan). Pada Jalan terlihat sebagai strip kaku di punggung dan benda gepeng dekat tangan (ujung sarung dan ujung kain). Dibiarkan sesuai hasil, tidak ditambal.
- Animasi Jalan: kaki berayun terpisah dengan baik, tidak ada kulit robek. Pada bingkai 7 sisi tampak ada gumpalan warna kulit di depan dagu (artefak "tubuh kedua" yang bergeser saat kepala bergerak); sedikit mengganggu.
- Serang masih memutar dan menyentak badan (belum membidik), cukup untuk pendekar bersenjata terpisah. Mati: rebah ke belakang, wajar; kepala terpotong di bingkai render uji hanya karena posisi kamera.
- Selempang batik di bahu ikut tertarik tipis saat lengan terangkat (hull tanpa rongga ketiak), tidak mencolok.
- Senjata TIDAK dibuat (sesuai aturan); sarung pedang menempel di punggung adalah bagian siluet.

## Pelajaran baru untuk dokumen metode

- Kisi meter harus digambar di atas **lembar asli** (potong dengan `c0`, `r0`, `h` dari `metrik.json`), bukan di atas `depan.png`/`samping.png`: latar yang diisi memanjang membuat tepi siluet tampak jauh lebih lebar.
- Sepatu terang di atas lantai berbayangan: pisahkan dengan **kehangatan warna (R-B)**, bukan hanya luminans.
- Potongan warna tim harus dipatok pada **titik tertinggi mesh yang sudah dihaluskan** (bukan voxel); jika tidak kotak tipis tertutup permukaan kepala dan terlihat sebagai bingkai berlubang.
- Perintah Blender di Git Bash: `--render`/`--fbx` jalur Windows absolut dalam tanda petik tunggal bekerja baik.

## Belum

- Prefab, `Animator controller`, material `Seragam`/`WARNA_TIM`, dan `WarnaTim` untuk Joko Tingkir di Unity; `.meta` FBX dibuat Unity saat Editor dibuka.
- Skala pahlawan (tinggi diatur kemudian), senjata pedang terpisah, dilihat di kamera game nyata; pemilik belum menilai hasilnya.
