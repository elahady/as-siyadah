# Rencana pindah ke Unity

Diputuskan pemilik pada 24 Desember 2026: game As-Siyadah dibangun di **Unity**, bukan Godot dan bukan Unreal. Godot (±7.000 baris GDScript, tahap 0–10) tetap di repo sebagai **prototipe acuan**; tidak dihapus.

## Alasan keputusan (jangan diulang tanpa data baru)

- **Tujuan:** grafis setara AoE 4 (pemilik mengakui ini soal aset, bukan mesin; AoE 4 sendiri memakai mesin buatan sendiri, Essence Engine, bukan mesin komersial).
- **Biaya:** Unity tanpa royalti. Gratis (Personal) selama pendapatan atau dana 12 bulan terakhir di bawah US$200 ribu; di atas itu Pro ±US$2.300 per tahun per kursi. Unreal: royalti 5% atas pendapatan seumur hidup di atas US$1 juta, yang mengganggu pemilik. Game mungkin dijual kelak; sementara ini untuk pemilik sendiri.
- **Kerja dengan agent:** C# dan adegan/prefab berbentuk teks, jadi agent bisa menulis dan menguji sendiri; Unreal banyak yang biner.
- **Perangkat keras:** RTX 3050 (6 GB, PC kantor) dan RTX 3060 (PC rumah); Unity lebih ringan daripada Unreal.
- **Banyak unit:** Unity punya jalur unit massal (Entities Graphics) bila perlu.
- Kelemahan yang diterima: batas atas grafis bawaan lebih rendah daripada Unreal (tanpa Lumen/Nanite); reputasi kebijakan harga Unity (biaya per instalasi dibatalkan Oktober 2024); butuh akun dan aktivasi lisensi di Unity Hub.

## Status 24 Desember 2026 malam dan cara melanjutkan

**Keadaan:** pemilik memutuskan memindahkan SEMUA yang ada di Godot ke Unity sekarang dengan agent paralel (bukan lewat potongan vertikal M1 dulu). Agent dijalankan di worktree terpisah (aturan: `docs/UNITY-ATURAN-AGENT.md`, kontrak fondasi: `docs/UNITY-ARSITEKTUR.md`, kontrak antarmodul: `Assets/Scripts/Kontrak/*.cs`). Atas permintaan pemilik semua agent **dihentikan** sekitar pukul 23.40 dan pekerjaan setengah jadi disimpan ke GitHub sebagai cabang WIP. Tidak ada agent yang berjalan sekarang.

### Peta cabang

| Bagian Godot | Cabang | Status | Catatan |
|---|---|---|---|
| Inti (data, tim, entitas, dunia, navigasi, kamera RTS, pilih unit, layar penuh, adegan) | `unity-fondasi` | **di `main`** | uji PlayMode inti lulus (agent: 16/16) |
| Suara + sintesis | `unity-suara` | **di `main`** | sampel identik dengan Godot; bunyinya belum didengar manusia |
| Model prosedural (semua unit, bangunan, alam) | `unity-model` | **di `main`** | 25 uji EditMode; ukuran sama dengan Godot |
| Prajurit dari Blender + uji beban | `unity-prajurit` | **di `main`** | prefab di `Assets/Resources/Unit/Prajurit.prefab`; angka FPS di bawah |
| Ekonomi (`ekonomi.gd`, `tugas_kumpul.gd`) | `unity-ekonomi` | **di `main`** | agent: 11/11 uji |
| Markas + tembok (`markas.gd`, `tugas_bangun.gd`, `tugas_naik.gd`) | `unity-markas` | **di `main`** | agent: 24/24 uji markas |
| HUD + minimap (`hud.gd`) | `unity-hud` | **di `main`** | agent: 19/19 uji; tangkapan layar belum diambil |
| Tempur + lawan (`tempur.gd`, `lawan.gd`) | `unity-tempur` | **di `main`** (selesai 25 Des) | uji tempur + lawan + gabungan 39/39 dengan modul asli; lihat `docs/status-unity/tempur.md` |
| Peradaban + kampanye (`peradaban.gd`, `kampanye.gd`) | `unity-peradaban` | **di `main`** (selesai 25 Des) | uji peradaban + kampanye 50/50, termasuk 7 uji gabungan; lihat `docs/status-unity/peradaban.md` |
| Tampilan + efek + modul suara (`tampilan.gd`) | `unity-tampilan` | **di `main`** (selesai 25 Des) | 41/41 uji; HUD tersambung ke tampilan, `KilatPutih` ke nuklir; 8 tangkapan layar di `docs/grafis/unity-tampilan-*.png`; lihat `docs/status-unity/tampilan.md` |

Semua cabang ada di GitHub (`origin/unity-*`). "Di `main`" berarti sudah digabung dan `main` terkompilasi 0 error.

### Hasil yang sudah terukur

- **Uji penuh di `main`, 25 Desember 2026 (PC rumah, RTX 3060): EditMode 40/40, PlayMode 216 lulus, 0 gagal, 1 dilewati (217)**, konsol 0 error. Yang dilewati sengaja: `TampilanUji.TangkapanLayar.PertempuranDanEfek` (`[Explicit]`, pembuat tangkapan layar).
- **Semua cabang `unity-*` sudah digabung ke `main`.** Agent peradaban dan tempur melaporkan tidak ada bagian Godot di modulnya yang belum dipindah.
- **Pelajaran uji gabungan:** `Utama.Mulai` memasang SEMUA modul yang ditemukan, jadi uji yang mengandaikan "tanpa modul X" harus menyaring modul (lihat `HarnaPertempuran.IsiPertempuran` di `Tests/Tempur/DasarUji.cs`). Uji yang memuat adegan (`SceneManager.LoadSceneAsync`) harus menghancurkan akar adegan aktif di `finally`, kalau tidak isinya membocor ke uji berikutnya.
- **Smart App Control Windows harus dimatikan** di PC yang menjalankan Unity: ia memblokir `Google.Protobuf.dll` (ILPP) dan DLL Burst, sehingga kompilasi skrip gagal.
- **Uji beban prajurit** (build Windows sungguhan, RTX 3050, 10 detik per sel; belum ada bangunan, medan berdetail, HUD, AI, atau navigasi di uji ini, dan GPU sempat dipakai 34-36% oleh sesi lain):

  | Unit | 1920x1080 | 3440x1440 |
  |---:|---:|---:|
  | 100 | 245 FPS | 153 FPS |
  | 200 | 162 FPS | 118 FPS |
  | 400 | 97 FPS | 81 FPS |

  Batas 60 FPS di 3440x1440 sekitar 600 unit (model penuh) atau 1.200 (model ringan). Beban ada di GPU. Animator bawaan Unity cukup (tanpa DOTS atau tekstur animasi vertex). Rincian dan percobaan optimasi: `docs/status-unity/prajurit.md`. RTX 3060 belum diuji.

### Keputusan dan temuan yang perlu diketahui

- **Render pipeline: URP** (template bawaan). Keputusan HDRP belum perlu diambil; lihat gambar di `docs/grafis/unity-prajurit-*.png`: medan masih datar polos, jadi sorotan perbaikan berikutnya adalah medan dan pencahayaan.
- **Git LFS belum diaktifkan** (kuota LFS gratis GitHub 1 GB). Putuskan sebelum aset besar bertambah; `.fbx` dan `.png` kini dikomit langsung (sekitar 12 MB).
- **Bug Godot yang SENGAJA dipertahankan di port lawan** (ditemukan agent markas): `lawan.gd` memeriksa `"sasaran" in u.tugas`, padahal `tugas_bangun.gd` hanya punya `_sasaran` privat, sehingga lawan tidak pernah menganggap pekerja bangun milik markas sedang membangun dan menugasi ulang dua warga tiap detik. Memperbaikinya adalah keputusan pemilik; titiknya `Lawan.Membangun` dan `TugasBangunUntuk` di `unity-tempur`.
- **Bug Godot lain (HUD):** pilihan campuran unit dan bangunan (shift-klik) bisa error di `hud.gd`; di port Unity ditampilkan nama bangunan.
- **Perbedaan yang diterima:** sumbu X minimap dicerminkan (Unity kiri-tangan); acak (hutan, pilihan jenis) berbeda dari Godot; seleksi dinonaktifkan sementara di mode menaruh bangunan (`Pilihan`); tombol "Suara" membisukan `AudioListener.volume` sedangkan M hanya musik; chip HUD menelan klik (di Godot tembus).
- **Cacat model prajurit** ikut terbawa (lihat `docs/RENCANA-GRAFIS.md`); `Serang` belum membidik.
- **Titik kumpul unit hasil latihan belum ada** (sama seperti Godot).
- **Tangkapan layar HUD** di 1600x900, 3440x1440, 1000x640 **belum diambil**: agent HUD terhenti karena perintah `unity command script eval` (untuk memasang HUD ke pertempuran yang berjalan) ditolak oleh sistem izin sesi itu, dan ukuran Game view di 3440x1440 mungkin perlu diatur lewat refleksi. Rupa pratinjau penempatan bangunan juga belum pernah dilihat.
- **Belum pernah dicoba tangan:** klik mouse dan keyboard sungguhan, layar penuh dan ultra lebar di monitor, F11/Alt+Enter, bunyi di perangkat audio nyata. Semua baru diuji lewat kode dan input tiruan.

### Langkah berikutnya (urut)

1. ~~Pasang peralatan di PC yang dipakai~~ **selesai di PC rumah, 25 Desember 2026.**
2. ~~`git pull`~~ **selesai.**
3. ~~Gabungkan cabang WIP (peradaban, tempur, tampilan)~~ **selesai**; konflik hanya berkas `.meta`, dan dua kelas tiruan `MarkasTiruan` di uji disesuaikan dengan anggota baru `IMarkas`.
4. ~~Selesaikan yang belum di tiap cabang WIP~~ **selesai** (cabang `unity-selesai-*` dan `unity-uji-*` sudah digabung).
5. ~~Sambungkan HUD ke tampilan~~ **selesai:** `ModulTampilan.Pasang` memanggil `Hud.Pasang`, nuklir memanggil `Hud.KilatPutih`.
6. ~~Uji penuh EditMode + PlayMode~~ **selesai (40/40 dan 216/217)**. **Belum:** mainkan satu pertempuran dari awal sampai menang atau kalah dengan tangan (adegan `Kampanye.unity` lalu `Utama.unity`); semua uji sejauh ini lewat kode dan input tiruan.
7. Tangkapan layar 1600x900 sudah ada (`docs/grafis/unity-tampilan-*.png`). **Belum:** 3440x1440 dan 1000x640, dan penilaian pemilik; perbaiki sesuai penilaian itu.
8. Setelah paritas dengan Godot tercapai (kode sudah; tinggal dicoba dan dinilai pemilik): pindahkan Godot ke `godot-prototipe/`, perbaiki cacat model prajurit, buat model karakter lain dengan `docs/METODE-MODEL-KARAKTER.md` (butuh lembar acuan tiga tampak dari pemilik), perbaiki medan dan pencahayaan, putuskan Git LFS.

### Pelajaran proses dari pengerjaan paralel (untuk kali berikut)

- Jalankan agent paralel hanya setelah kontrak (kelas dasar, antarmuka antarmodul, aturan) tertulis dan sudah di `main`. Itu yang membuat 7 cabang digabung dengan konflik hanya berkas `.meta`.
- Agent fondasi bekerja 40+ menit tanpa satu pun commit sampai diingatkan; ingatkan "commit dan push per potongan" di tiap tugas.
- Worktree punya `Library/` sendiri (impor pertama beberapa menit) dan jalurnya panjang (batas 260 karakter): 4 error impor shader tidak berbahaya; satu agent membuat drive pendek `T:` dengan `subst` (sudah saya hapus). Gunakan worktree di jalur pendek bila bisa.
- Tujuh Editor sekaligus membuat PC kantor sangat sibuk; agent diwajibkan menutup Editor saat tidak dipakai, tetapi masih ada yang tertinggal terbuka, sehingga perlu `unity editors running` lalu `unity close <jalur>`.
- Cabang WIP dari agent yang dihentikan: simpan dengan commit berlabel WIP ke `origin/unity-<nama>` (sudah dilakukan).

## Status M0 (24 Desember 2026, PC kantor): pemasangan dan proyek kosong

**Selesai:** Unity sudah terpasang dan proyek kosong dibuat. Pemilik tidak perlu memasang apa pun di PC ini.

- **Unity Hub 4.0.4** (winget, MSIX per pengguna, tanpa UAC) dan **Unity CLI 1.4.0** (`%LOCALAPPDATA%\Unity\bin\unity.exe`, dipasang lewat `irm https://unity.com/install.ps1`; skrip diperiksa dulu).
- **Unity Editor 6000.7.1f1 (LTS)** di `C:\Users\pc2\Unity\Editors\6000.7.1f1` (lokasi bawaan di Program Files butuh admin, jadi `unity install-path --set` diubah ke folder pengguna).
- **Login dan lisensi:** akun Unity pemilik sudah masuk di CLI; lisensi **Personal** aktif; syarat Editor diterima atas persetujuan pemilik.
- **Proyek:** `unity/AsSiyadah/` (template URP 3D, dibuat dengan `--bare --no-cloud`: tanpa paket Cinemachine/identitas bawaan, tanpa tautan cloud Unity, tanpa repo git baru). Paket `com.unity.pipeline` ditambahkan supaya Editor bisa dikendalikan dari perintah. Dibuka sekali: terimpor, konsol 0 error dan 0 peringatan.
- `.gitignore` Unity ada di `unity/AsSiyadah/.gitignore` (`Library/`, `Logs/`, `UserSettings/`, `*.csproj`, dan lain-lain; berkas `.meta` ikut di-commit). Folder `.github/skills/` yang dicopy Unity CLI ke proyek diabaikan (bukan bagian game).
- Git LFS belum diaktifkan (kuota LFS GitHub gratis hanya 1 GB); putuskan sebelum aset besar masuk.

**Cara kerja dengan proyek (dari terminal):**
```
unity open unity/AsSiyadah --batchmode --until-ready      # buka Editor tanpa jendela
unity command console status                              # cek error konsol (jalankan di folder proyek)
unity close .                                             # tutup Editor
unity editors --installed / unity license status / unity auth status
```
Panduan lengkap perintah ada di skill `unity-cli` (terpasang di `C:\Users\pc2\.claude\skills\unity-cli`).

**Pelajaran pemasangan di Windows (akun administrator):**
- Pemasang Editor (NSIS) meminta UAC walau diberi `--no-elevate`. Solusi yang bekerja tanpa mengklik UAC: jalankan dengan hak pengguna biasa lewat `__COMPAT_LAYER=RunAsInvoker` dan `UNITY_NO_ELEVATE=1` (dan `unity install ... --resume` memakai unduhan yang sudah ada).
- Di akhir, pemasang menampilkan kotak dialog "Would you like to view the list now?" (daftar dependensi yang butuh admin; hanya aturan firewall untuk Profiler, tidak penting). Dalam mode senyap pun dialog itu menahan proses; jawab "No" lewat pesan `BM_CLICK` ke tombolnya, atau klik manual.
- `--set-default` tidak bisa digabung dengan `--resume`; jadikan default sesudahnya dengan `unity editors default 6000.7.1f1`.
- Skill bantuan (37 buah) ditambahkan Unity CLI ke `~/.claude/skills` dan VS Code Copilot; CLI mengirim data penggunaan secara bawaan.

## Yang harus dikerjakan pemilik

Tidak ada untuk sekarang di PC kantor. Di **PC rumah**, bila mau bekerja di sana: pasang Unity Hub dan Editor 6000.7.1f1 yang sama, masuk dengan akun Unity, aktifkan Personal, lalu `git pull` (proyek ikut). Bisa juga lewat Unity CLI seperti di atas.

## Keputusan yang masih terbuka (dijawab oleh potongan vertikal)

- **Pipeline render: URP atau HDRP.** URP lebih ringan dan lebih mudah mengatur banyak unit; HDRP punya batas grafis lebih tinggi (bayangan, kabut volumetrik, cahaya) tetapi lebih berat dan lebih rumit. Usul: mulai **URP**; bila potongan vertikal tidak mencapai kesan yang diinginkan, uji HDRP **sebelum** porting gameplay (memindah pipeline belakangan mahal karena material).
- **Cara animasi banyak unit:** Animator biasa dengan LOD dulu; bila FPS kurang, Animation Instancing atau tekstur animasi vertex, atau Entities Graphics (DOTS).
- **Navigasi dan penghindaran antar unit:** NavMesh bawaan (paket AI Navigation) dulu; untuk ratusan unit mungkin perlu penghindaran sendiri atau flow field.

## Letak proyek dan berkas

- Proyek Unity: `unity/AsSiyadah/` (folder baru di repo yang sama). Godot tetap di akar repo sampai Unity mengejar, lalu dipindah ke `godot-prototipe/`.
- `.gitignore` Unity: `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.sln`. **Berkas `.meta` wajib di-commit.**
- **Git LFS** untuk berkas besar (`*.fbx`, `*.png`, `*.glb`, `*.wav`, `*.psd`); LFS tersedia di PC kantor (`git-lfs 3.4`). Atur `.gitattributes` sebelum aset masuk.
- Aset sumber (skrip Blender, lembar acuan) tetap di `seni/` dan `docs/grafis/`.

## Pemetaan Godot ke Unity

| Godot (sekarang) | Unity (target) |
|---|---|
| `Data.gd` (angka unit/bangunan) | ScriptableObject per jenis, atau JSON; angka sama persis |
| `Entitas`/`Unit`/`Bangunan` (Node3D) | MonoBehaviour pada GameObject (atau entitas DOTS bila perlu) |
| `Dunia` (daftar entitas, tim, sumber) | Pengelola permainan (singleton) |
| `Modul` (ekonomi, markas, tempur, lawan, peradaban, tampilan, suara, hud) | Sistem terpisah (komponen/layanan) dengan antarmuka yang sama; urutan porting di bawah |
| Navmesh sendiri + `perintah_jalan` | NavMesh (AI Navigation) + NavMeshAgent atau penghindaran sendiri |
| `KameraRts` | Kamera RTS sendiri (geser, putar, zoom) atau Cinemachine |
| `pilihan.gd` (seret pilih, klik kanan) | Skrip seleksi sendiri (rect select, raycast) |
| `hud.gd` (HUD kode) | UI Toolkit atau uGUI, dibangun lewat kode atau UXML |
| `tampilan.gd` + `model_*.gd` (model dari kode, efek) | Prefab dari model Blender + Animator; efek dengan Particle System/VFX Graph |
| `sintesis.gd` + `suara.gd` (suara dari kode) | Sintesis lewat `AudioClip.Create`/`OnAudioFilterRead`, atau berkas audio |
| Warna tim lewat *surface override* | `MaterialPropertyBlock` pada material `WARNA_TIM` (ramah SRP Batcher/instancing) |
| `uji/*.gd` (tujuh uji headless) | Unity Test Framework (EditMode dan PlayMode), dijalankan `-batchmode` |

## Urutan porting

- **M0 — Persiapan: SELESAI** (lihat "Status M0").
- **M1 — Potongan vertikal** (penentu keputusan):
  medan dan kamera RTS; prajurit dari lembar acuan (FBX), Animator Diam/Jalan/Serang/Mati, warna tim; pilih, perintah jalan; **uji beban 100–200 unit beranimasi (FPS di RTX 3050 dan 3060)**; pencahayaan awal; bandingkan tangkapan layar dengan AoE 4 (pemilik menilai).
  **Gerbang keputusan:** lanjut porting, atau ganti pipeline (HDRP) / cara animasi massal.
- **M2 — Ekonomi:** bahan, warga mengumpulkan dan menyetor (port `ekonomi.gd`).
- **M3 — Markas dan tembok:** membangun, melatih unit, antrean (port `markas.gd`).
- **M4 — Tempur dan lawan:** serang, menara, peluru, AI lawan (port `tempur.gd`, `lawan.gd`).
- **M5 — Peradaban:** zaman, landmark, riset, ciri khas, nuklir, peta kampanye (port `peradaban.gd`).
- **M6 — HUD, minimap, suara, musik, layar penuh dan ultra lebar** (port `hud.gd`, `suara.gd`, `sintesis.gd`).
- Tiap tahap: uji Unity Test Framework yang menyamai uji Godot yang sudah ada, lalu tangkapan layar dan penilaian pemilik.
- Setelah M1 lolos, karakter dan bangunan lain dikerjakan dengan metode `docs/METODE-MODEL-KARAKTER.md` (butuh lembar acuan dari pemilik).

## Ekspor aset ke Unity

- Skrip Blender prajurit sekarang punya opsi `--fbx <jalur>`: `blender -b --factory-startup -P seni/blender/prajurit.py -- --fbx unity/AsSiyadah/Assets/Models/prajurit.fbx`. Sudah diuji menghasilkan berkas (±4,5 MB, tekstur tertanam). **Belum diuji di Unity**: arah hadap (target menghadap +Z Unity), skala (1 satuan = 1 m), nama klip animasi (`Diam-loop`, `Jalan-loop`, `Serang`, `Mati`; di Unity berulang diatur di setelan impor klip, bukan lewat akhiran nama), dan material `WARNA_TIM` yang harus dipisah supaya bisa diwarnai per tim. Semua itu diperiksa di M1.
- Rangka dibuat generik (bukan Humanoid); animasi dipakai langsung. Bila nanti perlu berbagi animasi antar karakter, pertimbangkan rig Humanoid.
- Berkas `.glb` dari Godot tidak dipakai lagi di Unity (pakai FBX).

## Yang dibawa dari Godot

- Angka dan aturan permainan (`data.gd`, tabel biaya, zaman, landmark, riset), alur tahap 2–10, dan semua keputusan desain yang tertulis di `README.md`, `docs/arsitektur.md`, dan `docs/status/`.
- Pelajaran: aturan permainan dipisah dari tampilan (modul `tampilan`, `hud`, `suara` murni visual). Pertahankan pemisahan itu di Unity supaya logika bisa diuji tanpa grafis.

## Risiko

- Menulis ulang ±7.000 baris kode, termasuk penghindaran antar unit yang perilakunya halus; uji `uji_tahap1` mengingatkan bahwa hasilnya tidak selalu sama.
- Batas grafis Unity bawaan lebih rendah daripada Unreal; kesan AoE 4 tetap bergantung pada aset dan penyetelan.
- Kebijakan harga Unity bisa berubah; pantau syarat lisensi sebelum menjual.
- Cacat model prajurit yang diketahui (lihat `docs/RENCANA-GRAFIS.md`) ikut terbawa sampai diperbaiki.
