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
}

## ukuran = sisi alas (meter); pop = tambahan batas penduduk.
const BANGUNAN := {
	"balai_kota": {"nama": "Balai Kota", "hp": 1500, "ukuran": 6.0, "biaya": {"kayu": 300, "batu": 200}, "waktu": 60, "pop": 10, "zaman": 1},
	"rumah": {"nama": "Rumah", "hp": 300, "ukuran": 3.0, "biaya": {"kayu": 50}, "waktu": 12, "pop": 10, "zaman": 1},
	"barak": {"nama": "Barak", "hp": 800, "ukuran": 5.0, "biaya": {"kayu": 150}, "waktu": 30, "pop": 0, "zaman": 1},
	"bengkel": {"nama": "Bengkel Perang", "hp": 900, "ukuran": 5.0, "biaya": {"kayu": 200, "batu": 100}, "waktu": 40, "pop": 0, "zaman": 3},
	"tembok": {"nama": "Tembok", "hp": 600, "ukuran": 2.0, "biaya": {"batu": 20}, "waktu": 6, "pop": 0, "zaman": 1},
	"menara": {"nama": "Menara Jaga", "hp": 700, "ukuran": 3.0, "biaya": {"batu": 120}, "waktu": 30, "pop": 0, "zaman": 2, "serang": 12, "jangkauan": 14.0, "jeda": 1.5},
}

const POP_MAKS := 100

## bonus = kunci pengubah di Tim (pengali); komoditas berlaku selama daerahnya dikuasai.
const DAERAH := {
	"lamongan": {"nama": "Lamongan", "komoditas": "Lele dan bandeng", "cerita": "Joko Tingkir", "bonus": {"latih": 1.25}, "warna": Color(0.1, 0.55, 0.3), "tetangga": ["tuban", "gresik", "bojonegoro", "jombang", "mojokerto"], "minyak": 0, "tingkat": 0},
	"tuban": {"nama": "Tuban", "komoditas": "Siwalan", "cerita": "Ranggalawe", "bonus": {"pulih": 2.0}, "warna": Color(0.15, 0.35, 0.75), "tetangga": ["lamongan", "bojonegoro"], "minyak": 600, "tingkat": 1},
	"gresik": {"nama": "Gresik", "komoditas": "Semen", "cerita": "Nyai Ageng Pinatih", "bonus": {"hp_bangunan": 1.3}, "warna": Color(0.75, 0.65, 0.15), "tetangga": ["lamongan", "mojokerto"], "minyak": 600, "tingkat": 2},
	"bojonegoro": {"nama": "Bojonegoro", "komoditas": "Jati", "cerita": "Angling Dharma", "bonus": {"biaya_bangunan": 0.8}, "warna": Color(0.5, 0.3, 0.12), "tetangga": ["lamongan", "tuban", "jombang"], "minyak": 2000, "tingkat": 3},
	"jombang": {"nama": "Jombang", "komoditas": "Tebu", "cerita": "Kebo Kicak", "bonus": {"biaya_minyak": 0.75}, "warna": Color(0.35, 0.65, 0.2), "tetangga": ["lamongan", "bojonegoro", "mojokerto"], "minyak": 800, "tingkat": 4},
	"mojokerto": {"nama": "Mojokerto", "komoditas": "Cor kuningan", "cerita": "Majapahit dan Gajah Mada", "bonus": {"serang": 1.2}, "warna": Color(0.7, 0.15, 0.1), "tetangga": ["lamongan", "gresik", "jombang"], "minyak": 1000, "tingkat": 5},
}
