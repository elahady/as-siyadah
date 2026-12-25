# Status: model Penombak (25 Desember 2026, PC rumah, dibuat paralel dengan karakter lain)

Penombak (entri 4 di [DESKRIPSI-KARAKTER.md](../DESKRIPSI-KARAKTER.md)) dari lembar acuan pemilik `docs/referensi-karakter/referensi-penombak.jpeg` ("AGILE SPEAR INFANTRY", 2720x1530), dengan metode baku [METODE-MODEL-KARAKTER.md](../METODE-MODEL-KARAKTER.md): bentuk dari irisan siluet, tekstur dari proyeksi foto tiga tampak, rangka 16 tulang, empat animasi. Tombak tidak dibuat (di lembar ada, terpisah, di kolom kanan; sengaja di luar kolom tampak).

## Berkas

| Berkas | Isi |
|---|---|
| `docs/referensi-karakter/referensi-penombak.jpeg` | Lembar acuan (tidak diubah). |
| `seni/blender/siapkan_acuan_penombak.py` | Menyiapkan `seni/blender/acuan/penombak/` (`py -3.11 seni/blender/siapkan_acuan_penombak.py`). `diagnostik.png` ikut dibuat, jangan dikomit. |
| `seni/blender/penombak.py` | Salinan `teknisi.py` (opsi `--awalan`, `--anim`) ditambah `--tajam` dari `warga.py`; data Penombak. |
| `unity/AsSiyadah/Assets/Models/Penombak/penombak.fbx` | Penuh, 13,6 ribu segitiga, 2 mesh (badan + `HelmPuncakTim`). |
| `unity/AsSiyadah/Assets/Models/Penombak/penombak-ringan.fbx` | `--segiempat 2400 --gabung`, 4,8 ribu segitiga, satu renderer. |
| `docs/grafis/pilot-penombak-{depan34,depan,samping,belakang34,atas}.png` | Pratinjau 5 sudut. |

Perintah ulang:

```
py -3.11 seni/blender/siapkan_acuan_penombak.py
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/penombak.py -- --fbx C:/Project/as-siyadah/unity/AsSiyadah/Assets/Models/Penombak/penombak.fbx --render C:/Project/as-siyadah/docs/grafis
C:\Users\roziq\tools\blender\blender.exe -b --factory-startup -P seni/blender/penombak.py -- --fbx C:/Project/as-siyadah/unity/AsSiyadah/Assets/Models/Penombak/penombak-ringan.fbx --segiempat 2400 --gabung
```

## Angka

- `VOXEL terisi 136272` (lebih ramping dari Teknisi, 229196), `MODEL segitiga 13600` (penuh) dan `4800` (ringan), `UKUR zmin=-0.013 zmax=1.812`, `BOBOT otomatis: grup 17 kosong: []` (bobot otomatis berhasil, cadangan tidak terpakai; sama untuk versi ringan).
- Skala acuan 677,4 px/m (tinggi karakter 1217-1221 px di ketiga tampak, selisih < 0,4%).
- Titik sendi (kisi meter di atas `depan.png`/`samping.png`): `LENGAN = (0,22;1,38) (0,32;1,12) (0,37;0,96) (0,45;0,78)`, `LENGAN_R = 0,080/0,065/0,060/0,050`, `LENGAN_Y = -0,04/-0,07/0,0/0,03` (lengan menekuk ke depan pada pergelangan di tampak samping), `KAKI = (0,11;0,90) (0,145;0,50) (0,16;0,21)`.
- Impor ulang FBX di Blender: klip `Diam-loop` (49 bingkai), `Jalan-loop` (25), `Serang` (22), `Mati` (26). Dirender: Jalan 1/7/13/19, Serang 8, Mati 10/22.

## Yang tampak benar dibanding lembar

Helm zaitun dengan pelindung leher (kerudung) panjang sampai bahu dan ikat kepala di bawah tepi helm; rompi pelindung tipis; pelindung bahu; sarung tangan panjang; sabuk dengan dua kantong dan mata tombak cadangan di kanan (menempel, terbaca dari depan dan samping); pelindung paha, lutut, dan tulang kering; sepatu bot. Proporsi lebih ramping dan tinggi daripada Teknisi. Kaki menapak. Siluet dan warna cocok dengan lembar dari depan, samping, belakang.

Animasi: Jalan (langkah lebar, lengan mengayun), Serang (badan memutar dan menyentak), Mati (rebah) tanpa kulit melar atau robek yang mencolok; paha tampak sedikit menggembung di pinggul pada Jalan (pelindung paha ikut tertarik), tidak mengganggu.

## Warna tim

Satu potongan `HelmPuncakTim` (`WARNA_TIM`, tanpa tekstur) di puncak helm, 10 x 24 cm, mengikuti kubah. Tidak ada ransel, jadi tidak ada potongan kedua. Bidang biru di foto helm tetap ada di sisi dan depan kubah (hanya puncak yang berganti warna), tampak sebagai pinggiran biru di sekeliling potongan merah; itu tekstur, bukan potongan tim.

## Cacat dan batas

- Pada sudut ±45° tampak "wajah/badan kedua" (cacat bawaan metode). Permukaan atas bertekstur memanjang.
- Mata tombak cadangan di sabuk setipis ±1,5 cm: ada tetapi tebal dan tidak tajam.
- Tangan: jari-jari menyatu jadi satu bentuk sarung tangan (visual hull).
- Tombak tidak dibuat (sesuai tugas; lembar punya tombak terpisah, nanti dengan metode senjata). Serang belum menusuk, masih putar badan.

## Pelajaran baru untuk dokumen metode

1. **Warna tim di kubah (helm bulat):** kotak datar tidak cocok. Penghalusan Laplacian (volume dipertahankan) menggelembungkan puncak ±1 cm di atas puncak voxel (`zmax` 1,812 vs puncak voxel 1,800), jadi kotak yang ditaruh dari tinggi voxel terkubur di tengah dan menjuntai di ujungnya (terlihat di sudut belakang). Perbaikan di `penombak.py` (`tambalan_helm`): jaring titik dijatuhkan ke permukaan badan akhir dengan `BVHTree.ray_cast` dari atas, naik 2 mm, lalu Solidify ke dalam 8 mm. Rentang y jangan terlalu ke belakang (di bawah ±-0,1 m jaring mendarat di kerudung leher).
2. **Lembar berkarakter gelap di latar terang:** model latar polinomial (cara Warga) langsung bersih dengan ambang selisih 14 (Warga 11) dan pembukaan/penutupan 7 piksel; tanpa perlakuan khusus kepala. Cukup membatasi ke kolom tampak (`mk &= kolom`), karena kolom ke-4 berisi tombak terpisah yang bukan bagian dari biji badan tapi dekat tampak belakang. Di baris lantai (>= 1330) hanya piksel gelap (< 170) dihitung.
3. Ukur titik sendi dari `depan.png` hasil siapkan: latar yang diisi tampak "menyebar" (isi_latar), tepi badan asli ada di `diagnostik.png`/siluet; jangan membaca tepi badan dari sebar itu.
