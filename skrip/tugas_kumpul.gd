class_name TugasKumpul
extends Tugas
## Warga bolak-balik: ambil dari sumber, setor ke balai kota timnya, kembali.

const LAJU := 1.0  # bahan per detik, sebelum pengubah "kumpul"
const MUATAN := 10
const JARAK_AMBIL := 1.5  # dari tepi sumber
const JARAK_SETOR := 1.5  # dari sisi alas balai kota
const BATAS_COBA := 4  # gagal mendekat sebanyak ini: ganti sumber

var dunia: Dunia
var sumber: SumberDaya
var bahan := ""
var muatan := 0

var _titik_sumber := Vector3.ZERO
var _menyetor := false
var _porsi := 0.0
var _diperintah := false
var _coba := 0
var _lewati: Array[SumberDaya] = []  # tidak bisa didekati


func _init(dunia_permainan: Dunia, tujuan: SumberDaya) -> void:
	dunia = dunia_permainan
	sumber = tujuan
	bahan = tujuan.bahan
	_titik_sumber = tujuan.position


func jalankan(u: Unit, delta: float) -> bool:
	if _menyetor:
		_setor(u)
		return true
	if not _masih_ada(sumber):
		sumber = _sumber_terdekat()
		_lupakan_jalan()
		if sumber == null:
			_menyetor = muatan > 0  # antar sisa muatan dulu
			return _menyetor
		_titik_sumber = sumber.position
	if muatan >= MUATAN:
		_menyetor = true
		_lupakan_jalan()
	elif _datar(u.global_position - sumber.global_position).length() <= sumber.radius + JARAK_AMBIL:
		_tiba(u)
		_porsi += LAJU * u.tim.kali("kumpul") * delta
		var n := mini(int(_porsi), MUATAN - muatan)
		if n > 0:
			_porsi -= n
			muatan += sumber.ambil(n)
	else:
		var arah := _datar(u.global_position - sumber.global_position).normalized()
		_dekati(u, sumber.global_position + arah * (sumber.radius + 0.3))
		if _coba > BATAS_COBA:
			_lewati.append(sumber)
			sumber = null
	return true


func _setor(u: Unit) -> void:
	var balai := _balai_terdekat(u)
	if balai == null:
		return  # tunggu sampai ada balai kota yang jadi
	var alas := balai.alas()
	var p := Vector2(u.global_position.x, u.global_position.z)
	var tepi := p.clamp(alas.position, alas.end)
	if p.distance_to(tepi) <= JARAK_SETOR:
		_tiba(u)
		u.tim.tambah(bahan, muatan)
		muatan = 0
		_menyetor = false
	else:
		var dekat := p.clamp(alas.position - Vector2.ONE * 0.6, alas.end + Vector2.ONE * 0.6)
		_dekati(u, Vector3(dekat.x, 0, dekat.y))


## Perintahkan jalan sekali; ulangi (agak bergeser) bila unit berhenti sebelum sampai.
func _dekati(u: Unit, tujuan: Vector3) -> void:
	if _diperintah and u.berjalan:
		return
	if _diperintah:
		_coba += 1
		tujuan += Vector3(1.0, 0, 0).rotated(Vector3.UP, _coba * 2.4)
	_diperintah = true
	u.perintah_jalan(tujuan)


func _tiba(u: Unit) -> void:
	if u.berjalan:
		u.berhenti()
	_lupakan_jalan()


func _lupakan_jalan() -> void:
	_diperintah = false
	_coba = 0


func _masih_ada(s: Variant) -> bool:
	return is_instance_valid(s) and s.isi > 0


func _sumber_terdekat() -> SumberDaya:
	var hasil: SumberDaya = null
	var terbaik := INF
	for s in dunia.sumber:
		if s.bahan == bahan and _masih_ada(s) and s not in _lewati:
			var d := s.position.distance_squared_to(_titik_sumber)
			if d < terbaik:
				terbaik = d
				hasil = s
	return hasil


func _balai_terdekat(u: Unit) -> Bangunan:
	var hasil: Bangunan = null
	var terbaik := INF
	for b in dunia.bangunan:
		if b.jenis == "balai_kota" and b.tim == u.tim and b.hidup and b.selesai():
			var d := b.global_position.distance_squared_to(u.global_position)
			if d < terbaik:
				terbaik = d
				hasil = b
	return hasil


func _datar(v: Vector3) -> Vector3:
	return Vector3(v.x, 0.0, v.z)
