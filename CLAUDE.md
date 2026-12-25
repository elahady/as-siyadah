# Catatan kerja As-Siyadah

Baca [README.md](README.md) dulu: kesepakatan game dan tahapannya ada di sana.

**Keputusan desain 25 Desember 2026 ada di [docs/KEPUTUSAN-DESAIN.md](docs/KEPUTUSAN-DESAIN.md)** (satu zaman saja tanpa naik level; pedang berguna karena gangguan elektronik; progres jangka panjang dari konten per daerah). Itu mengalahkan README dan kode lama bila bertentangan (port Unity sudah satu zaman; kode Godot beku dan masih empat zaman).

## Cara kerja yang diminta pemilik

- Balas dalam bahasa Indonesia.
- Diskusikan dulu, jangan langsung membuat sebelum diminta.
- Tiap ada perubahan di repo ini, langsung commit dan push tanpa menunggu.
- Game harus orisinal. Age of Empires IV hanya acuan pola permainan.

## Posisi terakhir (24 Desember 2026)

Tahap 0 sampai 10 (bagian pertama kampanye) sudah di `main` dan lulus semua uji, tetapi pemilik belum mencoba tahap 2 dan seterusnya. Layar penuh sudah jadi. **Pemilik menilai grafis jelek (jauh dari AoE 4)**: rencana perbaikan dan keputusan yang menunggu ada di [docs/RENCANA-GRAFIS.md](docs/RENCANA-GRAFIS.md), baca itu dulu sebelum menyentuh grafis. **Mulai dari sini: `docs/PINDAH-UNITY.md` bagian "Status 24 Desember 2026 malam dan cara melanjutkan" (peta cabang, langkah berikutnya). PC baru: `docs/PANDUAN-PASANG-PC-BARU.md`.** **Keputusan 24 Desember 2026: game dilanjutkan di Unity** (bukan Godot/Unreal), rencana di [docs/PINDAH-UNITY.md](docs/PINDAH-UNITY.md); Godot tetap sebagai prototipe acuan. **Karakter baru dibuat dengan metode baku di [docs/METODE-MODEL-KARAKTER.md](docs/METODE-MODEL-KARAKTER.md)** (mulai dari lembar acuan tiga tampak dari pemilik; jangan menafsirkan sendiri). Pekerjaan dilanjutkan di PC rumah. Status umum di `docs/STATUS.md`.

**25 Desember 2026 (PC rumah): kode Godot sudah seluruhnya dipindah ke Unity.** Semua cabang `unity-*` sudah di `main`; uji penuh EditMode 40/40 dan PlayMode 216/217 (1 sengaja dilewati), konsol 0 error. Yang belum: dimainkan dengan tangan (klik, layar penuh, audio nyata), tangkapan layar 3440x1440 dan 1000x640, penilaian grafis oleh pemilik, lalu memindahkan Godot ke `godot-prototipe/`. Rincian dan langkah berikutnya: `docs/PINDAH-UNITY.md`. PC ini: Smart App Control Windows sudah dimatikan (wajib, kalau tidak kompilasi Unity gagal).

**Model karakter dari lembar acuan (25 Desember 2026, PC rumah):** 13 karakter manusia sudah jadi sampai FBX penuh dan ringan di `unity/AsSiyadah/Assets/Models/<Nama>/` (Warga, Teknisi, Laskar, Penombak, Pendekar, Penembak Jitu, Medis, Gajah Mada, Joko Tingkir, Ranggalawe, Nyai Ageng Pinatih, Angling Dharma, Kebo Kicak) dengan metode baku; lembar acuan di `docs/referensi-karakter/` (16 lembar, nama `referensi-<jenis>.jpeg`). Blender portabel di `C:\Users\roziq\tools\blender\blender.exe`, Python dengan Pillow: `py -3.11`. Tiap karakter punya `seni/blender/<jenis>.py`, `siapkan_acuan_<jenis>.py`, catatan `docs/status-unity/<jenis>.md`; tabel dan jebakan di `docs/METODE-MODEL-KARAKTER.md` (7b dan 6). **Klip `Mati` lama menenggelamkan badan** (turun -0,2 dan lengan diayun ke bawah): sudah diperbaiki di semua skrip baru dan di `warga.py`/`teknisi.py` (titik terendah bingkai 26 kini -0,08..0 m), **`prajurit.py` belum** karena sudah dipakai di game dan punya uji. **Warga kini terpasang di game** (26 Desember 2026, cabang `unity-model-warga`): `Resources/Unit/Warga.prefab` (penuh) dan `Prefabs/Warga/WargaRingan.prefab` dengan Animator, material `Materials/Warga/`, dan `WarnaTim`, dibangun `PembangunAset.BangunWarga()`; rincian di `docs/status-unity/warga-unity.md`. **Belum:** prefab, Animator, material, dan `WarnaTim` Unity untuk 12 karakter lain (`PembangunAset.cs` kini berjalur dan mengenal prajurit dan warga; tinggal menambah `Jalur`), klip kumpul/bangun untuk warga (game belum punya hook animasi tugas; bunyi kerja tetap jalan), dilihat dan dinilai pemilik; kendaraan (Jip, Tank, Meriam Kepung: metode belum ada); senjata dan perisai; keputusan pemilik soal rok/kain panjang yang menyatukan kaki (Gajah Mada, Ranggalawe, Nyai Ageng Pinatih) dan pedang tipis di punggung (Joko Tingkir, Pendekar).

**Lembar acuan Roziq (tokoh sentral, 25 Desember 2026):** `docs/referensi-karakter/referensi-roziq.jpeg` dari pemilik (ciri di `docs/DESKRIPSI-KARAKTER.md` bagian 12). Model sudah jadi sampai FBX penuh dan ringan di `unity/AsSiyadah/Assets/Models/Roziq/` (puncak peci = WARNA_TIM); catatan `docs/status-unity/roziq.md`, pratinjau `docs/grafis/roziq-pratinjau.png`. **Belum:** penilaian pemilik, prefab/Animator/material Unity. Temuan: `EPS = 0.03` pada skrip karakter lain membuat tekstur tampak tembus di permukaan miring; `roziq.py` memakai `1e-5`.

**Peta kampanye 38 daerah (25 Desember 2026):** peta Jawa Timur asli dengan 38 kabupaten/kota (batas dari geoBoundaries/BPS, CC BY 3.0 IGO; generator di `alat/peta-jatim/`, data `Scripts/Kampanye/DataPetaJatim.cs` dan `Scripts/Inti/TetanggaJatim.cs` dibuat generator, jangan disunting tangan). Isi daerah di `Scripts/Inti/IsiDaerahJatim.cs` (dokumen `docs/DAERAH-JATIM.md`, kolom Keyakinan menandai fakta yang perlu diperiksa pemilik); penyambung `Scripts/Inti/PenyambungDaerah.cs` mengisi tetangga, tingkat (BFS dari Lamongan, maks 6; bos Kab. Mojokerto 7), dan syarat bos (36 daerah; Kota Mojokerto kantong, direbut sesudah bos). Ciri khas daerah berjalan lewat `DataKhas.Jenis/Nilai`. Koalisi lawan = `min(6, (dikuasai-1)/4)`. Rincian: `docs/status-unity/peta-jatim.md` dan `logika-kampanye.md`. Uji: EditMode 59/59, PlayMode 254/256 (2 tangkapan layar sengaja dilewati). Belum: dimainkan dengan tangan, keseimbangan tingkat 6-7 belum dicoba nyata. Temuan: `Graphic` buatan sendiri tidak otomatis dapat `CanvasRenderer` di Unity 6000.7 (penyebab peta kosong dan galat `PetaDaerah`; sudah diperbaiki di `GambarPeta`; `GrafikIkon`/`GrafikMinimap` di `HudGrafik.cs` sudah diberi pengaman sama oleh perubahan satu zaman).

**Satu zaman (25 Desember 2026, cabang `unity-satu-zaman`):** port Unity tidak lagi punya zaman. `Zaman`/`NaikKe`/`Tim.Zaman`/naik zaman dihapus; semua pasukan dan bangunan terbuka, pembatasnya bahan, bangunan asal, penduduk, dan prasyarat (`DataBangunan.Prasyarat`: bengkel dan menara butuh barak rampung; aturan di `Inti/AturanBangun.cs`). Landmark = bangunan khas satu per tim dengan bonus tetap, dibangun lewat kelompok "Bangunan khas" di menu bangun warga. AI lawan membangun Alun-Alun, Pabrik Baja, Reaktor pada ambang lama 240-15T/600-40T/960-60T (`Lawan.AmbangLandmark`) dan membuka penembak/bengkel/riset berat menurut `Lawan.TahapWaktu`. Rincian dan risiko keseimbangan: `docs/status-unity/satu-zaman.md`. Godot tidak diubah. `GrafikIkon`/`GrafikMinimap` kini ikut diberi pengaman `CanvasRenderer`.

**Build .exe (25 Desember 2026):** `unity build --target StandaloneWindows64 --output C:/Project/as-siyadah/unity/AsSiyadah/Build/AsSiyadah.exe` (folder `Build/` di-gitignore; tanpa `--log-file` bila Editor terbuka). Jalan 25 detik tanpa pengecualian di log pemain. Build pertama gagal karena `Scripts/Model/Editor/LembarModelEditor.cs` berada di assembly runtime (kini dibungkus `#if UNITY_EDITOR`); shader `AsSiyadah/VertexColorLit` dan tiga shader URP sudah masuk Always Included Shaders. Catatan: Enter Play Mode Options mematikan domain reload, jadi state statis bertahan antarsesi Play di Editor (galat `MissingComponentException ... CanvasRenderer ... PetaDaerah` yang tampak di Editor ternyata bug nyata di `GambarPeta`, sudah diperbaiki, lihat paragraf peta 38 daerah).

**Menu jeda (25 Desember 2026):** `Scripts/Inti/MenuJeda.cs`, dipasang `Layar.Pasang()` (tidak di mode batch): tombol "Menu" kanan atas, Esc atau F10 membuka; isi Lanjut, Ganti layar penuh/jendela, Keluar dari game (`Application.Quit`, di Editor menghentikan Play). Waktu dijeda selama terbuka. Esc yang masih punya pilihan unit/bangunan dipakai membatalkan pilihan dulu, baru Esc berikutnya membuka menu. Build skrip-saja tidak menulis ulang `AsSiyadah.exe` (stub), cek `AsSiyadah_Data/Managed/AsSiyadah.dll`. Uji `UjiMenuJeda` 3/3.

**STATUS 25 DESEMBER 2026 SORE (lanjutkan dari sini):** medan Jatim paket P0, D, A, B, C, E dan UI-1/UI-2 sudah di `main` (`4c0db0c`, EditMode 115 lulus, PlayMode 362 lulus, 8 dilewati). Paket G dan paket F (uji, benchmark, tangkapan layar) juga sudah di `main`; tinggal dimainkan dengan tangan oleh pemilik.

*1. Medan Jawa Timur sebagai area main (Tahap 1).* Rencana lengkap: `docs/RENCANA-MEDAN-JATIM.md` (keputusan pemilik di bagian 0); kontrak: `docs/status-unity/medan-kontrak.md`; aturan agen: `docs/ATURAN-KERJA-AGEN.md`. Keputusan pemilik: medan = peta Jatim itu sendiri (38 daerah, bentuk daratan asli, kira-kira 2000x1100 m), awal main satu balai kota + 5 warga + bahan awal di Lamongan, semua 37 markas lawan sudah solid menurut tingkat, daerah lawan TIDAK saling serang (hanya pemain), AI hanya bertahan, balai kota lawan runtuh = daerah direbut (bangunan jadi milik pemain), segel bos (balai Kab. Mojokerto kebal sampai 36 daerah termasuk Lamongan). Arena lama tetap sebagai mode (`Sesi.Mode`).

| Paket | Cabang | Keadaan |
|---|---|---|
| P0 kontrak | di `main` | selesai, digabung (EditMode 73/73, PlayMode 281 lulus, 2 dilewati) |
| D kepemilikan, segel bos, menang/kalah | di `main` | selesai, digabung `41066c1` (cabangnya: EditMode 79, PlayMode 297 lulus) |
| A medan, NavMesh, adegan `Jatim.unity` | di `main` | selesai, digabung `51e9934` (EditMode 84 lulus, PlayMode 308 lulus; 2 dilewati); catatan `docs/status-unity/integrasi-medan.md` |
| B kamera, minimap Jatim, info daerah | di `main` | selesai, digabung `3ff4fda` (+ perbaikan `PetaPenuh` pada sudut miring); EditMode 115 lulus, PlayMode 340 lulus, 3 dilewati |
| C penghuni AI 37 daerah | di `main` | digabung `e118e06`; uji lulus penuh sesudah uji lama disesuaikan (`3b09971`); kinerja ±1.270 entitas belum diukur |
| E sumber daya | di `main` | selesai, digabung `c216485` (+ `fc599dc`); EditMode 104 lulus, PlayMode 325 lulus |
| G tampilan medan (selimut daerah, LOD, shader) | di `main` | selesai, digabung `0e5895e` (EditMode 129: 127 lulus; PlayMode 383: 373 lulus, 10 dilewati); LOD jarak membuat peta penuh 129 FPS vs 28 FPS tanpa LOD saat 37 daerah bangun serentak; rincian `docs/status-unity/medan-tampilan.md` |
| F uji, integrasi, tangkapan layar, benchmark | di `main` | selesai: `Tests/Medan/*` (8 uji ujung-ke-ujung dari adegan Jatim, pintasan kampanye, konsol bersih 4 menit), benchmark S2 (37 daerah serentak = 1.158 entitas, 36 ms/28 FPS di peta penuh tanpa LOD, 7,7 ms dengan LOD), tangkapan layar `docs/grafis/medan-jatim-akhir-*`; EditMode 129 lulus, PlayMode 384 lulus, 12 dilewati; rincian `docs/status-unity/medan-jatim.md`. **Keputusan pemilik 25 Des 2026: layar peta kampanye TIDAK dipensiunkan, dipertahankan sebagai pintasan ke peta permainan Jatim (tombol "BUKA DI PETA JATIM", layar akhir Jatim "Kembali ke peta").** |

Urutan gabung ke `main`: A -> C -> E -> B -> G -> F (P0 dan D sudah). Tiap gabung jalankan uji penuh. Risiko yang diketahui: lama perjalanan lintas peta (>5 menit pada 6 m/s), kinerja ±1.270 entitas AI belum terukur (tidur-bangun maks 4 daerah), bake NavMesh besar, keseimbangan jeda menyerah 5 detik dan jarak peringatan segel 30 m belum dimainkan. Pasukan lawan di daerah yang direbut DIBUBARKAN (bukan menjadi milik pemain): menyimpang dari ucapan pemilik "menyerah", tanyakan bila ingin berubah. Layar peta kampanye lama dipertahankan (pintasan ke peta Jatim, keputusan pemilik 25 Des).

*2. UI futuristik seluruh game.* Referensi dari pemilik (dibuat di Gemini) di `docs/referensi-ui/` (+ `CATATAN.md`; ikon bahan PNG belum layak pakai), prompt asal di `docs/PROMPT-UI-FUTURISTIK.md`. Teks UI tetap Indonesia; fitur yang ada di gambar tapi belum ada di game (tab Intelijen/Logistik/Pohon Teknologi, "Combat Requisition") TIDAK dibuat. Font Rajdhani (OFL).

| Paket | Cabang | Keadaan |
|---|---|---|
| UI-1 fondasi `GayaFuturistik` (sprite bingkai kode, font, ikon potongan referensi) + HUD + menu jeda | `unity-ui-gaya` | **di `main`** (gabung `65cae90`, bingkai minimap Jatim tersambung `4ac694e`); rincian `docs/status-unity/integrasi-ui.md` |
| UI-2 peta kampanye + `DialogHasil`/`DialogKonfirmasi` | `unity-ui-layar` | **di `main`** (gabung `2bdbf33`); `DialogHasil` sudah dipasang ke `LayarAkhir` (`0da84bf`); rincian `docs/status-unity/integrasi-ui.md` |

UI selesai digabung. Sisa UI (dari `docs/status-unity/integrasi-ui.md`): dua lapisan gaya belum disatukan (`GayaLayar` milik UI-2 untuk dialog/kampanye, `GayaFuturistik` milik UI-1 untuk HUD/menu jeda); selisih terhadap referensi (kaca bilah dan panel kurang tegas, tanpa ornamen tepi, bilah atas kosong di tengah pada 2560x1080, huruf kartu bangun mengecil sampai 8 pt pada 1000x640, dialog tanpa blur latar); peta kampanye belum ditangkap pada 1000x640. Tangkapan layar di `docs/grafis/integrasi-ui-*.png`. Teks layar akhir kini berlabel huruf besar (WAKTU, UNIT HILANG, DAERAH DIKUASAI).

*Lain-lain:* menu jeda (Menu, Esc, F10: Lanjut, Layar penuh, Keluar) sudah di `main` (`Inti/MenuJeda.cs`). `.exe` terakhir dibangun sebelum medan/UI baru (build skrip-saja tidak menulis ulang stub `AsSiyadah.exe`; cek `AsSiyadah_Data/Managed/AsSiyadah.dll`). Belum disetujui pemilik: MSAA 4x + SMAA. Konfirmasi layar penuh `.exe` di monitor 2560x1080 sudah tampak benar di tangkapan layar pemilik. Worktree agen ada di `C:\w\*` hanya di PC ini (akun/PC lain: `git fetch` lalu `git worktree add C:/w/<nama> <cabang>`); `C:\w` boleh dihapus pemilik dengan `git worktree remove`. `.meta` liar `Assets/Models/*` dan `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset` yang berubah sendiri jangan di-commit.

PC kantor: RTX 3050, i5-12400F, RAM 48 GB, Windows 10 64-bit, Godot 4.8 (winget). Di rumah RTX 3060.

## Arah cerita

Diubah 24 Desember 2026: dari enam peradaban sejarah menjadi penaklukan dunia berawal dari Lamongan (lihat README). Peta acuan dari tangkapan layar Google Maps hanya untuk bentuk wilayah; gambar petanya dibuat sendiri.

## Hal teknis

- Dunia dibangun dari kode (`skrip/utama.gd`); skenario hanya satu node.
- Navmesh dipanggang saat jalan di `skrip/peta.gd` dari daftar `rintangan` (tanpa fisika). Bangunan nanti perlu memanggang ulang.
- Unit diam mengalah kepada unit yang berjalan, lalu kembali bila terdorong jauh.
- Sesudah mengubah gerak, jalankan `uji/uji_tahap1.gd` beberapa kali: *avoidance* tidak selalu sama hasilnya.
- Sumber gambar: bentuk sederhana dulu. Model 3D *low-poly* menyusul, sumbernya belum diputuskan.
- Hasil jadi (`.exe`) nanti dibagikan lewat GitHub *Releases*.
