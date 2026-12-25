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

**Model karakter dari lembar acuan (25 Desember 2026, PC rumah):** 13 karakter manusia sudah jadi sampai FBX penuh dan ringan di `unity/AsSiyadah/Assets/Models/<Nama>/` (Warga, Teknisi, Laskar, Penombak, Pendekar, Penembak Jitu, Medis, Gajah Mada, Joko Tingkir, Ranggalawe, Nyai Ageng Pinatih, Angling Dharma, Kebo Kicak) dengan metode baku; lembar acuan di `docs/referensi-karakter/` (16 lembar, nama `referensi-<jenis>.jpeg`). Blender portabel di `C:\Users\roziq\tools\blender\blender.exe`, Python dengan Pillow: `py -3.11`. Tiap karakter punya `seni/blender/<jenis>.py`, `siapkan_acuan_<jenis>.py`, catatan `docs/status-unity/<jenis>.md`; tabel dan jebakan di `docs/METODE-MODEL-KARAKTER.md` (7b dan 6). **Klip `Mati` lama menenggelamkan badan** (turun -0,2 dan lengan diayun ke bawah): sudah diperbaiki di semua skrip baru dan di `warga.py`/`teknisi.py` (titik terendah bingkai 26 kini -0,08..0 m), **`prajurit.py` belum** karena sudah dipakai di game dan punya uji. **Belum:** prefab, Animator, material, dan `WarnaTim` Unity untuk semuanya (`PembangunAset.cs` baru mengenal prajurit), dilihat di kamera game, penilaian pemilik; kendaraan (Jip, Tank, Meriam Kepung: metode belum ada); senjata dan perisai; keputusan pemilik soal rok/kain panjang yang menyatukan kaki (Gajah Mada, Ranggalawe, Nyai Ageng Pinatih) dan pedang tipis di punggung (Joko Tingkir, Pendekar).

**Peta kampanye 38 daerah (25 Desember 2026):** peta Jawa Timur asli dengan 38 kabupaten/kota (batas dari geoBoundaries/BPS, CC BY 3.0 IGO; generator di `alat/peta-jatim/`, data `Scripts/Kampanye/DataPetaJatim.cs` dan `Scripts/Inti/TetanggaJatim.cs` dibuat generator, jangan disunting tangan). Isi daerah di `Scripts/Inti/IsiDaerahJatim.cs` (dokumen `docs/DAERAH-JATIM.md`, kolom Keyakinan menandai fakta yang perlu diperiksa pemilik); penyambung `Scripts/Inti/PenyambungDaerah.cs` mengisi tetangga, tingkat (BFS dari Lamongan, maks 6; bos Kab. Mojokerto 7), dan syarat bos (36 daerah; Kota Mojokerto kantong, direbut sesudah bos). Ciri khas daerah berjalan lewat `DataKhas.Jenis/Nilai`. Koalisi lawan = `min(6, (dikuasai-1)/4)`. Rincian: `docs/status-unity/peta-jatim.md` dan `logika-kampanye.md`. Uji: EditMode 59/59, PlayMode 254/256 (2 tangkapan layar sengaja dilewati). Belum: dimainkan dengan tangan, keseimbangan tingkat 6-7 belum dicoba nyata. Temuan: `Graphic` buatan sendiri tidak otomatis dapat `CanvasRenderer` di Unity 6000.7 (penyebab peta kosong dan galat `PetaDaerah`; sudah diperbaiki di `GambarPeta`; `GrafikIkon`/`GrafikMinimap` di `HudGrafik.cs` sudah diberi pengaman sama oleh perubahan satu zaman).

**Satu zaman (25 Desember 2026, cabang `unity-satu-zaman`):** port Unity tidak lagi punya zaman. `Zaman`/`NaikKe`/`Tim.Zaman`/naik zaman dihapus; semua pasukan dan bangunan terbuka, pembatasnya bahan, bangunan asal, penduduk, dan prasyarat (`DataBangunan.Prasyarat`: bengkel dan menara butuh barak rampung; aturan di `Inti/AturanBangun.cs`). Landmark = bangunan khas satu per tim dengan bonus tetap, dibangun lewat kelompok "Bangunan khas" di menu bangun warga. AI lawan membangun Alun-Alun, Pabrik Baja, Reaktor pada ambang lama 240-15T/600-40T/960-60T (`Lawan.AmbangLandmark`) dan membuka penembak/bengkel/riset berat menurut `Lawan.TahapWaktu`. Rincian dan risiko keseimbangan: `docs/status-unity/satu-zaman.md`. Godot tidak diubah. `GrafikIkon`/`GrafikMinimap` kini ikut diberi pengaman `CanvasRenderer`.

**Build .exe (25 Desember 2026):** `unity build --target StandaloneWindows64 --output C:/Project/as-siyadah/unity/AsSiyadah/Build/AsSiyadah.exe` (folder `Build/` di-gitignore; tanpa `--log-file` bila Editor terbuka). Jalan 25 detik tanpa pengecualian di log pemain. Build pertama gagal karena `Scripts/Model/Editor/LembarModelEditor.cs` berada di assembly runtime (kini dibungkus `#if UNITY_EDITOR`); shader `AsSiyadah/VertexColorLit` dan tiga shader URP sudah masuk Always Included Shaders. Catatan: Enter Play Mode Options mematikan domain reload, jadi state statis bertahan antarsesi Play di Editor (galat `MissingComponentException ... CanvasRenderer ... PetaDaerah` yang tampak di Editor ternyata bug nyata di `GambarPeta`, sudah diperbaiki, lihat paragraf peta 38 daerah).

**Menu jeda (25 Desember 2026):** `Scripts/Inti/MenuJeda.cs`, dipasang `Layar.Pasang()` (tidak di mode batch): tombol "Menu" kanan atas, Esc atau F10 membuka; isi Lanjut, Ganti layar penuh/jendela, Keluar dari game (`Application.Quit`, di Editor menghentikan Play). Waktu dijeda selama terbuka. Esc yang masih punya pilihan unit/bangunan dipakai membatalkan pilihan dulu, baru Esc berikutnya membuka menu. Build skrip-saja tidak menulis ulang `AsSiyadah.exe` (stub), cek `AsSiyadah_Data/Managed/AsSiyadah.dll`. Uji `UjiMenuJeda` 3/3.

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
