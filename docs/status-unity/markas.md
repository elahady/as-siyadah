# Status: markas dan tembok di Unity (cabang `unity-markas`)

Diperbarui 24 Desember 2026. Kontrak: `docs/UNITY-ARSITEKTUR.md`, antarmuka `Assets/Scripts/Kontrak/IMarkas.cs`. Padanan Godot: `skrip/modul/markas.gd`, `tugas_bangun.gd`, `tugas_naik.gd`, `uji/uji_markas.gd`.

## Sudah
- `AsSiyadah.Markas.Markas` (modul, `[UrutanModul(20)]`, nama "markas", `partial` dalam tiga berkas): `Markas.cs` (inti), `Markas.Aksi.cs` (klik kanan dan tombol bawah), `Markas.Taruh.cs` (mode menaruh, input, pratinjau).
  - Mendirikan: `TempatBoleh`, `Tempel` (snap petak 1 m, tembok 2 m, dibulatkan seperti `snappedf`), `Dirikan`, `PetakTembok` + `DirikanTembok` (ruas terhalang dilewati, berhenti bila bahan habis), biaya = dasar x `Tim.Kali("biaya_bangunan")` dibulatkan seperti `roundi` (menjauhi nol, dihitung dalam double), syarat zaman, kerangka dibayar lalu `Dunia.BuatBangunan(..., sudahJadi: false)` (Bangunan memanggil `Peta.TambahRintangan`, navmesh dipanggang ulang di akhir bingkai), unit sendiri yang tertimpa alas disuruh keluar setelah 3 langkah fisika.
  - Melatih: `Latih` (antrean maks 10, syarat asal/zaman/penduduk termasuk antrean, biaya), `BatalLatih`, `AdaAntrean`, `PopAntrean`, laju = `Tim.Kali("latih")`, biaya minyak = `Tim.Kali("biaya_minyak")`, titik keluar di sisi menghadap tengah peta, pesanan menunggu bila penduduk penuh, bangunan hancur mengembalikan biaya seluruh antrean.
  - Tembok: `Naik`/`Turun`/`Penghuni`, penembak berjalan ke ruas lalu `Unit.Naik`, satu ruas satu penembak, tembok runtuh = penghuni jatuh (`Unit.Turun`, luka 25% HP maks). Jangkauan tambahan (+4) dan luka separuh sudah di `Unit` (fondasi): modul tempur cukup memanggil `unit.Jangkauan()`.
  - Klik kanan lewat `Dunia.PenanganPerintah`: warga membangun/memperbaiki bangunan sendiri, penembak naik tembok (ruas kosong terdekat dalam 8 m), unit lain berjalan ke titik itu bila ada yang ditangani.
  - Tombol bawah lewat `Dunia.PenyediaAksi`: dirikan (warga), latih/batal (bangunan jadi), "Dibangun N%" (belum jadi), "Turun" (penembak di tembok). Teks, urutan, dan info sama dengan Godot.
  - Mode menaruh: pratinjau kotak transparan hijau/merah (primitif, bahan URP Unlit transparan), klik kiri taruh (Shift: taruh lagi), seret untuk tembok, klik kanan/Esc batal tanpa melepas pilihan atau menyuruh jalan, otomatis batal bila tak ada warga terpilih. Pesan "Tempat terhalang", "Bahan tidak cukup", "Tembok tidak bisa didirikan di situ" lewat `Dunia.KirimPesan`.
- `TugasBangun` dan `TugasNaik` (kelas `Tugas`, publik; `TugasBangun.Sasaran`, `TugasNaik.Sasaran`, statik `PerluDikerjakan`, `JarakAlas`, `TitikTepi`, `Membangun(unit)`).
- Tambahan di `IMarkas` (boleh, pemilik kontrak): `BatalLatih`, `PopAntrean`, `BiayaBangunan`, `BiayaLatih`, `BuatTugasBangun`, `Naik`, `Turun`, `Penghuni`.
- Uji: `Assets/Tests/Markas/UjiMarkas.cs` (24 uji PlayMode, rakitan `AsSiyadah.Tests.Markas`, memakai `PermainanUji`): seluruh isi `uji_markas.gd` (dirikan, tolak tumpang tindih/batu/luar peta/terkunci, selesai dibangun, perbaikan lewat klik kanan, pengubah biaya, komputer, latih/antrean/batal/waktu 12 detik/pengubah latih/batas penduduk, tembok 9 ruas 180 batu dan miring tanpa celah, penembak naik/jangkauan/luka separuh/satu ruas satu penembak/turun/runtuh jatuh/mati di atas tembok, klik kanan dan Esc tidak bocor, klik kiri taruh, seret tembok, tombol) ditambah uji baru: pembulatan biaya, `Tempel`, `TempatBoleh` (sumber, unit musuh), pesanan tertahan saat penduduk penuh, pekerja hanya warga sendiri, penembak kedua pindah ruas, pratinjau hijau/merah, dan input tiruan (mouse + papan ketik Input System).

## Hasil uji

Catatan 25 Desember 2026: setelah modul asli lain bergabung ke main, 4 uji markas pecah (bukan bug kode): Utama memasang semua modul, sedangkan uji mengandaikan hanya markas. Ekonomi menugasi warga menganggur (TugasKumpul), tempur menangani klik kanan ke bangunan musuh dan menambah tombol Serang Jalan, peradaban menambah 4 tombol di balai kota. Perbaikan: UjiMarkas.Mulai kini memasang HANYA modul markas (pola HarnaPertempuran.IsiPertempuran); asersi tidak diubah. Hasil: 24/24 lulus.

`unity test unity/AsSiyadah --mode PlayMode` (batch, Editor tertutup): 53 dari 53 lulus (24 markas + inti + suara), 0 gagal. Editor terbuka: `unity command test run --mode playmode --filter UjiMarkas` 24/24 tiga kali berturut-turut.

## Berbeda dari Godot (disengaja)
- **Input**: Godot menangani klik di `_unhandled_input` sebelum Pilihan. Pilihan Unity membaca mouse sendiri (polling) dan tidak bisa disela dari luar, jadi selama mode menaruh komponen `Pilihan` dinonaktifkan (pilihan unit tetap utuh) dan dinyalakan lagi satu bingkai setelah mode berakhir. Bila fondasi kelak menambah pintu masuk (mis. `Pilihan.Diblokir`), ganti ini.
- Hanya klik/rilis di luar UI yang dihitung untuk menaruh (`UiBantu.PenunjukDiAtasUi`).
- Pembulatan biaya memakai double (pengali float 0,85f diubah dulu ke 0,85) agar sama dengan GDScript.

## Belum / perlu diketahui
- Tampilan pratinjau (transparansi bahan, tinggi kotak) belum dilihat lewat tangkapan layar (Editor batch tanpa jendela); logika warna hijau/merah diuji, rupa visualnya belum.
- Input mouse sungguhan oleh orang (bukan perangkat tiruan) belum dicoba tangan.
- Titik kumpul unit hasil latihan belum ada (di Godot juga belum).
- Catatan Godot (bukan bug yang diperbaiki di sini): `lawan.gd` memakai `"sasaran" in u.tugas` untuk mengenali pekerja bangun, tetapi `tugas_bangun.gd` hanya punya `_sasaran`, jadi deteksi itu salah untuk tugas bangun milik markas. Di Unity pakai `TugasBangun.Membangun(unit)`.
- `IWujud.cs.meta` (fondasi/model) belum ada di repo; saya tidak menambahnya agar tidak bentrok GUID dengan agent lain.
- Impor pertama di worktree menampilkan 4 error `DirectoryNotFoundException` untuk `.urtshader` di `Library/PackageCache` (jalur worktree terlalu panjang bagi Windows); hilang pada impor berikutnya, bukan dari kode ini.
