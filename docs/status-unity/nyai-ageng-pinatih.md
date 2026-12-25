# Status: model Nyai Ageng Pinatih (25 Desember 2026, PC rumah)

Nyai Ageng Pinatih (entri 16 di [DESKRIPSI-KARAKTER.md](../DESKRIPSI-KARAKTER.md), pahlawan Gresik) dibuat dari lembar acuan pemilik `docs/referensi-karakter/referensi-nyai-ageng-pinatih.jpeg` ("NYAI AGENG PINATIH (MERCHANT LEADER)", 2720x1530) dengan metode baku [METODE-MODEL-KARAKTER.md](../METODE-MODEL-KARAKTER.md): bentuk dari irisan siluet, tekstur dari proyeksi foto tiga tampak, rangka 16 tulang, empat animasi.

## Berkas

| Berkas | Isi |
|---|---|
| `docs/referensi-karakter/referensi-nyai-ageng-pinatih.jpeg` | Lembar acuan dari pemilik (tidak diubah). |
| `seni/blender/siapkan_acuan_nyai_ageng_pinatih.py` | Menyiapkan data acuan ke `seni/blender/acuan/nyai_ageng_pinatih/` (`py -3.11 seni/blender/siapkan_acuan_nyai_ageng_pinatih.py`; `diagnostik.png` ikut dibuat, jangan dikomit). |
| `seni/blender/nyai_ageng_pinatih.py` | Salinan `warga.py` dengan data karakter ini, opsi `--tajam`, `--awalan`, `--anim Nama:bingkai`. |
| `unity/AsSiyadah/Assets/Models/NyaiAgengPinatih/nyai-ageng-pinatih.fbx` | Model penuh, 13,6 ribu segitiga, 3 mesh (badan + 2 potongan warna tim). |
| `unity/AsSiyadah/Assets/Models/NyaiAgengPinatih/nyai-ageng-pinatih-ringan.fbx` | Model ringan (`--segiempat 2400 --gabung`), 4,8 ribu segitiga, 1 renderer. |
| `docs/grafis/pilot-nyai-ageng-pinatih-*.png` | Pratinjau 5 sudut (depan34, depan, samping, belakang34, atas). |

Perintah ulang (jalur `--fbx` dan `--render` WAJIB absolut):

```
py -3.11 seni/blender/siapkan_acuan_nyai_ageng_pinatih.py
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/nyai_ageng_pinatih.py -- --fbx C:\Project\as-siyadah\unity\AsSiyadah\Assets\Models\NyaiAgengPinatih\nyai-ageng-pinatih.fbx --render C:\Project\as-siyadah\docs\grafis
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/nyai_ageng_pinatih.py -- --fbx C:\Project\as-siyadah\unity\AsSiyadah\Assets\Models\NyaiAgengPinatih\nyai-ageng-pinatih-ringan.fbx --segiempat 2400 --gabung
```

## Hasil ukur

- `UKUR zmin=-0.005 zmax=1.802` (penuh), `zmin=-0.004` (ringan). `BOBOT otomatis: grup 17 kosong: []` (bobot otomatis berhasil, cadangan tidak dipakai).
- Skala acuan 674,4 piksel per meter (karakter setinggi ±1215 piksel pada lembar 2720x1530; tinggi 1,80 m sampai puncak sanggul).
- Segitiga: 13.600 (penuh), 4.800 (ringan). `PULAU: 2 ... dibuang: [374]`: satu serpihan (knob tusuk konde) terlepas dari badan dibuang.
- FBX diimpor ulang di Blender: klip `Diam-loop` (49 bingkai), `Jalan-loop` (25), `Serang` (22), `Mati` (26).

## Segmentasi lembar ini

Lembar gradien kebiruan sama dengan Warga, jadi dipakai model latar polinomial derajat 6 (`siapkan_acuan_warga.py`), sisa galat latar ±0,65. Siluet dilihat di `diagnostik.png`: satu bagian, bersih, tanpa garis pemandu dan label. Penyesuaian khusus:

1. **Kisi lantai terang dimulai di baris 1215**, sedikit di atas hem kain, dan krem batik di tepi kain hampir seterang lantai. Dari baris itu ke bawah karakter ditentukan oleh piksel **gelap (lum < 172) atau kemerahan (R-B > 7)**, bukan oleh model latar (lantai bergaris abu-biru, B >= R). Kain batik krem (R > B) dan sepatu bot cokelat lolos; lantai tidak.
2. Pembukaan morfologis 7 piksel membuang garis pemandu mendatar (yang menyentuh bahu di beberapa baris), pembukaan 25 piksel di baris >= 1320 membuang serpihan bayangan sepatu.
3. Kolom tampak: depan 110-1010, samping 1100-1700, belakang 1800-2700; biji di jaket (depan 520,600; samping 1370,640; belakang 2215,600).
4. **Tusuk konde emas ikut siluet** (tipis tapi cukup tebal pada knobnya) sehingga puncak siluet 1-2 cm di atas sanggul; di hull sebagian serpihan terlepas, dibuang oleh pemangkasan pulau (bagian 1 skrip model). Sisa knob menempel di sisi kepala kanan karakter.

## Titik sendi (diukur dari gambar perempuan ini dengan kisi meter dan tabel jalur siluet)

- `LENGAN = (0,17;1,40) (0,293;1,12) (0,385;0,93) (0,435;0,77)`, `LENGAN_R = 0,072 0,060 0,048 0,040`, `LENGAN_Y = -0,07 -0,05 -0,015 0,035`. Sumbu lengan diukur dari lintasan tengah lengan baju tiap 5 cm (lengan miring 0,5 per 1 ke samping); pelindung bahu menonjol sampai x = 0,25, jadi pengecualian zona lengan dinaikkan dari 0,235 ke 0,255 supaya pelindung tidak terpotong.
- `KAKI = (0,09;0,92) (0,105;0,50) (0,108;0,16)`: kaki hampir lurus dan rapat (jarak tengah sepatu bot 0,11 m dari sumbu), panggul perempuan lebih sempit daripada pada Warga/Teknisi; tulang belakang: Panggul 0,92, Perut 1,06, Dada 1,28, Kepala 1,52 (leher tersempit di z 1,55).

## Warna tim (`WARNA_TIM`)

Sanggul bukan bidang datar dan tusuk konde terlalu kecil, dan tas pinggang tertutup lengan dari atas. Dipilih **dua potongan datar di puncak bahu** (ikut desain karakter: pelindung bahu hanya di bahu kanan, selendang di bahu kiri): `BahuKananTim` di atas pelindung bahu (kanan karakter, +X) dan `BahuKiriTim` di atas selendang (kiri, -X). Masing-masing papan tipis (0,08 x 0,18 x 0,014 m) yang dimiringkan mengikuti lereng bahu (14° dan -37°), tanpa tekstur, menempel pada tulang `Dada`. Terlihat jelas dari kamera atas dan dari samping.

## Animasi: batas yang jujur (kain panjang)

Kain menutup kaki sampai ±0,2 m dari tanah dan menyatu dengan jaket di pinggang, jadi **kaki tidak terpisah di visual hull kecuali bagian sepatu bot** (celah antar bot hanya z < 0,2). Hasil:

- **Bobot otomatis Blender tetap berhasil** (semua 17 grup terisi), jadi tidak perlu bobot cadangan. Di tengah kain, bobot terbagi paha kiri dan kanan.
- **Jalan:** kain tidak robek tetapi **melar menjadi bentuk "V/celana lebar"** saat kaki depan melangkah (kain ikut kaki depan dan kaki belakang sekaligus, hem jaket ikut terseret) (kain di antara kedua kaki ikut tertarik). Ayunan paha dikurangi dari 34° (Warga) ke 24° supaya kain tidak terlalu melar; pada langkah terlebar seluruh badan melayang 3,7 cm di atas tanah (dengan 34° yang sama seperti Warga: 9,5 cm pada model ini). Tetap tidak seperti rok sungguhan; layak untuk kamera RTS jauh, bukan sedekat tampilan potret.
- **Serang** (badan memutar dan menyentak, lengan menekuk sedikit) baik; tak ada kulit melar yang mencolok.
- **Mati:** badan rebah ke depan; titik terendah -0,62 m (lengan menggantung ke bawah saat badan telungkup, ditambah geser -0,2 m pada akar). Sebagian badan masuk ke bawah tanah pada bingkai akhir; rumus Mati disalin dari `warga.py` (angka Warga tidak saya periksa), belum dikoreksi.
- Cara memperbaiki sungguhan di masa depan (butuh keputusan pemilik, di luar metode baku): memisahkan rok sebagai mesh tersendiri dengan rangka rok (tulang tambahan) atau pemetaan bobot rok manual.

## Yang tampak benar dibanding lembar

Wajah, sanggul, kebaya biru dongker bermotif, selendang batik di bahu kiri, pelindung bahu perunggu di bahu kanan, sabuk dan gesper emas, kantong kulit di sisi kanan karakter, timbangan emas di sisi kiri, kain batik pesisir (parang dan bunga) dari tiga tampak, bot kulit cokelat. Proporsi (bahu sempit, pinggang dan pinggul lebar jaket) mengikuti siluet lembar sendiri.

## Cacat yang diketahui

- **Tubuh kedua** pada sudut 45° (foto samping menempel di sisi badan datar), bawaan metode; terlihat jelas pada tampak depan34 (kepala ganda).
- Permukaan atas (bahu, puncak kepala) bertekstur memanjang; potongan warna tim ditaruh di bahu.
- **Timbangan emas** (kiri karakter) ikut hull sebagai lempeng emas tipis di sisi pinggul: rantai tidak ada, hanya piringnya; pada 45° tampak sebagai irisan emas. Sama dengan kantong kulit yang menyatu dengan badan (tertekstur dari foto).
- **Tusuk konde** tersisa hanya sebagai tonjolan kecil di sisi kepala; sebagian puncaknya diratakan oleh irisan tiga tampak.
- Pose Serang masih memutar dan menyentak badan, belum membidik (karakter ini tidak bersenjata di lembar).

## Pelajaran untuk lembar berikutnya

1. Lembar dengan **kisi lantai terang yang menutup ujung kain/sepatu**: di baris lantai pakai aturan warna (gelap atau kemerahan) menggantikan model latar; kisi lantai abu-biru (B >= R) dan kain krem (R > B) terpisah bersih dengan R-B > 7.
2. **Pulau terlepas** pada hull (knob perhiasan tipis) dibuang dengan mencari komponen tersambung terbesar pada mesh voxel sebelum dihaluskan (kode di `nyai_ageng_pinatih.py`, bagian "buang serpihan terlepas").
3. **Jendela tinggi bahu** untuk potongan warna tim harus mulai di luar kepala (x > lebar kepala+tusuk konde); jendela terlalu ke dalam menangkap rambut dan menaruh potongan di atas kepala.
4. **Kain panjang** tetap menghasilkan bobot otomatis yang berhasil; pengurangan ayunan paha jadi 24° cukup untuk menjaga kain tidak melar parah.

## Belum

- Prefab, `Animator controller`, material, dan `WarnaTim` Unity; `.meta` FBX dibuat Unity saat Editor dibuka.
- Dilihat di kamera game nyata dan diuji pertempuran; pemilik belum menilai hasilnya.
- Skala pahlawan (tinggi tetap 1,8 m di model; diatur kemudian), timbangan kecil dan senjata terpisah.
