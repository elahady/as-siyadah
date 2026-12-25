# Isi 38 daerah Jawa Timur

Sumber data: `unity/AsSiyadah/Assets/Scripts/Inti/IsiDaerahJatim.cs` (`IsiDaerahJatim.Buat()`). Tabel ini dibuat dari berkas itu; bila berbeda, kode yang benar. Validasi otomatis: `Assets/Tests/Inti/EditMode/UjiIsiDaerah.cs`.

Yang diisi di sini: nama, komoditas, kisah, bonus, warna, minyak, bekal, ciri khas. **Tidak** diisi di sini: tetangga, tingkat lawan, dan syarat bos (itu urusan penyambung di `Data.cs` dan `TetanggaJatim.cs`).

## Urutan katalog

`lamongan` (awal) → lingkar awal (`tuban`, `gresik`, `bojonegoro`, `jombang`) → Arek dan sekitar Surabaya → Mataraman barat → Mataraman selatan dan Kediri raya → Malang raya dan Pasuruan → Tapal Kuda → Madura → `mojokerto` (bos akhir, paling belakang).

## Pedoman keseimbangan yang dipakai

- **Bonus**: satu pengubah per daerah, pengali 0,75 sampai 2,0 (entri baru 0,8 sampai 1,75). `biaya_*` selalu di bawah 1 (lebih murah), pengubah lain di atas 1. Sebaran seluruh 38: latih 6, kumpul 6, serang 6, biaya_bangunan 6, biaya_minyak 5, hp_bangunan 5, pulih 4.
- **Ciri khas** (32 entri baru): pangan 7 (laju 0,4 sampai 0,6), emas 8 (0,4 sampai 0,8), batu 5 (0,4 sampai 0,8), kayu 3 (0,4 sampai 0,5), pulih 3 (0,8 sampai 1,2 hp per detik), dan tiap jenis istimewa dua daerah baru: amuk (`surabaya`, `banyuwangi`), pasukan (`ponorogo`, `kota_pasuruan`), perkuat (`kota_madiun`, `pamekasan`). Enam entri lama tetap persis (amuk: tuban; pasukan: mojokerto; perkuat: jombang).
- **Minyak** (hadiah bila dikuasai atau dilawan): Bojonegoro 2000 (Cepu) tertinggi; daerah migas lain 300 sampai 1000 (Tuban, Gresik, Jombang, Mojokerto lama; baru: Sidoarjo 500, Sumenep 600, Bangkalan dan Sampang 300); sisanya 0 sampai 200.
- **Bekal** (bahan awal): paling banyak 300 satuan, sesuai komoditas.
- **Warna**: 38 warna dengan jarak RGB paling sedikit 0,15 satu sama lain dan cukup kontras terhadap latar peta (0,1; 0,2; 0,32). Dikelompokkan menurut wilayah budaya: Madura merah dan merah muda, Tapal Kuda oranye sampai kuning dan hijau limau, Mataraman hijau sampai biru kehijauan dan biru, Arek ungu sampai magenta, enam entri lama tidak diubah.
- **Nama tampilan**: kabupaten yang punya kota kembar ditulis "Kab. X" (Kab. Madiun, Kab. Kediri, Kab. Blitar, Kab. Malang, Kab. Pasuruan, Kab. Probolinggo); `mojokerto` tetap "Mojokerto" (entri lama).

Kolom **Keyakinan**: "tinggi" = fakta yang sudah mapan; "sedang" = ada bagian yang perlu diperiksa pemilik (alasan ditulis). Angka bonus, laju, minyak, dan bekal adalah keputusan desain, bukan fakta sejarah.

## Tabel 38 daerah

| Kunci | Nama | Komoditas | Kisah | Bonus | Ciri khas (jenis nilai) | Minyak | Bekal | Keyakinan |
|---|---|---|---|---|---|---|---|---|
| `lamongan` | Lamongan | Lele dan bandeng | Joko Tingkir | latih ×1.25 | **Tambak Lele**: pangan 0.5. Tambak menghasilkan pangan terus-menerus. | 0 | - | tinggi (entri lama) |
| `tuban` | Tuban | Siwalan | Ranggalawe | pulih ×2.0 | **Amuk Ranggalawe**: amuk. Begitu bangunannya rusak parah, serangan naik 30%. | 600 | pangan 100, kayu 50 | tinggi (entri lama) |
| `gresik` | Gresik | Semen | Nyai Ageng Pinatih | hp_bangunan ×1.3 | **Bandar Dagang**: emas 1.0. Pelabuhan dagang menghasilkan emas terus-menerus. | 600 | batu 150, emas 50 | tinggi (entri lama) |
| `bojonegoro` | Bojonegoro | Jati | Angling Dharma | biaya_bangunan ×0.8 | **Aji Angling Dharma**: pulih 1.5. Pasukan memulihkan diri perlahan. | 2000 | kayu 150, minyak 100 | tinggi (entri lama) |
| `jombang` | Jombang | Tebu | Kebo Kicak | biaya_minyak ×0.75 | **Seruduk Kebo Kicak**: perkuat. Pasukan lebih cepat dan lebih tahan. | 800 | pangan 200 | tinggi (entri lama) |
| `surabaya` | Surabaya | Pelabuhan dan galangan kapal | Bung Tomo dan 10 November | kumpul ×1.2 | **Semangat Arek Suroboyo**: amuk. Begitu ada bangunan rusak parah, serangan pasukan naik. | 200 | emas 100, batu 50 | tinggi: pertempuran 10 November, pelabuhan dan galangan kapal |
| `sidoarjo` | Sidoarjo | Udang dan bandeng | Candi Pari | biaya_minyak ×0.85 | **Tambak Udang**: pangan 0.4. Tambak udang dan bandeng menghasilkan pangan 0,4 per detik. | 500 | pangan 100, minyak 50 | tinggi: Candi Pari (Porong); udang dan bandeng; gas bumi |
| `kota_mojokerto` | Kota Mojokerto | Onde-onde | Raden Wijaya | biaya_bangunan ×0.9 | **Bata Merah Majapahit**: batu 0.4. Tungku bata merah menghasilkan batu 0,4 per detik. | 0 | batu 100, emas 30 | sedang: Raden Wijaya mendirikan Majapahit di wilayah Kabupaten Mojokerto, bukan di kotanya; onde-onde dan bata merah khas Mojokerto secara umum |
| `nganjuk` | Nganjuk | Bawang merah | Mpu Sindok | kumpul ×1.15 | **Pasar Bawang Merah**: emas 0.4. Perdagangan bawang merah menghasilkan emas 0,4 per detik. | 0 | pangan 150, emas 50 | tinggi: Prasasti Anjukladang (Mpu Sindok), bawang merah |
| `ngawi` | Ngawi | Padi | Manusia Trinil | hp_bangunan ×1.2 | **Lumbung Padi**: pangan 0.5. Sawah luas menghasilkan pangan 0,5 per detik. | 0 | pangan 150, kayu 50 | sedang: Manusia Trinil (tinggi); padi sebagai komoditas utama (sedang) |
| `magetan` | Magetan | Kerajinan kulit | Telaga Sarangan | pulih ×1.5 | **Udara Sejuk Sarangan**: pulih 0.8. Pasukan pulih 0,8 hp per detik berkat udara sejuk Lawu. | 0 | kayu 100, pangan 50 | sedang: Telaga Sarangan (tinggi); kerajinan kulit sebagai komoditas (sedang) |
| `madiun` | Kab. Madiun | Padi dan jati | Raden Ronggo Prawirodirdjo | biaya_bangunan ×0.85 | **Hutan Jati Madiun**: kayu 0.5. Hutan jati menghasilkan kayu 0,5 per detik. | 0 | kayu 150, pangan 50 | sedang: tokoh Raden Ronggo memerintah Madiun (tinggi); jati dan padi disebut secara umum |
| `kota_madiun` | Kota Madiun | Kereta api | Retno Dumilah | serang ×1.1 | **Pabrik Kereta Api**: perkuat. Pasukan baru lebih cepat dan lebih tahan berkat rekayasa pabrik kereta. | 0 | batu 100, emas 100 | sedang: Retno Dumilah dikaitkan dengan hari jadi Madiun; INKA di Kota Madiun (tinggi) |
| `ponorogo` | Ponorogo | Sate dan topeng Reog | Warok dan Reog | latih ×1.15 | **Warok Ponorogo**: pasukan. Prajurit warok yang tangguh datang berkala. | 0 | pangan 100, emas 50 | tinggi: Reog dan warok |
| `pacitan` | Pacitan | Hasil laut | Budaya Pacitan purba | hp_bangunan ×1.2 | **Karst Gunung Sewu**: batu 0.5. Tebing kapur menghasilkan batu 0,5 per detik. | 0 | batu 150, pangan 50 | sedang: budaya Pacitan purba/Punung (tinggi); "hasil laut" sengaja dibuat umum |
| `kediri` | Kab. Kediri | Tebu | Prabu Jayabaya | biaya_bangunan ×0.9 | **Tanah Subur Kelud**: pangan 0.5. Tanah vulkanik Kelud menghasilkan pangan 0,5 per detik. | 0 | pangan 200 | sedang: Jayabaya (tinggi); tebu sebagai komoditas dibuat umum |
| `kota_kediri` | Kota Kediri | Rokok kretek dan tahu | Dewi Kilisuci | kumpul ×1.2 | **Pabrik Kretek**: emas 0.8. Pabrik kretek menghasilkan emas 0,8 per detik. | 0 | emas 150, pangan 50 | sedang: Dewi Kilisuci dan Gua Selomangleng (sedang); rokok kretek dan tahu (tinggi) |
| `tulungagung` | Tulungagung | Marmer | Gayatri Rajapatni | hp_bangunan ×1.25 | **Tambang Marmer**: batu 0.8. Tambang marmer menghasilkan batu 0,8 per detik. | 0 | batu 200, emas 50 | tinggi: Candi Gayatri (Boyolangu), marmer Campurdarat |
| `trenggalek` | Trenggalek | Cengkih | Menak Sopal | pulih ×1.4 | **Hutan Rakyat Trenggalek**: kayu 0.4. Hutan rakyat menghasilkan kayu 0,4 per detik. | 0 | kayu 100, emas 50 | sedang: Menak Sopal (legenda pendiri, sedang); cengkih (sedang) |
| `blitar` | Kab. Blitar | Telur ayam | Candi Penataran | kumpul ×1.2 | **Peternakan Ayam Petelur**: pangan 0.6. Peternakan ayam petelur menghasilkan pangan 0,6 per detik. | 0 | pangan 200, emas 50 | tinggi: Candi Penataran, peternakan ayam petelur |
| `kota_blitar` | Kota Blitar | Wisata sejarah | Bung Karno | latih ×1.15 | **Ziarah Makam Proklamator**: emas 0.5. Peziarah dan wisatawan menghasilkan emas 0,5 per detik. | 0 | emas 100, pangan 50 | tinggi: makam Bung Karno di Kota Blitar |
| `malang` | Kab. Malang | Kopi dan tebu | Ken Arok dan Singasari | serang ×1.15 | **Kebun Kopi Dampit**: emas 0.5. Perkebunan kopi menghasilkan emas 0,5 per detik. | 0 | pangan 100, emas 100 | sedang: Ken Arok/Singasari (tinggi); kopi dan tebu (sedang) |
| `kota_malang` | Kota Malang | Keripik tempe | Kerajaan Kanjuruhan | latih ×1.2 | **Sentra Keripik Tempe**: pangan 0.4. Sentra keripik tempe menghasilkan pangan 0,4 per detik. | 0 | emas 100, pangan 100 | sedang: Kanjuruhan (tinggi); keripik tempe Sanan (tinggi) |
| `kota_batu` | Kota Batu | Apel | Candi Songgoriti | pulih ×1.75 | **Sejuknya Kota Batu**: pulih 1.0. Pasukan pulih 1 hp per detik berkat udara sejuk pegunungan. | 0 | pangan 150, emas 50 | sedang: apel (tinggi); Candi Songgoriti (sedang) |
| `pasuruan` | Kab. Pasuruan | Kawasan industri | Candi Jawi | biaya_bangunan ×0.9 | **Kawasan Industri**: emas 0.7. Kawasan industri menghasilkan emas 0,7 per detik. | 100 | emas 100, batu 100 | sedang: Candi Jawi (tinggi); kawasan industri (sedang) |
| `kota_pasuruan` | Kota Pasuruan | Perdagangan pelabuhan | Untung Suropati | latih ×1.15 | **Laskar Surapati**: pasukan. Prajurit laskar yang tangguh datang berkala. | 0 | emas 100, pangan 50 | sedang: Untung Suropati dikaitkan dengan Pasuruan (tinggi); perdagangan pelabuhan dibuat umum |
| `probolinggo` | Kab. Probolinggo | Listrik Paiton | Roro Anteng dan Joko Seger | biaya_minyak ×0.8 | **Berkah Gunung Bromo**: pulih 1.2. Pasukan pulih 1,2 hp per detik berkat udara pegunungan Tengger. | 100 | pangan 100, batu 50 | tinggi: legenda Roro Anteng dan Joko Seger, PLTU Paiton |
| `kota_probolinggo` | Kota Probolinggo | Mangga dan anggur | Pelabuhan Tanjung Tembaga | kumpul ×1.1 | **Kebun Mangga dan Anggur**: pangan 0.5. Kebun mangga dan anggur menghasilkan pangan 0,5 per detik. | 0 | pangan 150, emas 50 | sedang: mangga dan anggur (tinggi); Pelabuhan Tanjung Tembaga (sedang) |
| `lumajang` | Lumajang | Pisang | Arya Wiraraja | biaya_bangunan ×0.85 | **Pasir Semeru**: batu 0.6. Penambangan pasir dan batu Semeru menghasilkan batu 0,6 per detik. | 0 | batu 150, pangan 100 | tinggi: Arya Wiraraja dan Lamajang; pisang dan pasir Semeru |
| `jember` | Jember | Tembakau | Legenda Watu Ulo | kumpul ×1.15 | **Lelang Tembakau**: emas 0.8. Lelang tembakau menghasilkan emas 0,8 per detik. | 0 | emas 150, pangan 100 | sedang: tembakau (tinggi); legenda Watu Ulo (sedang) |
| `bondowoso` | Bondowoso | Tape dan kopi | Megalit Bondowoso | hp_bangunan ×1.15 | **Dapur Tape Bondowoso**: pangan 0.4. Pengolahan tape menghasilkan pangan 0,4 per detik. | 0 | pangan 100, kayu 100 | sedang: tape dan situs megalit (tinggi); kopi (sedang) |
| `situbondo` | Situbondo | Tebu | Taman Nasional Baluran | serang ×1.1 | **Hutan Baluran**: kayu 0.4. Hutan Baluran menghasilkan kayu 0,4 per detik. | 0 | pangan 100, kayu 100 | sedang: Taman Nasional Baluran (tinggi); tebu (sedang) |
| `banyuwangi` | Banyuwangi | Buah naga dan kopi | Blambangan | serang ×1.2 | **Puputan Bayu**: amuk. Begitu ada bangunan rusak parah, serangan pasukan naik. | 0 | pangan 150, kayu 100 | sedang: Blambangan dan Puputan Bayu (tinggi); buah naga dan kopi (sedang) |
| `bangkalan` | Bangkalan | Batik gentongan | Syaikhona Kholil | biaya_minyak ×0.85 | **Batik Gentongan**: emas 0.5. Perajin batik gentongan menghasilkan emas 0,5 per detik. | 300 | emas 100, pangan 50, minyak 50 | tinggi: Syaikhona Kholil dan batik gentongan Tanjung Bumi |
| `sampang` | Sampang | Garam | Trunojoyo | biaya_minyak ×0.8 | **Ladang Garam**: emas 0.5. Ladang garam menghasilkan emas 0,5 per detik. | 300 | emas 100, pangan 50, minyak 50 | sedang: garam (tinggi); Trunojoyo dikaitkan dengan Sampang (sedang) |
| `pamekasan` | Pamekasan | Batik tulis | Ronggosukowati | latih ×1.1 | **Karapan Sapi**: perkuat. Semangat karapan sapi membuat pasukan baru lebih cepat dan lebih tahan. | 100 | emas 100, pangan 100 | sedang: batik tulis (tinggi); Ronggosukowati sebagai pendiri (sedang) |
| `sumenep` | Sumenep | Keris dan gas alam | Joko Tole | serang ×1.15 | **Tambang Kapur**: batu 0.5. Tambang batu kapur menghasilkan batu 0,5 per detik. | 600 | batu 100, emas 100, minyak 50 | sedang: Joko Tole (legenda, sedang); keris dan gas alam lepas pantai (sedang) |
| `mojokerto` | Mojokerto | Cor kuningan | Majapahit dan Gajah Mada | serang ×1.2 | **Sumpah Palapa**: pasukan. Pasukan Bhayangkara datang berkala. | 1000 | emas 200 | tinggi (entri lama) |

## Cara menambah daerah

1. Tambahkan kunci baru ke `TetanggaJatim.cs` (daftar tetangga) dan bentuk poligonnya di data geografi peta.
2. Tambahkan satu baris `D(...)` di `IsiDaerahJatim.Buat()` pada urutan yang diinginkan (Mojokerto tetap paling belakang): kunci, nama tampilan, komoditas, kisah (satu frasa nyata dan hormat), tepat satu bonus `("kunci_pengubah", pengali)`, warna, minyak, bekal (total tidak lebih dari 300), dan `K(nama, info, jenis, nilai)`.
3. Kunci pengubah yang sah: `latih`, `pulih`, `hp_bangunan`, `biaya_bangunan`, `biaya_minyak`, `serang`, `kumpul`. Jenis khas yang sah: `pangan`, `emas`, `kayu`, `batu` (laju per detik, paling tinggi 1,0), `pulih` (0,5 sampai 1,5), `amuk`, `pasukan`, `perkuat` (tanpa nilai), atau kosong (hanya teks). Satu kalimat `Info` harus menyebut nilai yang sebenarnya.
4. Pilih warna yang jaraknya dari semua warna lain paling sedikit 0,15 dan tidak terlalu gelap.
5. Perbarui `KunciSemua` dan jumlah 38 di `UjiIsiDaerah.cs`, lalu baris di tabel ini beserta tingkat keyakinan faktanya.
6. Jalankan uji EditMode: `unity test <proyek> --mode EditMode --output <hasil.xml>`.
