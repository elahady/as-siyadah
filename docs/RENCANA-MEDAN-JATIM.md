# Rencana Tahap 1: peta Jawa Timur sebagai medan permainan

Dicatat 25 Desember 2026. Hasil perencanaan teknis dari kode yang ada, dan keputusan pemilik di bawah. **[K]** = dipastikan dari kode/data, **[A]** = asumsi/perkiraan yang belum diukur. Rencana ini mengalahkan alur "layar peta kampanye lalu arena" yang lama.

## 0. Keputusan pemilik (mengikat)

- Peta Jawa Timur itu sendiri adalah medan permainan: semua 38 kabupaten/kota ada sekaligus, area bermain seluas peta (daratan Jatim asli; laut tidak bisa dilalui; Madura tersambung lewat Jembatan Suramadu). Lebar sekitar 1,5-2 km dalam ukuran game.
- Pemain mulai dari Lamongan: **satu balai kota + 5 warga + bahan awal** (200 pangan, 200 kayu, 100 emas), seperti arena sekarang. Selebihnya dibangun sendiri.
- 37 daerah lain sudah berpenghuni: markas lawan kokoh sesuai tingkat daerah (1-6; bos Kab. Mojokerto tingkat 7).
- **Kabupaten tidak saling menyerang. Hanya pemain yang menyerang.** AI hanya bertahan.
- **Segel bos:** balai kota Kab. Mojokerto kebal sampai 36 daerah dikuasai (penjaganya tetap melawan bila didekati). Pesan: "Kab. Mojokerto terkunci: kuasai 36 daerah (n/36)".
- **Setelah balai kota lawan sebuah daerah hancur:** daerah jadi milik pemain; **bangunan lawan yang masih berdiri di daerah itu berpindah menjadi milik pemain** (termasuk menara); **pasukan lawan di daerah itu menyerah** (dilepas tanpa efek kematian setelah ±5 detik).
- Tahap 1 = medan bisa dimainkan. Tahap 2 (nanti): bonus/ciri khas daerah berlaku, bos, keseimbangan, simpan/muat.
- Data yang sudah ada tetap dipakai: bentuk peta (`DataPetaJatim`, `GeometriPeta`), tetangga (`TetanggaJatim`), isi 38 daerah (`IsiDaerahJatim`), tingkat (`PenyambungDaerah`).

## 1. Kondisi kode yang mengikat ke arena (ringkas) [K]

- `Utama` membuat `Peta` 100x100 m (`Peta.Setengah=50`), dua balai kota, lima warga per pihak, `PenemuModul.PasangSemua`. `Dunia.DaftarTim` dua tim (`Tim.Pemain=0`, `Tim.Musuh=1`).
- Konstanta ukuran arena dipakai di `Peta` (tanah, bake NavMesh, titik tes `Siap` (10,0,10)), `KameraRts.cs:81`, `Hud` (`MinimapTitik/MinimapDunia`), tiga salinan "dalam batas" (`Markas.TempatBoleh`, `ModulPeradaban.TempatKosong`, `Lawan.PetakKosong`), `ModulTampilan.Alam`.
- `Peta.PanggangSekarang` membangun ulang seluruh NavMesh (voxel 0,125, tile 256) tiap `Dunia.BuatBangunan`/`Hilang`. Rintangan = `List<Rect>` dipindai linear. Tiap `Unit` punya `NavMeshAgent` kualitas tinggi.
- `Lawan.cs` (691 baris) mengira "satu AI = `Dunia.Musuh`". `Tempur.CekAkhir` menyatakan "tim habis = akhir".
- `Tempur`: tiap unit menganggur memindai SEMUA unit tiap 0,3 detik (O(n²)). `ModulTampilan.Hias` memberi model penuh ke SETIAP entitas (prajurit 13,9 ribu segitiga).
- `Sesi.DaerahLawan/Dikuasai` dibaca `Lawan`, `Ekonomi.LetakkanSumber`, `ModulPeradaban.Pasang`. Hampir semua uji membangun arena lewat `PermainanUji`/`HarnaPertempuran`.

Data peta [K]: 2000 x 1103,3 satuan; daratan 1,13 km² bila 1 satuan = 1 m. Daerah terkecil: Kota Mojokerto (jari-jari terdalam 7,7 m), Kota Blitar 10,4, Kota Madiun 12,8, Kota Pasuruan 13,5, Kota Kediri 12,7, Kota Probolinggo 15,9. Terbesar: Banyuwangi (112), Malang (102), Jember (116). Lamongan: jari-jari 72,7, pusat peta (739,256). Suramadu: pantai Bangkalan (984,3; 229,6) ke Surabaya (989,1; 242,1), celah laut 13,4 m. Sebaran tingkat: T1=4, T2=10, T3=11, T4=8, T5=2, T6=1 (Sumenep), T7=1 (Mojokerto). Lamongan ke Kab. Mojokerto ±236 m; ke Banyuwangi ±1180 m (±200 dtk pada 6 m/s).

## 2. Arsitektur

### 2.1 Arena tetap hidup sebagai "mode"
Tambah `Sesi.Mode` (`Arena | Jatim`), bawaan `Arena`, **di-reset di `Sesi.Setel()`** (state statis bertahan antar-uji: domain reload dimatikan). Semua uji lama membangun arena tanpa mengubah mode, jadi tetap hijau. Jalur Jatim dicabangkan di titik sambung kecil. Layar kampanye lama dipensiunkan di akhir (paket F).

### 2.2 Model tim: satu `Tim.Musuh` bersama + `Entitas.Daerah`
Tetap dua tim. Semua penghuni AI = `Tim.Musuh`. `Entitas` mendapat: `string Daerah` (kunci daerah asal, "" bila bukan penghuni), `Color? WarnaTampil` (Tampilan dan Hud memakai `e.WarnaTampil ?? e.Tim.Warna`), `bool Kebal`, `bool Dilepas`, `event Action<Entitas,float> Terluka` (di `Kena`).
Alasan: kode yang meloop `DaftarTim`/`Dunia.Musuh` tetap benar; kabupaten otomatis tidak saling serang; kemenangan/kekalahan tidak bergantung jumlah entitas AI. Ditolak: satu Tim per daerah (relasi permusuhan baru, `Dunia.Musuh` ambigu, `ModulPeradaban` 38 kali per langkah).
Dampak: `Tempur.CekAkhir` hanya menghitung pemain (kalah bila pemain kehilangan semua entitas); menang = `Wilayah.Jumlah == 38`; `ModulPeradaban.Pasang` melewati blok lawan (bonus lawan, Gajah Mada) pada mode Jatim (Gajah Mada dibuat garnisun Kab. Mojokerto); `ModulPeradaban.SelesaiPertempuran` tidak memanggil `ProgresKampanye.Rebut`/"Kembali ke peta" pada Jatim.

### 2.3 Medan dan koordinat
1 satuan peta = 1 meter dunia. `dunia.x = peta.x - 1000`, `dunia.z = 551,65 - peta.y` (utara +Z, timur +X). Kamera awal `Yaw=180` (layar-atas = utara). Balai Lamongan (-261, 0, 295,65). Suramadu: ujung Surabaya (-10,9; 309,55), ujung Bangkalan (-15,7; 322,05). Batas `Rect(-1000,-551,65,2000,1103,3)`.
Tanah dibuat runtime dari data: satu mesh daratan dari `GeometriPeta.Titik/Segitiga` (warna per-vertex, campur 6-10% warna daerah), bidang laut y=-0,3, **selimut wilayah** (tekstur ±2048x1129, warna daerah + garis batas dari `GeometriPeta.Ruas`; daerah direbut digambar ulang), Jembatan Suramadu (kotak 8 x ±14 m, juga sumber NavMesh). Pohon/hiasan arena tidak dipakai. Batas kamera = batas peta + margin 60 m.

### 2.4 NavMesh (risiko terbesar)
Sumber: mesh daratan, kotak Suramadu, `ModifierBox` tiap rintangan (±625 bangunan AI + pemain). `voxelSize=0,25`, `tileSize=128`, radius agen 0,5. Bake awal async (`UpdateNavMeshDataAsync`, coroutine, layar muat + persen). Bila bake awal > 15 detik di PC target (RTX 3050/i5-12400F): bake sekali di Editor ke aset `NavMeshData` dan hanya pembaruan sebagian di runtime. Pembaruan bangunan: indeks spasial rintangan (grid 64 m), daftar "kotak kotor", `UpdateNavMeshDataAsync` dengan batas kecil, maks satu pembaruan berjalan, `NavmeshBerubah` dipancarkan saat selesai. **Spike S1 wajib dulu** (ukur bake awal, memori, apakah batas kecil hanya membangun tile di dalamnya, penyambungan antar `NavMeshData`). Rintangan tetap `Rect` (`Peta.Rintangan`) agar `Markas/Peradaban/Tempur` tidak berubah. `Peta.Siap` diganti bendera selesai-bake.

### 2.5 Penghuni AI: data dulu, objek hanya bila dekat
`TataLetak.Susun(kunci, tingkat)` murni dan deterministik (benih = hash kunci). Pusat markas = `GeometriPeta.Pusat`; `JariPakai=min(0,85·Jari, 45)`; tiap penempatan lolos titik-dalam-segitiga dan jarak ke tepi ≥ 3 m (butuh `GeometriPeta.JarakKeTepi`). Cincin: balai di pusat; rumah+barak 10-14 m; bengkel 16-20 m; menara cincin terluar menghadap Lamongan; tembok melingkar bergerbang bila T≥2.
Rumus awal (T=1..7, belum dimainkan): balai 1; rumah 1+T/2; barak 1+(T≥3)+(T≥5); bengkel (T≥2)+(T≥6); menara min(6,T), bos 8; ruas tembok 0 bila T=1 selain itu min(40,4(T-1)); prajurit 4+3T; penembak max(0,2T-2); tank max(0,T-4); meriam max(0,T-5); bos + Gajah Mada. Kota kecil: `s=clamp(JariPakai/(14+4T),0,35,1)`; bangunan non-balai dikali s (min satu menara bila JariPakai ≥ 9); pasukan dikali 0,5+0,5s. Anggaran ±644 unit dan ±625 bangunan [A].
**Tidur-bangun per daerah:** keadaan daerah = rekaman data (`RekamDaerah`); tanpa GameObject saat tidur. Rintangan semua daerah terdaftar di bake awal dari `TataLetak`. `PenjagaDaerah.Aktifkan/Redam` (±8 entitas per bingkai). Bangun bila unit/bangunan pemain ≤ 110 m dari tepi poligon atau kamera dekat (<160 m, zoom dekat); redam bila 30 detik tak terpenuhi dan tak ada alarm. Batas keras: 4 daerah aktif, ±200 unit AI. LOD jauh (kamera >250 m): renderer unit mati, penanda balai saja (S2 menentukan angka).

### 2.6 AI bertahan saja
`Lawan` TIDAK dipasang pada mode Jatim (filter di `Utama.Mulai`), kode `Lawan` utuh untuk arena dan uji. Modul baru `PenjagaDaerah` (`[UrutanModul(42, Nama="penjaga")]`): penjaga diam di pos (pulang bila >2,5 m dari rumah, cek tiap detik); aggro bawaan `Tempur`; kejar sebentar lalu pulang (tali 30 m, 40 m saat alarm; tak keluar poligon >25 m); balas bila diserang (event `Terluka` → alarm daerah 20 detik, semua penjaga menganggur `SerangJalan` ke penyerang, sekali per 3 detik); tidak melatih/ekonomi/menguat di Tahap 1; penjaga gugur tidak diganti.

### 2.7 Kepemilikan daerah
Kelas `Wilayah` (`Inti/`, `Dunia.Wilayah`, null di arena). Awal: Lamongan milik pemain. Aturan: balai kota `Tim=Musuh, Daerah=X` runtuh → `Wilayah.Rebut(X)`: menambah `Sesi.Dikuasai`, menggambar ulang selimut dan minimap, memancarkan `DaerahDirebut(kunci)`, pesan "X kini milikmu!". **Keputusan pemilik:** bangunan musuh `Daerah==X` yang masih berdiri berpindah ke `Tim.Pemain` (ganti `Tim`, warna, kepemilikan menara/barak/dll.; rintangan tetap; tidak dihitung ulang sebagai penghuni AI), dan unit musuh `Daerah==X` "menyerah" ±5 detik lalu `Dunia.Lepas` (tanpa efek kematian; unit yang sedang bertempur dengan pemain tetap bertempur sampai 5 detik berlalu). Rekaman data daerah tidur ikut berpindah pemilik. Pertanyaan teknis untuk paket D: pengaruh bangunan yang berpindah ke batas penduduk, produksi/latih, dan bonus `Tim` pemain; putuskan dengan alasan tertulis.
`Entitas.Daerah` diisi saat penghuni dibuat; entitas pemain tidak punya `Daerah` (`Medan.DaerahDi(posisi)` hanya untuk label HUD).
Segel bos: balai Kab. Mojokerto `Kebal=true` sampai `Data.Daerah["mojokerto"].Syarat` semuanya milik pemain (36). Menang: `Wilayah.Jumlah==38` → `Dunia.Akhiri(true)`; `LayarAkhir` varian Jatim ("Jawa Timur dikuasai", "Main dari awal"). Syarat tetangga tidak berlaku di medan terbuka. `ProgresKampanye.Simpan/Muat` tidak dipanggil di Tahap 1 (fungsi statis lain dipertahankan).

### 2.8 Ekonomi/sumber daya
Pemain: balai kota + 5 warga di Lamongan, stok awal, gugus awal sumber di sekitar balai (offset `DekatMarkas` lama) dan gugus kedua 40-80 m. Tiap daerah: 1 gugus bahan + komoditas (sumur minyak bila `Minyak>0`, sedikit uranium bila tingkat ≥4), maks ±10 sumber/daerah, ±40 di Lamongan (total ≤ 450). Sumber dibuat saat muat; model hanya untuk yang dekat kamera (<300 m, cek tiap 0,5 detik). Pemain hanya boleh membangun di daerah miliknya (`Peta.AlasBebas`: dalam daratan, tak menabrak rintangan, pusat alas di daerah milik pemain). Batas penduduk 100 tetap.

### 2.9 Kamera dan minimap
`KameraRts`: `JarakMaks` 60 → ±1500 pada Jatim; sudut naik 52°→±75° saat zoom keluar; `farClip` 400→3000, `nearClip` 0,3→3 pada zoom jauh (uji S3 presisi kedalaman); tombol "Peta penuh" (Tab/M) lompat ke jarak seluruh peta dan kembali; jepit ke `Peta.BatasKamera`; awal di Lamongan `Jarak 40`, `Yaw 180`.
Minimap berbentuk Jatim 320x176 satuan: `RawImage` dari tekstur 640x353 (segitiga `GeometriPeta`, warna menurut pemilik; hanya yang direbut digambar ulang) + lapisan `Graphic` ringan (titik 38 balai, unit pemain, kedip alarm, kerucut pandang). Klik kiri/seret pindah kamera, klik kanan `PerintahKanan`. `MinimapTitik/MinimapDunia` versi Jatim memakai `Medan.DariPeta/KePeta`; versi arena dipertahankan (uji `UjiHud`). Opsional: tombol "Peta" membuka `GambarPeta` layar penuh (peta strategis).

### 2.10 Pengganti layar kampanye
Adegan baru `Assets/Scenes/Jatim.unity` (satu `Utama` dengan penanda mode Jatim), jadi adegan pertama di Build Settings. `Utama.Bangun` bercabang: Jatim → `BangunJatim()`. Muat via coroutine dengan bilah kemajuan. Pensiun (paket F, setelah uji pengganti hijau): `PetaKampanye`, `PemicuKampanye`, `Kampanye.unity` dan uji layarnya. Dipertahankan: `GeometriPeta`, `DataPetaJatim`, `TetanggaJatim`, `PenyambungDaerah`, `IsiDaerahJatim`, `GambarPeta`, `ProgresKampanye` (fungsi statis). API publik baru tidak boleh mengandung "zaman".

### 2.11 Dampak ke uji
Pasti diubah/diganti (hanya saat layar kampanye dipensiunkan): `UjiKampanye` (panel/serang/alur), `UjiInti.AdeganUtamaBerjalanDariBuildSettings`, `TangkapanPeta`, bagian tombol "Peta" `UjiHud`. Tetap: `UjiInti` (selain adegan), `UjiMarkas`, `UjiTempur`, `UjiLawan`, `UjiGabungan`, `UjiEkonomi`, `UjiPeradaban*`, `UjiJatim`, `UjiPetaJatim`, uji Model/Suara/Prajurit/Tampilan.

## 3. Paket kerja

### P0 (satu agen, harus digabung ke `main` dulu): kontrak dan sambungan
Cabang `unity-medan-kontrak`, `C:/w/medan-kontrak`. Tidak mengubah perilaku arena; semua sambungan di balik `Sesi.Mode==Jatim` atau `Dunia.Medan/Wilayah != null`.
- `Inti/Sesi.cs`: `enum ModeMedan {Arena, Jatim}`, `Sesi.Mode` (reset di `Setel()`).
- `Inti/Medan.cs` (statis murni, bisa diuji EditMode):
```csharp
public static class Medan {
  public const float Lebar = 2000f, Tinggi = 1103.3f;
  public static Vector3 DariPeta(Vector2 p);   // (p.x-1000, 0, 551.65-p.y)
  public static Vector2 KePeta(Vector3 w);
  public static Rect Batas { get; }            // Rect(-1000,-551.65,2000,1103.3)
  public static bool Daratan(Vector3 w);
  public static string DaerahDi(Vector3 w);    // "" = laut
  public static Vector3 Pusat(string kunci);
  public static float Jari(string kunci);
  public static float JarakKeTepi(string kunci, Vector3 w);
  public static readonly Vector3 SuramaduBangkalan, SuramaduSurabaya;
}
```
  plus `GeometriPeta.DaerahTitik(Vector2 petaXY)` (grid kandidat 64x36) dan `GeometriPeta.JarakKeTepi`.
- `Inti/Entitas.cs`: `Daerah`, `WarnaTampil`, `Kebal` (`Kena` mengembalikan tanpa efek), `Dilepas`, event `Terluka`.
- `Inti/Dunia.cs`: bidang `Wilayah`, `Medan` (bendera), `Lepas(Entitas)` (membersihkan seperti `Hilang` tanpa `Mati`; `Dilepas=true` sebelum `EntitasHilang`), parameter `daerah`/`rintanganSudahAda` pada `BuatBangunan`, `daerah`/`warna` pada `BuatUnit`, dan metode `AlihkanKepemilikan(Entitas, Tim)` untuk keputusan "bangunan berpindah milik".
- Pelanggan `EntitasHilang` memeriksa `Dilepas` (`Markas.Hilang`, `ModulTampilan.Hilang`, `Tempur.CekAkhir`).
- `Peta`: `Bentuk`, pabrik `Peta.Buat(Transform, ModeMedan)` (objek nonaktif, atur, aktifkan), `AlasBebas(Rect, Tim)`, `BatasKamera`, kerangka `MulaiBatch/AkhiriBatch`; versi awal Jatim cukup NavMesh kotak datar ±1000 supaya paket lain bisa jalan sebelum paket A selesai.
- Kerangka `Wilayah` (bendera, event): `Milik`, `Jumlah`, `Dikuasai`, `Terkunci`, `Rebut`, `DaerahDirebut`.
- Cabang kosong (no-op di arena): `Ekonomi.LetakkanSumber`, `ModulPeradaban.Pasang/SelesaiPertempuran`, `Tempur.CekAkhir/TampilkanAkhir`, `ModulTampilan.GantiAlam`, `Hud.BuatMinimap`, `KameraRts` batas. Filter modul di `PenemuModul.PasangSemua(..., saring)` untuk melewati `Lawan` pada Jatim.
- Dokumen kontrak `docs/status-unity/medan-kontrak.md`. Penerimaan: seluruh uji lama hijau; uji EditMode `Medan` baru.

### Paket paralel (sesudah P0 digabung)
- **A. Medan dan NavMesh** (`unity-medan-peta`, besar): `Peta.cs`, `Medan/PembangunTanah.cs`, `PemanggangNavMesh.cs`, `SelimutWilayah.cs`, `Utama.cs`, `Editor/PembuatAdegan.cs`, `Jatim.unity`. Spike S1 dulu. Antarmuka: `Peta.Siap`, `Peta.NavmeshBerubah`, `Peta.AlasBebas`, `Peta.BatasKamera`, `IEnumerator Peta.PanggangAwal(Action<float>)`, `Utama.BangunJatim()`. Penerimaan: `CalculatePath` Lamongan→Banyuwangi dan →Sumenep (via Suramadu); tanpa jembatan Madura gagal; titik laut tak berjalan; bake awal ≤15 dtk atau aset prabakar; pembaruan satu bangunan <100 ms utas utama.
- **B. Kamera dan minimap** (`unity-medan-kamera`, sedang): `KameraRts.cs`, `Hud/Hud.cs` (minimap), `HudGrafik.cs`, `Hud/MinimapJatim.cs`, `Hud/InfoDaerah.cs`.
- **C. Penghuni AI** (`unity-medan-penghuni`, besar): `Penghuni/TataLetak.cs` (murni, uji EditMode dulu), `ResepTingkat.cs`, `RekamDaerah.cs`, `PenjagaDaerah.cs`, `TugasPulang.cs`. Antarmuka: `TataLetak.Susun`, `PenjagaDaerah.Aktifkan/Redam/Bubarkan/BatasAktif`, `PenjagaDaerah.RintanganAwal()`.
- **D. Kepemilikan, kemenangan, segel bos** (`unity-medan-wilayah`, sedang): `Inti/Wilayah.cs`, `Tempur/LayarAkhir.cs`, `Tempur.cs` (CekAkhir/TampilkanAkhir), `ModulPeradaban*` (blok Pasang/SelesaiPertempuran), `Inti/PemantauBalai.cs`. Termasuk perpindahan bangunan ke pemain dan unit menyerah.
- **E. Ekonomi/sumber daya** (`unity-medan-sumber`, kecil): `Ekonomi.LetakkanSumber`, `Medan/SebarSumber.cs`.
- **G. Tampilan medan** (`unity-medan-tampilan`, sedang; menunggu A kasar): `ModulTampilan.Alam.cs`, LOD jarak, shader tanah/laut.
- **F. Uji, integrasi, pensiun** (`unity-medan-uji`, sedang; terakhir): `Tests/Medan/*`, pensiun layar kampanye, benchmark S2, tangkapan layar, `CLAUDE.md`, `docs/status-unity/medan-jatim.md`.

Urutan gabung ke `main`: P0 → A → D → C → E → B → G → F. Kontrak tidak berubah sesudah P0 kecuali lewat pemilik P0. Worktree: `C:/w/medan-<nama>`; aturan lama (commit+push tiap potongan, `.meta`, tidak push ke `main`).

## 4. Risiko dan pertanyaan yang masih terbuka
1. **Skala/lama perjalanan:** 2000 m pada 6 m/s = >5 menit lintas peta; 8 kota enklaf hanya 8-20 m jari-jari (markas mini). Bila terlalu lambat: naikkan laju atau perjalanan cepat (Tahap 2).
2. **Kinerja belum terukur** (±1.270 entitas AI hanya hitungan awal): tidur-bangun + LOD; S2 menentukan; bila buruk pangkas rumus 2.5.
3. **Pembangunan di daerah baru:** hanya di daerah milik pemain; apakah balai kota kedua di daerah rebutan boleh, dan apakah batas penduduk 100 cukup untuk 38 daerah?
4. Teknis: bake/pembaruan sebagian NavMesh (S1), presisi kedalaman jarak 1500 (S3), kualitas selimut 2048 saat zoom dekat (S4), state statis antar-uji (reset `Sesi.Mode`).

## 5. Kriteria selesai Tahap 1
Uji otomatis: semua uji lama hijau, konsol 0 galat; EditMode `Medan` (bolak-balik koordinat, `DaerahDi(Pusat(k))==k` untuk 38, Suramadu), `TataLetak` (dalam poligon +3 m, tanpa tumpang tindih, monoton menurut tingkat, deterministik, ≤ anggaran), `Wilayah` (balai runtuh → direbut sekali; bangunan berpindah; unit menyerah; bos kebal <36; menang 38; kalah); PlayMode `UjiMedanJatim` (jalur NavMesh, AI pasif 120 detik, tidur-bangun ≤4 daerah). Kinerja (build, 1600x900): ≥60 FPS dekat, ≥45 FPS zoom penuh [A]; muat ≤20 detik [A]. Tangkapan layar 1600x900, 3440x1440, 1000x640: awal di Lamongan; peta penuh dengan 38 daerah dan minimap; Suramadu; markas T7 dan segel; Kota Mojokerto; sesudah merebut Tuban; minimap (klik pindah kamera, HUD tak terpotong di 1000x640).
