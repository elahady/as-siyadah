# As-Siyadah (السيادة)

Game strategi waktu nyata (RTS) orisinal: bangun peradaban dari Lamongan, taklukkan daerah demi daerah, sampai menguasai dunia.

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
- Satu zaman saja (masa kini versi alternatif), tanpa naik level. *Landmark* adalah bangunan khas dengan bonus. Pedang tetap berguna karena gangguan elektronik. Lihat [docs/KEPUTUSAN-DESAIN.md](docs/KEPUTUSAN-DESAIN.md) (port Unity sudah satu zaman, lihat [docs/status-unity/satu-zaman.md](docs/status-unity/satu-zaman.md); prototipe Godot dibekukan dan masih empat zaman).
- Pasukan bisa berdiri di atas tembok.
- Tiap peradaban punya cara main yang berbeda.

### Cerita dan dunia

- Tokoh sentral: **Muhammad Roziq Rizal Al Ahadi** (pemilik game).
- Latar masa kini versi alternatif (fiksi ilmiah): peradaban lama tidak pernah runtuh dan memakai teknologi modern, termasuk nuklir.
- Titik awal Lamongan, lalu Jawa Timur, lalu meluas sampai seluruh dunia. Jalan ceritanya panjang.
- Peta bertahap: ditambah setiap kali wilayah baru dikerjakan.
- Tiap daerah punya peradaban sendiri yang diilhami cerita daerahnya.
- Merebut daerah berarti teknologi daerah itu ikut menjadi milik pemain.
- Pemain juga bisa meriset sendiri teknologi baru.
- Sumber daya melekat pada tiap kota: bahan pokok (pangan, kayu, emas, batu, minyak, uranium) untuk membayar, dan komoditas khas daerah yang membuka bonus saat daerahnya direbut.
- Lawan juga meriset, dan yang tersisa bersekutu ketika pemain terlalu besar.
- Kota yang sudah direbut mengirim hasilnya sebagai bekal awal pertempuran berikutnya. Di peta pertempuran, warga tetap mengumpulkan bahan seperti di Age of Empires IV.
- Utsmaniyah, Bizantium, Mongol, Jepang, China, dan lainnya muncul saat ekspansi ke dunia.

### Komputer yang dipakai

| Tempat | Kartu grafis |
|---|---|
| Kantor (patokan performa) | NVIDIA RTX 3050 |
| Rumah | NVIDIA RTX 3060 |

## Tahapan

Tiap tahap harus bisa dicoba sebelum lanjut ke tahap berikutnya. Gambarnya memakai bentuk sederhana dulu.

- [x] **0. Persiapan:** pasang Godot, buat kerangka proyek.
- [x] **1. Peta dan gerak:** kamera, pilih unit, unit berjalan menghindari rintangan.
- [ ] **2. Ekonomi:** warga mengumpulkan pangan, kayu, emas, dan batu.
- [ ] **3. Markas:** balai kota, rumah, barak; latih warga dan prajurit.
- [ ] **4. Pertempuran:** menyerang, darah, mati, bangunan bisa dihancurkan.
- [ ] **5. Lawan komputer:** musuh membangun dan menyerang, ada menang dan kalah. Di sini game sudah bisa dimainkan utuh.
- [ ] **6. Zaman dan *landmark*.**
- [ ] **7. Tembok dan pengepungan:** pasukan di atas tembok, alat kepung.
- [ ] **8. Ciri khas Lamongan dan lawan pertama:** tokoh, unit khas, cara main.
- [ ] **9. Mempercantik:** model 3D, animasi, suara, musik.
- [ ] **10. Peta kampanye:** daerah lain di Jawa Timur, lalu dunia.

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

- Daftar peradaban tiap daerah dan ciri khasnya.
- Pedang sebagai pasukan inti atau pasukan khas daerah (arti "zaman" dan *landmark* sudah diputuskan, lihat docs/KEPUTUSAN-DESAIN.md).
- Sumber model 3D.

## Atribusi data

- Batas wilayah kabupaten/kota Jawa Timur di peta kampanye: [geoBoundaries](https://www.geoboundaries.org/) (sumber BPS), lisensi [CC BY 3.0 IGO](https://creativecommons.org/licenses/by/3.0/igo/). Data disederhanakan dan diproyeksikan ulang oleh `alat/peta-jatim/`; gambar petanya dibuat sendiri dari data itu. Rinciannya: `docs/status-unity/peta-jatim.md`.
