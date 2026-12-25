# Status: model Teknisi (26 Desember 2026, dibuat paralel dengan Warga)

Model Teknisi (tukang mesin dan bengkel) dari lembar acuan pemilik `docs/grafis/referensi-teknisi.png` ("MECHANIC & MACHINIST", 2720x1530), dibangun dengan metode baku `docs/METODE-MODEL-KARAKTER.md`: visual hull 1 cm, tekstur proyeksi tiga tampak lalu bake atlas 2048, rangka 16 tulang, empat animasi, potongan `WARNA_TIM`. Tanpa Unity Editor: berhenti di FBX dan pratinjau (belum ada prefab, controller, material URP).

## Berkas

| Berkas | Isi |
|---|---|
| `docs/grafis/referensi-teknisi.png` | Lembar acuan dari pemilik |
| `seni/blender/siapkan_acuan_teknisi.py` | Menyiapkan `seni/blender/acuan/teknisi/` (potongan, siluet, skala 694,1 px/m). Jalankan: `py -3.11 seni/blender/siapkan_acuan_teknisi.py` |
| `seni/blender/teknisi.py` | Salinan `prajurit.py`: titik sendi dan potongan tim disesuaikan; opsi baru `--awalan` (awalan nama pratinjau) dan `--anim Nama:bingkai` (pratinjau pose animasi) |
| `unity/AsSiyadah/Assets/Models/Teknisi/teknisi.fbx` | Keluaran FBX (menghadap +Z di Unity, 1 satuan = 1 m) |
| `docs/grafis/pilot-teknisi-{depan34,depan,belakang34,samping,atas}.png` | Pratinjau Blender |

Perintah: `blender -b --factory-startup -P seni/blender/teknisi.py -- --fbx <jalur absolut>/teknisi.fbx --render <jalur absolut>/docs/grafis` (jalur relatif untuk `--render` tidak menulis berkas di Blender ini; pakai jalur absolut). Blender: `C:\Users\roziq\tools\blender\blender.exe` (portabel 4.5.18 LTS; PC ini bukan `pc2`).

## Angka

`VOXEL terisi 229196`, `MODEL segitiga 13600` (badan; FBX penuh sama dengan prajurit: 4 mesh, badan + 3 potongan tim), `UKUR zmin=-0.004 zmax=1.806`, `BOBOT otomatis: grup 17 kosong: []` (bobot otomatis Blender berhasil, cadangan tidak terpakai).

Titik sendi diukur dari gambar depan/samping dengan kisi (`LENGAN` bahu 0,205/1,38, siku 0,325/1,12, pergelangan 0,385/0,98, ujung tangan 0,415/0,80; `LENGAN_Y` -0,035 sampai 0,07; `KAKI` 0,105/0,90, 0,135/0,50, 0,155/0,21). Potongan tim: `HelmPuncakTim` (puncak helm), `RanselAtasTim` (atas ransel), `RanselTutupTim` (tutup ransel di punggung, menimpa bidang biru di foto).

## Penilaian pratinjau (dibandingkan dengan lembar)

Benar: proporsi dan pakaian dari depan, samping, belakang sangat mirip lembar (helm dengan kacamata pelindung di dahi, overall biru tua kotor, lengan digulung, sarung tangan kulit, ikat pinggang perkakas dengan kunci pas dan palu di sisi, ransel kanvas). Kaki menapak. Jalan (langkah lebar, lengan mengayun) dan Serang (putar badan) tanpa kulit melar yang mencolok; Mati rebah ke tanah.

Cacat (sama seperti prajurit): "wajah dan badan kedua" pada sudut ±45° karena sisi model memakai foto tampak samping; permukaan atas (bahu, helm) bertekstur memanjang; tutup ransel biru dan garis biru helm di foto tetap biru di sisi yang tidak tertutup potongan tim (hanya puncak helm dan tutup ransel punggung yang berganti warna); perkakas di pinggang (kunci pas, palu) menyatu dengan paha di siluet depan sehingga tampak tebal; kunci pas dan palu tidak terpisah dari badan.

## Pelajaran segmentasi lembar baru (masuk ke dokumen metode oleh induk)

- Latar lembar ini gradien kebiruan dengan tengah lebih putih; helm putih/perak hampir sama terangnya dengan latar. **Ambang warna tunggal gagal** (lama: helm hilang; "kebiruan B-R>=5": bocor di tengah lembar). Yang berhasil: batas = tepi kuat (gradien > 5, dilebarkan 1 piksel) + banjir (flood) latar terang dari sudut gambar, lalu buka-tutup 9 piksel dan ambil hanya komponen yang memuat biji di badan.
- Baris lantai (kisi) menghalangi banjir (garis kisi bergradien) sehingga celah antar kaki ikut jadi "badan": untuk baris lantai (>= 1230) latar = piksel terang >= 175 tanpa syarat tepi.
- `ImageDraw.floodfill` Pillow 13 diam-diam tidak mengisi pada gambar besar ini (tidak mengubah apa pun, tanpa galat); `siapkan_acuan_teknisi.py` memakai pengisian per baris sendiri (`komponen`), tanpa scipy/cv2.
- Blender 4.5: `--render` dengan jalur relatif tidak menulis PNG (tanpa galat); pakai jalur absolut.

## Pembaruan klip Mati (25 Desember 2026)

Klip `Mati` lama menenggelamkan badan (turun -0,2 m dan lengan diayun ke bawah menembus lantai). Diperbaiki di `teknisi.py` (MATI_TURUN 0,16 dan lengan -30/-40); FBX penuh dan ringan dibangun ulang (versi ringan Teknisi baru dibuat sekarang: `teknisi-ringan.fbx`). Titik terendah mesh pada bingkai 26 kini -0,018 m (sebelumnya -0,33). Rincian di `docs/METODE-MODEL-KARAKTER.md` bagian 6.
