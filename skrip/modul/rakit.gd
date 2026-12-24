extends RefCounted
## Perakit mesh low-poly buatan sendiri: bentuk dasar (kotak, silinder, bola, atap) digabung
## menjadi satu ArrayMesh yang warnanya melekat di titik. Tidak ada aset dari luar.
## Semua bentuk bertumpu di "pos" (tengah alas), kecuali bola (tengah bola).

const BIASA := 0
const KILAP := 1
const CAHAYA := 2

static var _bahan: Array[StandardMaterial3D] = []

## Mode permukaan yang sedang dipakai: BIASA, KILAP (logam), atau CAHAYA (menyala, tanpa bayangan).
var mode := BIASA
## Variasi kecerahan per sisi supaya kesan low-poly terlihat.
var jitter := 0.05

var _v: Array[PackedVector3Array] = [PackedVector3Array(), PackedVector3Array(), PackedVector3Array()]
var _n: Array[PackedVector3Array] = [PackedVector3Array(), PackedVector3Array(), PackedVector3Array()]
var _c: Array[PackedColorArray] = [PackedColorArray(), PackedColorArray(), PackedColorArray()]
var _acak := RandomNumberGenerator.new()
var _xf := Transform3D.IDENTITY


func _init(benih := 7) -> void:
	_acak.seed = benih


## Bahan bersama tiap mode; warna datang dari titik.
static func bahan(jenis: int) -> StandardMaterial3D:
	if _bahan.is_empty():
		for i in 3:
			var b := StandardMaterial3D.new()
			b.vertex_color_use_as_albedo = true
			b.roughness = 0.9
			if i == KILAP:
				b.roughness = 0.35
				b.metallic = 0.7
			elif i == CAHAYA:
				b.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			_bahan.append(b)
	return _bahan[jenis]


func kosong() -> bool:
	return _v[BIASA].is_empty() and _v[KILAP].is_empty() and _v[CAHAYA].is_empty()


func ke_mesh() -> ArrayMesh:
	var mesh := ArrayMesh.new()
	for m in 3:
		if _v[m].is_empty():
			continue
		var arr := []
		arr.resize(Mesh.ARRAY_MAX)
		arr[Mesh.ARRAY_VERTEX] = _v[m]
		arr[Mesh.ARRAY_NORMAL] = _n[m]
		arr[Mesh.ARRAY_COLOR] = _c[m]
		mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arr)
		mesh.surface_set_material(mesh.get_surface_count() - 1, bahan(m))
	return mesh


# ---------------------------------------------------------------- bentuk

## Kotak; pos = tengah alas.
func kotak(pos: Vector3, ukuran: Vector3, warna: Color, rot := Vector3.ZERO, tutup := true) -> void:
	var b := Basis.from_euler(rot)
	kotak_xf(Transform3D(b, pos + b * Vector3(0, ukuran.y * 0.5, 0)), ukuran, warna, tutup)


## Kotak yang titik tengahnya di titik asal transformasi.
func kotak_xf(xf: Transform3D, ukuran: Vector3, warna: Color, tutup := true) -> void:
	_xf = xf
	var s := ukuran * 0.5
	_solid(_persegi(s.x, s.z, -s.y), _persegi(s.x, s.z, s.y), warna, Vector3.ZERO, tutup, true)


## Balok yang menyempit ke atas: limas (atas = 0), atap tumpang, atau sisi miring.
func limas(pos: Vector3, bawah: Vector2, atas: Vector2, tinggi: float, warna: Color, rot := Vector3.ZERO, geser := Vector2.ZERO) -> void:
	_xf = Transform3D(Basis.from_euler(rot), pos)
	var a := _persegi(atas.x * 0.5, atas.y * 0.5, tinggi)
	for i in a.size():
		a[i] += Vector3(geser.x, 0, geser.y)
	_solid(_persegi(bawah.x * 0.5, bawah.y * 0.5, 0.0), a, warna, Vector3(0, tinggi * 0.5, 0), false, true)


## Atap pelana: bubungan sejajar sumbu z.
func atap_pelana(pos: Vector3, lebar: float, panjang: float, tinggi: float, warna: Color, rot := Vector3.ZERO) -> void:
	_xf = Transform3D(Basis.from_euler(rot), pos)
	var w := lebar * 0.5
	var p := panjang * 0.5
	var bawah := PackedVector3Array([Vector3(-w, 0, -p), Vector3(w, 0, -p), Vector3(w, 0, p), Vector3(-w, 0, p)])
	var atas := PackedVector3Array([Vector3(0, tinggi, -p), Vector3(0, tinggi, -p), Vector3(0, tinggi, p), Vector3(0, tinggi, p)])
	_solid(bawah, atas, warna, Vector3(0, tinggi * 0.35, 0), true, false)


## Silinder atau kerucut terpancung (r_atas = 0: kerucut).
func silinder(pos: Vector3, r_bawah: float, r_atas: float, tinggi: float, seg: int, warna: Color, rot := Vector3.ZERO, tutup := true) -> void:
	_xf = Transform3D(Basis.from_euler(rot), pos)
	_solid(_bulat(r_bawah, seg, 0.0), _bulat(r_atas, seg, tinggi), warna, Vector3(0, tinggi * 0.5, 0), tutup, true)


## Silinder dari titik a ke titik b (laras, cerobong miring, pipa).
func silinder_antara(a: Vector3, b: Vector3, r_a: float, r_b: float, seg: int, warna: Color) -> void:
	var arah := b - a
	if arah.length() < 0.001:
		return
	var y := arah.normalized()
	var x := y.cross(Vector3.RIGHT if absf(y.x) < 0.9 else Vector3.UP).normalized()
	var z := x.cross(y)
	_xf = Transform3D(Basis(x, y, z), a)
	_solid(_bulat(r_a, seg, 0.0), _bulat(r_b, seg, arah.length()), warna, Vector3(0, arah.length() * 0.5, 0), true, true)


## Batang kotak dari a ke b (tiang miring, palang, tali).
func batang(a: Vector3, b: Vector3, tebal: float, warna: Color) -> void:
	var arah := b - a
	if arah.length() < 0.001:
		return
	var z := arah.normalized()
	var x := z.cross(Vector3.UP if absf(z.y) < 0.95 else Vector3.RIGHT).normalized()
	var y := z.cross(x)
	kotak_xf(Transform3D(Basis(x, y, z), (a + b) * 0.5), Vector3(tebal, tebal, arah.length()), warna)


## Bola low-poly; skala membuatnya lonjong. pos = pusat bola.
func bola(pos: Vector3, jari: float, warna: Color, seg := 7, cincin := 4, skala := Vector3.ONE, rot := Vector3.ZERO) -> void:
	_xf = Transform3D(Basis.from_euler(rot) * Basis.from_scale(skala), pos)
	var gelang: Array[PackedVector3Array] = []
	for k in cincin + 1:
		var t := PI * k / cincin
		gelang.append(_bulat(jari * sin(t), seg, -jari * cos(t), k * 0.5))
	for k in cincin:
		_solid(gelang[k], gelang[k + 1], warna, Vector3.ZERO, false, false)


## Kubah: separuh atas bola.
func kubah(pos: Vector3, jari: float, warna: Color, seg := 8, cincin := 3, skala := Vector3.ONE, rot := Vector3.ZERO) -> void:
	_xf = Transform3D(Basis.from_euler(rot) * Basis.from_scale(skala), pos)
	var gelang: Array[PackedVector3Array] = []
	for k in cincin + 1:
		var t := PI * 0.5 * k / cincin
		gelang.append(_bulat(jari * cos(t), seg, jari * sin(t)))
	for k in cincin:
		_solid(gelang[k], gelang[k + 1], warna, Vector3(0, -jari * 0.3, 0), false, false)


## Tabung yang pinggangnya menyempit (menara pendingin): r = [bawah, pinggang, atas].
func tabung_pinggang(pos: Vector3, r: Array, tinggi: float, seg: int, warna: Color) -> void:
	var bagian := 4
	_xf = Transform3D(Basis.IDENTITY, pos)
	var gelang: Array[PackedVector3Array] = []
	for k in bagian + 1:
		var t := float(k) / bagian
		var jari: float
		if t < 0.5:
			jari = lerpf(r[0], r[1], sin(t * PI))
		else:
			jari = lerpf(r[2], r[1], sin(t * PI))
		gelang.append(_bulat(jari, seg, tinggi * t, k * 0.5))
	for k in bagian:
		_solid(gelang[k], gelang[k + 1], warna, Vector3(0, tinggi * 0.5, 0), k == 0, false)


# ---------------------------------------------------------------- dalam

func _persegi(sx: float, sz: float, y: float) -> PackedVector3Array:
	return PackedVector3Array([Vector3(-sx, y, -sz), Vector3(sx, y, -sz), Vector3(sx, y, sz), Vector3(-sx, y, sz)])


func _bulat(jari: float, seg: int, y: float, putar := 0.0) -> PackedVector3Array:
	var hasil := PackedVector3Array()
	for i in seg:
		var s := TAU * (i + putar * 0.5) / seg
		hasil.append(Vector3(sin(s) * jari, y, cos(s) * jari))
	return hasil


func _solid(bawah: PackedVector3Array, atas: PackedVector3Array, warna: Color, pusat: Vector3, tutup_bawah: bool, tutup_atas: bool) -> void:
	var n := bawah.size()
	var b := PackedVector3Array()
	var a := PackedVector3Array()
	for i in n:
		b.append(_xf * bawah[i])
		a.append(_xf * atas[i])
	var p := _xf * pusat
	for i in n:
		var j := (i + 1) % n
		_tri(b[i], b[j], a[j], p, warna)
		_tri(b[i], a[j], a[i], p, warna)
	if tutup_bawah:
		for i in range(1, n - 1):
			_tri(b[0], b[i], b[i + 1], p, warna)
	if tutup_atas:
		for i in range(1, n - 1):
			_tri(a[0], a[i], a[i + 1], p, warna)


## Satu segitiga; sisi luarnya ditentukan oleh titik pusat bentuk.
func _tri(a: Vector3, b: Vector3, c: Vector3, pusat: Vector3, warna: Color) -> void:
	var k := (b - a).cross(c - a)
	if k.length_squared() < 0.000001:
		return
	var luar := (a + b + c) / 3.0 - pusat
	var n := k.normalized()
	if n.dot(luar) < 0.0:
		n = -n
	if k.dot(luar) > 0.0:  # berlawanan arah jarum jam dari luar: tukar supaya searah jarum jam
		var t := b
		b = c
		c = t
	var f := 1.0 + _acak.randf_range(-jitter, jitter)
	var w := Color(clampf(warna.r * f, 0.0, 1.0), clampf(warna.g * f, 0.0, 1.0), clampf(warna.b * f, 0.0, 1.0), warna.a)
	_v[mode].append(a)
	_v[mode].append(b)
	_v[mode].append(c)
	for i in 3:
		_n[mode].append(n)
		_c[mode].append(w)
