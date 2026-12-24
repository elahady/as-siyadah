# Status Unity: model prosedural (cabang `unity-model`)

Pindahan `skrip/modul/rakit.gd`, `model_unit.gd`, `model_bangunan.gd`, `model_alam.gd` ke C# (namespace `AsSiyadah.Model`). Ini model sementara; model Blender menggantikannya satu per satu nanti.

## Sudah

- **`Rakit`** (`Assets/Scripts/Model/Rakit.cs`): kotak, limas, atap pelana, silinder, silinder antara dua titik, batang, bola, kubah, tabung pinggang. Warna per titik, tiga mode permukaan (Biasa, Kilap, Cahaya) menjadi tiga submesh. Normal datar menghadap luar, batas (bounds) dihitung. `KeMesh()`, `Pasang(go, mesh)`, `BahanUntuk(mesh)`.
- **`AcakGodot`**: PCG32 dan `randf` Godot 4.8 yang persis sama (diuji dengan keluaran Godot), `Hash()` = `hash(String)` GDScript. Dengan ini bentuk acak (batu, tebing, gunung, tambang) dan variasi warna per sisi **identik** dengan Godot untuk benih yang sama.
- **Shader URP `AsSiyadah/VertexColorLit`** (`Assets/Shaders/`): warna = warna titik x `_Tint`, menerima dan menghasilkan bayangan (ForwardLit, ShadowCaster, DepthOnly, DepthNormals), SRP Batcher kompatibel (kode 0), `_Unlit` untuk mode Cahaya, `_Metallic`/`_Smoothness` untuk Kilap. Tiga material bersama di `Assets/Materials/Model/Resources/AsSiyadah/` (`Rakit.Bahan(mode)` memuatnya, atau membuatnya saat jalan bila tak ada).
- **`ModelUnit.Buat(jenis, warnaTim)`** mengembalikan `GameObject` "Wujud" dengan anak `Badan, KakiK, KakiN, LenganK, LenganN, Karung, Laras, RodaK, RodaN` (sesuai jenis) dan komponen **`DataModelUnit`** (`Tipe`, `Gaya`, `SudutK`, `SudutN`). Skala pahlawan (Roziq 1,22; Gajah Mada 1,32). Mesh di-cache per (jenis, warna). Jenis tak dikenal = manusia polos tanpa error.
- **`ModelBangunan`**: `Buat(jenis, warna)` ("Model"), `AmbilMesh`, `Perancah(ukuran)` / `BuatPerancah(ukuran)`, `Berasap(jenis)`, `PosisiAsap(jenis)` (angka dari `_pasang_kebul` di tampilan.gd), `Tinggi(...)`. Jenis tak dikenal = kotak 2x2x2.
- **`ModelAlam`**: `Pohon(0..2, terang)`, `Semak`, `Sumber(bahan)`, `Tebing(Rect, benih)`, `Tanah()` (110 m, 44x44 sel), `WarnaTanah(x, z, BisingTanah)`, `Rumput`, `Bunga(warna)`, `BatuKecil`, `Gunung(benih)`, `BidangLuar()`. Bahan tak dikenal = semak.
- **Uji EditMode** (`Assets/Tests/Model/Editor/`, 25 uji, semua lulus): semua jenis di `Data.UNIT` dan `Data.BANGUNAN` punya mesh; batas (min/maks tiap sumbu) dan jumlah titik per permukaan **sama dengan Godot** (angka diukur lewat skrip headless dan disimpan di `GodotUkuran.cs`); nama anak, meta, skala; tinggi manusia 1,65-1,85 m; menghadap +Z; tanpa NaN; urutan sisi (winding) benar; cache; bahan dan shader tanpa error, SRP Batcher kompatibel; cache bertahan setelah `UnloadUnusedAssets`.
- **Adegan uji** `Assets/Scenes/Uji/ModelLembar.unity` (isinya dibangun saat jalan oleh `LembarModel`) dan alat `Assets/Scripts/Model/Editor/LembarModelEditor.cs` (menu AsSiyadah/Model). Tangkapan layar di `docs/grafis/unity-model-prosedural*.png`.

## Kontrak untuk agent tampilan (penting)

- **Unit menghadap +Z.** Godot menghadap -Z, jadi geometri dan posisi anak unit **dicerminkan pada z** (kiri-kanan unit tetap; ini juga konversi tangan-kanan ke tangan-kiri yang benar). Akibatnya semua rumus animasi Godot dipindah dengan dua pembantu di `DataModelUnit`:
  - `rotation.x = rad` di Godot (kaki, lengan, roda, jatuhnya mayat) menjadi `transform.localRotation = DataModelUnit.PutarX(rad)` (positif = ayun ke depan, angka tetap).
  - `position.z = z` (laras: -0,3 tank, 0,2 meriam, serta hentakan) menjadi `DataModelUnit.Z(z)`; posisi awal laras sudah benar di model (tank +0,3, meriam -0,2).
- `Karung` ada sejak awal; tampilan harus menyembunyikannya (Godot: `karung.visible = false` lalu tampil saat membawa muatan).
- Bangunan dan alam memakai **koordinat Godot apa adanya** (pintu +Z, ke arah kamera). Satu-satunya konsekuensi: layar kiri-kanan tercermin dibanding Godot (diterima di aturan bersama).
- Bayangan tampil lewat Light dan pengaturan URP biasa; warna tim sudah ada di titik (tidak butuh `MaterialPropertyBlock`). `_Tint` di material tersedia bila nanti perlu.
- Cache mesh statis memakai `HideFlags.DontUnloadUnusedAsset` (kalau tidak, pemuatan adegan menghancurkannya). Panggil `ModelUnit.LepasCache()`, `ModelBangunan.LepasCache()`, `ModelAlam.LepasCache()`, `Rakit.BersihkanBahan()` saat keluar (padanan `_exit_tree` tampilan.gd).
- Tebing: Godot menyimpan `pusat` sebagai meta mesh; di sini mesh berpusat di titik asal, pasang objeknya di pusat persegi rintangan.

## Berbeda dari Godot / belum

- `BisingTanah` (warna bercak tanah) memakai bising simpleks sendiri, bukan FastNoiseLite Godot: pola bercak sejenis tetapi nilai tiap titik tidak identik.
- Material memakai shader URP sendiri (PBR URP), bukan StandardMaterial3D Godot: kilap dan pantulan sedikit beda. Tidak ada kabut/fog khusus.
- Tidak dipindah (bukan bagian model): efek (kebul, api), `model_glb.gd` (model Blender prajurit; diganti FBX), reruntuhan di `_runtuh`, perakit efek di tampilan.gd (memakai `Rakit` langsung, bisa dipanggil dari C#).
- `Data.UNIT/BANGUNAN` Unity milik agent lain; uji memakai tabel acuan sendiri yang disalin dari `data.gd`.
- Uji PlayMode belum ada (tidak diperlukan oleh model murni).
