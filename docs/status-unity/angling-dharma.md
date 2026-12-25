# Status: model Angling Dharma (25 Desember 2026, PC rumah)

Angling Dharma (pahlawan Bojonegoro, entri 17 di [DESKRIPSI-KARAKTER.md](../DESKRIPSI-KARAKTER.md)) dibuat dari lembar acuan pemilik `docs/referensi-karakter/referensi-angling-dharma.jpeg` ("PRABU ANGLING DHARMA (KSATRIA JATI)", 2720x1530) dengan metode baku [METODE-MODEL-KARAKTER.md](../METODE-MODEL-KARAKTER.md): bentuk dari irisan siluet, tekstur dari proyeksi foto tiga tampak, rangka 16 tulang (+ `Akar`), empat animasi.

## Berkas

| Berkas | Isi |
|---|---|
| `docs/referensi-karakter/referensi-angling-dharma.jpeg` | Lembar acuan dari pemilik (tidak diubah). |
| `seni/blender/siapkan_acuan_angling_dharma.py` | Menyiapkan data acuan ke `seni/blender/acuan/angling_dharma/` (`py -3.11 seni/blender/siapkan_acuan_angling_dharma.py`). Juga menulis `diagnostik.png` (jangan dikomit). |
| `seni/blender/angling_dharma.py` | Salinan `warga.py` dengan data Angling Dharma (titik sendi, potongan warna tim, folder acuan), opsi `--tajam`, `--awalan`, `--anim Nama:bingkai`. |
| `unity/AsSiyadah/Assets/Models/AnglingDharma/angling-dharma.fbx` | Model penuh, 13,6 ribu segitiga, 2 mesh (badan + potongan warna tim). |
| `unity/AsSiyadah/Assets/Models/AnglingDharma/angling-dharma-ringan.fbx` | Model ringan (`--segiempat 2400 --gabung`), 4,85 ribu segitiga, 1 renderer, 2 submesh (`Seragam`, `WARNA_TIM`). |
| `docs/grafis/pilot-angling-dharma-{depan34,depan,samping,belakang34,atas}.png` | Pratinjau 5 sudut. |

Perintah ulang:

```
py -3.11 seni/blender/siapkan_acuan_angling_dharma.py
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/angling_dharma.py -- --fbx C:/Project/as-siyadah/unity/AsSiyadah/Assets/Models/AnglingDharma/angling-dharma.fbx --render C:/Project/as-siyadah/docs/grafis
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/angling_dharma.py -- --fbx C:/Project/as-siyadah/unity/AsSiyadah/Assets/Models/AnglingDharma/angling-dharma-ringan.fbx --segiempat 2400 --gabung
```
(jalur `--fbx` dan `--render` harus absolut.)

## Hasil ukur

- `UKUR zmin=-0.003 zmax=1.803` (penuh) dan `zmax=1.804` (ringan): kaki menapak, tinggi 1,8 m.
- **Bobot:** `BOBOT otomatis: grup 17 kosong: ['Akar']`, jadi **bobot cadangan berbasis jarak yang dipakai** (satu-satunya grup kosong adalah `Akar`, yang memang tidak berpengaruh); hasil cadangan: `BOBOT jarak: grup kosong: ['Akar']`. Berbeda dengan Warga (otomatis lolos penuh).
- Skala acuan 680 piksel per meter (tinggi ±1225 piksel di ketiga tampak; selisih antar tampak ≤ 6 piksel).
- Segitiga: penuh 13.600 (badan), ringan 4.800 (badan) / 4.854 (dengan potongan warna tim).
- FBX diimpor ulang di Blender: klip `Rangka|Rangka|Diam-loop` (49 bingkai), `Jalan-loop` (25), `Serang` (22), `Mati` (26); mesh penuh `AnglingDharma` (material `Seragam`) + `IkatKepalaTim` (`WARNA_TIM`); z -0,003..1,804; 17 tulang.
- Titik sendi diukur dengan kisi meter di atas `depan.png`/`samping.png` dan daftar lebar siluet per ketinggian dari `siluet.npz`:
  `LENGAN = (0,21;1,41) (0,34;1,11) (0,415;0,90) (0,435;0,73)`, `LENGAN_R = 0,075 0,068 0,055 0,042`, `LENGAN_Y = -0,01 0 0,04 0,10`, `KAKI = (0,11;0,90) (0,15;0,50) (0,17;0,20)`, ujung kaki (0,19; y 0,17; z 0,03). Selangkangan di z ≈ 0,45 (kaki terpisah di bawahnya pada tampak depan dan belakang), pinggul di z 0,90.

## Warna tim (pilihan)

Potongan datar `IkatKepalaTim` (material `WARNA_TIM`, tanpa tekstur) di **puncak kepala di atas ikat kepala**: balok 0,10 x 0,14 x 0,016 m, tepi atasnya sedikit di atas titik tertinggi kepala. Alasannya: karakter tidak memakai helm, tidak ada ransel; kepala adalah satu-satunya bidang atas yang terlihat dari kamera atas (bahu tertutup jubah bertekstur hijau). Terlihat jelas pada pratinjau atas. Jubah hijau dan rompi jati tidak diberi warna tim (menjaga corak acuan).

## Yang tampak benar dibanding lembar

- Rompi jati berukir, liontin batu hijau di dada, ikat kepala hijau dengan simpul, sabuk kain batik gelap dengan gesper, kain hijau depan (apron) bermotif daun, pelindung lengan dan betis berukir, sepatu bot cokelat: semuanya ikut dari foto dan terbaca di pratinjau depan, samping, belakang.
- Keris di punggung (sarung dan hulu) ikut tertekstur di belakang, lengkap dengan jubah pendek yang menjuntai di punggung.
- Tinggi, proporsi, dan siluet sama dengan lembar; pose A dan celah lengan terjaga.

## Cacat dan batas (jujur)

- **Jubah pendek tidak dipisah dari badan.** Pada lembar jubah menyentuh sisi lengan (tampak depan, dari bahu sampai pinggul) sehingga di visual hull ia menjadi bagian zona lengan/badan: bidang jubah di antara lengan dan badan pada tampak depan **hilang atau menempel ke lengan**, sedangkan bagian di punggung (tampak samping, ketebalan ±0,2 m) ikut menjadi tonjolan di belakang badan. Jubah juga ikut bergerak dengan tulang Dada/Panggul/Paha (bobot jarak), bukan kain yang jatuh sendiri.
- **Animasi Jalan:** kain hijau panjang di depan dan ujung jubah bawah (z 0,4–0,8) tersangkut ke paha dan tampak sebagai **serpihan hijau yang melar** di antara kedua kaki pada bingkai 7 dan 19 (kain menjembatani kaki di zona pinggul). Kaki sendiri terpisah dengan baik (celah selangkangan di z < 0,45 pada tampak depan/belakang), ayunan, lutut, dan lengan wajar. Serpihan itu paling mencolok dari sudut depan 3/4; dari samping jelas tetapi pendek. Tidak diperbaiki (tidak mengubah desain).
- **Serang** (bingkai 8): badan memutar/menyentak, lengan sedikit menekuk; kain hijau depan juga sedikit tertarik. Tanpa kerusakan lain.
- **Mati:** di `warga.py` (dan `teknisi.py`) bingkai 14–26 memakai `turun = -0.12 / -0.2`, yang membenamkan badan ke dalam lantai preview (hanya sebagian roknya yang tampak). Di salinan ini `turun` diganti `-0.02 / 0.06 / 0.20 / 0.20` (badan terbalik telungkup di lantai, terlihat utuh di bingkai 14 dan 22, tanpa melar yang mencolok kecuali serpihan kain hijau seperti di Jalan). **Perlu diteruskan ke `warga.py`, `teknisi.py`, dan skrip lain bila pemilik setuju** (bila tidak, `Mati` di game akan membenamkan model ke tanah).
- Pada sudut ±45° tampak "tubuh kedua" (wajah/badan ganda dari foto samping yang menempel di sisi depan), cacat bawaan metode. Permukaan atas (puncak kepala, bahu) bertekstur memanjang.
- Sepatu belakang pada tampak samping (kaki satunya, lebih abu karena di belakang) sebagian masuk siluet; tidak berpengaruh karena irisan memakai tampak depan dan belakang untuk lebar.
- Cincin/liontin menempel di dada sebagai tekstur saja (tidak ada geometri); batu hijau tampak datar bila dilihat dari samping.

## Hal khusus lembar ini dan pelajaran untuk metode

1. **JPEG berlatar gradien** bekerja dengan salinan `siapkan_acuan_warga.py` tanpa perubahan metode; hanya `VIEWS`, `BIJI`, kolom contoh latar, dan dua parameter lantai yang berubah. Sisa galat model latar 0,6–0,7 (noise JPEG tidak mengganggu pada ambang 11, pembukaan 7 piksel).
2. **Kisi lantai membuat balok serpihan di samping sepatu.** Dengan `BARIS_LANTAI=1370` pada Warga, di lembar ini muncul tiga balok siluet palsu (±120 x 50 piksel) di kiri tiap kaki karena tepi kisi lantai ± bayangan lebih gelap dari model latar. Perbaikan: mulai penapis "hanya piksel gelap" lebih awal (`BARIS_LANTAI=1290`, luminans < 175) dan perkecil pembukaan area kaki dari 45 ke 21 piksel (45 memotong ujung sepatu menjadi kotak). Hasilnya bersih: lihat `diagnostik.png`.
3. **Titik biji** (`BIJI`) harus di badan pada ketiga tampak; pada pahlawan berjubah tubuh tengah tetap aman.
4. **Animasi Mati di salinan warga membenamkan model** (lihat di atas); sebaiknya perbaikan itu masuk ke dokumen metode dan semua skrip.
5. **Ukur lebar siluet per ketinggian dari `siluet.npz`** (daftar tengah-garis kiri/kanan tiap `z`) jauh lebih andal daripada membaca kisi pada gambar yang latarnya diperpanjang (`isi_latar` menyeret warna tepi sehingga tepi siluet tampak melebar di kisi).

## Belum

- Prefab, `Animator controller`, material `Seragam`/`WARNA_TIM`, dan `WarnaTim` untuk Angling Dharma di Unity; `.meta` FBX dibuat Unity saat Editor dibuka.
- Skala pahlawan (di atas 1,8 m) diatur kemudian, dan keris/senjata terpisah belum ada metodenya.
- Dilihat di kamera game nyata; pemilik belum menilai hasilnya.
