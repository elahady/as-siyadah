# Satu zaman (port Unity)

Dikerjakan 25 Desember 2026 di cabang `unity-satu-zaman`, mengikuti [docs/KEPUTUSAN-DESAIN.md](../KEPUTUSAN-DESAIN.md) bagian 1: dunia game adalah masa kini versi alternatif, hanya ada satu zaman, tidak ada naik zaman. **Hanya port Unity.** Prototipe Godot di akar repo tidak diubah dan masih empat zaman (acuan lama yang dibekukan).

## Yang dilepas

| Dulu | Sekarang |
| --- | --- |
| `DataUnit.Zaman`, `DataBangunan.Zaman`, `DataRiset.Zaman` (syarat latih/bangun/riset) | dihapus |
| `DataBangunan.NaikKe`, `Data.Zaman` (nama empat zaman), `Tim.Zaman` | dihapus |
| `IPeradaban.NaikZaman`, `LandmarkDibangun`, `ModulPeradaban.PilihanLandmark` | diganti `PunyaLandmark`, `BangunLandmark`, `JumlahLandmarkJadi` |
| tombol "Naik zaman: ..." di balai kota dan landmark | dihapus; bangunan khas ada di menu bangun warga |
| `BarisZaman` di HUD ("Zaman Rintisan (1/4)") | `BarisStatus` ("Bangunan khas 2/6", riset berjalan, status rudal) |
| bunyi "zaman" (fanfare) saat naik zaman | bunyi "khas" (bentuk gelombang sama) saat bangunan khas rampung |
| `Lawan.AmbangZaman`, `NaikZaman()`, `BiayaZaman` cadangan | `AmbangLandmark`, `TahapWaktu`, `JadwalLandmark`, `BangunKhas()` |

Uji `UjiInti.TidakAdaZamanDiApiPublik` memindai seluruh API publik di assembly `AsSiyadah`: tidak boleh ada anggota bernama "zaman" atau `NaikKe`.

## Pembatas yang tersisa

Semua pasukan dan bangunan terbuka sejak awal. Pembatasnya:

- **Bahan (biaya, harga tidak berubah):** tank butuh minyak, rudal nuklir butuh uranium dan emas, reaktor dan Benteng Angkasa butuh minyak.
- **Bangunan asal:** penembak dan prajurit dari barak, tank dan meriam dari bengkel, warga dari balai kota.
- **Penduduk:** batas rumah dan balai kota.
- **Prasyarat bangunan (baru, `DataBangunan.Prasyarat`):** Bengkel Perang dan Menara Jaga hanya boleh didirikan sesudah **Barak rampung** milik tim itu. Alasannya: dulu keduanya terkunci zaman 3 dan 2; tanpa pengganti, bengkel (tank 320 hp) bisa berdiri di menit pertama. Barak (150 kayu, 30 detik) adalah syarat termurah yang masuk akal dan sudah menjadi langkah pertama pemain maupun AI. Aturan dijaga di satu tempat, `Inti/AturanBangun.cs`, dipakai markas, peradaban, dan lawan.
- **Bangunan khas satu per tim per jenis** (lihat di bawah).

## Bangunan khas (landmark)

Enam: Alun-Alun Kadipaten (kumpul +15%), Padepokan Joko Tingkir (latih +20%), Pelabuhan Industri (biaya bangunan -15%), Pabrik Baja (serang +15%), Reaktor Nusantara (menghasilkan 0,5 uranium/detik, jalur rudal nuklir), Benteng Angkasa (hp bangunan +25%). Harga, darah, waktu bangun, dan `Bonus`/`Hasil` **tidak berubah**.

- Semua terbuka sejak awal. Maksimal satu per jenis per tim; yang sedang dibangun ikut dihitung. Yang runtuh boleh didirikan lagi.
- Dibangun lewat jalur bangunan biasa: warga dipilih, menu bangun memuat kelompok **"Bangunan khas"** (enam tombol berwarna emas gelap, di bawah bangunan biasa), klik kiri taruh, klik kanan batal. Tombol mati dengan alasan "Sudah dimiliki" bila jatahnya terpakai. Tombol yang dulu ada di balai kota dan mode penempatan landmark di modul peradaban dihapus; mode penempatan peradaban kini hanya untuk rudal nuklir.
- Bonus berlaku saat rampung (`ModulPeradaban.LandmarkRampung`), bukan saat mulai. Satu tim hanya mendapat bonus satu jenis sekali: landmark yang runtuh lalu didirikan lagi tidak melipatgandakannya (bonus tidak dicabut saat runtuh, sama seperti zaman yang tidak turun dulu).
- Tidak ada efek naik zaman; pesan rampung: "<Tim> mendirikan <Landmark>." (memicu bunyi "khas").
- Riset tetap di balai kota dan landmark; semua delapan riset tersedia sejak awal (syarat zaman dibuang). `nuklir` tidak lagi butuh zaman 4. Rudal nuklir tetap butuh riset `nuklir` selesai ditambah 100 uranium dan 200 emas.

## AI lawan

Dulu lawan "naik zaman" pada ambang `240 - 15T`, `600 - 40T`, `960 - 60T` detik (T = tingkat). Kini angka yang sama menjadi jadwal bangunan khas (`Lawan.AmbangLandmark`), supaya kurva kesulitan serupa:

| Ke- | Ambang (T=1) | Landmark | Alasan prioritas |
| --- | --- | --- | --- |
| 1 | 225 detik | Alun-Alun Kadipaten | ekonomi dulu (kumpul +15%), biaya paling murah |
| 2 | 560 detik | Pabrik Baja | militer (serang +15%) |
| 3 | 900 detik | Reaktor Nusantara | uranium dan jalur rudal nuklir, seperti dulu zaman 4 |

Satu landmark pada satu waktu: yang berikut menunggu yang sedang dibangun rampung. Bahan kurang: lawan menabung dan menahan pasukan baru (perilaku `_menabung` lama). Dengan modul peradaban lewat `IPeradaban.BangunLandmark`; tanpa itu lewat `Dirikan` sendiri (bukan bayar-lalu-naik seperti cadangan lama). Landmark selain tiga itu tidak dipakai lawan.

**Pengganti "zaman" untuk membuka pasukan lawan: `Lawan.TahapWaktu(waktu, tingkat)`** = berapa dari tiga ambang itu yang sudah lewat (0..3), murni fungsi waktu sehingga deterministik. Tahap menggantikan syarat zaman lama di AI saja:

| Tahap | Dibuka (sama seperti zaman = tahap + 1 dulu) |
| --- | --- |
| 1 | penembak (45% dari latihan barak), menara jaga (tingkat >= 1), riset `baja`, `beton`, `medis` |
| 2 | bengkel (dan dari situ tank bila minyak cukup, selain itu meriam), warga mencari minyak, riset `kilang`, `prefab` |
| 3 | warga mencari uranium, riset `nuklir` (lalu rudal untuk tingkat >= 3 seperti dulu) |

Jadi AI "boleh melatih jenis apa pun yang sumber dayanya ada", tetapi tidak membanjiri tank sejak menit pertama: tank butuh bengkel (tahap 2, setelah barak) dan minyak. Riset berat dijaga `Lawan.TahapRiset` supaya `nuklir` tidak datang di menit ke-3 hanya karena syarat zamannya hilang.

## Perubahan perilaku dan kesulitan yang diketahui

- **Pemain lebih bebas, tidak lebih murah:** bengkel, menara, penembak, tank, meriam, dan semua riset bisa langsung dibeli. Harga tetap, jadi tekanannya pindah ke bahan (batu untuk menara dan bengkel, minyak untuk tank). Pemain yang rajin bisa punya tank jauh lebih awal dari dulu (dulu butuh dua landmark). Belum dimainkan nyata; keseimbangan perlu dinilai pemilik.
- **Landmark tidak lagi "wajib":** dulu satu landmark per zaman adalah satu-satunya jalan; kini boleh dilewati atau diambil semuanya (jumlah total 6, harga 400/200 sampai 800/600/300 minyak).
- **AI sedikit lebih cepat membuka pasukan:** dulu AI menunggu landmark rampung (60 sampai 120 detik sesudah ambang) sebelum naik zaman; kini tahap terbuka tepat di ambang waktu. Selisih satu sampai dua menit di tiap tahap. Jadwal pembangunan landmarknya sendiri sama.
- **AI memilih landmark pasti** (ekonomi, militer, reaktor), bukan acak satu dari dua tiap zaman. Benteng Angkasa, Padepokan, dan Pelabuhan Industri tidak pernah dibangun AI.
- **Tombol bangun lebih banyak:** menu warga kini 12 tombol (6 biasa, 6 khas). Teks tombol memakai `resizeTextForBestFit` (10 sampai 15) supaya nama panjang muat di tombol 130x56.
- **Bunyi:** fanfare lama dipakai untuk bangunan khas rampung, nama klip `zaman` menjadi `khas` (gelombang sama persis; uji acuan hanya berganti nama).

## Kampanye, daerah, suara, tampilan

Daerah, `Bekal`, `Khas`, `Syarat`, dan rantai kampanye tidak mengacu zaman (diperiksa dengan grep: nol kemunculan); tidak ada yang diubah. Rumus `Lawan` selain jadwal (serangan pertama, ukuran gelombang, selang, koalisi) tidak disentuh, dan uji `UjiJatim` untuk rumus itu tetap lulus. `Tampilan` dan `Model` hanya menyebut "landmark" sebagai jenis bangunan; tidak ada model atau bunyi per zaman.

## Perbaikan terkait

`GrafikIkon` dan `GrafikMinimap` (`Scripts/Hud/HudGrafik.cs`) kini menambahkan `CanvasRenderer` di `Awake` bila belum ada, seperti `GambarPeta`: di Unity 6000.7 `RequireComponent` saja tidak cukup. Uji `UjiHud.GrafikHudSelaluPunyaCanvasRenderer` memeriksa instance HUD asli dan komponen yang ditambahkan polos.

## Uji

Diperbarui: `UjiInti` (data, API publik bebas zaman), `UjiMarkas` (prasyarat, semua pasukan terbuka, bangunan khas satu per tim, menu berkelompok), `UjiPeradaban*` (enam landmark, bonus tanpa zaman, semua riset terbuka, nuklir, label status), `UjiLawan` dan `UjiGabungan` (jadwal landmark berurutan dengan waktu simulasi, tahap pasukan, landmark nyata lewat peradaban dan markas asli), `UjiJatim` (ambang landmark, tahap, tahap riset), `UjiHud` (label status, CanvasRenderer), suara (nama klip). Uji yang hanya menguji naik zaman (`NaikZamanSampaiEmpat...`, `LandmarkKeduaUntukZamanSama...`, `Cadangan_NaikZamanBayarSendiri...`) dihapus atau diganti.

## Hal berisiko

1. Keseimbangan: tank dan bengkel kini tersedia tanpa dua landmark. Penghalangnya hanya barak, batu (100), dan minyak. Perlu dimainkan sebelum angka diubah.
2. Tahap AI berbasis waktu, bukan pencapaian: AI yang kesulitan ekonomi tetap membuka penembak/bengkel pada waktunya (hanya bahan yang menahan).
3. Bonus landmark tidak dicabut saat runtuh. Bila pemilik ingin dicabut, `ModulPeradaban.LandmarkRampung` perlu pasangan saat bangunan hilang.
4. Menu bangun memakai 3 baris panel 130x56; di jendela sempit (1000x640, ±5 tombol per baris) 12 tombol muat tiga baris tetapi tooltip dan teks sudah rapat.
5. Dokumen status lain (`peradaban.md`, `markas.md`, `tempur.md`) masih menyebut naik zaman sebagai sejarah port; yang berlaku adalah dokumen ini.
