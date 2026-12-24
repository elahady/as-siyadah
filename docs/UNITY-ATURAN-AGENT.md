# Aturan bersama agent: memindahkan Godot ke Unity

Dibaca oleh SEMUA agent yang memindahkan game As-Siyadah dari Godot ke Unity secara paralel. Rencana besar: `docs/PINDAH-UNITY.md`. Keputusan pemilik (24 Desember 2026): pindahkan SEMUA yang ada di Godot ke Unity sekarang, paralel.

## Sumber kebenaran

- **Perilaku dan angka = kode Godot di repo ini** (`skrip/`, `skrip/inti/`, `skrip/modul/`, `uji/`) dan dokumen `README.md`, `docs/arsitektur.md`, `docs/status/*.md`, `docs/STATUS.md`. Pindahkan perilaku dan angka **persis sama** (laju, biaya, jeda, jangkauan, pengali, urutan). Jangan "memperbaiki" aturan permainan; kalau menemukan bug di Godot, catat di laporan.
- Proyek Unity: `unity/AsSiyadah/` (Unity **6000.7.1f1**, URP 3D, paket Input System sudah ada).

## Lingkungan (sudah siap; jangan memasang ulang)

- Unity CLI: `C:\Users\pc2\AppData\Local\Unity\bin\unity.exe` (pakai path penuh; di Git Bash `/c/Users/pc2/AppData/Local/Unity/bin/unity.exe`). Editor 6000.7.1f1 terpasang dan **sudah login dan berlisensi Personal**. Syarat Editor sudah diterima.
- Panduan perintah: skill `unity-cli`, referensi di `C:\Users\pc2\.claude\skills\unity-cli\references\` (baca `build-run-test.md`, `integration-advanced.md`, `common-workflows.md` sebelum memakai perintahnya).
- Mesin: Windows 10, 12 utas CPU, 48 GB RAM, RTX 3050 6 GB, dibagi dengan agent lain yang berjalan bersamaan. **Satu Editor saja per agent, dan tutup (`unity close <proyek>`) saat selesai atau saat menunggu lama.** Jangan menjalankan bangun (`build`) berat tanpa perlu.
- Pemilik **tidak ada di depan PC**. Jangan butuh izin UAC, dialog, atau akun. Bila terhalang hal seperti itu, hentikan bagian itu dan laporkan; jangan mencoba menyiasati keamanan.
- Set `UNITY_NO_ELEVATE=1` dan `__COMPAT_LAYER=RunAsInvoker` bila menjalankan perintah pemasangan (seharusnya tak perlu).

## Cara bekerja di worktree sendiri

- Kamu bekerja di worktree git terpisah (salinan repo) pada cabang sendiri. **Folder proyek Unity di worktree belum punya `Library/`**: pembukaan pertama mengimpor (±1–3 menit). Buka dengan
  `unity open unity/AsSiyadah --batchmode --until-ready --timeout 900`, lalu `unity command console status` (jalankan dari dalam folder proyek) untuk memastikan **0 error** kompilasi dan impor. Tutup dengan `unity close .`.
- Nama cabang: `unity-<nama-tugas>` (ditulis di tugasmu). **Commit dan push ke `origin <cabang>` setiap satu potongan selesai** (jangan menumpuk). **Jangan push ke `main`.** Akhiri pesan commit dengan `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- Berkas `.meta` Unity **wajib** ikut di-commit bersama berkasnya. `Library/`, `Logs/`, `UserSettings/`, `Temp/` jangan (sudah di `.gitignore`).
- **Hanya sentuh folder milikmu** (lihat tugas). Berkas bersama (`ProjectSettings/`, `Packages/manifest.json`, `Assets/Scenes/`) hanya boleh diubah oleh agent fondasi. Bila butuh paket UPM tambahan, tambahkan **satu baris** lewat `unity pipeline`/skill `unity-package-management` (jangan menyunting yang sudah ada) dan sebutkan di laporan.
- Catat kemajuan di `docs/status-unity/<nama-tugas>.md` (sudah/sedang/belum), commit bersama kodenya.

## Konvensi kode

- Bahasa: C# (Unity 6). Namespace `AsSiyadah` dan turunannya (`AsSiyadah.Inti`, `.Modul`, `.Suara`, `.Model`, `.Tampilan`). Satu rakitan (tanpa `asmdef`) kecuali fondasi memutuskan lain dan mendokumentasikannya.
- **Nama diterjemahkan dari Godot**: `snake_case` Godot menjadi `PascalCase` (metode, kelas) atau `camelCase` (bidang privat) dengan kata Indonesia yang sama (`buat_unit` → `BuatUnit`, `musuh_terdekat` → `MusuhTerdekat`, `Entitas`, `Tim`, `Dunia`, `Modul`). Tujuannya supaya pemetaan Godot ke Unity mudah ditelusuri.
- Padanan Godot → Unity: sinyal → `event Action<...>`; `meta` (mis. `siap_pada`, `kena_pada`) → kamus `Meta` pada entitas; `Node3D` → `GameObject`/`MonoBehaviour`; `_physics_process` → `FixedUpdate` (`Time.fixedDeltaTime = 1f/60f`, sama dengan Godot); `_process` → `Update`; `Timer`/`create_timer` → coroutine atau penghitung waktu; `Resource` data → kelas C# biasa atau `static readonly`.
- **Koordinat dunia permainan dipertahankan sama** (x, z dengan arti yang sama; peta dan posisi awal sama). Godot: Y atas, depan = -Z, kanan-tangan. Unity: Y atas, kiri-tangan. **Kita tidak mengubah koordinat**; cermin kiri-kanan relatif terhadap Godot tidak penting bagi permainan. Kamera berada di sisi z positif menghadap -Z, sehingga pemain di bawah layar seperti di Godot. **Model menghadap +Z dalam ruang model Unity** (arah "depan" Unity); rotasi unit mengikuti arah gerak lewat `Quaternion.LookRotation`. Agent fondasi mendokumentasikan detail ini di `docs/UNITY-ARSITEKTUR.md`.
- Input memakai paket **Input System baru** (`UnityEngine.InputSystem`), bukan `UnityEngine.Input` lama.
- Tanpa `FindObjectOfType` di jalur panas, tanpa alokasi per bingkai di `Update`/`FixedUpdate` bila bisa dihindari (akan ada ratusan unit).

## Pengujian

- Padanan uji Godot (`uji/uji_*.gd`) ditulis sebagai uji **Unity Test Framework** (EditMode atau PlayMode) di `Assets/Tests/<Area>/`. Jalankan dengan `unity test` (baca `build-run-test.md`). Laporkan hasil **apa adanya**, termasuk yang gagal atau tidak bisa dijalankan.
- Verifikasi tampilan dengan tangkapan layar sungguhan hanya bila tugasmu menyangkut tampilan, lewat perintah Editor (skill `unity-pipeline`, `playmode-verification-loop.md`). Simpan PNG di luar repo atau di `docs/grafis/` bila layak dipamerkan.

## Laporan akhir (pesan terakhir agent)

Singkat: apa yang jadi (berkas dan kelas), hasil uji apa adanya, bagian Godot yang **belum** dipindah atau berbeda perilakunya, perubahan di luar folder milikmu, paket yang ditambahkan, dan hal yang perlu diketahui agent lain (kontrak publik yang dibuat).
