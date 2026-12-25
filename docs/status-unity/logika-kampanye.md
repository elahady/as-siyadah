# Logika kampanye 38 daerah Jawa Timur (Unity)

Cabang `unity-jatim-logika`. Bagian logika dari pekerjaan tiga jalur (geometri peta oleh agen A, isi 38 daerah oleh agen C, logika ini oleh agen B).

## Alur data

```
IsiDaerahJatim.Buat()  ──►  PenyambungDaerah.Sambung(isi, TetanggaJatim.Daftar)  ──►  Data.Daerah (Katalog<DataDaerah>)
 (nama, komoditas, bonus,       Tetangga (simetris), Tingkat (BFS), Syarat (bos),
  khas, warna, minyak, bekal)   urutan katalog, validasi
```

`Data.Daerah` dibangun sekali saat `Data` pertama dipakai. Data salah melempar `InvalidOperationException` (dibungkus `TypeInitializationException` bila lewat `Data`; uji memanggil `PenyambungDaerah.Sambung` langsung).

## Penyambung (`Scripts/Inti/PenyambungDaerah.cs`)

| Kolom | Rumus | Alasan |
|---|---|---|
| Urutan katalog | `lamongan` pertama, sisanya menurut urutan `IsiDaerahJatim` | Panel dan menu mengambil daerah pertama; Lamongan titik mulai |
| Tetangga | dari `TetanggaJatim`, **disimetriskan** (a tetangga b ⇒ b tetangga a); isian di entri diabaikan | `BisaDiserang` memeriksa searah dari wilayah pemain; graf asimetris membuat daerah tak bisa direbut |
| Tingkat | `lamongan` = 0; lainnya `min(6, jarak BFS dari Lamongan)`; bos `mojokerto` = 7 | Kesulitan naik halus menurut jarak dari Lamongan; bos selalu paling berat |
| Syarat | hanya `mojokerto`: semua daerah lain yang **bisa dicapai dari Lamongan tanpa melewati bos** | Kalau ada daerah kantong yang hanya berbatasan dengan bos (mis. kota di dalam kabupaten), memasukkannya ke syarat membuat kampanye buntu. Kantong direbut sesudah bos; "tamat" tetap saat 38 daerah dikuasai |

Validasi (semua `InvalidOperationException` dengan pesan menyebut kuncinya): daftar kosong, kunci kosong atau ganda, daerah awal/bos tak ada, kunci tak dikenal di graf (kunci graf maupun tetangga), daerah tanpa daftar tetangga, bertetangga dengan diri sendiri, graf tak terhubung dari Lamongan (pesan memuat daftar daerah tak terjangkau), ciri khas kosong, `Jenis` tak dikenal, `Nilai <= 0` untuk jenis bahan dan `pulih`.

## Ciri khas generik (`ModulPeradaban`)

Tiap daerah dikuasai memberi teknologi `khas_<kunci>`. Perilakunya dibaca dari `Data.Daerah[kunci].Khas.Jenis/Nilai` (bukan nama daerah). Satu tim boleh punya banyak ciri khas.

| Jenis | Efek | Penumpukan antar daerah |
|---|---|---|
| `pangan` `emas` `kayu` `batu` | laju bahan per detik = `Nilai`, menambah laju hasil tim | dijumlahkan, batas `BatasLajuKhas` = 5 per bahan per detik |
| `pulih` | semua unit tim pulih `Nilai` hp/detik | dijumlahkan, batas `BatasPulihKhas` = 4 hp/detik |
| `amuk` | sekali per tim: begitu ada bangunan jadi dengan Hp < 50% HpMaks, serangan x1,3 | tidak menumpuk (sekali per tim) |
| `pasukan` | dua prajurit tangguh (Hp x1,4) tiap 90 detik bila ada balai kota dan pop belum penuh | satu pewaktu per tim, tidak berlipat |
| `perkuat` | unit tim (lama dan baru) laju x1,2 dan Hp x1,15 | sekali per unit, tidak berlipat |
| `""` | hanya teks | , |

Perilaku enam daerah lama identik (lamongan pangan 0,5; gresik emas 1,0; tuban amuk; bojonegoro pulih 1,5; jombang perkuat; mojokerto pasukan). `Gajah Mada` tetap muncul untuk lawan `mojokerto` (kunci daerah, bukan jenis).

Batas atas sengaja ada: dengan 38 daerah, jumlah tanpa batas bisa membuat satu ciri khas mendominasi ekonomi. Cache `kunci teknologi → DataKhas` menyimpan acuan objek, jadi `Jenis`/`Nilai` dibaca langsung tiap langkah (uji bisa mengubahnya sementara).

## Koalisi dan rumus lawan (`Lawan.cs`)

`Koalisi = min(6, (dikuasai - 1) / 4)`: tiap 4 daerah dikuasai (selain Lamongan) menambah satu sekutu, maksimum 6 (tercapai pada 25 daerah). Rumus lama `dikuasai - 2` tanpa batas memberi 36 pada 38 daerah.

Tingkat sekarang sampai 7. Semua rumus dicek untuk T = 0..7 dan K = 0..6 (diuji di `UjiJatim.RumusLawanTakPernahNegatifAtauNolSampaiTingkat7DanKoalisi6`):

| Rumus | T = 7, K = 6 | Aman karena |
|---|---|---|
| Serangan pertama `max(180, (330 - 25T) * 0,95^K)` | 180 | lantai 180; sebelum lantai, 330 - 175 = 155 masih positif |
| Selang gelombang `max(40, max(60, 130 - 10T) / (1 + 0,15K))` | 40 (nilai mentah 31,6) | lantai 60 mencegah negatif saat T >= 7; **lantai akhir 40 baru**, supaya koalisi besar tidak memadatkan gelombang (sebelumnya terendah 55 detik) |
| Ukuran gelombang `min(25, 3 + T/2 + 2G + K)` | 12 + 2G | dibatasi 25, selalu >= 3 |
| Ambang landmark ke-1/2/3 (`Lawan.AmbangLandmark`, dulu ambang naik zaman 2/3/4): `240 - 15T`, `600 - 40T`, `960 - 60T` | 135 / 320 / 540 detik | positif sampai T = 7 dan tetap berurutan (1 < 2 < 3); juga ambang tahap AI (lihat satu-zaman.md) |
| Kelonggaran bahan `min(3,5, 0,3T + 0,4K)` per detik (pangan, kayu, emas) | 3,5 (mentah 4,5) | **batas 3,5 baru**: nilai tertinggi lama (T = 5, K = 4) 3,1, jadi daerah lama tidak berubah |
| Bantuan sekutu `min(12, 2K)` unit, tank mulai K >= 3 | 12 unit | maks 12 sudah ada |
| Target warga `min(16, 8 + 2T)`, menara `min(4, 1 + T/2)` | 16, 4 | sudah berbatas |

Sekutu (`Lawan.DaftarSekutu(sasaran, dikuasai)`): daerah yang belum dikuasai pemain dan bukan sasaran. Tetangga sasaran didahulukan, lalu tetangga wilayah pemain (urutan tetangga); bila kosong, daerah bebas mana pun (cadangan). Pesan menyebut dua nama pertama, atau "Koalisi" bila daftar kosong.

## Kampanye dan panel

- `BisaDiserang` tetap: belum dikuasai, semua `Syarat` terpenuhi, dan bertetangga dengan wilayah pemain. Kunci tak dikenal mengembalikan `false` (tidak lempar).
- `ProgresKampanye.DaerahTerdekat()`: BFS dari Lamongan lewat Tetangga, mengembalikan daerah pertama yang bisa diserang (urutan jarak). Dipakai panel saat dibuka dan setelah "Mulai dari awal"; `lamongan` bila tak ada.
- `Muat` kompatibel dengan simpanan lama (enam kunci lama tetap sah, kunci tak dikenal dibuang, Lamongan selalu pertama).
- Panel (440 px): judul "Jawa Timur: n dari 38 daerah" (atau "Seluruh Jawa Timur dikuasai. Babak pertama selesai."), baris "Tingkat lawan: n dari 7" (daerah yang belum dikuasai), "Bertetangga: Nama (milikmu|serang|terkunci), ...", dan status. Bos terkunci: "Status: terkunci. Kuasai dulu semua daerah lain di Jawa Timur."
- Rincian berada di area gulir (`ScrollRect` + `RectMask2D` + `ContentSizeFitter`, roda mouse atau seret); paragraf dirapatkan (satu baris kosong dihapus). Tombol Serang dan "Mulai dari awal" tidak tertimpa teks panjang.

## Perubahan perilaku yang diketahui

- Tingkat lama (tuban 1, gresik 2, bojonegoro 3, jombang 4, mojokerto 5) menjadi BFS: semua tetangga langsung Lamongan 1, bos 7. Gresik dan Jombang kini lebih mudah dari sebelumnya, Mojokerto lebih berat.
- Koalisi pada 5 daerah dikuasai: dulu 3, kini 1 (kurva lebih landai; lihat tabel di atas).
- Daerah awal panel: daerah terdekat dari Lamongan yang bisa diserang (urutan tetangga), bukan lagi "pertama di katalog".
- Bos hanya menuntut daerah yang bisa dicapai tanpa bos; daerah kantong (bila ada) direbut sesudahnya.

## Uji

`Tests/Peradaban/UjiJatim.cs` (data, graf, BFS, syarat, rantai penuh tiga strategi, simpanan lama, koalisi, rumus lawan, penyambung dan validasi, tiap `Jenis`), ditambah pembaruan `UjiKampanye`, `UjiLawan`, `UjiInti`. Pembantu: `Tests/Inti/DaerahUji.cs`.
