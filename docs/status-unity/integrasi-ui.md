# Integrasi UI futuristik (UI-1, UI-2, LayarAkhir)

Dikerjakan 25 Desember 2026 oleh koordinator integrasi di worktree `C:/w/integrasi` (cabang `unity-integrasi-ui`, dari `origin/main` `afda177`). Tiap tahap: kompilasi bersih, EditMode penuh, PlayMode penuh, lalu dorong ke `main` (fast-forward, tanpa force). Hasil XML di `C:/w/_hasil/ui-integrasi-*.xml` (tidak di repo).

## Urutan, hash, dan hasil uji

| Tahap | Isi | Hash di `main` | Konflik | EditMode | PlayMode penuh |
|---|---|---|---|---|---|
| 1 | UI-1 `unity-ui-gaya` (gabung `--no-ff`) + penyambungan bingkai minimap ke minimap Jatim paket B | gabung `65cae90`, sambungan `4ac694e` | tidak ada (git menggabung otomatis, makna `Hud.cs`/`HudGrafik.cs` diperiksa tangan, lihat bawah) | 117: 115 lulus, 0 gagal, 2 dilewati (`SpikeS1b/S1c.Jalankan`, sengaja) | 354: 350 lulus, 0 gagal, 4 dilewati (3 tangkapan UI-1 + `TangkapanKameraJatim`) |
| 2 | UI-2 `unity-ui-layar` (gabung `--no-ff`) | `2bdbf33` | tidak ada | 117: 115 lulus, 0 gagal, 2 dilewati | 367: 361 lulus, 0 gagal, 6 dilewati (tangkapan layar [Explicit]) |
| 3 | `DialogHasil` dipasang ke `LayarAkhir`, perbaikan tema tombol, tangkapan layar integrasi | `0da84bf` | - | 117: 115 lulus, 0 gagal, 2 dilewati | 370: 362 lulus, 0 gagal, 8 dilewati (semua tangkapan [Explicit] + satu uji kamera render) |

Dorong ke `main`: `afda177..4ac694e`, `4ac694e..2bdbf33`, `2bdbf33..0da84bf` (fast-forward). `UjiTahap1.DuaPuluhUnitBerjalanMenghindariRintangan` tidak gagal pada satu pun putaran.

## Tahap 1: UI-1 dan paket B

- `Hud.cs`, `HudGrafik.cs` ikut diubah UI-1 (HUD, gaya) dan paket B (`BuatMinimapJatim` memanggil `MinimapJatim.Buat`); git menggabung tanpa konflik karena kedua sisi menyentuh bagian berbeda. Dicek manual: `BuatMinimap` memanggil `BuatMinimapJatim` di medan Jatim lalu keluar; `Hud.Tik` memanggil `SelarasBingkaiMinimap()` untuk arena maupun Jatim, jadi bingkai bergaya UI-1 (`BingkaiMinimap`, `PenandaMinimap` dengan sudut amber dan tombol zoom +/-) mengikuti `Hud.Minimap` apa pun isinya.
- Bingkai (lapik 10) menimpa label `InfoDaerah` paket B (diletakkan 4 satuan di atas minimap). Perbaikan: konstanta `Hud.LapikBingkaiMinimap` = 10, dan `InfoDaerah` naik sebesar itu (4 + lapik).
- Uji baru `UjiKameraJatim.BingkaiBergayaMengelilingiMinimapJatimDenganZoom`: bingkai membungkus area minimap Jatim dan di dalam layar, urutan gambar (bingkai di bawah isi, penanda dan tombol di atas), label daerah di atas bingkai, tombol +/- benar-benar mengubah `KameraRts.Jarak`.

## Tahap 2: UI-2

Lulus apa adanya (WIP-nya tidak bermasalah). `GayaLayar` (lapisan gaya sementara UI-2) masih terpisah dari `GayaFuturistik` UI-1; belum disatukan (lihat risiko).

## Tahap 3: DialogHasil di LayarAkhir (paket D)

Susunan baru: `LayarAkhir/DialogHasil/Kotak/{Judul, Subjudul, Tabel/Baris_n/{Label,Nilai}, MainLagi, Kembali}`. Konstanta `LayarAkhir.JalurKotak`. Akar `LayarAkhir` dan dialog tidak menelan klik di luar kotak (tirai mati), seperti sebelumnya, supaya tombol "Kembali ke peta" modul peradaban (arena/kampanye) tetap terjangkau.

Teks (Indonesia):
- Jatim: judul `HasilAkhir.Judul` ("JAWA TIMUR DIKUASAI" / "KALAH"), subjudul "MISI SELESAI // 38 DAERAH" atau "MISI GAGAL // PASUKAN HABIS", baris WAKTU / UNIT HILANG / DAERAH DIKUASAI, tombol "[ MAIN LAGI ]".
- Arena/kampanye: judul "MENANG"/"KALAH", baris WAKTU dan UNIT HILANG (BARU: `Tempur.TampilkanAkhir` kini mengirim `HasilAkhir`; dulu tanpa statistik), tombol "[ MAIN LAGI ]".

Uji yang diubah bersamaan:
- `UjiKepemilikanDaerah` (menang dan kalah Jatim): bukan lagi `CariTeks("Waktu: ")`, `"Unit hilang: N"`, `"Daerah dikuasai: N/38"` melainkan `NilaiBaris("WAKTU"|"UNIT HILANG"|"DAERAH DIKUASAI")` (label huruf besar, nilai di komponen `Nilai`: "38/38", "0", "2/38"); judul "JAWA TIMUR DIKUASAI" / "KALAH" tetap dicari; tombol `LayarAkhir/DialogHasil/Kotak/MainLagi` ada, `.../Kembali` tidak; tombol lama `LayarAkhir/MainLagi` tidak ada.
- `UjiTempur.MenangDanKalah_LayarAkhirDenganMainLagi`: jalur `Kotak/Judul`, `Kotak/MainLagi` (teks "[ MAIN LAGI ]"), baris WAKTU dan UNIT HILANG.
- Baru: `UjiKepemilikanDaerah.TemaTombolHudTidakMerusakTombolLayarAkhirBergayaSendiri`.

### Bug nyata yang ditemukan dan diperbaiki
`Hud.TemaiTombol` menema SEMUA `Button` di bawah akar UI lewat `GayaFuturistik.TerapkanTombol`, yang menambah `Image` bila tidak ada. Tombol `DialogHasil`/`DialogKonfirmasi` memakai `BingkaiSudut` (sebuah `Graphic`), sehingga `AddComponent<Image>` gagal (satu Graphic per GameObject) lalu NullReferenceException tiap putaran `Hud.Tik` begitu layar akhir muncul di dunia ber-HUD. Perbaikan: `TerapkanTombol` melewati Button yang grafiknya bukan `Image` (mengembalikan null). Uji sebelumnya tidak menangkapnya karena hanya menunggu 2 bingkai; ditemukan lewat uji tangkapan layar.

Perbaikan kecil `DialogHasil`: judul panjang mengecil menurut jumlah huruf (muat satu baris di lebar 560), dan bingkai tabel tidak digambar bila tanpa baris.

## Tangkapan layar (`docs/grafis/`)

Uji [Explicit] baru `Tests/Tampilan/TangkapanIntegrasi.cs` (`--filter TangkapanIntegrasi`): kamera merender ke RenderTexture seukuran target, kanvas Screen Space Camera; tidak memakai `.exe` dan tidak mengubah pengaturan layar. Berkas `integrasi-ui-{jatim-hud, jatim-menang, jatim-kalah, arena-hud, menu-jeda}-{1600x900, 2560x1080, 1000x640}.png`. Peta kampanye (UI-2): `unity-ui-kampanye-{1600x900, 2560x1080}[-maju].png` (dari cabang UI-2, tidak dibuat ulang; tanpa 1000x640). `ui-hud-*.png` dan `ui-menu-jeda.png` dari UI-1.

### Selisih yang tersisa terhadap `docs/referensi-ui`
HUD:
- Latar bilah atas dan panel bangun di game agak keabu-abuan/buram; referensi kaca navy gelap dengan tepi cyan lebih tegas dan ornamen (garis serong amber, takik) di tepi bilah.
- Ringkasan pilihan di game satu baris tanpa deretan ikon orang (sengaja: tidak ada di game). Ikon bangunan khas semua sama; ikon bahan potongan papan gaya (bukan gambar baru).
- Minimap: bingkai bergaya ada, penanda sudut amber dan tombol +/-; tidak ada tanda skala di tepi dan bingkai pandang kamera tidak seperti kotak amber referensi (isi Jatim: bentuk daerah merah/biru, tanpa tekstur medan). Label "Lamongan (milikmu)" masih berhuruf tepi hitam (bukan gaya baru).
- Pada layar sangat lebar (2560x1080) bilah atas melebar penuh dengan isi rata kiri (ruang kosong di tengah); referensi mengisi lebar.
- Pada 1000x640 kartu bangun dan huruf kecil (8-10 pt) sulit dibaca.
Dialog hasil: bentuk dan warna sudah dekat; selisih: tanpa blur latar (tirai mati supaya klik lolos), tanpa garis "Esc to Continue", tidak ada baris keempat (Commendation / Tactical Status, tidak ada di game), tidak ada hiasan sirkuit pada ujung judul yang sepenuhnya mengikuti referensi, pada Jatim hanya satu tombol (tak ada peta kampanye).
Peta kampanye: tanpa tab Intelijen/Logistik/Pohon Teknologi dan biaya "Combat Requisition" (sengaja tidak dibuat), tanpa persentase garnisun; peta tidak punya pulau kecil/Bali dan label kecil menumpuk (Sampang/Pamekasan, Kota ...).
Menu jeda: panel dan tiga tombol sesuai; referensi hanya Resume/Toggle Fullscreen/Quit (sama).

## MENYIMPANG dari rencana
- MENYIMPANG (kecil): `Tempur.TampilkanAkhir` arena kini mengirim `HasilAkhir` (waktu dan unit hilang) ke `LayarAkhir.Buat`; permintaan hanya memasang `DialogHasil`.
- MENYIMPANG (kecil): `InfoDaerah` (berkas paket B) dan `GayaFuturistik.TerapkanTombol` (UI-1) diubah demi integrasi.
- Tangkapan peta kampanye 1000x640 tidak dibuat ulang; `TangkapanKampanye` hanya punya 1600x900 dan 2560x1080.

## Risiko
- Dua lapisan gaya: `GayaLayar`/`BingkaiSudut` (UI-2, dialog dan kampanye) dan `GayaFuturistik` (UI-1, HUD, menu jeda). Tampilannya mirip tetapi belum satu kode; menyatukan butuh perhatian pada `PenggayaTombol` vs `TombolFuturistik`.
- `Hud.TemaiTombol` masih menjalankan `GetComponentsInChildren<Button>` tiap putaran dan menema semua Button baru; tombol bergaya sendiri dengan grafik `Image` tetap akan ditimpa.
- Huruf kartu bangun mengecil sampai 8 pt untuk biaya panjang dan ukuran layar kecil (1000x640).
- Konsol di luar uji tidak diperiksa; permainan nyata (`.exe`) tidak dijalankan.
