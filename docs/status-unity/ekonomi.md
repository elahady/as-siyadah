# Status: ekonomi Unity (cabang `unity-ekonomi`)

Diperbarui 24 Desember 2026. Padanan Godot: `skrip/modul/ekonomi.gd`, `skrip/tugas_kumpul.gd`, `uji/uji_ekonomi.gd`.

## Sudah
- `Assets/Scripts/Ekonomi/Ekonomi.cs` (namespace `AsSiyadah.Ekonomi`, `[UrutanModul(10)]`, nama modul "ekonomi", implementasi `IEkonomi`):
  - sumber bahan sisi pemain + cermin musuh (`CerminZ = -2`) + tengah peta + dua sumur minyak (cadangan minyak daerah lawan dibagi rata, pembagian bilangan bulat);
  - `SuruhKumpul(Unit, SumberDaya)`: hanya warga, sumber tidak kosong; muatan dibawa bila bahan sama dengan tugas lama;
  - `SumberDi(titik)`: sumber terdekat dalam `Radius + 0,8`;
  - penangan klik kanan (`Dunia.PenanganPerintah`): ditolak bila tidak ada sumber, ada musuh dalam 0,6 m, atau tidak ada warga di rombongan; non-warga berjalan ke titik berformasi 4 kolom (jarak 1,4);
  - label HUD `BarisBahan` (GameObject bernama tepat itu, anak langsung `Ui`, jangkar kiri atas, posisi (12, 8)-(1412, 36) satuan kanvas, tidak menelan klik), isi "Pangan N     Kayu N ... Uranium N     Penduduk pop/batas", segar tiap `Tim.Berubah` pemain.
- `Assets/Scripts/Ekonomi/TugasKumpul.cs` (namespace `AsSiyadah.Ekonomi`): nama publik `Muatan`, `Bahan`, `Sumber`, `Dunia`; konstanta `Laju` 1, `MuatanMaks` 10, `JarakAmbil` 1,5, `JarakSetor` 1,5, `BatasCoba` 4; laju dikali `Tim.Kali("kumpul")`; ganti ke sumber sejenis terdekat bila habis; antar sisa muatan lalu berhenti bila tak ada sumber sejenis; menahan muatan bila tak ada balai kota selesai.
- Uji PlayMode `Assets/Tests/Ekonomi/UjiEkonomi.cs` (asmdef `AsSiyadah.Tests.Ekonomi`, memakai `PermainanUji`): padanan semua kasus `uji_ekonomi.gd` ditambah beberapa kasus (jumlah/isi/cermin sumber, musuh di atas sumber, `SuruhKumpul` abaikan unit lain, tata letak HUD).

## Hasil uji
`unity test` (Editor tertutup, 24 Desember 2026):
- `UjiEkonomi` (PlayMode, 11 kasus): lulus 11/11, empat kali jalan berturut-turut (tanpa kegagalan; 90 detik waktu permainan selesai dalam ~3 detik nyata).
- Seluruh PlayMode proyek: 40/40 lulus. EditMode: 35/35 lulus.
- Kompilasi: 0 error dari kode ekonomi. Konsol Editor menampilkan 4 error impor aset paket `com.unity.render-pipelines.core` (`*.urtshader`, DirectoryNotFoundException): jalur worktree terlalu panjang (> 260 karakter, batas MAX_PATH Windows) untuk berkas path tracing di `Library/PackageCache`. Tidak terkait kode permainan dan tidak mempengaruhi uji; hilang bila proyek dibuka dari jalur lebih pendek.
- Peringatan analyzer UAL0010/UAL0013 pada statik `Ekonomi.cs` dibiarkan (sama seperti fondasi).

## Belum / berbeda dari Godot
- Tidak ada yang bergantung pada modul lain (ekonomi.gd tidak memakai TugasBangun).
- Tata letak hutan Unity memakai RNG berbeda dari Godot (catatan fondasi); uji "sumber bebas rintangan" memeriksa sumber ekonomi terhadap rintangan Unity, bukan Godot.
- `_porsi` TugasKumpul memakai `double` (GDScript float 64-bit) tetapi `delta` dari `Unit.Langkah` bertipe `float` (1/60 dalam 32-bit), jadi saat jatuhnya pembulatan `int(porsi)` bisa berbeda satu langkah dari Godot.
- Warga musuh belum disuruh bekerja (bagian modul lawan, lewat `IEkonomi.SuruhKumpul`), sama seperti Godot tahap 2.

## Untuk agent lain
- `using AsSiyadah.Ekonomi;` untuk `TugasKumpul` (`u.Tugas is TugasKumpul k` -> `k.Muatan`, `k.Bahan`).
- Ke modul ekonomi: `Dunia.AmbilModul("ekonomi") as IEkonomi` (tanpa bergantung pada kelas konkret).
