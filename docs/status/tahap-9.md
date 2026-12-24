# Status tahap 9 (tampilan dan suara)

Branch: `tahap-9-tampilan`

## Sudah
- `skrip/modul/rakit.gd`: perakit mesh low-poly dari kode (kotak, silinder, limas, atap, bola, kubah), warna di titik.
- `model_unit.gd`: warga, prajurit, penembak, tank, meriam, Roziq, Gajah Mada, tiap jenis berbeda.
- `model_bangunan.gd`: balai kota, rumah, barak, bengkel, tembok, menara, enam landmark, perancah.
- `model_alam.gd`: tanah, pohon (3 jenis), semak, batu, tebing, sumber bahan, gunung latar.
- `tampilan.gd`: memasang model ke unit, bangunan, sumber; animasi jalan, memukul, bekerja; efek percikan, debu, asap, api; runtuh, mayat, ledakan, rudal dan ledakan nuklir; tanah, langit.
- `hud.gd`: bilah bahan yang membungkus baris, minimap, tombol Peta (dua klik) dan Suara, info pilihan, tema.
- Dicek lewat tangkapan layar jendela sungguhan.

- `sintesis.gd` + `suara.gd`: 24 efek dan dua musik (damai, tempur; nada gamelan) disintesis dari kode, suara 3D berposisi, musik silih berganti menurut pertempuran, tombol M.
- `uji/uji_tampilan.gd` (56 pemeriksaan) lulus; enam uji lama lulus (uji_tahap1 kadang gagal di "tengah hutan": sudah dicatat sebelumnya, tidak memakai modul).

## Sedang
- Pemeriksaan FPS dan tangkapan layar lanjutan (layar akhir, nuklir, tombol panel).

## Belum
- Ukur FPS di RTX 3050 selama pertempuran besar.
