extends RefCounted
## Model 3D bangunan dan landmark. Pintu menghadap +z (ke arah kamera awal).
## Warna tim dipakai pada atap, bendera, dan hiasan.

const Rakit := preload("res://skrip/modul/rakit.gd")

const BATU := Color(0.64, 0.62, 0.57)
const BATU_GELAP := Color(0.44, 0.43, 0.41)
const KREM := Color(0.89, 0.83, 0.68)
const KAYU := Color(0.5, 0.33, 0.19)
const KAYU_TUA := Color(0.33, 0.21, 0.12)
const EMAS := Color(0.95, 0.78, 0.25)
const GELAP := Color(0.1, 0.1, 0.12)
const PUTIH := Color(0.94, 0.93, 0.9)
const BAJA := Color(0.52, 0.56, 0.62)
const BATA := Color(0.55, 0.25, 0.18)

static var _cache := {}


## Mesh bangunan (satu mesh banyak permukaan), dipakai bersama per jenis dan warna tim.
static func mesh(jenis: String, w: Color) -> ArrayMesh:
	var kunci := "%s/%s" % [jenis, w.to_html()]
	if not _cache.has(kunci):
		var r := Rakit.new(hash(jenis))
		match jenis:
			"balai_kota": _balai_kota(r, w)
			"rumah": _rumah(r, w)
			"barak": _barak(r, w)
			"bengkel": _bengkel(r, w)
			"tembok": _tembok(r, w)
			"menara": _menara(r, w)
			"alun_alun": _alun_alun(r, w)
			"padepokan": _padepokan(r, w)
			"pelabuhan_industri": _pelabuhan(r, w)
			"pabrik_baja": _pabrik(r, w)
			"reaktor": _reaktor(r, w)
			"benteng_angkasa": _benteng(r, w)
			_: r.kotak(Vector3.ZERO, Vector3(2, 2, 2), w)
		_cache[kunci] = r.ke_mesh()
	return _cache[kunci]


static func node(jenis: String, w: Color) -> MeshInstance3D:
	var m := MeshInstance3D.new()
	m.name = "Model"
	m.mesh = mesh(jenis, w)
	return m


## Iga-iga perancah yang tampil selama dibangun.
static func perancah(ukuran: float) -> ArrayMesh:
	var kunci := "perancah/%.1f" % ukuran
	if not _cache.has(kunci):
		var r := Rakit.new(3)
		var s := ukuran * 0.5 + 0.1
		var t := 3.2
		for sx in [-1.0, 1.0]:
			for sz in [-1.0, 1.0]:
				r.kotak(Vector3(sx * s, 0, sz * s), Vector3(0.12, t, 0.12), KAYU)
		for y in [1.0, 2.1, 3.0]:
			for sx in [-1.0, 1.0]:
				r.batang(Vector3(sx * s, y, -s), Vector3(sx * s, y, s), 0.08, KAYU.lightened(0.15))
			for sz in [-1.0, 1.0]:
				r.batang(Vector3(-s, y, sz * s), Vector3(s, y, sz * s), 0.08, KAYU.lightened(0.15))
		r.batang(Vector3(-s, 0.2, s), Vector3(s, 2.9, s), 0.06, KAYU)
		r.batang(Vector3(s, 0.2, -s), Vector3(-s, 2.9, -s), 0.06, KAYU)
		_cache[kunci] = r.ke_mesh()
	return _cache[kunci]


static func bendera(r: Rakit, pos: Vector3, tinggi: float, w: Color) -> void:
	r.silinder(pos, 0.05, 0.04, tinggi, 5, Color(0.8, 0.8, 0.82))
	r.bola(pos + Vector3(0, tinggi + 0.04, 0), 0.07, EMAS, 5, 3)
	r.kotak(pos + Vector3(0.43, tinggi - 0.62, 0), Vector3(0.8, 0.55, 0.03), w)
	r.kotak(pos + Vector3(0.43, tinggi - 0.4, 0.01), Vector3(0.8, 0.08, 0.03), EMAS)


static func _jendela(r: Rakit, pos: Vector3, lebar: float, tinggi: float, rot := Vector3.ZERO) -> void:
	r.kotak(pos, Vector3(lebar + 0.12, tinggi + 0.12, 0.05), KAYU_TUA, rot)
	r.mode = Rakit.CAHAYA
	r.kotak(pos + Vector3(0, 0.06, 0.03), Vector3(lebar, tinggi, 0.03), Color(1.0, 0.85, 0.5), rot)
	r.mode = Rakit.BIASA


# ---------------------------------------------------------------- bangunan dasar

static func _balai_kota(r: Rakit, w: Color) -> void:
	r.kotak(Vector3(0, 0, 0), Vector3(6, 0.45, 6), BATU_GELAP)
	for i in 3:  # tangga depan
		r.kotak(Vector3(0, 0.45 - i * 0.12, 2.65 + i * 0.1), Vector3(2.8 - i * 0.2, 0.12, 0.62 - i * 0.1), BATU)
	r.kotak(Vector3(0, 0.45, -0.4), Vector3(4.4, 2.2, 4.0), KREM)
	r.kotak(Vector3(0, 0.45, -0.4), Vector3(4.6, 0.25, 4.2), BATU)  # bingkai bawah
	for i in 6:  # tiang serambi
		r.silinder(Vector3(-2.0 + i * 0.8, 0.45, 2.35), 0.13, 0.11, 2.2, 6, PUTIH)
	r.kotak(Vector3(0, 2.62, 0.55), Vector3(4.8, 0.2, 3.5), w.darkened(0.15))  # atap serambi
	r.kotak(Vector3(0, 0.45, 1.6), Vector3(1.0, 1.6, 0.12), KAYU_TUA)  # pintu
	r.mode = Rakit.KILAP
	r.kotak(Vector3(0, 2.05, 1.62), Vector3(1.3, 0.08, 0.1), EMAS)
	r.mode = Rakit.BIASA
	_jendela(r, Vector3(-1.5, 1.2, 1.61), 0.55, 0.7)
	_jendela(r, Vector3(1.5, 1.2, 1.61), 0.55, 0.7)
	r.limas(Vector3(0, 2.82, -0.4), Vector2(5.6, 5.4), Vector2(3.2, 3.0), 1.1, w)
	r.kotak(Vector3(0, 3.9, -0.4), Vector3(2.6, 0.9, 2.4), KREM)
	_jendela(r, Vector3(0, 4.15, 0.82), 0.6, 0.5)
	r.limas(Vector3(0, 4.8, -0.4), Vector2(3.5, 3.3), Vector2(0.3, 0.3), 1.6, w.lightened(0.05))
	bendera(r, Vector3(0, 6.35, -0.4), 1.7, w)
	for sx in [-1.0, 1.0]:  # lampu taman
		r.silinder(Vector3(sx * 2.6, 0.45, 2.8), 0.05, 0.05, 1.0, 5, GELAP)
		r.mode = Rakit.CAHAYA
		r.bola(Vector3(sx * 2.6, 1.55, 2.8), 0.13, Color(1, 0.9, 0.6), 5, 3)
		r.mode = Rakit.BIASA


static func _rumah(r: Rakit, w: Color) -> void:
	r.kotak(Vector3(0, 0, 0), Vector3(2.8, 0.22, 2.8), BATU_GELAP)
	r.kotak(Vector3(0, 0.22, 0), Vector3(2.3, 1.25, 2.3), KREM)
	r.atap_pelana(Vector3(0, 1.45, 0), 3.1, 3.0, 1.15, w)
	r.kotak(Vector3(0, 0.22, 1.15), Vector3(0.55, 0.95, 0.07), KAYU_TUA)
	_jendela(r, Vector3(-0.7, 0.8, 1.16), 0.4, 0.4)
	_jendela(r, Vector3(1.16, 0.8, 0.0), 0.4, 0.4, Vector3(0, PI / 2, 0))
	r.kotak(Vector3(0.7, 1.9, -0.6), Vector3(0.32, 0.9, 0.32), BATA)
	r.kotak(Vector3(0, 0.22, 1.35), Vector3(1.1, 0.1, 0.4), BATU)  # teras


static func _barak(r: Rakit, w: Color) -> void:
	r.kotak(Vector3(0, 0, 0), Vector3(4.8, 0.3, 4.8), BATU_GELAP)
	r.kotak(Vector3(0, 0.3, -0.5), Vector3(4.3, 1.5, 3.0), KAYU)
	for i in 5:
		r.kotak(Vector3(-1.9 + i * 0.95, 0.3, 1.0), Vector3(0.14, 1.5, 0.14), KAYU_TUA)
	r.atap_pelana(Vector3(0, 1.8, -0.5), 3.9, 4.8, 1.3, w.darkened(0.1), Vector3(0, PI / 2, 0))
	r.kotak(Vector3(0, 0.3, 1.02), Vector3(1.0, 1.2, 0.08), KAYU_TUA)
	_jendela(r, Vector3(-1.5, 0.95, 1.03), 0.5, 0.45)
	_jendela(r, Vector3(1.5, 0.95, 1.03), 0.5, 0.45)
	for i in 3:  # rak tombak dan perisai
		var x := -1.8 + i * 0.4
		r.batang(Vector3(x, 0.3, 1.9), Vector3(x + 0.1, 2.0, 1.9), 0.05, KAYU)
		r.mode = Rakit.KILAP
		r.silinder_antara(Vector3(x + 0.1, 2.0, 1.9), Vector3(x + 0.12, 2.3, 1.9), 0.06, 0.0, 4, Color(0.8, 0.8, 0.85))
		r.mode = Rakit.BIASA
	r.kotak(Vector3(-1.4, 0.3, 1.9), Vector3(1.4, 0.1, 0.4), KAYU_TUA)
	r.kotak(Vector3(1.0, 0.3, 1.9), Vector3(0.1, 1.5, 0.1), KAYU)  # boneka latihan
	r.kotak(Vector3(1.0, 1.0, 1.9), Vector3(0.9, 0.1, 0.1), KAYU)
	r.bola(Vector3(1.0, 1.7, 1.9), 0.2, Color(0.75, 0.62, 0.35), 5, 3)
	r.kotak(Vector3(1.0, 0.7, 1.84), Vector3(0.4, 0.55, 0.1), w)
	bendera(r, Vector3(-2.2, 0.3, 2.0), 2.6, w)


static func _bengkel(r: Rakit, w: Color) -> void:
	r.kotak(Vector3(0, 0, 0), Vector3(4.8, 0.25, 4.8), BATU_GELAP)
	r.kotak(Vector3(0, 0.25, -0.5), Vector3(4.4, 2.0, 3.4), BAJA)
	r.kotak(Vector3(0, 0.25, 1.2), Vector3(2.4, 1.7, 0.1), GELAP)  # gerbang
	r.kotak(Vector3(0, 1.95, 1.22), Vector3(2.6, 0.3, 0.12), w)
	for i in 3:  # atap bergerigi
		r.limas(Vector3(0, 2.25, -1.7 + i * 1.2), Vector2(4.6, 1.2), Vector2(4.6, 0.2), 0.8, w.darkened(0.2), Vector3.ZERO, Vector2(0, 0.5))
	r.silinder(Vector3(1.7, 2.25, -1.6), 0.32, 0.26, 2.6, 8, BATA)
	r.silinder(Vector3(1.7, 4.8, -1.6), 0.3, 0.3, 0.12, 8, GELAP)
	r.mode = Rakit.KILAP  # roda gigi
	r.silinder_antara(Vector3(-1.7, 1.3, 1.26), Vector3(-1.7, 1.3, 1.36), 0.5, 0.5, 8, Color(0.85, 0.5, 0.15))
	for i in 8:
		var a := TAU * i / 8.0
		r.kotak_xf(Transform3D(Basis.from_euler(Vector3(0, 0, a)), Vector3(-1.7 + sin(a) * 0.55, 1.3 + cos(a) * 0.55, 1.32)), Vector3(0.18, 0.18, 0.1), Color(0.85, 0.5, 0.15))
	r.mode = Rakit.BIASA
	r.kotak(Vector3(-1.9, 0.25, 2.0), Vector3(0.8, 0.6, 0.8), KAYU)  # peti
	r.kotak(Vector3(-1.9, 0.85, 2.0), Vector3(0.6, 0.5, 0.6), KAYU.lightened(0.1))
	r.silinder(Vector3(1.8, 0.25, 2.0), 0.3, 0.3, 0.7, 7, Color(0.7, 0.2, 0.15))  # tong
	r.batang(Vector3(2.0, 0.25, 0.9), Vector3(2.0, 3.0, 0.9), 0.1, Color(0.9, 0.7, 0.15))  # derek
	r.batang(Vector3(2.0, 3.0, 0.9), Vector3(1.0, 3.0, 0.9), 0.1, Color(0.9, 0.7, 0.15))


static func _tembok(r: Rakit, w: Color) -> void:
	r.kotak(Vector3(0, 0, 0), Vector3(2.0, 1.0, 2.0), BATU_GELAP)
	r.kotak(Vector3(0, 1.0, 0), Vector3(2.0, 1.0, 2.0), BATU)
	r.kotak(Vector3(0, 1.0, 0), Vector3(2.04, 0.07, 2.04), BATU_GELAP.darkened(0.15))
	r.kotak(Vector3(0, 1.55, 0), Vector3(2.03, 0.1, 2.03), w)  # pita warna tim
	for s in [-0.93, 0.93]:  # pagar tepi
		r.kotak(Vector3(s, 2.0, 0), Vector3(0.14, 0.28, 2.0), BATU)
		r.kotak(Vector3(0, 2.0, s), Vector3(2.0, 0.28, 0.14), BATU)


static func _menara(r: Rakit, w: Color) -> void:
	r.kotak(Vector3(0, 0, 0), Vector3(2.8, 0.35, 2.8), BATU_GELAP)
	r.limas(Vector3(0, 0.35, 0), Vector2(2.4, 2.4), Vector2(1.9, 1.9), 3.3, BATU)
	for i in 3:
		r.kotak(Vector3(0, 0.6 + i * 1.0, 1.02 - i * 0.04), Vector3(0.12, 0.45, 0.08), GELAP)
	r.kotak(Vector3(0, 1.8, 0.9), Vector3(2.0, 0.1, 0.1), w)
	r.kotak(Vector3(0, 3.65, 0), Vector3(2.9, 0.3, 2.9), BATU_GELAP)
	for i in 8:
		var a := TAU * i / 8.0
		r.kotak(Vector3(sin(a) * 1.25, 3.95, cos(a) * 1.25), Vector3(0.5, 0.45, 0.5), BATU, Vector3(0, a, 0))
	for sx in [-0.85, 0.85]:
		for sz in [-0.85, 0.85]:
			r.silinder(Vector3(sx, 3.95, sz), 0.07, 0.07, 1.1, 5, KAYU)
	r.limas(Vector3(0, 5.0, 0), Vector2(2.5, 2.5), Vector2(0.2, 0.2), 1.0, w)
	r.mode = Rakit.KILAP  # busur kepung
	r.batang(Vector3(-0.6, 4.55, -0.1), Vector3(0.6, 4.55, -0.1), 0.06, GELAP)
	r.batang(Vector3(0, 4.55, 0.4), Vector3(0, 4.55, -0.9), 0.07, LOGAM_TUA())
	r.mode = Rakit.BIASA


static func LOGAM_TUA() -> Color:
	return Color(0.4, 0.4, 0.44)


# ---------------------------------------------------------------- landmark

static func _alun_alun(r: Rakit, w: Color) -> void:
	r.kotak(Vector3(0, 0, 0), Vector3(6, 0.2, 6), Color(0.76, 0.73, 0.63))
	for s in [-2.85, 2.85]:  # pagar rendah, depan terbuka
		r.kotak(Vector3(s, 0.2, 0), Vector3(0.25, 0.5, 6), BATU)
	r.kotak(Vector3(0, 0.2, -2.85), Vector3(6, 0.5, 0.25), BATU)
	for s in [-1.0, 1.0]:  # gapura
		r.kotak(Vector3(s * 1.0, 0.2, 2.8), Vector3(0.5, 2.3, 0.5), BATU)
		r.limas(Vector3(s * 1.0, 2.5, 2.8), Vector2(0.6, 0.6), Vector2(0.1, 0.1), 0.5, w)
	r.kotak(Vector3(0, 2.0, 2.8), Vector3(1.6, 0.4, 0.4), EMAS)
	r.kotak(Vector3(0, 0.2, -0.3), Vector3(3.4, 0.4, 3.4), BATU)  # pendopo
	for sx in [-1.35, 1.35]:
		for sz in [-1.65, 1.05]:
			r.silinder(Vector3(sx, 0.6, sz), 0.14, 0.12, 2.5, 6, KAYU_TUA)
	r.limas(Vector3(0, 3.0, -0.3), Vector2(4.6, 4.6), Vector2(2.2, 2.2), 0.9, w)
	r.limas(Vector3(0, 3.9, -0.3), Vector2(2.3, 2.3), Vector2(0.3, 0.3), 1.1, w.lightened(0.08))
	r.mode = Rakit.KILAP
	r.bola(Vector3(0, 5.1, -0.3), 0.18, EMAS, 6, 4)
	r.silinder(Vector3(2.3, 0.2, 2.3), 0.35, 0.12, 3.8, 6, EMAS)  # tugu
	r.bola(Vector3(2.3, 4.1, 2.3), 0.2, EMAS, 5, 3)
	r.mode = Rakit.BIASA
	for sx in [-2.0, 2.0]:  # beringin
		r.silinder(Vector3(sx, 0.2, -2.1), 0.3, 0.2, 2.2, 6, Color(0.36, 0.26, 0.17))
		r.bola(Vector3(sx, 3.0, -2.1), 1.1, Color(0.14, 0.38, 0.17), 7, 4, Vector3(1, 0.8, 1))
		r.bola(Vector3(sx + 0.5, 3.5, -2.0), 0.8, Color(0.2, 0.46, 0.2), 6, 3)


static func _padepokan(r: Rakit, w: Color) -> void:
	r.kotak(Vector3(0, 0, 0), Vector3(6, 0.3, 6), BATU_GELAP)
	r.kotak(Vector3(0, 0.3, 0), Vector3(5.0, 0.3, 5.0), BATU)
	r.kotak(Vector3(0, 0.6, -0.4), Vector3(3.4, 1.7, 3.2), KAYU)
	for i in 5:
		r.silinder(Vector3(-1.7 + i * 0.85, 0.6, 1.5), 0.12, 0.12, 1.9, 6, KAYU_TUA)
	r.kotak(Vector3(0, 0.6, 1.2), Vector3(0.9, 1.4, 0.1), KAYU_TUA)
	r.limas(Vector3(0, 2.3, -0.4), Vector2(5.0, 4.8), Vector2(3.4, 3.2), 0.9, w)
	r.kotak(Vector3(0, 3.15, -0.4), Vector3(2.8, 0.5, 2.6), KAYU)
	r.limas(Vector3(0, 3.65, -0.4), Vector2(3.8, 3.6), Vector2(2.2, 2.2), 0.8, w.lightened(0.05))
	r.kotak(Vector3(0, 4.4, -0.4), Vector3(1.8, 0.5, 1.8), KAYU)
	r.limas(Vector3(0, 4.85, -0.4), Vector2(2.6, 2.6), Vector2(0.2, 0.2), 1.3, w.lightened(0.1))
	r.mode = Rakit.KILAP
	r.bola(Vector3(0, 6.3, -0.4), 0.16, EMAS, 5, 3)
	r.mode = Rakit.BIASA
	for i in 5:  # tonggak latihan
		var x := -2.3 + i * 0.55
		r.silinder(Vector3(x, 0.3, 2.45), 0.1, 0.1, 0.7 + (i % 3) * 0.35, 6, KAYU)
	for sx in [-1.0, 1.0]:  # gong
		r.kotak(Vector3(sx * 2.45, 0.3, -0.6), Vector3(0.12, 2.1, 0.12), KAYU_TUA)
	r.kotak(Vector3(2.45, 2.3, -0.6), Vector3(0.12, 0.12, 0.1), KAYU_TUA)
	r.mode = Rakit.KILAP
	r.silinder_antara(Vector3(-2.45, 1.45, -0.7), Vector3(-2.45, 1.45, -0.55), 0.45, 0.45, 8, EMAS)
	r.mode = Rakit.BIASA
	r.kotak(Vector3(-2.45, 2.3, -0.6), Vector3(0.12, 0.12, 0.1), KAYU_TUA)


static func _pelabuhan(r: Rakit, w: Color) -> void:
	r.kotak(Vector3(0, 0, 0), Vector3(6, 0.25, 6), Color(0.32, 0.34, 0.37))
	r.kotak(Vector3(-0.9, 0.25, -1.3), Vector3(3.8, 2.3, 3.0), Color(0.45, 0.55, 0.62))
	r.atap_pelana(Vector3(-0.9, 2.55, -1.3), 3.8, 3.4, 0.9, w.darkened(0.2), Vector3(0, PI / 2, 0))
	r.kotak(Vector3(-0.9, 0.25, 0.2), Vector3(2.0, 1.7, 0.1), GELAP)
	var warna_peti := [Color(0.75, 0.2, 0.15), Color(0.2, 0.4, 0.7), Color(0.9, 0.6, 0.15), w]
	for i in 4:
		var lantai := i % 2
		var kolom := i / 2
		r.kotak(Vector3(1.9 + kolom * 0.0, 0.25 + lantai * 0.75, -1.7 + kolom * 1.9), Vector3(1.25, 0.72, 2.6) if false else Vector3(1.25, 0.72, 1.7), warna_peti[i])
	r.kotak(Vector3(-2.3, 0.25, 1.8), Vector3(1.2, 0.72, 1.7), warna_peti[2])
	for sz in [2.4]:  # kran portal
		for sx in [-2.6, 2.6]:
			r.kotak(Vector3(sx, 0.25, sz), Vector3(0.22, 4.4, 0.22), Color(0.95, 0.75, 0.1))
		r.kotak(Vector3(0, 4.65, sz), Vector3(5.6, 0.28, 0.35), Color(0.95, 0.75, 0.1))
		r.kotak(Vector3(0, 4.35, sz), Vector3(0.6, 0.3, 0.6), w)
		r.batang(Vector3(0, 4.3, sz), Vector3(0, 2.4, sz), 0.04, GELAP)
		r.kotak(Vector3(0, 2.1, sz - 0.4), Vector3(0.7, 0.3, 0.7), warna_peti[1])
	r.mode = Rakit.CAHAYA
	r.bola(Vector3(-2.9, 2.6, -2.9), 0.15, Color(1, 0.6, 0.2), 5, 3)
	r.mode = Rakit.BIASA


static func _pabrik(r: Rakit, w: Color) -> void:
	r.kotak(Vector3(0, 0, 0), Vector3(6, 0.25, 6), Color(0.3, 0.3, 0.32))
	r.kotak(Vector3(0, 0.25, -0.6), Vector3(5.2, 2.4, 3.8), Color(0.45, 0.3, 0.25))
	for i in 4:
		r.limas(Vector3(0, 2.65, -2.1 + i * 1.0), Vector2(5.4, 1.0), Vector2(5.4, 0.15), 0.8, w.darkened(0.25), Vector3.ZERO, Vector2(0, 0.42))
	for i in 3:
		var x := -1.8 + i * 1.8
		var h := 4.6 + (i % 2) * 1.2
		r.silinder(Vector3(x, 0.25, -2.1), 0.42, 0.3, h, 8, BATA)
		r.silinder(Vector3(x, 0.25 + h * 0.55, -2.1), 0.36, 0.36, 0.2, 8, w)
		r.mode = Rakit.CAHAYA
		r.silinder(Vector3(x, 0.25 + h, -2.1), 0.3, 0.3, 0.06, 8, Color(1, 0.5, 0.15))
		r.mode = Rakit.BIASA
	r.kotak(Vector3(0, 0.25, 1.32), Vector3(2.2, 1.6, 0.12), GELAP)
	r.mode = Rakit.CAHAYA
	r.kotak(Vector3(0, 0.5, 1.4), Vector3(1.7, 1.0, 0.05), Color(1.0, 0.55, 0.15))
	r.mode = Rakit.KILAP
	r.silinder_antara(Vector3(-2.7, 2.4, 1.4), Vector3(2.7, 2.4, 1.4), 0.15, 0.15, 6, BAJA)
	r.silinder_antara(Vector3(-2.7, 1.9, 1.4), Vector3(2.7, 1.9, 1.4), 0.1, 0.1, 6, Color(0.8, 0.4, 0.15))
	for i in 4:  # tumpukan batang baja
		for j in 3 - i / 2:
			r.silinder_antara(Vector3(2.0 + j * 0.3 - i * 0.0, 0.5 + (i % 2) * 0.25, 1.9 + i * 0.0), Vector3(2.0 + j * 0.3, 0.5 + (i % 2) * 0.25, 2.8), 0.12, 0.12, 5, Color(0.7, 0.73, 0.78))
	r.mode = Rakit.BIASA
	r.kotak(Vector3(-2.2, 0.25, 2.0), Vector3(1.2, 0.5, 1.0), Color(0.3, 0.25, 0.22))


static func _reaktor(r: Rakit, w: Color) -> void:
	r.kotak(Vector3(0, 0, 0), Vector3(7, 0.3, 7), Color(0.55, 0.56, 0.58))
	r.tabung_pinggang(Vector3(-1.7, 0.3, -1.3), [1.9, 1.3, 1.55], 6.0, 10, Color(0.78, 0.78, 0.76))
	r.silinder(Vector3(-1.7, 0.3 + 5.8, -1.3), 1.55, 1.55, 0.2, 10, GELAP)
	r.silinder(Vector3(-1.7, 0.3 + 1.4, -1.3), 1.55, 1.55, 0.2, 10, w)
	r.silinder(Vector3(2.0, 0.3, 0.9), 1.6, 1.6, 1.7, 10, Color(0.85, 0.85, 0.82))  # kubah kungkung
	r.kubah(Vector3(2.0, 2.0, 0.9), 1.6, Color(0.82, 0.83, 0.8), 10, 3)
	r.mode = Rakit.CAHAYA
	r.silinder(Vector3(2.0, 1.2, 0.9), 1.64, 1.64, 0.16, 10, Color(0.3, 1.0, 0.4))
	r.kotak(Vector3(-2.7, 0.3, 2.3), Vector3(2.2, 0.08, 0.5), Color(0.3, 1.0, 0.4))
	r.mode = Rakit.BIASA
	r.kotak(Vector3(-1.2, 0.3, 2.3), Vector3(3.2, 1.6, 2.0), Color(0.6, 0.62, 0.64))  # ruang kendali
	r.kotak(Vector3(-1.2, 1.9, 2.3), Vector3(3.4, 0.2, 2.2), w)
	_jendela(r, Vector3(-1.9, 1.1, 3.31), 0.8, 0.5)
	_jendela(r, Vector3(-0.5, 1.1, 3.31), 0.8, 0.5)
	r.mode = Rakit.KILAP
	r.silinder_antara(Vector3(-1.7, 1.0, -0.1), Vector3(2.0, 1.0, 0.9), 0.2, 0.2, 6, BAJA)
	r.silinder_antara(Vector3(-1.7, 2.1, 1.7), Vector3(-1.7, 1.0, 1.7), 0.12, 0.12, 6, BAJA)
	r.mode = Rakit.BIASA
	r.kotak(Vector3(2.8, 0.3, -2.6), Vector3(1.8, 0.9, 1.4), Color(0.45, 0.47, 0.5))  # gardu


static func _benteng(r: Rakit, w: Color) -> void:
	r.limas(Vector3(0, 0, 0), Vector2(7, 7), Vector2(5.6, 5.6), 1.3, BAJA.darkened(0.15))
	r.kotak(Vector3(0, 1.3, 0), Vector3(5.6, 0.2, 5.6), BAJA)
	r.mode = Rakit.CAHAYA
	r.kotak(Vector3(0, 0.4, 3.0), Vector3(3.0, 0.1, 0.4), Color(0.3, 0.8, 1.0))
	r.mode = Rakit.KILAP
	r.silinder(Vector3(0, 1.5, 0), 1.5, 1.2, 3.8, 8, BAJA.lightened(0.1))
	r.silinder(Vector3(0, 5.3, 0), 1.4, 1.4, 0.25, 8, w)
	r.mode = Rakit.CAHAYA
	for i in 8:
		var a := TAU * i / 8.0
		r.kotak(Vector3(sin(a) * 1.46, 2.2, cos(a) * 1.46), Vector3(0.22, 2.4, 0.1), Color(0.3, 0.8, 1.0), Vector3(0, a, 0))
	r.mode = Rakit.KILAP
	r.silinder(Vector3(0, 5.55, 0), 0.15, 0.1, 1.2, 6, BAJA)
	r.kubah(Vector3(0, 6.6, 0), 0.9, Color(0.9, 0.92, 0.95), 10, 3, Vector3(1, 0.5, 1), Vector3(-0.7, 0, 0.2))  # piringan radar
	r.silinder_antara(Vector3(0, 6.6, 0), Vector3(0.2, 7.5, -0.5), 0.04, 0.04, 4, GELAP)
	r.bola(Vector3(0.2, 7.55, -0.5), 0.08, Color(1, 0.3, 0.2), 4, 3)
	for sx in [-1.0, 1.0]:  # silo rudal
		for sz in [-1.0, 1.0]:
			r.silinder(Vector3(sx * 2.3, 1.5, sz * 2.3), 0.75, 0.75, 0.7, 8, BAJA.darkened(0.2))
			r.silinder(Vector3(sx * 2.3, 2.2, sz * 2.3), 0.4, 0.4, 0.9, 7, PUTIH)
			r.silinder(Vector3(sx * 2.3, 3.1, sz * 2.3), 0.4, 0.0, 0.7, 7, w)
	r.mode = Rakit.BIASA
