extends RefCounted
## Model alam buatan sendiri: tanah, pohon, batu, tebing, sumber bahan, pegunungan latar.

const Rakit := preload("res://skrip/modul/rakit.gd")

const RUMPUT := Color(0.33, 0.57, 0.18)
const TANAH := Color(0.5, 0.4, 0.26)
const BATANG := Color(0.38, 0.26, 0.16)
const EMAS := Color(1.0, 0.8, 0.22)

static var _cache := {}


static func _ambil(kunci: String, buat: Callable) -> ArrayMesh:
	if not _cache.has(kunci):
		_cache[kunci] = buat.call()
	return _cache[kunci]


# ---------------------------------------------------------------- pohon

## variasi 0: mahoni berdaun bulat, 1: cemara runcing, 2: kelapa.
static func pohon(variasi: int, terang := false) -> ArrayMesh:
	return _ambil("pohon/%d/%s" % [variasi, terang], func() -> ArrayMesh:
		var r := Rakit.new(40 + variasi)
		var g := Color(0.16, 0.4, 0.19)
		if terang:
			g = Color(0.3, 0.55, 0.2)
		match variasi:
			0:
				r.silinder(Vector3.ZERO, 0.3, 0.2, 1.8, 6, BATANG)
				r.bola(Vector3(0, 2.5, 0), 1.15, g, 7, 4, Vector3(1, 0.85, 1))
				r.bola(Vector3(0.5, 3.1, 0.2), 0.8, g.lightened(0.1), 6, 3)
				r.bola(Vector3(-0.5, 2.9, -0.3), 0.7, g.darkened(0.1), 6, 3)
			1:
				r.silinder(Vector3.ZERO, 0.28, 0.2, 1.0, 6, BATANG)
				r.silinder(Vector3(0, 0.8, 0), 1.2, 0.0, 1.8, 7, g.darkened(0.05))
				r.silinder(Vector3(0, 1.8, 0), 0.95, 0.0, 1.7, 7, g)
				r.silinder(Vector3(0, 2.7, 0), 0.65, 0.0, 1.6, 7, g.lightened(0.08))
			_:
				r.silinder(Vector3.ZERO, 0.28, 0.17, 3.6, 6, Color(0.5, 0.38, 0.25), Vector3(0.06, 0, 0.04))
				for i in 6:
					var a := TAU * i / 6.0
					var ujung := Vector3(sin(a) * 1.5, 3.3, cos(a) * 1.5)
					r.batang(Vector3(0.1, 3.6, 0.0), ujung, 0.12, g.lightened(0.05))
					r.bola(ujung * 0.7 + Vector3(0.07, 0.3, 0), 0.38, g, 5, 3, Vector3(1.4, 0.3, 1.4), Vector3(0, a, 0))
				r.bola(Vector3(0.1, 3.5, 0.0), 0.18, Color(0.5, 0.35, 0.15), 5, 3)
		return r.ke_mesh())


## Semak: tiga gundukan daun dengan buah.
static func semak() -> ArrayMesh:
	return _ambil("semak", func() -> ArrayMesh:
		var r := Rakit.new(51)
		var g := Color(0.2, 0.5, 0.2)
		r.bola(Vector3(0, 0.45, 0), 0.7, g, 7, 4, Vector3(1.0, 0.7, 1.0))
		r.bola(Vector3(0.5, 0.4, 0.3), 0.5, g.lightened(0.1), 6, 3)
		r.bola(Vector3(-0.45, 0.4, -0.25), 0.5, g.darkened(0.1), 6, 3)
		for i in 9:
			var a := TAU * i / 9.0 + i * 0.7
			var d := 0.55 + (i % 3) * 0.12
			r.bola(Vector3(sin(a) * d, 0.5 + (i % 2) * 0.25, cos(a) * d), 0.1, Color(0.85, 0.15, 0.3), 4, 3)
		return r.ke_mesh())


static func _batu(r: Rakit, pos: Vector3, jari: float, w: Color, benih: int) -> void:
	var a := RandomNumberGenerator.new()
	a.seed = benih
	r.bola(pos, jari, w, 6, 3, Vector3(a.randf_range(0.9, 1.3), a.randf_range(0.6, 1.0), a.randf_range(0.9, 1.3)), Vector3(0, a.randf() * TAU, 0))


static func _tambang(w: Color, kristal: Color, kilap: bool, cahaya: bool) -> ArrayMesh:
	var r := Rakit.new(hash(w.to_html()))
	_batu(r, Vector3(0, 0.35, 0), 0.8, w, 1)
	_batu(r, Vector3(0.55, 0.3, 0.45), 0.55, w.lightened(0.08), 2)
	_batu(r, Vector3(-0.5, 0.3, -0.4), 0.55, w.darkened(0.08), 3)
	if cahaya:
		r.mode = Rakit.CAHAYA
	elif kilap:
		r.mode = Rakit.KILAP
	for i in 6:
		var a := TAU * i / 6.0 + 0.4
		var d := 0.35 + (i % 2) * 0.3
		var tinggi := 0.5 + (i % 3) * 0.22
		r.silinder(Vector3(sin(a) * d, 0.5, cos(a) * d), 0.12, 0.0, tinggi, 5, kristal, Vector3(sin(a) * 0.4, 0, cos(a) * 0.4))
	return r.ke_mesh()


static func sumber(bahan: String) -> ArrayMesh:
	match bahan:
		"pangan":
			return semak()
		"kayu":
			return pohon(0, true)
		"emas":
			return _ambil("emas", func() -> ArrayMesh: return _tambang(Color(0.5, 0.45, 0.38), EMAS, true, false))
		"batu":
			return _ambil("batu", func() -> ArrayMesh:
				var r := Rakit.new(61)
				var abu := Color(0.55, 0.53, 0.5)
				_batu(r, Vector3(0, 0.45, 0), 0.9, abu, 11)
				_batu(r, Vector3(0.7, 0.35, 0.4), 0.6, abu.lightened(0.1), 12)
				_batu(r, Vector3(-0.6, 0.3, 0.5), 0.5, abu.darkened(0.1), 13)
				_batu(r, Vector3(-0.2, 0.3, -0.7), 0.55, abu.lightened(0.05), 14)
				return r.ke_mesh())
		"minyak":
			return _ambil("minyak", func() -> ArrayMesh:
				var r := Rakit.new(62)
				var hitam := Color(0.06, 0.06, 0.07)
				r.mode = Rakit.KILAP
				r.silinder(Vector3(0, 0.0, 0), 1.3, 1.25, 0.08, 10, hitam)
				r.mode = Rakit.BIASA
				var baja := Color(0.55, 0.58, 0.62)
				for sx in [-1.0, 1.0]:
					for sz in [-1.0, 1.0]:
						r.batang(Vector3(sx * 0.55, 0.08, sz * 0.55), Vector3(sx * 0.14, 2.6, sz * 0.14), 0.09, baja)
				for y in [0.9, 1.6]:
					var s: float = 0.55 - (y - 0.08) * 0.16
					r.batang(Vector3(-s, y, -s), Vector3(s, y, -s), 0.06, baja)
					r.batang(Vector3(-s, y, s), Vector3(s, y, s), 0.06, baja)
					r.batang(Vector3(-s, y, -s), Vector3(-s, y, s), 0.06, baja)
					r.batang(Vector3(s, y, -s), Vector3(s, y, s), 0.06, baja)
				r.kotak(Vector3(0, 2.6, 0), Vector3(0.4, 0.25, 0.4), Color(0.8, 0.3, 0.15))
				r.silinder(Vector3(1.0, 0.08, 0.7), 0.3, 0.3, 0.6, 7, Color(0.7, 0.2, 0.12))
				r.silinder(Vector3(0.6, 0.08, 1.0), 0.3, 0.3, 0.6, 7, Color(0.2, 0.3, 0.5))
				return r.ke_mesh())
		"uranium":
			return _ambil("uranium", func() -> ArrayMesh: return _tambang(Color(0.22, 0.24, 0.22), Color(0.45, 1.0, 0.2), false, true))
	return semak()


# ---------------------------------------------------------------- tebing dan tanah

## Dinding batu dari bongkahan yang menutupi persegi (rect) yang sama dengan rintangan.
static func tebing(rect: Rect2, benih: int) -> ArrayMesh:
	var r := Rakit.new(benih)
	var a := RandomNumberGenerator.new()
	a.seed = benih
	var asal := rect.get_center()
	var sel := 2.2
	var nx := maxi(1, roundi(rect.size.x / sel))
	var nz := maxi(1, roundi(rect.size.y / sel))
	for i in nx:
		for j in nz:
			var px := (i + 0.5) / nx * rect.size.x - rect.size.x * 0.5
			var pz := (j + 0.5) / nz * rect.size.y - rect.size.y * 0.5
			var lebar_x := rect.size.x / nx
			var lebar_z := rect.size.y / nz
			var jari := maxf(lebar_x, lebar_z) * 0.62
			var abu := Color(0.46, 0.42, 0.37).lerp(Color(0.38, 0.45, 0.32), a.randf() * 0.35)
			var tinggi := a.randf_range(0.8, 1.1)
			r.bola(Vector3(px, 0.4, pz), jari, abu, 6, 3,
				Vector3(lebar_x / (jari * 1.7), tinggi * 1.2 / jari, lebar_z / (jari * 1.7)), Vector3(0, a.randf() * TAU, 0))
			if a.randf() < 0.7:
				r.bola(Vector3(px + a.randf_range(-0.3, 0.3), 1.4, pz + a.randf_range(-0.3, 0.3)), jari * 0.45, abu.lightened(0.08), 6, 3,
					Vector3(1, 0.8, 1), Vector3(0, a.randf() * TAU, 0))
	var m := r.ke_mesh()
	m.set_meta("pusat", asal)
	return m


## Warna tanah di titik (x, z): rumput bercak, jalur tanah di tengah, halaman markas.
static func warna_tanah(x: float, z: float, bising: FastNoiseLite) -> Color:
	var n := bising.get_noise_2d(x, z)
	var c := RUMPUT.lerp(Color(0.42, 0.64, 0.2), clampf(n * 1.5 + 0.2, 0.0, 1.0))
	c = c.lerp(Color(0.24, 0.48, 0.16), clampf(-n * 1.6, 0.0, 0.7))
	var tanah := 0.0
	for tengah: float in [36.0, -38.0]:  # halaman markas
		tanah = maxf(tanah, 1.0 - clampf((Vector2(x, z).distance_to(Vector2(0, tengah)) - 5.0) / 6.0, 0.0, 1.0))
	var jalur := 1.0 - clampf((absf(x + n * 3.0) - 1.2) / 2.0, 0.0, 1.0)
	tanah = maxf(tanah, jalur * 0.85 * (1.0 - clampf((absf(z + 2.0) - 40.0) / 6.0, 0.0, 1.0)))
	c = c.lerp(TANAH.lerp(Color(0.62, 0.52, 0.36), clampf(n + 0.5, 0.0, 1.0) * 0.5), tanah * 0.7)
	var luar := clampf((maxf(absf(x), absf(z)) - 48.0) / 6.0, 0.0, 1.0)
	return c.lerp(Color(0.3, 0.42, 0.24), luar * 0.7)


static func tanah() -> ArrayMesh:
	return _ambil("tanah", func() -> ArrayMesh:
		var bising := FastNoiseLite.new()
		bising.seed = 5
		bising.frequency = 0.045
		var titik := PackedVector3Array()
		var warna := PackedColorArray()
		var normal := PackedVector3Array()
		var sel := 2.5
		var n := 44  # 110 m
		var awal := -n * sel * 0.5
		for i in n:
			for j in n:
				var x0 := awal + i * sel
				var z0 := awal + j * sel
				var p := [Vector2(x0, z0), Vector2(x0 + sel, z0), Vector2(x0 + sel, z0 + sel), Vector2(x0, z0 + sel)]
				for k in [0, 1, 2, 0, 2, 3]:  # searah jarum jam dari atas
					var q: Vector2 = p[k]
					titik.append(Vector3(q.x, 0, q.y))
					warna.append(warna_tanah(q.x, q.y, bising))
					normal.append(Vector3.UP)
		var arr := []
		arr.resize(Mesh.ARRAY_MAX)
		arr[Mesh.ARRAY_VERTEX] = titik
		arr[Mesh.ARRAY_NORMAL] = normal
		arr[Mesh.ARRAY_COLOR] = warna
		var mesh := ArrayMesh.new()
		mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arr)
		mesh.surface_set_material(0, Rakit.bahan(Rakit.BIASA))
		return mesh)


static func rumput() -> ArrayMesh:
	return _ambil("rumput", func() -> ArrayMesh:
		var r := Rakit.new(71)
		r.jitter = 0.1
		for i in 5:
			var a := TAU * i / 5.0
			r.silinder(Vector3(sin(a) * 0.1, 0, cos(a) * 0.1), 0.05, 0.0, 0.35 + (i % 3) * 0.12, 3, Color(0.35, 0.6, 0.25).lightened(i * 0.03), Vector3(sin(a) * 0.35, 0, cos(a) * 0.35), false)
		return r.ke_mesh())


static func bunga(warna: Color) -> ArrayMesh:
	return _ambil("bunga/" + warna.to_html(), func() -> ArrayMesh:
		var r := Rakit.new(72)
		r.silinder(Vector3.ZERO, 0.02, 0.02, 0.3, 3, Color(0.3, 0.55, 0.22))
		r.bola(Vector3(0, 0.32, 0), 0.08, warna, 5, 3)
		return r.ke_mesh())


static func batu_kecil() -> ArrayMesh:
	return _ambil("batu_kecil", func() -> ArrayMesh:
		var r := Rakit.new(73)
		_batu(r, Vector3(0, 0.12, 0), 0.25, Color(0.58, 0.57, 0.55), 5)
		_batu(r, Vector3(0.28, 0.08, 0.1), 0.15, Color(0.5, 0.5, 0.5), 6)
		return r.ke_mesh())


## Gunung latar di luar peta.
static func gunung(benih: int) -> ArrayMesh:
	return _ambil("gunung/%d" % benih, func() -> ArrayMesh:
		var r := Rakit.new(benih)
		var a := RandomNumberGenerator.new()
		a.seed = benih
		var tinggi := a.randf_range(22.0, 44.0)
		var jari := tinggi * a.randf_range(1.3, 1.7)
		var hijau := Color(0.26, 0.4, 0.28).lerp(Color(0.34, 0.4, 0.4), a.randf() * 0.6)
		r.silinder(Vector3.ZERO, jari, jari * 0.45, tinggi * 0.5, 7, hijau.darkened(0.1))
		r.silinder(Vector3(0, tinggi * 0.5, 0), jari * 0.45, jari * 0.07, tinggi * 0.5, 7, hijau.lightened(0.12), Vector3(0, 0.4, 0))
		return r.ke_mesh())
