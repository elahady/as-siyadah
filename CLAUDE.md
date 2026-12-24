# Catatan kerja As-Siyadah

Baca [README.md](README.md) dulu: kesepakatan game dan tahapannya ada di sana.

## Cara kerja yang diminta pemilik

- Balas dalam bahasa Indonesia.
- Diskusikan dulu, jangan langsung membuat sebelum diminta.
- Tiap ada perubahan di repo ini, langsung commit dan push tanpa menunggu.
- Game harus orisinal. Age of Empires IV hanya acuan pola permainan.

## Posisi terakhir (24 Desember 2026)

Tahap 0 selesai, tahap 1 sudah dibuat dan lulus uji otomatis. **Menunggu pemilik mencobanya** (rasa gerak unit dan kamera) sebelum lanjut ke tahap 2 (ekonomi).

PC kantor: RTX 3050, i5-12400F, RAM 48 GB, Windows 10 64-bit, Godot 4.8 (winget). Di rumah RTX 3060.

## Usulan yang belum disetujui

- Empat zaman, dua pilihan *landmark* tiap naik zaman.
- Utsmaniyah unggul di meriam, Bizantium di tembok dan pertahanan.

Keduanya baru dibutuhkan mulai tahap 6.

## Hal teknis

- Dunia dibangun dari kode (`skrip/utama.gd`); skenario hanya satu node.
- Navmesh dipanggang saat jalan di `skrip/peta.gd` dari daftar `rintangan` (tanpa fisika). Bangunan nanti perlu memanggang ulang.
- Unit diam mengalah kepada unit yang berjalan, lalu kembali bila terdorong jauh.
- Sesudah mengubah gerak, jalankan `uji/uji_tahap1.gd` beberapa kali: *avoidance* tidak selalu sama hasilnya.
- Sumber gambar: bentuk sederhana dulu. Model 3D *low-poly* menyusul, sumbernya belum diputuskan.
- Hasil jadi (`.exe`) nanti dibagikan lewat GitHub *Releases*.
