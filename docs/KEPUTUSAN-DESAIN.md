# Keputusan desain

Dicatat 25 Desember 2026, hasil diskusi dengan pemilik. Yang ada di sini mengalahkan README dan kode lama bila bertentangan.

## 1. Satu zaman saja, tanpa naik level

- Dunia game adalah masa kini versi alternatif. Hanya ada **satu zaman**: sekarang.
- Tidak ada tangga "Zaman Rintisan sampai Zaman Nuklir" dan tidak ada naik zaman di dalam pertandingan.
- Semua jenis pasukan dan bangunan terbuka sejak awal. Pembatasnya adalah **bahan** (tank butuh minyak, rudal nuklir butuh uranium) dan **bangunan khusus**, bukan zaman.
- *Landmark* tetap ada, tetapi bukan gerbang zaman: ia menjadi **bangunan khas dengan bonus** (contoh: Padepokan Joko Tingkir mempercepat pasukan pedang).

Alasan: tema "peradaban lama yang tidak pernah runtuh" bentrok dengan mekanik mulai dari nol lalu naik zaman. Satu zaman juga membuat pertandingan tidak menghabiskan seluruh isi game dalam sekali main.

**Akibat ke kode:** `ZAMAN`, kunci `zaman` di unit dan bangunan, `naik_ke` di landmark, dan modul naik zaman di `peradaban` perlu dilepas dari syarat zaman.

- **Unity: selesai (25 Desember 2026, cabang `unity-satu-zaman`).** Zaman dilepas dari data, markas, peradaban, lawan, HUD, dan suara. Pembatas kini bahan, bangunan asal, penduduk, dan prasyarat bangunan (bengkel dan menara butuh barak rampung); landmark jadi bangunan khas satu per tim dengan bonus tetap; AI lawan memakai ambang waktu lama sebagai jadwal landmark dan tahap pasukan. Rincian, jadwal AI, dan risiko: [status-unity/satu-zaman.md](status-unity/satu-zaman.md).
- **Godot: tidak diubah.** Prototipe di akar repo dibekukan sebagai acuan lama dan masih empat zaman.

## 2. Alasan pedang tetap berguna: gangguan elektronik

Pemilik ingin perang memakai pedang. Alasan di dalam cerita:

- Medan perang penuh **pengacau sinyal** (*jamming*). Drone dan senjata terpandu tidak andal, jadi pasukan kembali ke senjata yang tidak bergantung elektronik. Ini berdasar kenyataan perang modern.
- **Senjata mekanis tetap jalan:** tank diesel, senapan mekanis. Tidak ada drone dan rudal terpandu.
- **Zona pengacau:** bangunan atau alat (misalnya "Pemancar Pengacau") membuat senjata jarak jauh di area tertentu meleset atau macet. Di area itu pasukan jarak dekat unggul.
- **Nuklir terhubung ke cerita:** ledakan nuklir menghasilkan pulsa elektromagnetik (EMP) yang melumpuhkan elektronik di sekitarnya, jadi meluncurkannya berisiko.
- **Tradisi hidup:** karena peradaban lama tidak pernah runtuh, tiap daerah masih melatih bela diri tradisional (keris, pedang, tombak) dengan pelindung modern.

Keseimbangan dasarnya seperti gunting-batu-kertas: pasukan jarak dekat kuat melawan penembak dan bangunan; penembak dan kendaraan kuat dari jauh dan lemah bila didekati.

## 3. Progres bertahun-tahun datang dari konten per daerah

Game dirilis bertahap: Jawa Timur dulu, beberapa bulan kemudian Jawa Tengah, dan seterusnya sampai luar negeri. Kemajuan jangka panjang **bukan** dari zaman, melainkan dari:

- peradaban tiap daerah dengan pasukan khas, pahlawan, dan teknologi daerahnya;
- merebut daerah berarti teknologinya menjadi milik pemain;
- pahlawan dan riset permanen yang terbawa antar pertandingan;
- tingkat kesulitan tiap daerah.

**Akibat ke desain data:** daerah, unit, dan teknologi sebaiknya berupa berkas data per babak peta, supaya menambah daerah tidak perlu menulis ulang kode.

## Belum diputuskan

- Pedang adalah pasukan inti di semua daerah, atau pasukan khas daerah tertentu.
- Daftar pasukan lengkap: usulan dan deskripsi tiap karakter ada di [DESKRIPSI-KARAKTER.md](DESKRIPSI-KARAKTER.md), belum disetujui.
- Daftar peradaban tiap daerah dan ciri khasnya.
- Sumber model 3D.

## 4. Peta kampanye 38 daerah (disetujui pemilik 25 Desember 2026)

- Peta kampanye memakai batas asli 38 kabupaten/kota Jawa Timur (lihat `docs/status-unity/peta-jatim.md`).
- **Syarat bos:** Kab. Mojokerto terkunci sampai 36 daerah dikuasai (bukan 37). Kota Mojokerto adalah kantong yang hanya berbatasan dengan Kab. Mojokerto, jadi direbut sesudah bos; tamat tetap saat 38 daerah dikuasai.
- **Tingkat lawan:** jarak dari Lamongan, maksimal 6; bos Kab. Mojokerto tingkat 7. Tuban, Gresik, Bojonegoro, dan Jombang semuanya tingkat 1. Keseimbangan tingkat 6-7 belum pernah dimainkan nyata.
- **Fakta daerah:** daftar keyakinan "sedang" di `docs/DAERAH-JATIM.md` diterima apa adanya untuk sekarang; pemilik memeriksa belakangan.
