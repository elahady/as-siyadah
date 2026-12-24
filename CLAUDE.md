# Catatan kerja As-Siyadah

Baca [README.md](README.md) dulu: kesepakatan game dan tahapannya ada di sana.

## Cara kerja yang diminta pemilik

- Balas dalam bahasa Indonesia.
- Diskusikan dulu, jangan langsung membuat sebelum diminta.
- Tiap ada perubahan di repo ini, langsung commit dan push tanpa menunggu.
- Game harus orisinal. Age of Empires IV hanya acuan pola permainan.

## Posisi terakhir (24 Desember 2026)

Tahap 0 dan 1 selesai. Pemilik sudah mencoba: gerak unit dan kamera dinilai enak. Berikutnya tahap 2 (ekonomi), **didiskusikan dulu** sebelum dibuat.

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
