# Panduan memasang peralatan di PC baru (Windows)

Untuk melanjutkan pekerjaan As-Siyadah di PC yang belum punya **Blender** dan **Unity** (mis. PC rumah). Semua langkah di bawah sudah dijalankan dan terbukti di PC kantor pada 24 Desember 2026, kecuali yang diberi tanda **(belum dicoba)**. Kerjakan berurutan; tiap bagian ada pemeriksaan hasilnya.

## Ringkasan: apa yang dipasang dan berapa besar

| Alat | Versi yang dipakai | Untuk apa | Unduhan / terpasang |
|---|---|---|---|
| Git | terbaru | mengambil repo | kecil |
| Python 3 + Pillow + numpy | 3.11 atau lebih baru | menyiapkan gambar acuan (`siapkan_acuan.py`) | kecil |
| **Blender** | **4.5.18 LTS (portabel)** | membuat model karakter dari lembar acuan | ±400 MB / ±1,2 GB |
| **Unity Hub + Unity CLI** | Hub 4.x, CLI 1.4+ | memasang dan mengendalikan Unity | kecil |
| **Unity Editor** | **6000.7.1f1 (LTS)** | game | ±3,9 GB / ±9 GB |
| Godot (opsional) | 4.8 | hanya untuk melihat prototipe lama | ±200 MB |

Ruang disk bebas yang disarankan: **60 GB** (proyek Unity membuat folder `Library/` ±1–2 GB yang tidak masuk git). GPU: RTX 3060 atau setara cukup (uji beban di RTX 3050 6 GB sudah lancar). Windows 10 22H2 atau Windows 11, 64-bit.

> **Penting: jalur pendek.** Windows membatasi jalur berkas 260 karakter dan Unity memakai jalur yang panjang. Letakkan repo di jalur **pendek**, misalnya `C:\Proyek\as-siyadah`, bukan di dalam folder `Documents\...\...`. Di PC kantor, jalur worktree yang panjang menyebabkan 4 error impor shader yang tidak berbahaya, dan agent sempat membuat drive pendek `T:` untuk menyiasatinya.

## 1. Git dan repo

```powershell
winget install --id Git.Git -e
```
Buka terminal baru, lalu:
```powershell
mkdir C:\Proyek ; cd C:\Proyek
git clone https://github.com/elahady/as-siyadah.git   # repo privat: masuk dengan akun GitHub pemilik
cd as-siyadah
git log -1 --oneline
```
Pemeriksaan: `git log` menampilkan commit terbaru `main`. (Nama repo di GitHub: `elahady/as-siyadah`.)

Opsional (disarankan): `git config --global core.longpaths true`.

## 2. Python dengan Pillow dan numpy

```powershell
winget install --id Python.Python.3.11 -e
```
Terminal baru, lalu `pip install pillow numpy`. Pemeriksaan: `python -c "import PIL, numpy; print('ok')"`.

## 3. Blender 4.5.18 LTS portabel (tanpa izin administrator)

Versi 4.5 LTS dipakai karena skrip di `seni/blender/` ditulis dan diuji untuk versi itu (versi 5.x belum diuji).

```powershell
$d = "$env:USERPROFILE\tools"; New-Item -ItemType Directory -Force $d | Out-Null
$zip = "$d\blender-4.5.18.zip"
Invoke-WebRequest "https://download.blender.org/release/Blender4.5/blender-4.5.18-windows-x64.zip" -OutFile $zip
(Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
# HARUS persis: a30713554b8fe83e92114d7792a75cbc5204333b6edd886852c82195572a6c34
```
Bila angkanya berbeda, **hentikan** dan unduh ulang (jangan dipakai). Jika cocok:
```powershell
Expand-Archive $zip -DestinationPath "$d\blender-ext" -Force
Move-Item (Get-ChildItem "$d\blender-ext" -Directory | Select-Object -First 1).FullName "$d\blender"
Remove-Item "$d\blender-ext","$zip" -Recurse -Force
& "$d\blender\blender.exe" -b --factory-startup --python-expr "import bpy,numpy; print('BPY_OK', bpy.app.version_string)"
```
Pemeriksaan: tercetak `BPY_OK 4.5.18 LTS`. Blender dipakai selalu tanpa jendela (`-b`); Anda tidak perlu membukanya.

## 4. Unity Hub dan Unity CLI (tanpa administrator)

```powershell
winget install --id Unity.UnityHub -e --silent
```
Hub berbentuk MSIX per pengguna sehingga **tidak** meminta UAC. Perintah pemasangan Editor di Hub versi baru dipindah ke **Unity CLI**; pasang dengan skrip resmi Unity. Anjuran: unduh dan baca dulu sebelum menjalankan (skripnya hanya mengunduh dari CDN resmi Unity, memverifikasi SHA-256, memasang ke `%LOCALAPPDATA%\Unity\bin`, dan menambah PATH pengguna):

```powershell
$f = "$env:TEMP\install-unity-cli.ps1"
Invoke-WebRequest https://unity.com/install.ps1 -OutFile $f
notepad $f                      # baca dulu
powershell -NoProfile -ExecutionPolicy Bypass -File $f
```
Buka **terminal baru** supaya `unity` dikenali. Pemeriksaan: `unity --version` (1.4.0 atau lebih baru). Bila `unity` belum dikenali, pakai jalur penuh `$env:LOCALAPPDATA\Unity\bin\unity.exe`.

Catatan: pemasang CLI juga menambah ±37 panduan (skill) Unity ke Claude Code dan VS Code (GitHub Copilot), dan CLI mengirim data penggunaan secara bawaan (cara mematikan: <https://docs.unity.com/en-us/unity-cli/data-collection-privacy-controls>).

## 5. Masuk akun Unity dan aktifkan lisensi Personal

Anda perlu akun Unity (gratis; daftar di <https://unity.com> bila belum punya).

```powershell
unity auth login
```
CLI mencetak alamat masuk lalu membuka browser. Selesaikan masuk di browser (bisa juga membuka alamat itu di HP). Pemeriksaan: `unity auth status` menampilkan akun Anda.

Lisensi **Personal** gratis selama pendapatan atau dana Anda di bawah US$200 ribu per tahun (lihat <https://unity.com/products>). Mengaktifkannya berarti **menerima syarat lisensi Unity**; baca dulu: <https://unity.com/legal/editor-terms-of-service/software>. Bila setuju:
```powershell
unity license activate --personal --accept-eula
unity license status          # harus menampilkan Unity Personal
```

## 6. Unity Editor 6000.7.1f1

Pasang ke folder milik pengguna supaya tidak butuh administrator untuk lokasinya:
```powershell
New-Item -ItemType Directory -Force "$env:USERPROFILE\Unity\Editors" | Out-Null
unity install-path --set "$env:USERPROFILE\Unity\Editors"
unity install 6000.7.1f1 --no-elevate --yes --accept-eula
```
Unduhan ±3,9 GB lalu tahap pemasangan beberapa menit. Hal yang terjadi di PC kantor, yang mungkin juga terjadi di PC Anda:

- **Jendela UAC** ("Do you want to allow this app to make changes…"): karena akun Windows Anda administrator dan Anda ada di depan PC, **klik Yes**. (Di PC kantor, saat tidak ada orang, pemasang dijalankan dengan hak pengguna biasa lewat `$env:__COMPAT_LAYER="RunAsInvoker"` sebelum perintah `unity install`; itu juga bekerja, tetapi tidak perlu bila Anda bisa mengklik UAC.)
- **Kotak dialog "Would you like to view the list now?"** di akhir pemasang (daftar dependensi yang butuh administrator, hanya aturan firewall untuk Profiler): pilih **No**. Dialog ini menahan proses tanpa batas sampai dijawab, bahkan dalam mode senyap.
- Bila unduhan terputus: ulangi dengan `unity install 6000.7.1f1 --resume --no-elevate --yes --accept-eula` (jangan digabung dengan `--set-default`).

Lalu:
```powershell
unity editors default 6000.7.1f1
unity terms accept 6000.7.1f1 --architecture x86_64 --yes     # setelah membaca syarat Editor (tautan di bagian 5)
unity editors --installed
unity editors verify 6000.7.1f1
```
Pemeriksaan: daftar memuat `6000.7.1f1`, dan `verify` menampilkan `editor ok`.

**Alternatif lewat tampilan (Unity Hub):** buka Unity Hub, masuk akun, aktifkan lisensi Personal, lalu *Installs → Install Editor → Archive* dan pilih 6000.7.1f1. Versi yang dipakai harus **persis 6000.7.1f1** supaya proyek tidak diminta mengupgrade.

## 7. Membuka proyek pertama kali

```powershell
cd C:\Proyek\as-siyadah\unity\AsSiyadah
unity open . --batchmode --until-ready --timeout 900
unity command console status
```
Impor pertama memakan beberapa menit (membuat `Library/`). Pemeriksaan: `console status` menampilkan `compilationFailed: false` dan `consoleErrors: 0`. Tutup dengan `unity close .`. (Atau tambahkan folder itu lewat Unity Hub → *Add → Add project from disk* dan buka dengan jendela biasa.)

Menjalankan uji: `unity test . --mode EditMode --output C:\Proyek\edit.xml` dan `unity test . --mode PlayMode --output C:\Proyek\play.xml` (tutup Editor dulu; keluaran bisa dibaca sebagai XML NUnit).

## 8. (Opsional) Godot untuk prototipe lama

```powershell
winget install --id GodotEngine.GodotEngine -e
```
Prototipe Godot ada di akar repo (`project.godot`); jalankan dengan `mainkan.bat`. Tidak dibutuhkan untuk Unity.

## 9. Mulai sesi Claude Code di PC itu

Buka folder `C:\Proyek\as-siyadah` di Claude Code, lalu katakan kira-kira: *"Baca `CLAUDE.md` dan `docs/PINDAH-UNITY.md` bagian 'Status 24 Desember malam dan cara melanjutkan', lalu lanjutkan."* Semua keadaan terakhir, cabang yang belum digabung, dan langkah berikutnya tertulis di sana.

## Daftar periksa akhir (semua harus benar)

- [ ] `git log -1` memperlihatkan commit terbaru `main`.
- [ ] `python -c "import PIL, numpy"` berhasil.
- [ ] Blender mencetak `BPY_OK 4.5.18 LTS`.
- [ ] `unity auth status` menampilkan akun Anda; `unity license status` menampilkan Unity Personal.
- [ ] `unity editors --installed` memuat 6000.7.1f1 dan `unity editors verify 6000.7.1f1` berstatus `editor ok`.
- [ ] Proyek terbuka tanpa jendela: `ready`, 0 error, `compilationFailed: false`.

## Jebakan yang sudah ditemui (ringkas)

| Gejala | Penyebab | Solusi |
|---|---|---|
| `unity install` gagal "needs administrator rights" | lokasi bawaan di Program Files | `unity install-path --set <folder milik pengguna>` |
| `ELEVATION_CANCELLED` di akhir pemasangan | pemasang meminta UAC dan tidak dijawab | klik Yes; atau `__COMPAT_LAYER=RunAsInvoker` |
| Pemasangan "macet" di tahap Installing | kotak dialog "view the list now?" menunggu jawaban | klik **No** |
| `--set-default` ditolak bersama `--resume` | kombinasi opsi tak boleh | atur default sesudahnya dengan `unity editors default` |
| 4 error `.urtshader` di konsol | jalur proyek lebih dari 260 karakter | letakkan repo di jalur pendek |
| `unity: command not found` | PATH belum diperbarui | buka terminal baru, atau pakai jalur penuh |
| `unity test` tidak menulis hasil | jalur keluaran gaya Git Bash (`/tmp/...`) | pakai jalur Windows (`C:/...`) |
