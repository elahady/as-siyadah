# Rencana pindah ke Unity

Diputuskan pemilik pada 24 Desember 2026: game As-Siyadah dibangun di **Unity**, bukan Godot dan bukan Unreal. Godot (±7.000 baris GDScript, tahap 0–10) tetap di repo sebagai **prototipe acuan**; tidak dihapus.

## Alasan keputusan (jangan diulang tanpa data baru)

- **Tujuan:** grafis setara AoE 4 (pemilik mengakui ini soal aset, bukan mesin; AoE 4 sendiri memakai mesin buatan sendiri, Essence Engine, bukan mesin komersial).
- **Biaya:** Unity tanpa royalti. Gratis (Personal) selama pendapatan atau dana 12 bulan terakhir di bawah US$200 ribu; di atas itu Pro ±US$2.300 per tahun per kursi. Unreal: royalti 5% atas pendapatan seumur hidup di atas US$1 juta, yang mengganggu pemilik. Game mungkin dijual kelak; sementara ini untuk pemilik sendiri.
- **Kerja dengan agent:** C# dan adegan/prefab berbentuk teks, jadi agent bisa menulis dan menguji sendiri; Unreal banyak yang biner.
- **Perangkat keras:** RTX 3050 (6 GB, PC kantor) dan RTX 3060 (PC rumah); Unity lebih ringan daripada Unreal.
- **Banyak unit:** Unity punya jalur unit massal (Entities Graphics) bila perlu.
- Kelemahan yang diterima: batas atas grafis bawaan lebih rendah daripada Unreal (tanpa Lumen/Nanite); reputasi kebijakan harga Unity (biaya per instalasi dibatalkan Oktober 2024); butuh akun dan aktivasi lisensi di Unity Hub.

## Status M0 (24 Desember 2026, PC kantor)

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
