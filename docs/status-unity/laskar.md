# Status: model Laskar (25 Desember 2026, PC rumah, dibuat paralel dengan karakter lain)

Laskar (entri 3 di [DESKRIPSI-KARAKTER.md](../DESKRIPSI-KARAKTER.md)) dibuat dari lembar acuan pemilik `docs/referensi-karakter/referensi-laskar.jpeg` ("SWORD INFANTRY", 2720x1530) dengan metode baku [METODE-MODEL-KARAKTER.md](../METODE-MODEL-KARAKTER.md): bentuk dari irisan siluet, tekstur dari proyeksi foto tiga tampak, rangka 16 tulang, empat animasi. Tanpa Unity Editor: berhenti di FBX dan pratinjau. Perisai (kolom kanan lembar) tidak dibuat.

## Berkas

| Berkas | Isi |
|---|---|
| `docs/referensi-karakter/referensi-laskar.jpeg` | Lembar acuan dari pemilik (tidak diubah). |
| `seni/blender/siapkan_acuan_laskar.py` | Menyiapkan `seni/blender/acuan/laskar/` (`py -3.11 seni/blender/siapkan_acuan_laskar.py`). `diagnostik.png` ikut dibuat, jangan dikomit. |
| `seni/blender/laskar.py` | Salinan `teknisi.py` (membawa opsi pratinjau `--awalan` dan `--anim Nama:bingkai`) dengan data Laskar. |
| `unity/AsSiyadah/Assets/Models/Laskar/laskar.fbx` | Model penuh, 13,6 ribu segitiga badan, 4 mesh (badan + 3 potongan tim). |
| `unity/AsSiyadah/Assets/Models/Laskar/laskar-ringan.fbx` | `--segiempat 2400 --gabung`: 4,8 ribu segitiga, 1 renderer. |
| `docs/grafis/pilot-laskar-{depan34,depan,samping,belakang34,atas}.png` | Pratinjau 5 sudut. |

Perintah ulang (jalur `--fbx` dan `--render` harus absolut):

```
py -3.11 seni/blender/siapkan_acuan_laskar.py
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/laskar.py -- --fbx C:/Project/as-siyadah/unity/AsSiyadah/Assets/Models/Laskar/laskar.fbx --render C:/Project/as-siyadah/docs/grafis
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/laskar.py -- --fbx C:/Project/as-siyadah/unity/AsSiyadah/Assets/Models/Laskar/laskar-ringan.fbx --segiempat 2400 --gabung
```

## Angka

- `VOXEL terisi 235220`, `MODEL segitiga 13600` (penuh) dan 4800 (ringan). `UKUR zmin=-0.007 zmax=1.807`. `BOBOT otomatis: grup 17 kosong: []` (bobot otomatis berhasil, cadangan tidak dipakai).
- Skala acuan 673,7 px/m (karakter setinggi ±1214 px). Kolom tampak pada lembar asli: depan 110-920, samping 940-1330, belakang 1430-2230 (perisai di kanan sengaja di luar kolom).
- FBX diimpor ulang di Blender: klip `Diam-loop` (49 bingkai), `Jalan-loop` (25), `Serang` (22), `Mati` (26); material `Seragam` dan `WARNA_TIM`.
- Titik sendi (kisi meter di atas `depan.png`/`samping.png`): `LENGAN = (0,21;1,42) (0,33;1,18) (0,44;0,96) (0,47;0,74)`, `LENGAN_R = 0,090 0,080 0,055 0,050`, `LENGAN_Y = -0,07 -0,09 0,01 0,07`, `KAKI = (0,12;0,90) (0,15;0,48) (0,19;0,20)`.
- Warna tim (`WARNA_TIM`, tiga potongan): `HelmPuncakTim` (kubah pipih di puncak helm), `RanselAtasTim` (atas ransel), `RanselTutupTim` (pelat di tutup ransel punggung, menimpa bidang biru di foto).

## Yang tampak benar dibanding lembar

Helm balistik dengan pelindung leher, rompi pelindung dengan pelat dada, bahu dan lengan atas berpelindung, pelindung siku dan lutut, sarung tangan tanpa jari, sepatu bot taktis, ransel taktis di punggung, kain batik di pinggang (simpul dan ujung menjuntai di depan), dan **sarung pedang ramping di pinggang kiri** yang ikut siluet depan dan belakang. Kaki menapak. Proporsi dari depan, samping, dan belakang sangat mirip lembar.

## Cacat dan batas (jujur)

- **Sarung pedang** tampak sebagai pita tipis gelap menempel di paha kiri; ujung bawahnya tidak setajam di lembar, dan di tampak samping tak terlihat (memang tersembunyi di sisi kiri). Dibiarkan sesuai hasil siluet.
- Pada sudut ±45° tampak "tubuh kedua" (foto samping menempel di sisi badan yang datar), bawaan metode.
- Permukaan atas (puncak helm, bahu, atas ransel) bertekstur memanjang. Potongan tim hanya mengganti warna di tempatnya: **garis biru di helm dan tutup biru ransel di foto tetap biru** di sisi yang tidak tertutup potongan (puncak helm tertutup kubah kecil; tutup ransel tertutup pelat persegi yang tampak seperti kotak menempel, tidak mengikuti ujung runcing tutup).
- Lengan bawah bertekstur belang di tampak 3/4 (foto samping diproyeksikan ke lengan yang diputar), bawaan metode.
- Animasi: Jalan (bingkai 1, 7, 13, 19) kaki berayun lebar, sepatu agak melar di tumit, tanpa robekan; Serang (bingkai 8) memutar badan tanpa kulit melar mencolok; Mati sampai bingkai 22 rebah tertelungkup. Potongan tim bersifat kaku (terikat tulang Dada/Kepala), jadi pada pose Mati pelat ransel tampak sedikit melayang di atas ransel yang melentur.
- Perisai tidak dibuat (lembar terpisah).

## Pelajaran baru (untuk dokumen metode; induk yang memindahkan)

1. **Sarung/pedang di satu sisi menggeser "tengah badan".** Skrip siapkan menghitung `pusat` dari lebar siluet pada z 0,3-0,8 m; di Laskar sarung pedang kiri membuat pusat meleset 6,5 cm (kaki tampak tak simetris terhadap sumbu x=0, garis hijau kisi di luar tengah helm). Perbaikan: pada tampak depan dan belakang hitung `pusat` dari baris bahu-lengan (z 1,1-1,6 m, simetris dalam pose A); tampak samping tetap memakai kaki.
2. **Mati di `warga.py`/`teknisi.py` membenamkan badan di lantai.** Roboh ke depan memutar badan -90 derajat sehingga ransel (y -0,33) jadi atas dan dada jadi bawah; titik terendah z = -0,15 + `turun`. Dengan `turun` akhir -0,2 seluruh badan di bawah lantai (hanya ransel dan tutup helm tampak). Di `laskar.py` urutan `turun` diubah ke -0,02 / +0,04 / +0,13 / +0,13 dan badan rebah di atas lantai. Karakter lain sebaiknya disamakan bila tubuhnya serupa (ransel di punggung).
3. **Potongan tim di puncak helm harus berbentuk kubah, bukan kotak rata.** Kotak rata dengan sisi atas sedikit di bawah puncak voxel tenggelam di tengah dan hanya tepinya muncul sebagai garis tipis (halus Laplacian menaikkan puncak ±7 mm). `elips()` di `laskar.py` membuat elipsoid pipih yang puncaknya 4 mm di atas titik tertinggi vertex sesungguhnya (`z_atas_helm` dihitung dari mesh, bukan voxel).
4. **Jendela `tinggi_di` untuk ransel harus di belakang tudung leher.** Tudung pelindung leher menjangkau y = -0,22 dan lebih tinggi dari ransel; jendela y(-0,34; -0,25) menghindarinya.
5. **Garis pemandu horizontal di lembar ini menyentuh puncak helm** (garis di baris ±211 px), tetapi pembukaan 7 piksel dan banjir dari biji badan sudah cukup; siluet bersih tanpa perubahan lain dari `siapkan_acuan_warga.py` selain kolom, biji, baris lantai (`BARIS_LANTAI=1250`, sepatu gelap), dan pembuangan semua piksel di luar kolom tampak (menghindari perisai di kolom kanan).
