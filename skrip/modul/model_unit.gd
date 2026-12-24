extends RefCounted
## Model 3D unit buatan sendiri dari kode. Tiap jenis punya bentuk dan perlengkapan sendiri,
## termasuk dua pahlawan. Mesh disimpan per (jenis, warna tim) dan dipakai bersama.

const Rakit := preload("res://skrip/modul/rakit.gd")

const KULIT := Color(0.86, 0.66, 0.5)
const GELAP := Color(0.13, 0.13, 0.15)
const LOGAM := Color(0.78, 0.8, 0.84)
const EMAS := Color(0.95, 0.78, 0.25)
const KAYU := Color(0.45, 0.3, 0.17)

## Skala model tiap jenis (pahlawan lebih besar).
const SKALA := {"roziq": 1.22, "gajah_mada": 1.32}

static var _cache := {}


## Pohon node untuk satu unit. Bagian bernama: Badan, KakiK, KakiN, LenganK, LenganN,
## Karung, Laras, RodaK, RodaN (sesuai jenisnya). Meta "tipe": "manusia" atau "kendaraan".
static func buat(jenis: String, warna: Color) -> Node3D:
	var kunci := "%s/%s" % [jenis, warna.to_html()]
	if not _cache.has(kunci):
		_cache[kunci] = _rakit(jenis, warna)
	var data: Dictionary = _cache[kunci]
	var akar := Node3D.new()
	akar.name = "Wujud"
	akar.set_meta("tipe", data.tipe)
	akar.set_meta("sudut_k", data.get("sudut_k", 0.0))
	akar.set_meta("sudut_n", data.get("sudut_n", 0.0))
	akar.set_meta("gaya", data.get("gaya", "tebas"))
	for bagian: Dictionary in data.bagian:
		var simpul: Node3D
		if bagian.mesh == null:
			simpul = Node3D.new()
		else:
			var m := MeshInstance3D.new()
			m.mesh = bagian.mesh
			simpul = m
		simpul.name = bagian.nama
		simpul.position = bagian.pos
		akar.add_child(simpul)
	if SKALA.has(jenis):
		akar.scale = Vector3.ONE * SKALA[jenis]
	return akar


static func _bagian(nama: String, mesh: Mesh, pos: Vector3) -> Dictionary:
	return {"nama": nama, "mesh": mesh, "pos": pos}


static func _rakit(jenis: String, w: Color) -> Dictionary:
	if jenis == "tank":
		return _tank(w)
	if jenis == "meriam":
		return _meriam(w)
	return _manusia(jenis, w)


# ---------------------------------------------------------------- manusia

static func _manusia(jenis: String, w: Color) -> Dictionary:
	var baju := w
	var celana := Color(0.2, 0.22, 0.3)
	match jenis:
		"warga":
			baju = w.lightened(0.5)
			celana = Color(0.38, 0.3, 0.2)
		"prajurit":
			celana = Color(0.2, 0.24, 0.17)
		"penembak":
			baju = w.darkened(0.2)
			celana = Color(0.16, 0.18, 0.22)
		"roziq":
			baju = Color(0.95, 0.94, 0.9)
			celana = Color(0.12, 0.12, 0.17)
		"gajah_mada":
			baju = Color(0.55, 0.1, 0.12)
			celana = Color(0.15, 0.2, 0.4)

	# --- badan (tidak bergerak): dada, kepala, perlengkapan
	var b := Rakit.new(21)
	b.kotak(Vector3(0, 0.75, 0), Vector3(0.5, 0.6, 0.3), baju)
	b.kotak(Vector3(0, 0.72, 0), Vector3(0.53, 0.09, 0.33), GELAP)
	b.kotak(Vector3(0, 1.3, 0), Vector3(0.62, 0.1, 0.28), baju.darkened(0.12))  # bahu
	b.bola(Vector3(0, 1.52, 0), 0.17, KULIT, 6, 4)
	b.kotak(Vector3(0, 1.38, -0.02), Vector3(0.1, 0.07, 0.1), KULIT)  # leher
	var punya_karung := false
	match jenis:
		"warga":
			b.silinder(Vector3(0, 1.6, 0), 0.4, 0.0, 0.17, 8, Color(0.85, 0.74, 0.38))
			b.kotak(Vector3(0, 0.78, -0.16), Vector3(0.4, 0.5, 0.03), Color(0.35, 0.25, 0.15))  # celemek
			punya_karung = true
		"prajurit":
			b.kubah(Vector3(0, 1.52, 0), 0.2, Color(0.28, 0.33, 0.24), 7, 3)
			b.kotak(Vector3(0, 0.85, -0.14), Vector3(0.4, 0.4, 0.1), w.darkened(0.3))  # pelindung dada
			b.kotak(Vector3(-0.3, 1.33, 0), Vector3(0.18, 0.1, 0.3), w.lightened(0.1))
			b.kotak(Vector3(0.3, 1.33, 0), Vector3(0.18, 0.1, 0.3), w.lightened(0.1))
		"penembak":
			b.kubah(Vector3(0, 1.53, 0), 0.19, Color(0.2, 0.22, 0.2), 7, 3)
			b.kotak(Vector3(0, 1.52, -0.17), Vector3(0.3, 0.07, 0.05), Color(0.1, 0.35, 0.55))  # kacamata
			b.kotak(Vector3(0, 0.82, 0.19), Vector3(0.36, 0.45, 0.16), Color(0.25, 0.26, 0.2))  # ransel
			b.kotak(Vector3(0, 0.95, -0.15), Vector3(0.34, 0.1, 0.05), Color(0.3, 0.3, 0.25))  # magasin
		"roziq":
			b.silinder(Vector3(0, 1.62, 0), 0.155, 0.135, 0.12, 8, GELAP)  # peci
			b.mode = Rakit.KILAP
			b.kotak(Vector3(0, 0.38, 0.17), Vector3(0.58, 0.95, 0.04), EMAS)  # jubah
			b.batang(Vector3(-0.27, 1.32, -0.17), Vector3(0.27, 0.78, -0.17), 0.07, Color(0.8, 0.1, 0.1))
			b.mode = Rakit.BIASA
			b.kotak(Vector3(0, 0.68, -0.16), Vector3(0.18, 0.06, 0.04), EMAS)
		"gajah_mada":
			b.mode = Rakit.KILAP
			b.silinder(Vector3(0, 1.62, 0), 0.15, 0.2, 0.15, 8, EMAS)  # mahkota
			for i in 4:
				var a := TAU * i / 4.0
				b.silinder(Vector3(sin(a) * 0.17, 1.76, cos(a) * 0.17), 0.04, 0.0, 0.12, 4, EMAS)
			b.kotak(Vector3(-0.34, 1.32, 0), Vector3(0.2, 0.14, 0.34), EMAS)
			b.kotak(Vector3(0.34, 1.32, 0), Vector3(0.2, 0.14, 0.34), EMAS)
			b.mode = Rakit.BIASA
			b.limas(Vector3(0, 0.3, 0), Vector2(0.62, 0.44), Vector2(0.52, 0.34), 0.5, Color(0.9, 0.9, 0.85))  # kain
			b.kotak(Vector3(0, 0.3, 0.19), Vector3(0.6, 1.0, 0.05), Color(0.35, 0.05, 0.08))  # jubah
			b.kotak(Vector3(0, 1.0, -0.16), Vector3(0.36, 0.3, 0.04), Color(0.9, 0.9, 0.85))

	# --- kaki (satu mesh, dipasang dua kali)
	var k := Rakit.new(22)
	k.kotak(Vector3(0, -0.75, 0), Vector3(0.2, 0.75, 0.22), celana)
	k.kotak(Vector3(0, -0.77, -0.03), Vector3(0.23, 0.15, 0.3), GELAP)

	# --- lengan kiri (polos, atau berperisai)
	var ln := Rakit.new(23)
	ln.kotak(Vector3(0, -0.55, 0), Vector3(0.13, 0.55, 0.15), baju.darkened(0.08))
	ln.bola(Vector3(0, -0.6, 0), 0.07, KULIT, 5, 3)
	if jenis == "prajurit":
		ln.kotak(Vector3(-0.1, -0.78, -0.05), Vector3(0.05, 0.5, 0.5), w.lightened(0.05), Vector3.ZERO)
		ln.mode = Rakit.KILAP
		ln.kotak(Vector3(-0.13, -0.57, -0.05), Vector3(0.04, 0.12, 0.12), EMAS)
		ln.mode = Rakit.BIASA

	# --- lengan kanan memegang senjata
	var lk := Rakit.new(24)
	lk.kotak(Vector3(0, -0.55, 0), Vector3(0.13, 0.55, 0.15), baju.darkened(0.08))
	lk.bola(Vector3(0, -0.6, 0), 0.07, KULIT, 5, 3)
	var sudut_k := 0.35
	var sudut_n := 0.0
	var gaya := "tebas"
	match jenis:
		"warga":  # kapak
			lk.batang(Vector3(0, -0.45, 0), Vector3(0, -1.1, 0), 0.05, KAYU)
			lk.mode = Rakit.KILAP
			lk.kotak(Vector3(0, -1.2, -0.02), Vector3(0.05, 0.16, 0.24), LOGAM)
			lk.mode = Rakit.BIASA
			gaya = "kerja"
		"prajurit":  # pedang
			sudut_k = 1.9
			lk.mode = Rakit.KILAP
			lk.batang(Vector3(0, -0.62, 0), Vector3(0, -1.5, 0), 0.05, LOGAM)
			lk.kotak(Vector3(0, -0.64, 0), Vector3(0.24, 0.04, 0.07), EMAS)
			lk.mode = Rakit.BIASA
			lk.batang(Vector3(0, -0.5, 0), Vector3(0, -0.64, 0), 0.06, KAYU)
		"penembak":  # senapan, dua tangan
			sudut_k = 1.35
			sudut_n = 1.15
			gaya = "tembak"
			lk.batang(Vector3(0, -0.35, 0.02), Vector3(0, -0.8, 0.02), 0.09, KAYU)
			lk.mode = Rakit.KILAP
			lk.batang(Vector3(0, -0.7, 0), Vector3(0, -1.55, 0), 0.06, GELAP)
			lk.mode = Rakit.BIASA
		"roziq":  # keris emas
			sudut_k = 1.7
			lk.mode = Rakit.KILAP
			lk.batang(Vector3(0, -0.62, 0), Vector3(0, -1.35, 0), 0.06, EMAS)
			lk.kotak(Vector3(0, -0.64, 0), Vector3(0.2, 0.04, 0.08), EMAS.darkened(0.2))
			lk.mode = Rakit.BIASA
		"gajah_mada":  # tombak panjang
			sudut_k = 1.0
			lk.batang(Vector3(0, -0.2, 0), Vector3(0, -2.0, 0), 0.05, KAYU)
			lk.mode = Rakit.KILAP
			lk.silinder_antara(Vector3(0, -2.0, 0), Vector3(0, -2.4, 0), 0.07, 0.0, 4, LOGAM)
			lk.kotak(Vector3(0, -1.95, 0), Vector3(0.18, 0.05, 0.05), EMAS)
			lk.mode = Rakit.BIASA

	var bagian := [
		_bagian("Badan", b.ke_mesh(), Vector3.ZERO),
		_bagian("KakiK", k.ke_mesh(), Vector3(0.12, 0.75, 0)),
		_bagian("KakiN", k.ke_mesh(), Vector3(-0.12, 0.75, 0)),
		_bagian("LenganK", lk.ke_mesh(), Vector3(0.32, 1.3, 0)),
		_bagian("LenganN", ln.ke_mesh(), Vector3(-0.32, 1.3, 0)),
	]
	if punya_karung:
		var s := Rakit.new(25)
		s.bola(Vector3(0, 0, 0), 0.24, Color(0.62, 0.5, 0.3), 6, 4, Vector3(1.0, 1.1, 0.8))
		s.silinder(Vector3(0, 0.2, 0), 0.08, 0.06, 0.1, 5, Color(0.5, 0.4, 0.25))
		bagian.append(_bagian("Karung", s.ke_mesh(), Vector3(0, 0.95, 0.3)))
	return {"tipe": "manusia", "bagian": bagian, "sudut_k": sudut_k, "sudut_n": sudut_n, "gaya": gaya}


# ---------------------------------------------------------------- kendaraan

static func _tank(w: Color) -> Dictionary:
	var b := Rakit.new(31)
	var cat := w.darkened(0.25)
	b.kotak(Vector3(0, 0.3, 0), Vector3(1.2, 0.42, 1.9), cat)
	b.limas(Vector3(0, 0.3, -0.95), Vector2(1.2, 0.01), Vector2(1.2, 0.01), 0.01, cat)  # penutup tipis
	b.kotak(Vector3(0, 0.3, -1.0), Vector3(1.1, 0.35, 0.3), cat.lightened(0.08), Vector3(0.5, 0, 0))  # miring depan
	b.silinder(Vector3(0, 0.72, 0.1), 0.52, 0.44, 0.3, 8, cat.lightened(0.05))  # menara
	b.silinder(Vector3(0.22, 1.02, 0.25), 0.14, 0.14, 0.06, 6, GELAP)  # palka
	b.kotak(Vector3(0, 0.74, 0.5), Vector3(0.7, 0.24, 0.3), cat.darkened(0.1))  # bagasi menara
	b.batang(Vector3(-0.3, 1.0, 0.3), Vector3(-0.3, 1.5, 0.3), 0.03, GELAP)  # antena
	b.kotak(Vector3(0, 0.6, 0.95), Vector3(0.9, 0.16, 0.1), w)  # panel tim
	# lintasan dan roda
	for sisi in [-1.0, 1.0]:
		b.kotak(Vector3(sisi * 0.72, 0.0, 0), Vector3(0.3, 0.46, 2.1), Color(0.14, 0.14, 0.15))
		for i in 5:
			var z := -0.8 + i * 0.4
			b.silinder_antara(Vector3(sisi * 0.58, 0.22, z), Vector3(sisi * 0.9, 0.22, z), 0.2, 0.2, 8, Color(0.3, 0.3, 0.32))
	b.mode = Rakit.KILAP
	b.kotak(Vector3(0, 0.84, 0.05), Vector3(0.2, 0.12, 0.2), cat.darkened(0.2))
	var l := Rakit.new(32)
	l.mode = Rakit.KILAP
	l.silinder_antara(Vector3(0, 0, 0.1), Vector3(0, 0, -1.6), 0.09, 0.075, 7, Color(0.22, 0.23, 0.25))
	l.silinder_antara(Vector3(0, 0, -1.4), Vector3(0, 0, -1.7), 0.12, 0.12, 7, Color(0.18, 0.18, 0.2))
	return {"tipe": "kendaraan", "bagian": [
		_bagian("Badan", b.ke_mesh(), Vector3.ZERO),
		_bagian("Laras", l.ke_mesh(), Vector3(0, 0.88, -0.3)),
	]}


static func _roda() -> ArrayMesh:
	var r := Rakit.new(33)
	var cincin := 8
	var jari := 0.55
	for i in cincin:
		var a := TAU * i / cincin
		var c := TAU * (i + 1) / cincin
		r.batang(Vector3(0, sin(a) * jari, cos(a) * jari), Vector3(0, sin(c) * jari, cos(c) * jari), 0.1, KAYU.darkened(0.1))
	for i in 4:
		var a := TAU * i / 8.0
		r.batang(Vector3(0, sin(a) * jari, cos(a) * jari), Vector3(0, -sin(a) * jari, -cos(a) * jari), 0.07, KAYU)
	r.silinder_antara(Vector3(-0.08, 0, 0), Vector3(0.08, 0, 0), 0.1, 0.1, 6, GELAP)
	return r.ke_mesh()


static func _meriam(w: Color) -> Dictionary:
	var b := Rakit.new(34)
	b.kotak(Vector3(0, 0.45, 0.2), Vector3(0.5, 0.22, 1.5), KAYU)
	b.kotak(Vector3(0, 0.45, 0.9), Vector3(0.35, 0.12, 0.9), KAYU.darkened(0.15))  # ekor
	b.silinder_antara(Vector3(-0.62, 0.55, 0.1), Vector3(0.62, 0.55, 0.1), 0.06, 0.06, 6, GELAP)  # as
	b.kotak(Vector3(0, 0.67, -0.5), Vector3(0.9, 0.7, 0.07), w.darkened(0.1), Vector3(-0.2, 0, 0))  # perisai
	b.kotak(Vector3(0, 0.67, 0.0), Vector3(0.3, 0.12, 0.3), w)
	var l := Rakit.new(35)
	l.mode = Rakit.KILAP
	l.silinder_antara(Vector3(0, 0, 0.55), Vector3(0, 0.3, -1.4), 0.2, 0.14, 8, Color(0.42, 0.3, 0.16))
	l.silinder_antara(Vector3(0, 0.3, -1.4), Vector3(0, 0.34, -1.6), 0.19, 0.19, 8, Color(0.3, 0.22, 0.12))
	l.silinder_antara(Vector3(0, -0.05, 0.4), Vector3(0, 0.0, 0.7), 0.09, 0.09, 6, GELAP)
	var roda := _roda()
	return {"tipe": "kendaraan", "bagian": [
		_bagian("Badan", b.ke_mesh(), Vector3.ZERO),
		_bagian("Laras", l.ke_mesh(), Vector3(0, 0.78, 0.2)),
		_bagian("RodaK", roda, Vector3(0.65, 0.55, 0.1)),
		_bagian("RodaN", roda, Vector3(-0.65, 0.55, 0.1)),
	]}
