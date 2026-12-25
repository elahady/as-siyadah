# Aturan kerja agen paralel (Unity As-Siyadah)

Berlaku untuk setiap agen paket (medan Jatim, UI futuristik). Dibuat 25 Desember 2026.

## Bahasa dan gaya
Balas, komentar, dan pesan commit dalam bahasa Indonesia. Nama Indonesia, komentar ringkas. Satu `MonoBehaviour` per berkas. API publik tidak boleh mengandung kata "zaman" (ada uji pemindai).

## Git
- Worktree jalur pendek: `git worktree add C:/w/<nama> -b <cabang> origin/main`. Kerja HANYA di worktree itu; jangan sentuh `C:\w\*` lain atau folder utama `C:\Project\as-siyadah`; jangan pernah `rm -rf`/hapus massal.
- Commit dan push ke cabang sendiri tiap kemajuan nyata (`git push -u origin <cabang>`). Pesan commit diakhiri `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- JANGAN gabung atau push ke `main` (tugas koordinator).
- `.meta` Unity wajib di-commit untuk berkas/folder baru. JANGAN ubah `ProjectSettings/` atau `Packages/manifest.json`. Jangan commit perubahan `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset` (diubah Unity sendiri) dan jangan commit `.meta` liar di `Assets/Models/*`. `Assets/Scenes/`: hanya paket A yang menambah `Jatim.unity`.

## Menjalankan uji (mesin ini menjalankan banyak Unity sekaligus)
- PowerShell, segarkan PATH dulu: `$env:Path = [Environment]::GetEnvironmentVariable('Path','User') + ';' + [Environment]::GetEnvironmentVariable('Path','Machine')`.
- `unity test C:/w/<nama>/unity/AsSiyadah --mode EditMode --output C:/w/_hasil/<nama>-edit.xml --timeout 1800`; PlayMode: `--mode PlayMode --filter <NamaKelas> ... --output C:/w/_hasil/<nama>-play.xml --timeout 3000`. Jalur `--output` gaya `C:/...`. Impor pertama beberapa menit. Baca XML dengan PowerShell `[xml]`.
- Saat bekerja pakai `--filter` (uji bertarget). Jalankan PlayMode PENUH hanya di akhir (sekali, ulang bila perlu). Satu `unity test` pada satu waktu untuk worktree-mu. `unity test` menolak proyek yang dibuka Editor.
- Hentikan hanya proses Unity yang kamu mulai (menurut PID); jangan menutup Editor/proses lain.
- JANGAN menjalankan `.exe` game dengan `-screen-width`/`-screen-height` (mencemari registri pemilik). Jangan ubah pengaturan Windows.

## Jebakan teknis yang sudah diketahui
- Enter Play Mode Options mematikan domain reload: state statis bertahan antar-Play/uji; reset di `Sesi.Setel()` dan di uji.
- Uji yang memuat adegan wajib membersihkan akar adegan di `finally` (tanpa `yield return` di `finally`); uji yang mengandaikan "tanpa modul X" harus menyaring modul.
- `UjiTahap1.DuaPuluhUnitBerjalanMenghindariRintangan` tidak stabil: jalankan sendirian bila gagal sebelum menyimpulkan.
- `Graphic` buatan sendiri di Unity 6000.7 tidak otomatis dapat `CanvasRenderer`: tambahkan di `Awake`. Skrip Editor-only di assembly runtime wajib `#if UNITY_EDITOR`. `Shader.Find` perlu shader di Always Included.
- Bug Godot `Lawan.Membangun`/`TugasBangunUntuk` sengaja dipertahankan; jangan diperbaiki.
- Pelanggan `Dunia.EntitasHilang` baru wajib memeriksa `e.Dilepas` (tanpa efek kematian, bukan korban).

## Laporan akhir
Singkat dan jujur: cabang + hash commit terakhir, hasil EditMode/PlayMode (lulus/gagal/dilewati), penyimpangan dari rencana (tandai "MENYIMPANG"), risiko untuk paket lain. Jangan menjalankan agen lain. Jangan menandai selesai bila ada uji gagal yang kamu sebabkan. Tulis dokumen status di `docs/status-unity/<paket>.md`.
