# Status: model Pendekar (25 Desember 2026, PC rumah, dibuat paralel dengan karakter lain)

Pendekar (entri 5 di [DESKRIPSI-KARAKTER.md](../DESKRIPSI-KARAKTER.md)) dari lembar acuan pemilik `docs/referensi-karakter/referensi-pendekar.jpeg` ("TRADITIONAL PENDEKAR (WARRIOR)", 2720x1530), dengan metode baku [METODE-MODEL-KARAKTER.md](../METODE-MODEL-KARAKTER.md): visual hull 1 cm, tekstur proyeksi tiga tampak lalu bake atlas 2048, rangka 16 tulang, empat animasi, potongan `WARNA_TIM`. Tanpa Unity Editor: berhenti di FBX dan pratinjau (belum ada prefab, controller, material URP).

## Berkas

| Berkas | Isi |
|---|---|
| `docs/referensi-karakter/referensi-pendekar.jpeg` | Lembar acuan dari pemilik (tidak diubah) |
| `seni/blender/siapkan_acuan_pendekar.py` | Menyiapkan `seni/blender/acuan/pendekar/` (potongan, siluet, metrik, `diagnostik.png`). `py -3.11 seni/blender/siapkan_acuan_pendekar.py` |
| `seni/blender/pendekar.py` | Salinan `teknisi.py` dengan data Pendekar (opsi `--awalan`, `--anim Nama:bingkai`, `--segiempat`, `--gabung` ikut) |
| `unity/AsSiyadah/Assets/Models/Pendekar/pendekar.fbx` | Penuh: 13,6 ribu segitiga badan (+54 segitiga potongan tim), 2 mesh |
| `unity/AsSiyadah/Assets/Models/Pendekar/pendekar-ringan.fbx` | Ringan (`--segiempat 2400 --gabung`): 4,8 ribu segitiga, 1 mesh (2 submesh) |
| `docs/grafis/pilot-pendekar-{depan34,depan,samping,belakang34,atas}.png` | Pratinjau 5 sudut |

Perintah:

```
py -3.11 seni/blender/siapkan_acuan_pendekar.py
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/pendekar.py -- --fbx <abs>/unity/AsSiyadah/Assets/Models/Pendekar/pendekar.fbx --render <abs>/docs/grafis
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/pendekar.py -- --fbx <abs>/unity/AsSiyadah/Assets/Models/Pendekar/pendekar-ringan.fbx --segiempat 2400 --gabung
```

## Angka

- Skala acuan 677,2 px/m (tinggi tiap tampak 1222, 1221, 1214 piksel). Model latar: sisa galat 0,7 per kanal.
- `VOXEL terisi 189226`, `MODEL segitiga 13600` (ringan 4800), `UKUR zmin=-0.007 zmax=1.801`, `BOBOT otomatis: grup 17 kosong: []` (bobot otomatis berhasil, cadangan tidak dipakai).
- FBX diimpor ulang di Blender: klip `Rangka|Rangka|Diam-loop` (1-49), `Jalan-loop` (1-25), `Serang` (1-22), `Mati` (1-26), pada FBX penuh dan ringan.
- Titik sendi (kisi meter di atas `depan.png`/`samping.png`): `LENGAN` bahu (0,21; 1,38), siku (0,325; 1,10), pergelangan (0,385; 0,93), ujung tangan (0,40; 0,76); `LENGAN_R` 0,075/0,068/0,065/0,045; `LENGAN_Y` -0,07/-0,09/-0,01/0,05; `KAKI` (0,105; 0,90), (0,14; 0,50), (0,20; 0,21) dengan `KAKI_Y` -0,05/-0,08/-0,05; tulang belakang sedikit ke belakang (y -0,04 sampai -0,02) sesuai tampak samping (celana pangsi lebar: sumbu tungkai diukur dari sepatu, bukan dari tepi celana).
- Warna tim: satu potongan `UdengAtasTim` (0,13 x 0,15 x 0,018 m) di puncak kepala = bagian atas pipih udeng yang biru di lembar. Tanpa ransel, jadi tidak ada potongan lain.

## Penilaian pratinjau (dibandingkan dengan lembar)

Benar: proporsi dan pakaian dari depan, samping, belakang sangat mirip lembar: udeng hitam dengan bagian atas biru, baju pangsi hitam, pelindung dada bersegmen dengan tali bahu, pelindung lengan bawah, stagen bermotif dengan simpul dan ujung menjuntai di depan, celana longgar, sepatu ringan. Dari belakang terlihat tali dan sarung pedang menyilang di punggung dan keris bergagang kayu di pinggang belakang (menempel pada tekstur). Kaki menapak. Jalan (langkah lebar, lengan mengayun), Serang (putar badan, menyentak), Mati (rebah) tanpa kulit melar atau robek yang mencolok pada bingkai yang diperiksa (Jalan 1/7/13/19, Serang 8, Mati 10/22).

## Cacat dan batas

- Sama dengan karakter lain: "wajah/badan kedua" pada sudut ±45°, permukaan atas (bahu, kepala) bertekstur memanjang.
- **Gagang dan sarung pedang di punggung** terbentuk dari irisan siluet sebagai batang tipis miring menempel punggung (tampak jelas dari belakang 3/4, sebagian terputus pada gagang atas); bukan pedang terpisah. **Keris** hanya tekstur di pinggang belakang (tidak menjorok di siluet). Tidak ditambal geometri karangan.
- Ujung stagen di depan menyatu dengan paha pada siluet depan, tampak agak tebal.
- Bagian biru udeng di foto tetap biru di sisi yang tidak tertutup potongan tim (hanya puncak yang berganti warna).
- Bagian atas pipih udeng dari lembar bukan bidang datar sempurna (kepala melengkung): potongan tim memotong kurva itu, tepinya sedikit terlihat dari kamera atas.
- Serang masih memutar dan menyentak badan (belum membidik), sama seperti karakter lain.

## Pelajaran baru (untuk dokumen metode, dipindahkan induk)

1. **Pakaian gelap di latar terang:** model latar polinomial (cara Warga) paling bersih. Kulit, ikat kepala biru, dan tepi tipis ikut tanpa tambalan. Contoh latar di celah antar tampak: `(0,190) (850,1190) (1500,1890) (2530,2720)`.
2. **Lantai dan sepatu:** pembukaan 45 piksel di area kaki (cara Warga) memotong moncong sepatu yang sebagian terang, sedangkan bayangan/kisi lantai yang tidak terlalu terang lolos ambang selisih. Yang berhasil di sini: dari baris 1250 ke bawah hanya piksel dengan luminans < 185 yang dihitung (celana, sepatu), lalu pembukaan 15 piksel saja. Ambang 140 memotong sepatu; tanpa batas luminans muncul gumpalan lantai di sisi sepatu.
3. **Klip `Mati` bawaan `prajurit.py`/`teknisi.py` menenggelamkan badan ke lantai** (`Akar` turun -0,2 pada putaran -90 derajat: badan rebah setebal ±0,25 m di bawah z=0). Di `pendekar.py` turunan diganti menjadi +0,03 (bingkai 14) dan +0,11 (bingkai 22 dan 26) sehingga badan rebah di atas tanah. Berlaku juga untuk Warga dan Teknisi bila ingin diperbaiki.
4. Pada lembar yang pakaiannya hitam, gambar kisi meter di atas `depan.png`/`samping.png` (bukan lembar asli) tetap cukup: gambar itu sudah berskala sama dengan `metrik.json`.

## Belum

- Prefab, `Animator controller`, material `Seragam`/`WARNA_TIM`, dan `WarnaTim` untuk Pendekar di Unity; `.meta` FBX dibuat Unity saat Editor dibuka.
- Dilihat di kamera game nyata; pemilik belum menilai hasilnya.
- Pedang dan keris sebagai senjata terpisah (lembar senjata belum ada).
