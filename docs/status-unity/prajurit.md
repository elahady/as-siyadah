# Status Unity: prajurit + uji beban (cabang `unity-prajurit`, 24 Desember 2026)

## Hasil utama (angka FPS, PC kantor: RTX 3050 6 GB, i5-12400F, 12 utas)

Uji beban N prajurit beranimasi (berdiri, berjalan acak, menyerang bergantian), medan datar, matahari + bayangan, kamera strategi (sudut 52, jarak 30, fov 50), **build Player Windows 64 (Mono, Direct3D 12, kualitas PC bawaan proyek: 4 kaskade bayangan, 50 m, bayangan lembut, 2048)**, tiap sel diukur 10 detik setelah pemanasan 3 detik. Model penuh = 13,9 ribu segitiga per prajurit, 4 SkinnedMeshRenderer.

| N prajurit | 1920x1080 FPS | ms rata-rata | ms p99 | 3440x1440 FPS | ms rata-rata | ms p99 |
|---:|---:|---:|---:|---:|---:|---:|
| 50 | 330 | 3,03 | 4,05 | 182 | 5,49 | 6,61 |
| 100 | 245 | 4,07 | 5,16 | 153 | 6,53 | 7,61 |
| **200** | **162** | 6,19 | 7,19 | **118** | 8,48 | 9,53 |
| 400 | 97 | 10,30 | 11,32 | 81 | 12,40 | 13,36 |

**Kesimpulan: 200 unit jauh di atas 60 FPS di kedua resolusi (162 dan 118 FPS), 400 unit juga di atas 60 FPS (97 dan 81). Syarat "optimasi bila di bawah 60 FPS pada 200 unit" tidak terpicu.** Batas 60 FPS pada 3440x1440 dengan model penuh ada di sekitar 600 unit (61 FPS), dan dengan model ringan (5,1 ribu segitiga, 1 renderer) melewati 1200 unit (71 FPS).

Beban dibatasi **GPU**, bukan CPU: waktu GPU (FrameTimingManager) ≈ waktu bingkai di semua sel, sedangkan utas utama hanya 1,1 ms (50 unit) sampai 3,5 ms (400 unit). Animator biasa tidak jadi leher botol.

### Syarat dan kejujuran pengukuran (baca sebelum memakai angka ini)

- Layar sungguhan, resolusi nyata dikonfirmasi (`layarNyata` = 1920x1080 dan 3440x1440 di berkas hasil). 3440x1440 memakai FullScreenWindow, 1920x1080 jendela 1920x1080. Monitor 60 Hz, vsync mati (FPS sampai 489 teramati, jadi tidak terkunci).
- **PC dibagi dengan agent lain**: sebelum dan sesudah uji GPU sudah terpakai 34–36% oleh sesi lain (log `nvidia-smi`), dan CPU tidak kosong. Angka di sini kemungkinan **sedikit lebih pesimis** daripada PC sepi. Pengulangan sel `dasar` dalam dua jalan terpisah berbeda ≤4% (mis. 400 unit 1080p: 97,1 dan 99,3 FPS; 200 unit 3440: 117,9 dan 117,2), jadi hasilnya stabil.
- Ini hanya prajurit di atas medan datar: **tanpa bangunan, medan berdetail, HUD, AI, navigasi, efek**. Anggaran GPU 8–12 ms pada 400 unit berarti sisa ruang untuk isi game tidak besar di 3440x1440 bila ingin 60 FPS; CPU masih lega (utas utama 3,5 ms).
- Unit tidak bertabrakan dan tidak memakai NavMesh; perilaku acak sederhana (30% berdiri, 40% berjalan 3,2 satuan/detik, 30% menyerang tiap 0,9 detik). Biaya logika game nyata belum ada di angka ini.
- Pascaproses (tonemapping ACES + bloom) aktif; tanpa MSAA; tanpa SSAO.
- Pengujian RTX 3060 (PC rumah) belum dilakukan. 3060 ±1,5–1,8x lebih cepat daripada 3050; itu perkiraan, bukan ukuran.

### Mode Play di Editor (bagian yang diminta; Editor menambah beban)

Editor Unity berjendela (bukan batch), Game view diatur ukuran tetap 1920x1080 dan 3440x1440, Play Mode nyata:

| N | 1920x1080 FPS | ms p99 | utas utama ms | 3440x1440 FPS | ms p99 | utas utama ms |
|---:|---:|---:|---:|---:|---:|---:|
| 50 | 258 | 5,06 | 2,54 | 167 | 7,50 | 4,54 |
| 100 | 196 | 6,64 | 3,63 | 142 | 8,44 | 5,66 |
| 200 | 132 | 12,83 | 5,86 | 108 | 13,71 | 7,51 |
| 400 | 80 | 17,34 | 10,44 | 76 | 15,07 | 11,30 |

Editor ±20–25% lebih lambat daripada build (utas utama 2–3x lebih berat: pemeriksaan Editor, Game view, Inspector), dan p99 lebih buruk. **Editor batch tanpa jendela tidak bisa dipakai untuk mengukur FPS render**: kamera tidak menampilkan ke layar, `Renderer.isVisible` salah, dan FPS yang terbaca (400–900) hanya biaya CPU. Berkas `prajurit-uji-beban/hasil-editor.jsonl` memuat angka itu hanya sebagai bukti, jangan dipakai.

## Percobaan optimasi (dicatat walau tidak wajib; N = 200 / 400, model penuh kecuali disebut)

FPS pada 1920x1080 | 3440x1440, dari jalan yang sama (`hasil-varian1.jsonl`; baris `dasar` jalan ini 168/99 | 117/80).

| Percobaan | 200 @1080 | 400 @1080 | 200 @1440 | 400 @1440 | Hasil |
|---|---:|---:|---:|---:|---|
| dasar | 168 | 99 | 117 | 80 | pembanding |
| bayangan lebih ringan (2 kaskade, 35 m, keras, peta 1024) | 192 | 120 | 135 | 94 | +14–21% |
| unit tidak melempar bayangan | 203 | 125 | 140 | 105 | +21–31% (bayangan unit = ±25% waktu GPU) |
| skinWeights 2 tulang | 158 | 96 | 118 | 80 | tidak ada manfaat (±0%) |
| matikan Volume pascaproses | 157 | 95 | 116 | 80 | tidak terukur (±0%; kemungkinan murah) |
| animasi berjenjang (Animator.Update manual tiap 2 atau 4 bingkai untuk unit jauh) | 152 | 90 | 116 | 80 | **lebih buruk**: utas utama 3,5 ms ke 6,4 ms; kehilangan pemrosesan Animator paralel |
| bayangan ringan + animasi berjenjang | 177 | 105 | 134 | 93 | sama dengan bayangan ringan saja, minus biaya berjenjang |

Model ringan (Blender `--segiempat 2400 --gabung`: 5,1 ribu segitiga, **1 SkinnedMeshRenderer, 2 submesh**; model penuh 13,9 ribu segitiga dan 4 renderer), jalan lain (`hasil-ringan.jsonl`):

| Percobaan | 200 @1080 | 400 @1080 | 200 @1440 | 400 @1440 |
|---|---:|---:|---:|---:|
| model ringan, pengaturan dasar | 277 | 183 | 163 | 128 |
| + bayangan ringan | 276 | 179 | 181 | 146 |
| + unit tanpa bayangan | 298 | 192 | 176 | 148 |

Model ringan: **+84% (400 unit 1080p) dan +60% (400 unit 3440x1440)**, di pengamatan mata dari kamera game nyaris tidak berbeda (tekstur atlas sama; lihat `docs/grafis/unity-prajurit-penuh-vs-ringan.png`). Penggabungan mesh (4 renderer jadi 1) ikut menurunkan panggilan gambar dan pekerjaan utas utama (2,2 ms vs 3,5 ms pada 400 unit).

Skala lebih besar (`hasil-besar-*.jsonl`, 6 detik per sel):

| N | model penuh 1080p | model penuh 3440x1440 | model ringan 1080p | model ringan 3440x1440 |
|---:|---:|---:|---:|---:|
| 600 | 74 | 61 | 150 | 106 |
| 800 | 56 | 50 | 116 | 91 |
| 1200 | 39 | 36 | 87 | 71 |

Belum dicoba karena tidak diperlukan (FPS sudah di atas 60 pada 200 unit): LODGroup bertingkat dengan beberapa mesh, tekstur animasi vertex, Entities Graphics/DOTS, Mesh LOD otomatis Unity 6, atau Animation Instancing.

## Rekomendasi: cara animasi banyak unit

1. **Pakai Animator biasa**, dengan pengaturan yang sudah dibuat di prefab: rangka Generic, **Optimize Game Objects** (tulang tidak jadi GameObject), `AnimatorCullingMode.AlwaysAnimate`, GPU skinning bawaan (empat tulang), `skinnedMotionVectors` mati. Utas utama hanya 3,5 ms pada 400 unit; DOTS/Entities Graphics/tekstur animasi vertex **tidak diperlukan sekarang**, dan menambah kerumitan besar (kehilangan Animator, transisi, `WarnaTim`). Simpan sebagai rencana cadangan bila kelak ada ribuan unit.
2. **Jangan** menurunkan frekuensi Animator dengan `Animator.Update` manual per unit: terukur lebih lambat karena kehilangan penjadwalan paralel bawaan.
3. **Titik penghematan nyata ada di GPU**: (a) **mesh ringan satu renderer** (+60–84% pada 400 unit) sebagai LOD jauh atau model utama; rencanakan LODGroup 2–3 tingkat (13,9 ribu, ±5 ribu, ±2 ribu segitiga) dengan `--segiempat`/`--gabung` di `seni/blender/prajurit.py`; (b) bayangan: unit jauh tidak perlu melempar bayangan, 2 kaskade bila kurang; (c) gabungkan renderer per karakter (4 jadi 1).
4. Resolusi 3440x1440 menambah ±25–45% waktu GPU dibanding 1080p; pada ultra lebar sediakan opsi skala render (URP `renderScale`) di menu grafis.
5. **Keputusan pindah engine: dari sisi kinerja, Unity URP dengan Animator biasa lolos dengan margin besar pada PC ini.** Tidak ada alasan kinerja untuk mengganti pipeline atau memakai DOTS. Alasan menunda HDRP tetap berlaku (HDRP lebih berat daripada URP; uji hanya bila tujuan visual tidak tercapai).

## Penilaian tampilan: apakah setara versi Godot? (penilaian jujur)

- **Model dan tekstur sama persis** (FBX dari skrip Blender yang sama, atlas 2048 yang sama), jadi kesan karakter di Unity setara versi Godot: dari depan, samping, belakang tetap mirip lembar acuan. Warna tim terbaca dari kamera atas (helm, ransel, emblem dada) pada 200 dan 400 unit.
- **Cacat model yang sudah diketahui ikut terbawa**, tidak lebih baik dan tidak lebih buruk: "wajah kedua" di sisi kepala pada sudut ±45°, permukaan atas (bahu, helm) bertekstur memanjang, belum ada rongga ketiak sehingga `Serang` hanya memutar badan dan menyentak (tidak membidik), kepala dan badan agak kotak. Lihat `docs/grafis/unity-prajurit-tampak.png` dan `unity-prajurit-animasi.png`.
- **Pencahayaan belum disamakan penuh dengan Godot**: matahari (arah, warna, kekuatan bayangan 0,75) dan kamera (52 derajat, jarak 30, fov 50) disalin dari kode Godot; lingkungan hanya ambient tiga warna + tonemapping ACES + bloom ringan sebagai pendekatan filmic + glow Godot, tanpa langit prosedural. Medan datar hijau polos; pada tangkapan layar Godot tahap pilot medan lebih terang dan berumput rendah, jadi perbandingan "keseluruhan adegan" tidak adil.
- **Di mana kurang**: pada jarak kamera game prajurit hanya setinggi ±50–90 piksel, sehingga detail tekstur wajah dan perlengkapan hampir tak terlihat; kesan "AoE 4" ditentukan terrain, bangunan, dan efek, bukan prajurit. Bayangan Unity lembut dan jelas; tidak ada kekurangan khas Unity yang ditemukan di model ini selain `Serang` yang masih sederhana. Pemilik yang menilai akhir.

## Yang dibuat (berkas)

| Berkas | Isi |
|---|---|
| `seni/blender/prajurit.py` | Opsi `--fbx` dipakai; **perbaikan arah**: model menghadap +Y di Blender (konvensi Godot), dan eksportir FBX + importer Unity selalu menaruh "depan" Blender di -Z Unity, juga bila `axis_forward` diganti (diuji `-Z` dan `Z`: hasil sama). Perbaikan: objek akar diputar 180 derajat pada sumbu Z sebelum ekspor FBX (dikembalikan sesudahnya), `axis_forward="-Z"`, `axis_up="Y"` bawaan. Opsi baru `--segiempat N` (sasaran segiempat badan, bawaan 6800) dan `--gabung` (gabung mesh jadi satu renderer, 2 submesh). |
| `Assets/Models/Prajurit/prajurit.fbx` (+ `Tekstur/PrajuritAtlas.png`) | Model penuh. 1 satuan = 1 m, tinggi 1,80 m, kaki di y=0, menghadap +Z (diuji `PrajuritAsetTests`). |
| `Assets/Models/Prajurit/prajurit-ringan.fbx` (+ `TeksturRingan/`) | Model ringan (5,1 ribu segitiga, 1 renderer). |
| `Assets/Materials/Prajurit/Seragam.mat`, `Seragam_Ringan.mat`, `WARNA_TIM.mat` | URP Lit, GPU instancing aktif; `Seragam` memakai atlas; `WARNA_TIM` terpisah (slot sendiri, tanpa tekstur), dipakai bersama model penuh dan ringan. |
| `Assets/Animation/PrajuritAnim.controller` (+ `PrajuritRinganAnim.controller`) | Parameter `Laju` (float), `Serang` dan `Mati` (trigger), `KecepatanJalan` dan `KecepatanSerang` (float). Diam<->Jalan menurut `Laju` (ambang 0,05, blend 0,12 s seperti `ap.play(mau, 0.12)`); Serang dari mana pun (bisa diulang), kembali ke Jalan atau Diam menurut laju; Mati dari mana pun, bertahan. Klip: `Diam` dan `Jalan` berulang (bingkai penutup yang sama dengan bingkai awal dibuang agar tidak tersendat), `Serang` dan `Mati` sekali. |
| `Assets/Resources/Unit/Prajurit.prefab` (**prefab final**, dimuat modul tampilan lewat `Resources.Load<GameObject>("Unit/Prajurit")`) dan `Assets/Prefabs/Prajurit/PrajuritRingan.prefab` | Model + Animator (Generic, Optimize Game Objects) + `PengendaliAnimasi` (`IAnimasiWujud`) + `WarnaTim` (`IWarnaTim`), semua pada akar prefab. Uji: `Resources.Load` memberi prefab dan kedua antarmuka ditemukan. |
| `Assets/Scripts/Tampilan/Prajurit/WarnaTim.cs` | Mengimplementasikan `IWarnaTim`. `Atur(Color)`: mewarnai **hanya** slot bermaterial `WARNA_TIM` lewat `MaterialPropertyBlock` per slot (`_BaseColor`); material aset tidak berubah. |
| `Assets/Scripts/Tampilan/Prajurit/PengendaliAnimasi.cs` | `SetLaju(float)`, `Serang()`, `Mati()` (+ `Hidupkan()`, `AcakFase()`). Aturan Godot: Serang diutamakan di atas Jalan di atas Diam; kecepatan klip Serang = panjang klip / 0,42; kecepatan Jalan = clamp(laju / 3,2; 0,6; 2,4); setelah `Mati()` panggilan lain diabaikan. |
| (rakitan) | Setelah menggabung `origin/main`, skrip prajurit ikut rakitan `AsSiyadah` (`Assets/Scripts/AsSiyadah.asmdef`); asmdef sementara milik saya dihapus. Uji merujuk rakitan `AsSiyadah`. |
| `Assets/Animation/Editor/PembangunAset.cs` | Membangun ulang semua aset di atas dari FBX (idempoten). |
| `Assets/Scenes/Uji/UjiBeban.unity`, `UjiBeban.cs`, `Editor/UjiBebanPembangun.cs`, `UjiBebanProfil.asset`, `UjiTanah.mat` | Adegan dan penguji beban. |
| `Assets/Tests/Prajurit/EditMode/PrajuritAsetTests.cs`, `PlayMode/PrajuritAnimasiTests.cs` (+ asmdef) | Uji (lihat di bawah). |
| `docs/grafis/unity-prajurit-*.png` | Tangkapan layar: `tampak`, `animasi`, `penuh-vs-ringan`, `kamera-200-1080p`, `kamera-400-3440x1440`. |
| `docs/status-unity/prajurit-uji-beban/*.jsonl` | Hasil mentah semua jalan uji. |

## Hasil uji otomatis (Unity Test Framework)

- EditMode `PrajuritAsetTests`: **5 lulus** (komponen prefab; parameter dan klip controller, berulang atau tidak; tinggi 1,8 m, kaki y=0, dada di +Z dan ransel di -Z; material WARNA_TIM terpisah tanpa tekstur dan atlas terpasang pada URP Lit; WarnaTim hanya mewarnai 3 slot WARNA_TIM dan material aset tidak berubah).
- PlayMode `PrajuritAnimasiTests`: **4 lulus** (Laju membuat Diam<->Jalan dan kecepatan klip dibatasi 0,6–2,4; Serang selesai ±0,42 s + blend 0,12 s dalam toleransi 0,15 s lalu kembali; Serang saat berjalan kembali ke Jalan; Mati sekali main, bertahan, dan mengabaikan panggilan sesudahnya).
- Sesudah menggabung `origin/main`: kompilasi 0 error; seluruh uji EditMode (Model, Suara, Prajurit) lulus dan PlayMode 33 dari 33 lulus (termasuk 4 uji animasi prajurit).
- Konsol 0 error kode. Ada 2 error impor `Library/PackageCache/...PathTracing/Shaders/*.urtshader` ("Could not find a part of the path"): path worktree melebihi batas 260 karakter Windows; tidak terkait kode game dan tidak mempengaruhi URP.

## Cara mengulang

```
# 1. FBX (Blender portabel), model penuh dan ringan
blender -b --factory-startup -P seni/blender/prajurit.py -- --fbx unity/AsSiyadah/Assets/Models/Prajurit/prajurit.fbx
blender -b --factory-startup -P seni/blender/prajurit.py -- --fbx unity/AsSiyadah/Assets/Models/Prajurit/prajurit-ringan.fbx --segiempat 2400 --gabung
# 2. aset Unity (Editor terbuka): script run memanggil AsSiyadah.Tampilan.PembangunAset.Bangun() lalu BangunRingan(),
#    UjiBebanPembangun.BangunAdegan(), UjiBebanPembangun.BangunPlayer("C:/tmp/as-siyadah-uji", true)
# 3. uji beban di Player
UjiBeban.exe -uji -uji-hasil hasil.jsonl [-uji-n 50,100,200,400] [-uji-res 1920x1080,3440x1440] [-uji-varian dasar,bayangan-ringan,...] [-uji-model ringan] [-uji-foto folder]
```
`unity test` batch gagal membuka bila ada Editor lain pada proyek yang sama; saya menjalankan `unity command test run --mode editor|playmode` pada Editor yang sedang terbuka.

## Belum / perlu diketahui agent lain

- Belum: LODGroup bertingkat nyata dan pilihan LOD otomatis di game; Animator `CullUpdateTransforms` (batal dipakai: tidak merender sama sekali di tangkapan kamera manual karena animasi tidak berjalan untuk renderer yang tidak "terlihat"; di game dengan layar sungguhan aman, tetapi baru dipakai bila ada unit luar layar yang banyak); sinkronisasi `Serang` dengan peluru/damage (kode game memanggil `PengendaliAnimasi.Serang()`); suara; pengujian di RTX 3060.
- `Assets/Scripts/Kontrak/IWujud.cs.meta` tidak ada di `main` (dibuat Unity di PC ini tetapi tidak saya komit supaya tidak bentrok GUID); pemilik berkas itu sebaiknya mengomitnya.
- Berkas `.fbx`/`.png` dikomit langsung (tanpa Git LFS; keputusan LFS belum diambil): ±12 MB bertambah di riwayat. Berkas `.meta` folder induk (`Assets/Animation.meta`, `Materials.meta`, `Models.meta`, `Prefabs.meta`, `Scripts.meta`, `Tests.meta`) mungkin bentrok dengan cabang agent lain (GUID beda); pilih salah satu saat menggabung.
- Build Player dan pembukaan Editor mengubah otomatis beberapa berkas pengaturan bersama (`Assets/Settings/PC_RPAsset.asset` bidang `m_Prefilter*`, `DefaultVolumeProfile.asset`, `UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings/GraphicsSettings.asset` dan `MultiplayerManager.asset`, folder `ProjectSettings/Packages/`). **Semuanya saya kembalikan ke keadaan awal dan tidak dikomit**; pengaturan proyek dan kualitas tidak diubah sama sekali (percobaan bayangan diubah lewat kode saat jalan dan dipulihkan).
