extends Modul
## Markas (tahap 3) dan tembok (tahap 7): mendirikan bangunan, melatih unit, naik tembok.

const TugasBangun := preload("res://skrip/modul/tugas_bangun.gd")

const ANTREAN_MAKS := 10
const UKURAN_KOTAK := 2.0  # tembok menempel ke petak ini supaya rapat

var _antrean := {}  # Bangunan -> Array berisi {"jenis", "maju", "biaya"}
var _usir: Array[Dictionary] = []  # menunggu navmesh dipanggang ulang


func pasang(dunia_permainan: Dunia, lapisan_ui: CanvasLayer) -> void:
	super.pasang(dunia_permainan, lapisan_ui)
	dunia.entitas_hilang.connect(_hilang)


# --- Mendirikan bangunan ----------------------------------------------------

func biaya_bangunan(pemilik: Tim, jenis: String) -> Dictionary:
	var hasil := {}
	var dasar: Dictionary = Data.BANGUNAN[jenis].biaya
	for k in dasar:
		hasil[k] = roundi(dasar[k] * pemilik.kali("biaya_bangunan"))
	return hasil


## Titik tempat bangunan akan benar-benar berdiri.
func tempel(jenis: String, titik: Vector3) -> Vector3:
	var petak := UKURAN_KOTAK if jenis == "tembok" else 1.0
	return Vector3(snappedf(titik.x, petak), 0.0, snappedf(titik.z, petak))


## Apakah tempatnya kosong (biaya tidak diperiksa).
func tempat_boleh(pemilik: Tim, jenis: String, titik: Vector3) -> bool:
	var ukuran: float = Data.BANGUNAN[jenis].ukuran
	var p := tempel(jenis, titik)
	var alas := Rect2(Vector2(p.x, p.z) - Vector2.ONE * ukuran * 0.5, Vector2.ONE * ukuran)
	var batas := Rect2(Vector2.ONE * -Peta.SETENGAH, Vector2.ONE * Peta.SETENGAH * 2.0)
	if not batas.encloses(alas):
		return false
	for r in dunia.peta.rintangan:
		if r.intersects(alas):
			return false
	for s in dunia.sumber:
		if TugasBangun.jarak_alas(alas, s.position) < s.radius + 0.3:
			return false
	for u in dunia.unit:
		if u.tim != pemilik and alas.has_point(Vector2(u.global_position.x, u.global_position.z)):
			return false
	return true


func dirikan(pemilik: Tim, jenis: String, titik: Vector3, pekerja: Array[Unit]) -> Bangunan:
	var b := _taruh(pemilik, jenis, titik)
	if b:
		_tugaskan(pekerja, pemilik, [b])
	return b


func _taruh(pemilik: Tim, jenis: String, titik: Vector3) -> Bangunan:
	if pemilik.zaman < Data.BANGUNAN[jenis].zaman or not tempat_boleh(pemilik, jenis, titik):
		return null
	if not pemilik.bayar(biaya_bangunan(pemilik, jenis)):
		return null
	var b := dunia.buat_bangunan(jenis, pemilik, tempel(jenis, titik), false)
	_usir.append({"alas": b.alas(), "frame": 3})
	return b


func _tugaskan(pekerja: Array[Unit], pemilik: Tim, sasaran: Array) -> void:
	for u in pekerja:
		if is_instance_valid(u) and u.hidup and u.tim == pemilik and u.jenis == "warga":
			u.beri_tugas(TugasBangun.new(sasaran))


# --- Melatih unit -----------------------------------------------------------

func biaya_latih(pemilik: Tim, jenis: String) -> Dictionary:
	var hasil: Dictionary = Data.UNIT[jenis].biaya.duplicate()
	if hasil.has("minyak"):
		hasil.minyak = roundi(hasil.minyak * pemilik.kali("biaya_minyak"))
	return hasil


func antrean(b: Bangunan) -> Array:
	return _antrean.get(b, [])


## Penduduk yang sedang dipesan di semua antrean milik tim.
func pop_antrean(pemilik: Tim) -> int:
	var jumlah := 0
	for b: Bangunan in _antrean:
		if b.tim == pemilik:
			for pesanan: Dictionary in _antrean[b]:
				jumlah += Data.UNIT[pesanan.jenis].pop
	return jumlah


func latih(b: Bangunan, jenis: String) -> bool:
	if not is_instance_valid(b) or not b.hidup or not b.selesai():
		return false
	var d: Dictionary = Data.UNIT[jenis]
	var pemilik := b.tim
	if d.asal != b.jenis or pemilik.zaman < d.zaman or antrean(b).size() >= ANTREAN_MAKS:
		return false
	if pemilik.pop + pop_antrean(pemilik) + d.pop > pemilik.pop_batas:
		return false
	var biaya := biaya_latih(pemilik, jenis)
	if not pemilik.bayar(biaya):
		return false
	if not _antrean.has(b):
		_antrean[b] = []
	_antrean[b].append({"jenis": jenis, "maju": 0.0, "biaya": biaya})
	return true


## Membatalkan pesanan terakhir; biayanya kembali.
func batal_latih(b: Bangunan) -> void:
	if antrean(b).is_empty():
		return
	_kembalikan(b.tim, _antrean[b].pop_back())
	if _antrean[b].is_empty():
		_antrean.erase(b)


func _kembalikan(pemilik: Tim, pesanan: Dictionary) -> void:
	for k in pesanan.biaya:
		pemilik.tambah(k, pesanan.biaya[k])


## "latih" adalah pengali laju: 1.25 berarti 25% lebih cepat.
func _majukan_latihan(delta: float) -> void:
	for b: Bangunan in _antrean.keys():
		var pesanan: Dictionary = _antrean[b][0]
		var d: Dictionary = Data.UNIT[pesanan.jenis]
		pesanan.maju = minf(1.0, pesanan.maju + delta * b.tim.kali("latih") / d.waktu)
		# Rumah hancur di tengah jalan: unit jadi tetap menunggu tempat.
		if pesanan.maju >= 1.0 and b.tim.pop + d.pop <= b.tim.pop_batas:
			_antrean[b].pop_front()
			if _antrean[b].is_empty():
				_antrean.erase(b)
			dunia.buat_unit(pesanan.jenis, b.tim, _titik_keluar(b))


## Di depan bangunan (sisi yang menghadap tengah peta), atau sisi lain bila terhalang.
func _titik_keluar(b: Bangunan) -> Vector3:
	var alas := b.alas()
	var depan := Vector3(b.position.x, 0, b.position.z - signf(b.position.z + 0.01) * 10.0)
	for i in 8:
		var calon := TugasBangun.titik_tepi(alas, depan, 1.0, i)
		if dunia.peta.titik_jalan(calon).distance_to(calon) < 1.0:
			return calon
	return TugasBangun.titik_tepi(alas, depan, 1.0)


func _hilang(e: Entitas) -> void:
	if not e is Bangunan:
		return
	var b := e as Bangunan
	for pesanan: Dictionary in antrean(b):
		_kembalikan(b.tim, pesanan)
	_antrean.erase(b)


# --- Tiap frame fisika ------------------------------------------------------

func _physics_process(delta: float) -> void:
	if dunia == null or dunia.berakhir:
		return
	_majukan_latihan(delta)
	for i in range(_usir.size() - 1, -1, -1):
		_usir[i].frame -= 1
		if _usir[i].frame <= 0:
			_keluarkan(_usir[i].alas)
			_usir.remove_at(i)


## Unit yang tertimpa alas bangunan baru disuruh keluar.
func _keluarkan(alas: Rect2) -> void:
	for u in dunia.unit:
		if alas.has_point(Vector2(u.global_position.x, u.global_position.z)):
			u.perintah_jalan(TugasBangun.titik_tepi(alas, u.global_position, 0.8))
