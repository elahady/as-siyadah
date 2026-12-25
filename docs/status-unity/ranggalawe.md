# Status: model Ranggalawe (25 Desember 2026, PC rumah)

Ranggalawe (entri 15 di [DESKRIPSI-KARAKTER.md](../DESKRIPSI-KARAKTER.md); pahlawan, Tuban) dibuat dari lembar acuan pemilik `docs/referensi-karakter/referensi-ranggalawe.jpeg` (judul "RONGGOLAWE (WARRIOR OFFICER)", 2720x1530) dengan metode baku [METODE-MODEL-KARAKTER.md](../METODE-MODEL-KARAKTER.md). Ejaan berkas mengikuti proyek: `ranggalawe`.

## Berkas

| Berkas | Isi |
|---|---|
| `docs/referensi-karakter/referensi-ranggalawe.jpeg` | Lembar acuan dari pemilik (tidak diubah). |
| `seni/blender/siapkan_acuan_ranggalawe.py` | Menyiapkan data acuan ke `seni/blender/acuan/ranggalawe/` (`py -3.11 seni/blender/siapkan_acuan_ranggalawe.py`). `diagnostik.png` di folder itu hanya untuk dilihat, jangan dikomit. |
| `seni/blender/ranggalawe.py` | Salinan `warga.py` dengan data Ranggalawe; punya opsi `--awalan` dan `--anim Nama:bingkai` (pratinjau pose) seperti `teknisi.py`. |
| `unity/AsSiyadah/Assets/Models/Ranggalawe/ranggalawe.fbx` | Model penuh, 13,6 ribu segitiga (badan) + 2 pelat warna tim (54 segitiga tiap pelat), 3 mesh. |
| `unity/AsSiyadah/Assets/Models/Ranggalawe/ranggalawe-ringan.fbx` | `--segiempat 2400 --gabung`: 4,9 ribu segitiga, 1 renderer, 2 submesh (`Seragam`, `WARNA_TIM`). |
| `docs/grafis/pilot-ranggalawe-{depan34,depan,samping,belakang34,atas}.png` | Pratinjau 5 sudut. |

Perintah ulang:

```
py -3.11 seni/blender/siapkan_acuan_ranggalawe.py
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/ranggalawe.py -- --fbx C:\Project\as-siyadah\unity\AsSiyadah\Assets\Models\Ranggalawe\ranggalawe.fbx --render C:\Project\as-siyadah\docs\grafis --awalan pilot-ranggalawe
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/ranggalawe.py -- --fbx C:\Project\as-siyadah\unity\AsSiyadah\Assets\Models\Ranggalawe\ranggalawe-ringan.fbx --segiempat 2400 --gabung
```

## Hasil ukur

- `UKUR zmin=-0.005 zmax=1.798`. Skala acuan 676 piksel per meter (karakter ±1220 piksel). Segitiga badan 13.600 (penuh), 4.800 badan / 4.908 total (ringan). Voxel terisi 257.566.
- `BOBOT otomatis: grup 17 kosong: ['Akar', 'Panggul']` -> bobot otomatis Blender GAGAL sebagian, skrip memakai **bobot cadangan** (jarak ke tulang). Dengan jari-jari warga (Panggul/Perut 0,22) Panggul tetap kosong, karena badan Ranggalawe lebar (setengah lebar ±0,27 m di sabuk) sehingga tak ada titik permukaan dalam jangkauan sumbu. Jari-jari dinaikkan (Panggul/Perut 0,32; Dada 0,34; Kepala 0,18): hasil `BOBOT jarak: grup kosong: ['Akar']` (Akar memang tak berbobot, disengaja).
- FBX diimpor ulang di Blender: 17 tulang (termasuk Akar), klip `Rangka|Rangka|Diam-loop` (49 bingkai), `Jalan-loop` (25), `Serang` (22), `Mati` (26); material `Seragam` dan `WARNA_TIM` (tanpa tekstur) terpisah. Arah hadap +Y (FBX diputar 180 derajat seperti salinan).

## Warna tim

Dua pelat datar `WARNA_TIM` (`BahuKananTim`, `BahuKiriTim`) di puncak pelindung bahu, sedikit miring mengikuti lereng bahu (z puncak voxel 1,52 m). Pilihan: ikat kepala adalah pita tipis tanpa bidang atas (puncak kepala tertutup rambut), sedangkan pelindung bahu paling besar dan paling datar dari kamera atas. Ikat kepala tetap merah tua dari tekstur (untuk tim merah akan tampak serasi, untuk tim lain tidak diubah).

## Hal khusus lembar ini

1. **Latar dan segmentasi:** gradien kebiruan seperti Warga, jadi memakai model latar polinomial (`siapkan_acuan_warga.py`) hampir tanpa perubahan: hanya `VIEWS` (depan 110-910, samping 1010-1650, belakang 1800-2620), `BIJI`, dan kolom contoh latar. Siluet bersih satu bagian (dilihat di `diagnostik.png`), ikat kepala dan ekornya utuh.
2. **Sarung pedang yang menjorok:** di tampak samping sarung (±0,9 m) menjulur ±0,5 m ke belakang badan dan gagangnya ke depan sabuk. Irisan siluet akan membuatnya lempengan selebar badan di belakang kaki. Karena sarung "menempel di badan" (brief), siluet SAMPING dipotong pada kedalaman badan: `CLIP_BELAKANG` (kiri x=1225 px, baris 590-1165) dan `CLIP_DEPAN` (kanan x=1484 px, baris 634-845), lalu serpihan terputus dibuang. Tampak depan dan belakang tidak dipotong, jadi sarung tetap tampak di tekstur dan di siluet depan. Pedang tidak dibuat.
3. **Titik pusat tampak:** `pusat` di metrik.json tadinya dihitung dari baris z 0,3-0,8 m, tempat sarung memelarkan siluet (pusat samping meleset ±0,1 m). Diganti baris z 0,05-0,35 m (tungkai bawah). Pelajaran umum untuk lembar yang membawa sarung/tas di pinggang.
4. **Titik sendi (kisi meter):** `LENGAN = (0,29;1,38) (0,385;1,08) (0,42;0,88) (0,43;0,78)`, `LENGAN_R = 0,095 0,075 0,058 0,050`, `LENGAN_Y = -0,09 -0,07 0,00 0,03`, `KAKI = (0,13;0,92) (0,18;0,50) (0,20;0,17)`, tulang belakang Panggul 0,88-1,00, Perut 1,00-1,22, Dada 1,22-1,50, Kepala 1,50-1,82. Zona lengan dilebarkan 0,115 -> 0,14 (`ZONA_LENGAN`) karena pelindung bahu menjorok sampai x=0,42 m.
5. **Animasi Mati:** warisan warga menurunkan Akar 0,2 m; pada badan setebal ini dada tenggelam di bawah lantai (hanya pelat bahu tampak). Di `ranggalawe.py` Akar justru dinaikkan (0,22 m pada bingkai 22) sehingga badan rebah tertelungkup di atas tanah. Warga dan Teknisi mungkin punya masalah yang sama bila badan mereka tebal; belum diperiksa.

## Cacat dan batas yang diketahui

- Bawaan metode: "tubuh kedua" pada sudut 45° (muka kedua di sisi kepala dan dada), tekstur memanjang di permukaan atas.
- **Sarung pedang:** hanya ada sebagai tekstur di badan plus sirip tipis di sisi kiri pinggang (bagian sarung yang lebih lebar dari rok baja di tampak depan/belakang) dan lempengan kayu di sisi paha pada tampak samping. Bagian yang menjorok ke belakang dan ujungnya hilang (disengaja). Saat berjalan, sirip itu ikut berayun bersama paha dan tampak seperti lempeng gelap mengilap yang melambai (lihat pose Jalan bingkai 7 dan 19).
- **Rok baja dan kain di pinggang menjembatani kedua kaki:** metode tidak memisahkan kaki di sana. Bobot cadangan membagi rok ke paha kiri/kanan menurut jarak, sehingga saat melangkah ada pelat rok yang melar dan menembus (terutama pelat samping rok); tampak jelas di Jalan bingkai 7 dan 19 serta Mati. Tidak ada robekan lubang, tetapi bukan gerak kain yang wajar. Diterima sebagai batas metode.
- Pose Serang tetap sama dengan Warga (badan memutar dan menyentak, lengan menekuk sedikit); tak bersenjata jadi tidak membidik.
- Ikat kepala: ekor kain di tampak belakang menjadi gumpalan tipis di belakang leher (dari siluet samping); masih terbaca merah dan terlihat sesuai.
- Bahu dan lengan atas berotot: bentuk dan pelindung lengan bawah terbawa baik dari siluet; jari tangan menyatu (jari-jari sebesar ±1-2 cm tidak bertahan).

## Belum

- Prefab, Animator, material Unity dan `WarnaTim`; dilihat di kamera game; penilaian pemilik. Skala pahlawan (di atas 1,8 m) diatur kemudian.
