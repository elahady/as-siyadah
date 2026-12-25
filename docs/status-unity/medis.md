# Status: model Medis (25 Desember 2026, dibuat paralel dengan karakter lain)

Medis (entri 8 di [DESKRIPSI-KARAKTER.md](../DESKRIPSI-KARAKTER.md)) dibangun dari lembar acuan pemilik `docs/referensi-karakter/referensi-medis.jpeg` ("FIELD MEDIC", 2720x1530) dengan metode baku [METODE-MODEL-KARAKTER.md](../METODE-MODEL-KARAKTER.md): visual hull 1 cm, tekstur proyeksi tiga tampak lalu bake atlas 2048, rangka 16 tulang, empat animasi, potongan `WARNA_TIM`. Tanpa Unity Editor: berhenti di FBX dan pratinjau (belum ada prefab, controller, material URP).

## Berkas

| Berkas | Isi |
|---|---|
| `docs/referensi-karakter/referensi-medis.jpeg` | Lembar acuan dari pemilik (tidak diubah). |
| `seni/blender/siapkan_acuan_medis.py` | Menyiapkan `seni/blender/acuan/medis/` (depan, samping, belakang, `siluet.npz`, `metrik.json`; `diagnostik.png` ikut dibuat, jangan dikomit). `py -3.11 seni/blender/siapkan_acuan_medis.py` |
| `seni/blender/medis.py` | Salinan `teknisi.py` (opsi `--awalan`, `--anim Nama:bingkai`, `--segiempat`, `--gabung`) dengan data Medis; potongan warna tim memakai fungsi baru `lapis` (lihat bawah). |
| `unity/AsSiyadah/Assets/Models/Medis/medis.fbx` | Model penuh (13,6 ribu segitiga badan + 2 potongan tim, 3 mesh). |
| `unity/AsSiyadah/Assets/Models/Medis/medis-ringan.fbx` | `--segiempat 2400 --gabung`: badan 4,8 ribu segitiga, satu renderer (2 submesh: `Seragam`, `WARNA_TIM`). |
| `docs/grafis/pilot-medis-{depan34,depan,samping,belakang34,atas}.png` | Pratinjau Blender 5 sudut. |

Perintah ulang (jalur `--fbx` dan `--render` harus absolut):

```
py -3.11 seni/blender/siapkan_acuan_medis.py
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/medis.py -- --fbx C:\Project\as-siyadah\unity\AsSiyadah\Assets\Models\Medis\medis.fbx --render C:\Project\as-siyadah\docs\grafis
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/medis.py -- --fbx C:\Project\as-siyadah\unity\AsSiyadah\Assets\Models\Medis\medis-ringan.fbx --segiempat 2400 --gabung
```

## Angka

- Skala acuan 674,8 piksel per meter (tinggi tiap tampak 1216, 1216, 1212 piksel).
- `VOXEL terisi 208977`, `MODEL segitiga 13600` (penuh) dan `4800` (ringan), `UKUR zmin=-0.004 zmax=1.808`, `BOBOT otomatis: grup 17 kosong: []` (bobot otomatis Blender berhasil, cadangan tidak terpakai; berlaku untuk model penuh dan ringan).
- Titik sendi diukur dengan kisi meter di atas `depan.png`/`samping.png`: `LENGAN` bahu 0,205/1,38, siku 0,345/1,13, pergelangan 0,425/0,98, ujung tangan 0,445/0,80; `LENGAN_Y` -0,04, -0,025, 0,035, 0,08; `KAKI` 0,105/0,90, 0,13/0,50, 0,165/0,21; tulang belakang dan kepala sama dengan Teknisi (Panggul 0,90, Perut 1,05, Dada 1,26, Kepala 1,50 sampai 1,82).
- FBX diimpor ulang di Blender: klip `Diam-loop` (49 bingkai), `Jalan-loop` (25), `Serang` (22), `Mati` (26).

## Penilaian pratinjau (dibandingkan dengan lembar)

Benar: helm zaitun dengan lambang tambah putih di sisi, rompi pelindung dengan kantong magasin dan gunting di dada, tanda tambah putih di dada dan bahu, lengan baju digulung, sarung tangan abu-biru, sabuk dengan dua kantong, tas P3K di pinggang kanan (tanda tambah putih), ransel besar di punggung, celana kargo, bot cokelat. Siluet bersih (satu bagian, helm utuh, tanpa serpihan lantai); kaki menapak. Animasi: Jalan (langkah lebar, lengan mengayun), Serang (badan memutar dan menyentak) dan Mati (rebah ke depan sampai tengkurap) tanpa kulit melar atau robek yang mencolok, diperiksa pada bingkai Jalan 1/7/13/19, Serang 8, Mati 10/22 dari FBX hasil impor.

Warna tim: **bukan putih**. Acuan memang biru di dua tempat, dan hanya dua itu yang menjadi `WARNA_TIM`: garis memanjang di puncak helm dan tutup tas punggung (menutup bagian atas dan punggung tas). Helm lainnya zaitun dan tanda tambah putih tidak tersentuh, jadi potongan tim tetap beda dari simbol medis.

## Cacat dan batas

- Sama seperti karakter lain: "tubuh kedua" (kepala dan badan kedua) pada sudut sekitar 45 derajat karena foto samping menempel di sisi badan; permukaan atas (helm, bahu, atas ransel) bertekstur memanjang.
- Biru pada foto yang tidak tertutup potongan tim tetap biru: tepi garis biru helm di sisi dan bawah, tepi tutup tas di sisi tas, dan bagian belakang helm sedikit. Hanya dua potongan itu yang berganti warna di game.
- Gunting dan pisau kecil di dada, kantong, tas P3K di pinggang, dan sarung tangan menyatu dengan badan (bagian tekstur, bukan geometri terpisah); kantong pinggang menebalkan pinggul di siluet.
- Rongga ketiak tidak ada (batas metode): lengan terangkat tinggi akan melar, jadi `Serang` hanya memutar dan menyentak badan; Medis tidak bersenjata jadi cukup.
- Ada sedikit bayangan lantai di bawah sol bot pada siluet samping (sol tampak sekitar 1 cm lebih tebal); tidak terlihat di pratinjau.

## Pelajaran baru untuk dokumen metode (induk yang memindahkan)

1. **Segmentasi lembar ber-helm gelap:** model latar halus (`siapkan_acuan_warga.py`, polinomial derajat 6, selisih > 11) langsung menghasilkan siluet bersih tanpa penyesuaian kecuali kolom, biji, dan baris lantai. Sisa galat latar ±0,7. Untuk bot: **pembukaan 45 piksel di baris kaki (bawaan Warga) memotong ujung sepatu dan sol**; di lembar ini diganti pembukaan 15 piksel (`BARIS_SEPATU = 1300`) karena tidak ada bayangan lantai tebal, hasilnya sol dan ujung bot utuh. Periksa gambar `diagnostik.png` yang di-zoom di kaki, jangan hanya seluruh gambar.
2. **Potongan `WARNA_TIM` yang mengikuti lengkung** (fungsi `lapis` di `medis.py`): kotak datar (cara Teknisi) melayang atau menusuk di puncak helm yang berbentuk kubah dan di atas tas yang miring. Yang berhasil: buat jaring kulit selebar potongan dari **garis profil (y, z) yang sedikit di luar permukaan** (busur untuk helm, profil punggung lalu atas tas yang diambil dari voxel), lalu **Shrinkwrap `NEAREST_SURFACEPOINT` ke badan** (jarak 3 mm), dan buang titik yang harus pindah lebih dari 7 cm. Proyeksi lurus sepanjang sumbu (`PROJECT`) gagal: bagian belakang helm dan tepi tas yang curam meregang jadi dinding merah panjang ke leher dan pinggang.
3. **Bobot potongan tim harus disalin dari titik badan terdekat** (KDTree), bukan satu tulang (`Kepala` atau `Dada`): dengan bobot satu tulang potongan di atas tas melayang sebagai busur merah terpisah saat badan membungkuk di `Mati`/`Serang`, karena bobot kulit di tas dibagi beberapa tulang.
4. Menguji klip dari FBX hasil impor: selain slot aksi dan awalan `Rangka|Rangka|`, material hasil impor FBX Blender kadang tampak tembus pandang di pratinjau cepat; atur `blend_method = OPAQUE` dan hapus tautan alfa di skrip uji (hanya urusan pratinjau, FBX tidak bermasalah).

## Perlu keputusan pemilik

Tidak ada yang mendesak. Satu hal opsional: warna tim di game akan mengganti biru acuan hanya di puncak helm dan tutup tas; bila ingin garis biru helm dan tutup tas seluruhnya ikut (termasuk sisi tas), perlu menambah luas potongan tim atau memisahkan warna biru dari tekstur.
