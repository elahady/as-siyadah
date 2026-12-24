extends Tugas
## Warga membangun (atau memperbaiki) satu per satu bangunan di daftarnya, mulai dari yang terdekat.

const JANGKAUAN := 1.8  # dari tepi alas
const JARAK_DIRI := 0.8  # tujuan berdiri, di luar alas
const PERCOBAAN_MAKS := 8
const LAJU_PERBAIKAN := 0.5  # kali laju membangun

var _daftar := []  # Bangunan; isinya bisa sudah dihapus
var _sasaran: Variant = null
var _percobaan := 0


func _init(daftar: Array) -> void:
	_daftar = daftar.duplicate()


static func perlu_dikerjakan(b: Variant) -> bool:
	return is_instance_valid(b) and b.hidup and (not b.selesai() or b.hp < b.hp_maks)


## Jarak di bidang tanah dari titik ke alas (0 bila di dalamnya).
static func jarak_alas(alas: Rect2, titik: Vector3) -> float:
	var p := Vector2(titik.x, titik.z)
	return p.distance_to(p.clamp(alas.position, alas.end))


## Titik di luar alas ke arah "dari"; "putaran" > 0 mencoba sisi lain.
static func titik_tepi(alas: Rect2, dari: Vector3, jarak: float, putaran := 0) -> Vector3:
	var tengah := alas.get_center()
	var arah := Vector2(dari.x, dari.z) - tengah
	if arah.length() < 0.01:
		arah = Vector2.DOWN
	arah = arah.rotated(putaran * PI / 4.0)
	var setengah := alas.size * 0.5 + Vector2.ONE * jarak
	var skala := minf(setengah.x / maxf(absf(arah.x), 0.001), setengah.y / maxf(absf(arah.y), 0.001))
	var p := tengah + arah * skala
	return Vector3(p.x, 0.0, p.y)


func jalankan(unit: Unit, delta: float) -> bool:
	if not perlu_dikerjakan(_sasaran):
		_sasaran = _terdekat(unit)
		_percobaan = 0
		if _sasaran == null:
			unit.berhenti()
			return false
		if jarak_alas(_sasaran.alas(), unit.global_position) > JANGKAUAN:
			unit.perintah_jalan(titik_tepi(_sasaran.alas(), unit.global_position, JARAK_DIRI))
	var b: Bangunan = _sasaran
	var alas := b.alas()
	var di_dalam := alas.grow(-0.05).has_point(Vector2(unit.global_position.x, unit.global_position.z))
	if not di_dalam and jarak_alas(alas, unit.global_position) <= JANGKAUAN:
		if unit.berjalan:
			unit.berhenti()
		_percobaan = 0
		var waktu: float = Data.BANGUNAN[b.jenis].waktu
		if b.selesai():
			b.pulihkan(b.hp_maks * delta * LAJU_PERBAIKAN / waktu)
		else:
			b.bangun(delta / waktu)
	elif not unit.berjalan:
		_percobaan += 1
		if _percobaan > PERCOBAAN_MAKS:  # tidak terjangkau: lewati
			_daftar.erase(_sasaran)
			_sasaran = null
		else:
			unit.perintah_jalan(titik_tepi(alas, unit.global_position, JARAK_DIRI, _percobaan - 1))
	return true


func _terdekat(unit: Unit) -> Variant:
	var hasil: Variant = null
	var terbaik := INF
	for b in _daftar:
		if perlu_dikerjakan(b):
			var d := jarak_alas(b.alas(), unit.global_position)
			if d < terbaik:
				terbaik = d
				hasil = b
	return hasil
