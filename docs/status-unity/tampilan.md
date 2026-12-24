# Status Unity: tampilan, efek, modul suara, sambungan HUD (cabang `unity-selesai-tampilan`)

Diperbarui 25 Desember 2026 (PC rumah, RTX 3060, Unity 6000.7.1f1). Padanan Godot: `skrip/modul/tampilan.gd` (urutan modul 60), `model_unit.gd`, `model_bangunan.gd`, `model_alam.gd`, `model_glb.gd`, `rakit.gd`, `suara.gd` (urutan 70), `uji/uji_tampilan.gd`. Titik awal: cabang WIP `unity-tampilan` yang sudah digabung ke `main`.

## Hasil uji (apa adanya)

| Himpunan | Perintah | Hasil |
|---|---|---|
| Tampilan (PlayMode) | `unity test . --mode PlayMode --filter "Tampilan" --output C:/w/hasil-tampilan.xml` | **41/41 lulus**, 0 gagal, 0 dilewati (awal sesi: 24 lulus, 10 gagal, 1 dilewati dari 35) |
| EditMode seluruh proyek | `unity test . --mode EditMode` | **40/40 lulus** |
| HUD (PlayMode, `UjiHud`) | `--filter "UjiHud"` | 18/19. Satu gagal: `LabelModulLainDitataUlangMenurutNama` (dua label `BarisBahan`); itu gagal yang sudah diketahui dan bukan urusan tampilan (koordinator memperbaikinya) |
| PlayMode seluruh proyek | belum dijalankan penuh oleh saya | modul lain dijalankan agent lain; hanya `Tampilan` dan `UjiHud` yang saya jalankan |

Konsol 0 error, 0 peringatan saat kompilasi. Tangkapan layar: bagian "Tangkapan layar" di bawah.

## Sudah dipindahkan (kode di `Assets/Scripts/Tampilan/`, namespace `AsSiyadah.Tampilan`)

- `ModulTampilan` (`[UrutanModul(60)]`, partial: `.cs`, `.Wujud`, `.Animasi`, `.Mati`, `.Nuklir`, `.Alam`): model unit dan bangunan menggantikan bentuk sederhana; animasi jalan, memukul, menembak, bekerja (menebang/menambang/membangun dengan bunyi), karung muatan, laras tank menyentak, roda meriam berputar; kilat putih saat terluka; perancah bangunan yang sedang dibangun lalu debu dan peristiwa `selesai_bangun`; asap cerobong (bengkel, pabrik baja, reaktor); bangunan rusak (<50% berasap, <25% berapi, pulih = padam); mayat (jatuh lalu tenggelam), bangkai tank (kelabu, berasap, terlonjak), runtuhnya bangunan (reruntuhan, debu, guncangan kamera); peluru diberi jejak cahaya (berat berasap); alam (tanah, bidang luar, 26 gunung latar, tebing, pohon, rumput, bunga, batu kecil, sumber bahan yang mengecil), langit gradien, cahaya matahari, tonemapping dan bloom; rudal nuklir (luncur dari 170 m, bola api, gelombang kejut, awan jamur, bekas ledakan, guncangan 1,6 detik, kilat putih).
- Peristiwa `ModulTampilan.Peristiwa(nama, posisi)` untuk suara: `pukul, tembak, meriam, kena_unit, kena_bangunan, mati_unit, runtuh, ledak, bangun, tebang, tambang, petik, selesai_bangun, latih, nuklir_luncur, nuklir_ledak`. Tanda dari modul tempur dibaca lewat meta `siap_pada` (berubah dan > 0 = serangan baru) dan `kena_pada` (berubah = terluka), kontrak di `docs/status-unity/tempur.md`.
- `Efek` (kolam letusan paling banyak 48, pemancar terus-menerus, bahan), `Pelunak` (padanan tween Godot), `ModelPrefab`, `PengendaliAnimasi`, `WarnaTim`, `TugasInfo`, `IPeluru`.
- **Prajurit dari Blender** (`Assets/Resources/Unit/Prajurit.prefab`): dipakai otomatis untuk jenis `prajurit` lewat `ModelPrefab` (Animator dengan klip Diam, Jalan, Serang, Mati lewat `IAnimasiWujud`; warna tim lewat slot material `WARNA_TIM`; fase Diam diacak; bangkai memainkan Mati lalu tenggelam). Jenis lain memakai model prosedural `ModelUnit` yang sudah ada. Prefab bernama PascalCase ditemukan juga (`Prajurit.prefab` untuk jenis `prajurit`, `GajahMada` untuk `gajah_mada`).
- `ModulSuara` (`[UrutanModul(70)]`): menyambung peristiwa tampilan, pesan dunia, akhir permainan, klik tombol uGUI, pilihan unit, dan klik kanan ke `PenghubungSuara`/`PemutarSuara` (sintesis ada di `docs/status-unity/suara.md`).

## Sambungan HUD (langkah 5 `PINDAH-UNITY.md`)

- `ModulTampilan.Pasang` membuat GameObject `Hud` (anak `Ui`), menambahkan komponen `Hud` dan memanggil `Hud.Pasang(Dunia, Ui, KameraRts, Modul)` lewat `PasangHud`. Padanan `hud.pasang(dunia, ui, kamera, self)`.
- `RudalJatuh` memanggil `Hud.KilatPutih(1)` (bila `Hud` terpasang; tanpa HUD, `ModulTampilan` menggambar lapisan putihnya sendiri). Diuji dengan HUD sungguhan dan modul peradaban sungguhan.
- **Perubahan di luar folder tampilan (satu baris)**: `Assets/Scripts/Hud/Hud.cs`, `public sealed class Hud : MonoBehaviour` menjadi `: MonoBehaviour, IHud`. Antarmuka `IHud` (`Pasang`, `KilatPutih`) memang sudah cocok dengan metode `Hud`; ini menggantikan penyambungan lewat refleksi (`HudRefleksi`, dihapus) dengan penyambungan terkompilasi. `IHud.cs` ada di folder `Tampilan`, bukan `Kontrak`.

## Yang saya perbaiki sesi ini

- **Uji**: enam uji gagal karena prajurit kini berupa prefab Blender (tanpa simpul `KakiK`/`LenganK`/`MeshRenderer`): uji sendi buatan kode memaksa model prosedural lewat `ModelPrefab.Pemuat`; penghitung mesh ikut menghitung `SkinnedMeshRenderer`. Uji roda memakai meriam (tank tidak punya roda, Godot juga) dan mengukur sudut terjauh (roda berputar lebih dari 360 derajat dalam 1 detik, sudut akhir menipu). Uji laras menunggu lebih lama dari 0,42 detik. Uji klik tombol menunggu waktu NYATA 0,6 detik (`ModulSuara` memindai tombol dengan `Time.unscaledDeltaTime`, yang hanya ±0,3 ms per bingkai saat `captureFramerate`). Uji kolam letusan tidak lagi mengandaikan dunia sepi (warga lawan terus membangun dan berdebu).
- **Bug nyata, bukan hanya uji**: (1) `ModulTampilan.OnDestroy` melepas cache model statis; karena `Destroy` menunda `OnDestroy` ke akhir bingkai, modul pertempuran LAMA bisa melepas cache yang baru dipakai modul BARU (mulai ulang dalam satu bingkai: model unit awal kehilangan mesh). Kini cache hanya dilepas instans terakhir. (2) Kolam letusan memakai `ParticleSystemCullingMode.Automatic`, yang menjeda sistem tak-berulang di luar layar sehingga slotnya tersangkut "memancar" sampai terlihat kamera; kini `AlwaysSimulate`. (3) Peluru modul tempur TIDAK dikenali (bidang privat `_luka`/`_penyerang`, bukan anggota publik `Luka`/`Penyerang`), jadi tidak pernah diberi jejak; pengenal kini membaca juga anggota privat, dan jenis jejak (ringan/berat) mengikuti luka tembakan terbaru karena peluru dikolamkan dan dipakai ulang oleh unit berbeda.
- Uji baru: prajurit Blender sungguhan (prefab ditemukan, skinned mesh, warna tim, tanpa hitbox, Animator masuk Diam, Jalan, Serang, Mati), Hud sungguhan terpasang dan kilat nuklir lewat Hud, nuklir dari modul peradaban sungguhan (sirene, rudal, jamur, kilat), peluru modul tempur sungguhan, dan kilat bawaan tanpa Hud.

## Beda perilaku dari Godot (dan alasannya)

- Animasi berjalan di `Update` dengan `Time.deltaTime` (Godot: `_physics_process`), karena `NavMeshAgent` memindahkan unit tiap bingkai render; rumus (laju, fase, ayun, durasi serang 0,42 detik) sama.
- Model prosedural menghadap +Z; sumbu X putaran sendi dan Z laras dibalik tandanya lewat `DataModelUnit.PutarX`/`Z` supaya rumus Godot dipindah tanpa mengubah angka.
- Partikel: `ParticleSystem` bukan `CPUParticles3D`; kolam 48 dan semua angka (umur, kecepatan, gravitasi, skala, kurva tumbuh/susut, gradien) sama, tetapi bentuk sebar (kerucut/setengah bola/bola) dipetakan dari sudut sebar dan tidak identik piksel demi piksel.
- Langit: shader gradien `AsSiyadah/LangitGradien` + cahaya sekitar tiga warna (Godot: `ProceduralSkyMaterial`). Pascaolah: tonemapping **Neutral** + bloom + eksposur 0,8 (Godot: Filmic); Unity tidak punya Filmic, ACES lebih gelap dan lebih kontras. Perlu dinilai pemilik.
- `MultiMesh` Godot diganti penggabungan mesh (satu panggilan gambar per jenis); acak sebaran pohon dan hiasan memakai `AcakGodot` (PCG32 yang diverifikasi terhadap `RandomNumberGenerator` Godot 4.8, benih 9 dan 21 seperti Godot). Titik pohon asalnya dari `Peta` (RNG .NET, lihat `UNITY-ARSITEKTUR.md`), jadi tata letak hutan tidak identik dengan Godot.
- Kilat luka memakai shader `AsSiyadah/Lapis` sebagai material tambahan (padanan `material_overlay`).
- Rudal: tween jatuh memakai waktu permainan (`Time.deltaTime`), mengikuti `timeScale` seperti `create_tween` Godot.
- Kilat putih Hud memakai waktu TAK berskala (kebijakan Hud), jadi saat uji dengan `captureFramerate` (bingkai jauh lebih cepat dari waktu nyata) kilat bertahan lama; di permainan nyata normal 1 detik.
- Seleksi, bar darah, label: bukan urusan modul ini (bar darah milik modul tempur; modul tampilan boleh menggantinya dengan menonaktifkan komponen `BarDarah`).

## Belum / perlu diketahui

- **Rupa belum dinilai manusia.** Tangkapan layar ada, tetapi belum ada keputusan pemilik; HUD, minimap, dan efek sudah tampak benar, medan masih datar polos dan pencahayaan sederhana (lihat `docs/RENCANA-GRAFIS.md`).
- Hanya jenis `prajurit` yang berupa model Blender; model lain masih prosedural (butuh lembar acuan per jenis, `docs/METODE-MODEL-KARAKTER.md`). Cacat model prajurit (bentuk kotak, tekstur permukaan atas, `Serang` belum membidik) ikut terbawa.
- Klik tetikus/keyboard sungguhan, layar penuh dan ultra lebar di monitor, dan bunyi di perangkat audio nyata belum dicoba tangan. Tangkapan layar hanya 1600x900 (3440x1440 dan 1000x640 belum).
- Jalur Player (build) belum diuji: `Resources.Load` prefab di build, dan `Shader.Find("AsSiyadah/VertexColorLit")` di `Rakit` (shader itu ada di `Assets/Shaders`, bukan `Resources`, dan tidak ada di Always Included Shaders; shader efek `EfekLembut`, `LangitGradien`, `Lapis` ada di `Assets/Scripts/Tampilan/Resources/` sehingga ikut build). Periksa sebelum membangun.
- Bunyi `latih` mengikuti `Dunia.Waktu > 4` (Godot: `Time.get_ticks_msec() > 4000`, waktu sejak proses mulai); beda hanya bila sesi diulang dalam satu proses.
- Uji `TangkapanLayar` bertanda `[Explicit]`: tidak ikut `unity test` biasa.

## Tangkapan layar (1600x900, `docs/grafis/`)

Dibuat oleh uji `TangkapanLayar` (`Assets/Tests/Tampilan/TangkapanLayar.cs`): kamera permainan merender ke `RenderTexture` 1600x900 dan kanvas UI dipindah ke Screen Space Camera pada kamera itu, jadi HUD ikut tergambar tanpa jendela Game view, dialog, atau perintah Editor. Perintah `unity pipeline`/`script eval` tidak dipakai. Ulangi: `unity test unity/AsSiyadah --mode PlayMode --filter "TangkapanLayar" --output C:/w/hasil-tangkapan.xml` (Editor tertutup).

| Berkas | Isi |
|---|---|
| `unity-tampilan-markas.png` | markas pemain: balai kota, barak, bengkel (asap), menara, rumah, warga, bilah bahan, minimap |
| `unity-tampilan-pertempuran.png`, `-2.png`, `-dekat.png` | dua pasukan bertemu: prajurit Blender, penembak, tank, meriam, kilat luka, darah, bangkai |
| `unity-tampilan-runtuh.png` | bangunan hancur: debu, serpih, reruntuhan |
| `unity-tampilan-nuklir-kilat.png`, `-bola-api.png`, `-awan-jamur.png` | rudal nuklir dari peradaban sungguhan: kilat putih lewat Hud, bola api dan gelombang kejut, awan jamur dan bekas ledakan |

Catatan jujur: `FPS` pada HUD di gambar bukan angka nyata (uji berjalan dengan waktu tetap). Pada `nuklir-bola-api` dan `nuklir-awan-jamur`, kilat putih dipadamkan lewat `Hud.KilatPutih(0.0001)` supaya efek di bawahnya terlihat (alasan di bagian beda perilaku).
