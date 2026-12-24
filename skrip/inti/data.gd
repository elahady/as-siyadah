class_name Data
extends RefCounted
## Angka dan daftar bersama. Modul membaca dari sini; jangan menyalin angkanya.

const BAHAN: Array[String] = ["pangan", "kayu", "emas", "batu", "minyak", "uranium"]

## waktu = detik latih; laju = m/detik; serang = luka per pukulan; jeda = detik antar pukulan.
const UNIT := {
	"warga": {"nama": "Warga", "hp": 40, "laju": 5.5, "serang": 3, "jangkauan": 1.0, "jeda": 1.5, "biaya": {"pangan": 50}, "waktu": 12, "pop": 1, "asal": "balai_kota", "zaman": 1},
	"prajurit": {"nama": "Prajurit", "hp": 90, "laju": 6.0, "serang": 10, "jangkauan": 1.2, "jeda": 1.2, "biaya": {"pangan": 60, "emas": 20}, "waktu": 15, "pop": 1, "asal": "barak", "zaman": 1},
	"penembak": {"nama": "Penembak", "hp": 60, "laju": 5.5, "serang": 9, "jangkauan": 10.0, "jeda": 1.4, "biaya": {"pangan": 40, "kayu": 40}, "waktu": 16, "pop": 1, "asal": "barak", "zaman": 2},
	"tank": {"nama": "Tank", "hp": 320, "laju": 5.0, "serang": 35, "jangkauan": 11.0, "jeda": 2.5, "biaya": {"emas": 150, "minyak": 100}, "waktu": 30, "pop": 3, "asal": "bengkel", "zaman": 3},
	"meriam": {"nama": "Meriam Kepung", "hp": 110, "laju": 3.5, "serang": 70, "jangkauan": 18.0, "jeda": 5.0, "biaya": {"kayu": 120, "emas": 100}, "waktu": 30, "pop": 2, "asal": "bengkel", "zaman": 3, "kali_bangunan": 3.0},
	# Pahlawan: asal "" supaya tidak bisa dilatih; muncul lewat modul peradaban.
	"roziq": {"nama": "Roziq", "hp": 500, "laju": 6.5, "serang": 25, "jangkauan": 1.6, "jeda": 1.0, "biaya": {}, "waktu": 0, "pop": 0, "asal": "", "zaman": 1, "pahlawan": true},
	"gajah_mada": {"nama": "Gajah Mada", "hp": 700, "laju": 5.5, "serang": 30, "jangkauan": 1.6, "jeda": 1.2, "biaya": {}, "waktu": 0, "pop": 0, "asal": "", "zaman": 1, "pahlawan": true},
}

## ukuran = sisi alas (meter); pop = tambahan batas penduduk.
const BANGUNAN := {
	"balai_kota": {"nama": "Balai Kota", "hp": 1500, "ukuran": 6.0, "biaya": {"kayu": 300, "batu": 200}, "waktu": 60, "pop": 10, "zaman": 1},
	"rumah": {"nama": "Rumah", "hp": 300, "ukuran": 3.0, "biaya": {"kayu": 50}, "waktu": 12, "pop": 10, "zaman": 1},
	"barak": {"nama": "Barak", "hp": 800, "ukuran": 5.0, "biaya": {"kayu": 150}, "waktu": 30, "pop": 0, "zaman": 1},
	"bengkel": {"nama": "Bengkel Perang", "hp": 900, "ukuran": 5.0, "biaya": {"kayu": 200, "batu": 100}, "waktu": 40, "pop": 0, "zaman": 3},
	"tembok": {"nama": "Tembok", "hp": 600, "ukuran": 2.0, "biaya": {"batu": 20}, "waktu": 6, "pop": 0, "zaman": 1},
	"menara": {"nama": "Menara Jaga", "hp": 700, "ukuran": 3.0, "biaya": {"batu": 120}, "waktu": 30, "pop": 0, "zaman": 2, "serang": 12, "jangkauan": 14.0, "jeda": 1.5},
	# Landmark: "zaman" = syarat membangun, "naik_ke" = zaman yang dicapai begitu rampung.
	# "bonus" pengali di Tim; "hasil" bahan per detik. Tidak untuk menu bangun biasa.
	"alun_alun": {"nama": "Alun-Alun Kadipaten", "hp": 2000, "ukuran": 6.0, "biaya": {"pangan": 400, "emas": 200}, "waktu": 60, "pop": 0, "zaman": 1, "landmark": true, "naik_ke": 2, "bonus": {"kumpul": 1.15}},
	"padepokan": {"nama": "Padepokan Joko Tingkir", "hp": 2000, "ukuran": 6.0, "biaya": {"pangan": 400, "emas": 200}, "waktu": 60, "pop": 0, "zaman": 1, "landmark": true, "naik_ke": 2, "bonus": {"latih": 1.2}},
	"pelabuhan_industri": {"nama": "Pelabuhan Industri", "hp": 2500, "ukuran": 6.0, "biaya": {"pangan": 600, "emas": 400, "batu": 200}, "waktu": 90, "pop": 0, "zaman": 2, "landmark": true, "naik_ke": 3, "bonus": {"biaya_bangunan": 0.85}},
	"pabrik_baja": {"nama": "Pabrik Baja", "hp": 2500, "ukuran": 6.0, "biaya": {"pangan": 600, "emas": 400, "batu": 200}, "waktu": 90, "pop": 0, "zaman": 2, "landmark": true, "naik_ke": 3, "bonus": {"serang": 1.15}},
	"reaktor": {"nama": "Reaktor Nusantara", "hp": 3000, "ukuran": 7.0, "biaya": {"pangan": 800, "emas": 600, "minyak": 300}, "waktu": 120, "pop": 0, "zaman": 3, "landmark": true, "naik_ke": 4, "hasil": {"uranium": 0.5}},
	"benteng_angkasa": {"nama": "Benteng Angkasa", "hp": 4000, "ukuran": 7.0, "biaya": {"pangan": 800, "emas": 600, "minyak": 300}, "waktu": 120, "pop": 0, "zaman": 3, "landmark": true, "naik_ke": 4, "bonus": {"hp_bangunan": 1.25}},
}

const ZAMAN: Array[String] = ["Zaman Rintisan", "Zaman Kadipaten", "Zaman Mesin", "Zaman Nuklir"]

## Riset mandiri di balai kota atau landmark; waktu dalam detik.
const RISET := {
	"irigasi": {"nama": "Irigasi Bengawan", "zaman": 1, "biaya": {"pangan": 100, "kayu": 100}, "waktu": 30, "bonus": {"kumpul": 1.15}},
	"latihan": {"nama": "Latihan Laskar", "zaman": 1, "biaya": {"pangan": 150, "emas": 50}, "waktu": 30, "bonus": {"latih": 1.2}},
	"baja": {"nama": "Senjata Baja", "zaman": 2, "biaya": {"pangan": 150, "emas": 150}, "waktu": 45, "bonus": {"serang": 1.15}},
	"beton": {"nama": "Beton Bertulang", "zaman": 2, "biaya": {"kayu": 200, "batu": 100}, "waktu": 45, "bonus": {"hp_bangunan": 1.2}},
	"medis": {"nama": "Tim Medis", "zaman": 2, "biaya": {"pangan": 200, "emas": 100}, "waktu": 40, "bonus": {"pulih": 1.5}},
	"kilang": {"nama": "Kilang Minyak", "zaman": 3, "biaya": {"emas": 250, "batu": 150}, "waktu": 50, "bonus": {"biaya_minyak": 0.85}},
	"prefab": {"nama": "Bangunan Pracetak", "zaman": 3, "biaya": {"kayu": 300, "emas": 200}, "waktu": 50, "bonus": {"biaya_bangunan": 0.85}},
	"nuklir": {"nama": "Program Nuklir", "zaman": 4, "biaya": {"emas": 500, "minyak": 200}, "waktu": 90, "hasil": {"uranium": 0.4}},
}

## Rudal nuklir: jeda antar peluncuran dan lama peringatan sebelum jatuh (detik).
const NUKLIR := {"biaya": {"uranium": 100, "emas": 200}, "jeda": 240.0, "jatuh": 10.0, "radius": 14.0, "luka": 1200.0}

const POP_MAKS := 100

## bonus = kunci pengubah di Tim (pengali); komoditas berlaku selama daerahnya dikuasai.
const DAERAH := {
	"lamongan": {"nama": "Lamongan", "komoditas": "Lele dan bandeng", "cerita": "Joko Tingkir", "bonus": {"latih": 1.25}, "warna": Color(0.1, 0.55, 0.3), "tetangga": ["tuban", "gresik", "bojonegoro", "jombang", "mojokerto"], "minyak": 0, "tingkat": 0, "bekal": {}, "khas": {"nama": "Tambak Lele", "info": "Tambak menghasilkan pangan terus-menerus."}},
	"tuban": {"nama": "Tuban", "komoditas": "Siwalan", "cerita": "Ranggalawe", "bonus": {"pulih": 2.0}, "warna": Color(0.15, 0.35, 0.75), "tetangga": ["lamongan", "bojonegoro"], "minyak": 600, "tingkat": 1, "bekal": {"pangan": 100, "kayu": 50}, "khas": {"nama": "Amuk Ranggalawe", "info": "Begitu bangunannya rusak parah, serangan naik 30%."}},
	"gresik": {"nama": "Gresik", "komoditas": "Semen", "cerita": "Nyai Ageng Pinatih", "bonus": {"hp_bangunan": 1.3}, "warna": Color(0.75, 0.65, 0.15), "tetangga": ["lamongan", "mojokerto"], "minyak": 600, "tingkat": 2, "bekal": {"batu": 150, "emas": 50}, "khas": {"nama": "Bandar Dagang", "info": "Pelabuhan dagang menghasilkan emas terus-menerus."}},
	"bojonegoro": {"nama": "Bojonegoro", "komoditas": "Jati", "cerita": "Angling Dharma", "bonus": {"biaya_bangunan": 0.8}, "warna": Color(0.5, 0.3, 0.12), "tetangga": ["lamongan", "tuban", "jombang"], "minyak": 2000, "tingkat": 3, "bekal": {"kayu": 150, "minyak": 100}, "khas": {"nama": "Aji Angling Dharma", "info": "Pasukan memulihkan diri perlahan."}},
	"jombang": {"nama": "Jombang", "komoditas": "Tebu", "cerita": "Kebo Kicak", "bonus": {"biaya_minyak": 0.75}, "warna": Color(0.35, 0.65, 0.2), "tetangga": ["lamongan", "bojonegoro", "mojokerto"], "minyak": 800, "tingkat": 4, "bekal": {"pangan": 200}, "khas": {"nama": "Seruduk Kebo Kicak", "info": "Pasukan lebih cepat dan lebih tahan."}},
	"mojokerto": {"nama": "Mojokerto", "komoditas": "Cor kuningan", "cerita": "Majapahit dan Gajah Mada", "bonus": {"serang": 1.2}, "warna": Color(0.7, 0.15, 0.1), "tetangga": ["lamongan", "gresik", "jombang"], "minyak": 1000, "tingkat": 5, "bekal": {"emas": 200}, "khas": {"nama": "Sumpah Palapa", "info": "Pasukan Bhayangkara datang berkala."}, "syarat": ["tuban", "gresik", "bojonegoro", "jombang"]},
}
