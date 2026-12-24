# Status: tempur dan lawan di Unity (cabang `unity-tempur`)

Diperbarui 25 Desember 2026 (cabang `unity-selesai-tempur`, dari `main`). Padanan Godot: `skrip/modul/tempur.gd` (urutan modul 30) dan `skrip/modul/lawan.gd` (urutan 40), tahap 4 dan 5 (`docs/status/tahap-4-5.md`).

## Sudah

- `Assets/Scripts/Tempur/` (namespace `AsSiyadah.Tempur`):
  - `Tempur` (`[UrutanModul(30)]`, mengimplementasikan `ITempur`): serang dan balas, teman di radius 8 m ikut membalas, serang otomatis (pindai tiap 0,3 s), serang jalan (tombol "Serang Jalan" atau Ctrl + klik kanan), klik kanan pada musuh (titik tanah atau badan di layar), menara, pulih (10 s tanpa luka, 1,5 darah per detik x `kali("pulih")`), `kali("serang")` dan `KaliBangunan` meriam, peringatan "Bangunanmu/Pasukanmu diserang!" tiap 15 s, tembok (jarak dekat tidak memukul unit di atas tembok, menyerang ruasnya), cek menang/kalah.
  - `TugasSerang`, `TugasSerangJalan`, `Peluru` (35 m/detik, dikolamkan, tanpa alokasi per tembakan setelah pemanasan), `BarDarah` (uGUI, kolam elemen, tanpa alokasi per bingkai), `LayarAkhir` (uGUI: MENANG/KALAH dan tombol "Main lagi" memanggil `Sesi.KePertempuran()`).
- `Assets/Scripts/Lawan/` (namespace `AsSiyadah.Lawan`): `Lawan` (`[UrutanModul(40)]`) dan `TugasBangunLawan`. Pasokan (bonus tingkat + koalisi, cadangan bila tanpa ekonomi), bagi warga menurut bobot, bangun (balai kota, rumah, barak, bengkel, menara; tempat mencari spiral di sekitar markas), latih (lewat `IMarkas.Latih` atau antrean cadangan), naik zaman (lewat `IPeradaban` atau bayar sendiri), riset, nuklir (tingkat >= 3), bertahan, gelombang serangan, koalisi (bantuan sekutu dari tepi peta).
- Uji PlayMode di `Assets/Tests/Tempur/` (asmdef `AsSiyadah.Tests.Tempur`): `UjiTempur` (padanan `uji_tempur.gd`, tiap bagian jadi uji sendiri, ditambah uji meta, kontrak `ITempur`, tombol Serang Jalan, bar darah), `UjiLawan` (padanan `uji_lawan.gd`, ditambah jadwal/rumus, jalur cadangan, dan modul tiruan), `ModulTiruan.cs` (tiruan `IEkonomi`, `IMarkas`, `ITempur`, `IPeradaban`, bertanda `Eksplisit`, nama sama dengan modul asli), `DasarUji.cs` (`HarnaPertempuran`: seperti `PermainanUji` tetapi `Sesi` bisa diatur sebelum dunia dibangun).

## Kontrak publik yang dibuat (untuk agent lain)

- **Meta pada entitas** (nama dan arti sama dengan Godot; waktu = `Tempur.Waktu`, jam modul tempur mulai 0 saat dipasang, bukan `Dunia.Waktu`):
  - `siap_pada` (float): jam saat serangan berikutnya boleh. Diatur tiap pukulan/tembakan unit dan menara (jam + jeda). Belum pernah menyerang = tidak ada (bawaan 0). Modul tampilan: bandingkan dengan nilai sebelumnya, berubah dan > 0 = mulai animasi serang.
  - `kena_pada` (float): jam saat terakhir terkena luka lewat `BeriLuka`. Belum pernah = tidak ada (bawaan `float.NegativeInfinity` di pulih; tampilan boleh memakai bawaan -1 seperti Godot).
  - Konstanta: `Tempur.MetaSiapPada`, `Tempur.MetaKenaPada`.
- `Tempur.Serang(Unit, Entitas)` (padanan `serang`), `Tempur.CariMusuh(...)`, `Tempur.JarakKe(e, titik)`, `Tempur.TembokDari(e)`, `Tempur.Waktu`.
- `LayarAkhir.Nama` = "LayarAkhir" (anak `Ui`), judul "Judul", tombol "MainLagi". Modul peradaban (kampanye) menaruh tombolnya sendiri di atas (tombol "Main lagi" turun ke 90% tinggi bila `Assets/Scenes/Kampanye.unity` ada di Build Settings, seperti `ResourceLoader.exists` di Godot).
- Bar darah dibuat modul tempur (seperti Godot) di `Ui` anak "BarDarah" indeks 0 (di belakang HUD lain). Modul tampilan yang ingin menggantinya cukup menonaktifkan komponen `BarDarah`.

## Beda perilaku dari Godot (dan alasannya)

- `lawan._tugas_bangun` dan `_membangun` (BUG GODOT YANG SENGAJA DIPERTAHANKAN, keputusan koordinator): Godot memeriksa `"sasaran" in u.tugas`, padahal `tugas_bangun.gd` milik markas hanya punya `_sasaran` (privat), jadi pekerja bangun milik markas TIDAK PERNAH dianggap sedang membangun oleh lawan. Akibatnya, bila modul markas ada, tiap detik dua warga ditugasi ulang ke bangunan lawan yang belum rampung (tugasnya diganti baru terus). Di Unity: `Lawan.Membangun(u)` hanya benar untuk `TugasBangunLawan` yang `Terhitung`; tugas milik markas (`AsSiyadah.Markas.TugasBangun` dan lainnya) tidak dideteksi walau punya properti publik `Sasaran`. Bila markas ada, lawan menugasi pekerja dengan tugas bangun MILIK MARKAS lewat `IMarkas.BuatTugasBangun(b)` (padanan `load(TUGAS_MARKAS).new([b])` Godot; sejak 25 Desember; bila markas tidak menyediakannya, mis. tiruan uji, jatuh ke `TugasBangunLawan { Terhitung = false }`), dan itu tidak terdeteksi `Membangun`, jadi hasilnya sama dengan Godot. Diuji: `UjiLawan.Bangun_TanpaMarkas_...`, `Bangun_DenganMarkas_MeniruGodot_...` (markas tiruan) dan `UjiGabungan.MarkasAsli_BugGodotDipertahankan_...` (markas asli). Memperbaikinya (deteksi `Sasaran`, atau `BuatTugasBangun` yang terdeteksi) adalah keputusan pemilik; ubah `Lawan.Membangun` dan `TugasBangunUntuk`.
- Waktu `Tempur.Waktu` dan `Lawan.Waktu` bertipe `double` dan bertambah 1/60 persis (Godot: delta double); meta `siap_pada`/`kena_pada` disimpan `float` (`MetaKamus`), selisih rumus beberapa puluh mikrodetik.
- Pembulatan biaya bangunan lawan: `roundi` Godot (setengah menjauhi nol) dipakai lewat `Math.Round(..., AwayFromZero)`; pengali tim bertipe `float` (Godot `double`), selisih bisa terjadi hanya di perbatasan .5.
- Acak (`randf`, `randf_range`) memakai `UnityEngine.Random`; urutan hasil tidak sama dengan Godot (jenis prajurit/penembak, titik sisi lain mengepung bangunan).
- Bar darah memakai uGUI (Godot: `draw_rect`): ukuran 70/30 satuan kanvas, tinggi kepala 2/4/7 m, warna sama.
- Pilihan musuh dengan tetikus: ambang 28 piksel dikali `UiBantu.SkalaKanvas`.
- `ITempur.Jangkauan(unit)` = `unit.Jangkauan()` (sudah memuat bonus di atas tembok dari fondasi).

## Hasil uji

Lihat bagian "Hasil" di bawah.

## Hasil

Dijalankan 25 Desember 2026 di PC rumah (Unity 6000.7.1f1, worktree `C:\w\tempur`), cabang `unity-selesai-tempur`:

- **PlayMode `AsSiyadah.Tests.Tempur`: 39/39 lulus** (UjiTempur 14, UjiLawan 16, UjiGabungan 9). Perintah: `unity test . --mode PlayMode --filter "AsSiyadah.Tests.Tempur" --output C:/w/hasil-tempur.xml`.
- **EditMode (seluruh proyek): 40/40 lulus.** PlayMode seluruh proyek tidak dijalankan di sesi ini (hanya uji tempur/lawan).
- Pertempuran utuh (pemain diam, daerah gresik) lulus di tiga susunan modul: tempur+lawan saja (jalur cadangan, ±5 detik nyata untuk 900 detik permainan), ekonomi+markas+tempur+lawan asli, dan semua modul yang ditemukan Utama (ekonomi, markas, tempur, lawan, peradaban, tampilan, suara, HUD).

### Yang gagal pada lari pertama (24/30) dan perbaikannya

Semua kegagalan ada di uji, bukan di kode permainan:

- 5 uji `UjiLawan` ("Cadangan_*", "Ekonomi_WargaMenganggur...", "Bangun_TanpaMarkas...", "Koalisi_NamaSekutu...") mengandaikan dunia hanya berisi modul tempur dan lawan. Sejak ekonomi, markas, peradaban digabung ke `main`, `Utama` memasang SEMUA modul yang ditemukan, jadi modul asli tercampur ke uji jalur cadangan dan modul tiruan. Perbaikan: `HarnaPertempuran.IsiPertempuran(params string[] nama)` (di `DasarUji.cs`) membangun dunia lewat `Utama` modeUji lalu memasang HANYA modul yang diminta; `UjiLawan.Mulai` memakai tempur+lawan.
- 1 uji (`Bertahan_PasukanLawanMenghadangMusuhDekatBangunannya`) bergantung pada waktu keputusan pertama lawan (kini jatuh di bingkai pertama, penjaga sudah tiba saat diperiksa). Perbaikan: yang diperiksa kini panggilan `SerangJalan` ke penyusup dan penjaga bergerak ke arahnya.

### Uji gabungan baru (`UjiGabungan.cs`, modul ASLI, bukan tiruan)

- modul asli ditemukan lewat kontrak (`IEkonomi`, `IMarkas`, `ITempur`) dan ekonomi dianggap nyata (sumber daya ada);
- ekonomi asli: 5 warga lawan dibagi menurut bobot (pangan, kayu, emas, pangan, kayu), tanpa pasokan cadangan (batu tetap 0), warga benar-benar membawa muatan;
- markas asli: balai kota melatih warga, barak didirikan lewat `IMarkas.Dirikan` dan rampung, warga bertambah;
- bug Godot dipertahankan dengan markas asli: tugas bangun markas tidak terdeteksi dan diganti tiap detik pada 2 warga; bangunan tetap rampung;
- tempur asli: gelombang lawan menyerang balai kota pemain (luka, pesan "diserang", pesan gelombang);
- tempur + markas asli: penembak di atas tembok (bonus jangkauan 4 m lewat `ITempur.Jangkauan`) tidak dipukul petarung jarak dekat, tembok diserang, penembak jatuh dan terluka saat tembok runtuh;
- peradaban asli: lawan naik zaman lewat landmark;
- pertempuran utuh (lihat atas).

## Belum / perlu diketahui

- Dari kode Godot tidak ada fungsi di `tempur.gd` dan `lawan.gd` yang belum dipindah (dibandingkan sub-rutin demi sub-rutin pada 25 Desember: kontrak, bantuan, pindai, menara, pulih, perintah pemain, aksi, menang/kalah, tugas, peluru; dan semua tahap keputusan lawan). Yang berbeda hanya yang ada di "Beda perilaku" di atas.
- Belum diuji otomatis atau hanya diuji dengan tiruan: nuklir lawan (`Lawan.Nuklir`, tingkat >= 3) dan riset lawan dengan modul peradaban ASLI (hanya `PeradabanTiruan` dan naik zaman lewat landmark asli); koalisi bersama ekonomi/markas asli; Ctrl + klik kanan dan klik tetikus sungguhan (kamera) pada musuh (logika diuji lewat `PenanganPerintah` dan tombol Serang Jalan; tetikus di batch tidak bisa); tampilan bar darah dan layar akhir tidak diambil tangkapan layarnya.
- Acak (`randf`) memakai `UnityEngine.Random`: jenis prajurit/penembak dan titik sisi lain mengepung bangunan tidak sama urutannya dengan Godot; uji memakai benih tetap.
- Keseimbangan angka belum disetel (sama seperti Godot).
- Belum pernah dicoba tangan oleh manusia (pertempuran utuh hanya diuji tanpa pemain).
