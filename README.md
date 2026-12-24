# As-Siyadah (السيادة)

Game strategi waktu nyata (RTS) orisinal: pilih peradaban dan tokoh pemimpin, bangun kekuatan, lalu kuasai peta.

Polanya terinspirasi dari Age of Empires IV. Nama, gambar, bangunan, peta, suara, dan musiknya buatan sendiri atau dari aset berlisensi bebas. Aset milik game lain tidak dipakai.

## Kesepakatan

| Hal | Keputusan |
|---|---|
| Nama | As-Siyadah. Hanya judulnya berbahasa Arab |
| Bahasa dalam game | Indonesia |
| Mesin game | Godot |
| Platform | Windows |
| Grafis | 3D *low-poly* |
| Lawan | Komputer |
| Cara menang | Semua pasukan dan bangunan musuh hancur tak bersisa |

### Pola permainan

- Kumpulkan bahan, bangun markas, latih pasukan, serang musuh.
- Naik zaman dengan membangun bangunan bersejarah (*landmark*).
- Pasukan bisa berdiri di atas tembok.
- Tiap peradaban punya cara main yang berbeda.

### Peradaban

| Peradaban | Tokoh |
|---|---|
| Utsmaniyah | Muhammad Al-Fatih |
| Bizantium | Konstantinus XI |
| Majapahit | Gajah Mada |
| Mongol | Jenghis Khan |
| Jepang | Oda Nobunaga |
| China | Kaisar Taizong |

Versi pertama hanya **Utsmaniyah lawan Bizantium**. Empat lainnya menyusul setelah dasarnya enak dimainkan.

### Komputer yang dipakai

| Tempat | Kartu grafis |
|---|---|
| Kantor (patokan performa) | NVIDIA RTX 3050 |
| Rumah | NVIDIA RTX 3060 |

## Tahapan

Tiap tahap harus bisa dicoba sebelum lanjut ke tahap berikutnya. Gambarnya memakai bentuk sederhana dulu.

- [x] **0. Persiapan:** pasang Godot, buat kerangka proyek.
- [ ] **1. Peta dan gerak:** kamera, pilih unit, unit berjalan menghindari rintangan. *Sudah dibuat, menunggu dicoba pemilik.*
- [ ] **2. Ekonomi:** warga mengumpulkan pangan, kayu, emas, dan batu.
- [ ] **3. Markas:** balai kota, rumah, barak; latih warga dan prajurit.
- [ ] **4. Pertempuran:** menyerang, darah, mati, bangunan bisa dihancurkan.
- [ ] **5. Lawan komputer:** musuh membangun dan menyerang, ada menang dan kalah. Di sini game sudah bisa dimainkan utuh.
- [ ] **6. Zaman dan *landmark*.**
- [ ] **7. Tembok dan pengepungan:** pasukan di atas tembok, alat kepung.
- [ ] **8. Ciri khas Utsmaniyah dan Bizantium:** tokoh, unit khas, cara main.
- [ ] **9. Mempercantik:** model 3D, animasi, suara, musik.
- [ ] **10. Empat peradaban lainnya.**

## Cara mencoba

Butuh Godot 4.8 (`winget install GodotEngine.GodotEngine`), lalu klik dua kali [mainkan.bat](mainkan.bat).

| Aksi | Tombol |
|---|---|
| Pilih unit | Klik, atau seret kotak. Shift untuk menambah |
| Jalan | Klik kanan |
| Batal pilih | Esc |
| Geser kamera | WASD, tombol panah, atau tempel kursor ke tepi layar |
| Putar kamera | Q / E |
| Zoom | Roda mouse |

## Isi repo

| Folder | Isi |
|---|---|
| `skenario/` | Adegan Godot |
| `skrip/` | Kode game (GDScript) |
| `uji/` | `uji_tahap1.gd` uji otomatis gerak, `tangkap.gd` uji klik dan tangkapan layar |

Uji otomatis: `godot --headless --path . --fixed-fps 60 --script res://uji/uji_tahap1.gd`

## Cara main di komputer lain

- Sedang dikembangkan: `git pull`, lalu buka proyeknya dengan Godot.
- Sudah enak dimainkan: unduh `.exe` dari halaman *Releases* di GitHub.

Progres permainan (*save*) tersimpan di masing-masing komputer.

## Belum diputuskan

- Jumlah zaman dan daftar *landmark* tiap peradaban.
- Ciri khas Utsmaniyah dan Bizantium.
- Sumber model 3D.
