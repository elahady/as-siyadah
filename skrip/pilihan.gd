class_name Pilihan
extends Control
## Memilih unit (klik / kotak seret) dan memberi perintah jalan (klik kanan).

const BATAS_SERET := 6.0
const JARAK_KLIK := 24.0
const JARAK_FORMASI := 1.4
const JARAK_SLOT_MIN := 1.2

var kamera: KameraRts
var peta: Peta
var dunia: Dunia
var unit_semua: Array[Unit]:
	get:
		return dunia.unit.filter(func(u: Unit) -> bool: return u.tim == dunia.pemain())
var bangunan_terpilih: Bangunan = null

var _awal := Vector2.ZERO
var _akhir := Vector2.ZERO
var _menahan := false


func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_IGNORE


func terpilih() -> Array[Unit]:
	return unit_semua.filter(func(u: Unit) -> bool: return u.terpilih)


## Semua yang sedang dipilih (unit, atau satu bangunan).
func entitas_terpilih() -> Array[Entitas]:
	var hasil: Array[Entitas] = []
	hasil.append_array(terpilih())
	if is_instance_valid(bangunan_terpilih) and bangunan_terpilih.hidup:
		hasil.append(bangunan_terpilih)
	return hasil


func _lepas_semua() -> void:
	for u in unit_semua:
		u.terpilih = false
	if is_instance_valid(bangunan_terpilih):
		bangunan_terpilih.terpilih = false
	bangunan_terpilih = null


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseButton:
		if event.button_index == MOUSE_BUTTON_LEFT:
			if event.pressed:
				_menahan = true
				_awal = event.position
				_akhir = event.position
			elif _menahan:
				_menahan = false
				_akhir = event.position
				_pilih(event.shift_pressed)
				queue_redraw()
		elif event.button_index == MOUSE_BUTTON_RIGHT and event.pressed:
			var titik: Variant = kamera.titik_tanah(event.position)
			if titik != null and not terpilih().is_empty():
				var ditangani := dunia.penangan_perintah.any(
					func(p: Callable) -> bool: return p.call(terpilih(), titik))
				if not ditangani:
					for u in terpilih():
						u.beri_tugas(null)
					perintah_kelompok(titik)
	elif event is InputEventMouseMotion and _menahan:
		_akhir = event.position
		queue_redraw()
	elif event is InputEventKey and event.pressed and event.physical_keycode == KEY_ESCAPE:
		_lepas_semua()


## Sebar tujuan dalam barisan menghadap arah gerak, supaya tidak berebut satu titik.
func perintah_kelompok(titik: Vector3) -> void:
	var kelompok := terpilih()
	if kelompok.is_empty():
		return
	# Klik di batu atau hutan: kumpulkan rombongan di tepi terdekat, jangan terpencar.
	titik = peta.titik_jalan(titik)
	titik.y = 0.0
	var pusat := Vector3.ZERO
	for u in kelompok:
		pusat += u.global_position
	pusat /= kelompok.size()
	var maju := titik - pusat
	maju.y = 0
	maju = maju.normalized() if maju.length() > 0.1 else Vector3.FORWARD
	var samping := maju.cross(Vector3.UP)

	var kolom := ceili(sqrt(kelompok.size()))
	var baris := ceili(float(kelompok.size()) / kolom)
	var slot: Array[Vector3] = []
	for i in kelompok.size():
		var x := (i % kolom) - (kolom - 1) / 2.0
		@warning_ignore("integer_division")
		var y := (baris - 1) / 2.0 - (i / kolom)
		slot.append(_tempat_kosong(titik + (samping * x + maju * y) * JARAK_FORMASI, slot))

	# Slot paling depan diisi unit terdekat lebih dulu, agar jalur tidak saling silang.
	var sisa := kelompok.duplicate()
	for s in slot:
		var relatif := s - titik + pusat
		var terdekat: Unit = sisa[0]
		for u: Unit in sisa:
			if u.global_position.distance_squared_to(relatif) \
					< terdekat.global_position.distance_squared_to(relatif):
				terdekat = u
		sisa.erase(terdekat)
		terdekat.perintah_jalan(s)


## Titik bisa diinjak terdekat dari "ingin" yang belum ditempati slot lain.
## Tanpa ini, klik di batu atau hutan membuat beberapa unit berebut titik yang sama.
func _tempat_kosong(ingin: Vector3, terpakai: Array[Vector3]) -> Vector3:
	for cincin in 8:
		for i in maxi(1, cincin * 8):
			var geser := Vector3(JARAK_SLOT_MIN * cincin, 0, 0).rotated(Vector3.UP, TAU * i / maxi(1, cincin * 8))
			var calon := peta.titik_jalan(ingin + geser)
			calon.y = 0.0
			if terpakai.all(func(t: Vector3) -> bool: return t.distance_to(calon) >= JARAK_SLOT_MIN):
				return calon
	return peta.titik_jalan(ingin)


func _pilih(tambah: bool) -> void:
	if not tambah:
		_lepas_semua()
	if _awal.distance_to(_akhir) < BATAS_SERET:
		var kena: Unit = null
		var jarak := JARAK_KLIK
		for u in unit_semua:
			var d := _di_layar(u).distance_to(_akhir)
			if d < jarak:
				jarak = d
				kena = u
		if kena:
			kena.terpilih = not kena.terpilih if tambah else true
		elif not tambah:
			var titik: Variant = kamera.titik_tanah(_akhir)
			if titik != null:
				for b in dunia.bangunan:
					if b.tim == dunia.pemain() and b.alas().has_point(Vector2(titik.x, titik.z)):
						bangunan_terpilih = b
						b.terpilih = true
	else:
		var kotak := Rect2(_awal, _akhir - _awal).abs()
		for u in unit_semua:
			if kotak.has_point(_di_layar(u)):
				u.terpilih = true


func _di_layar(u: Unit) -> Vector2:
	return kamera.kamera.unproject_position(u.global_position + Vector3(0, 0.8, 0))


func _draw() -> void:
	if _menahan and _awal.distance_to(_akhir) >= BATAS_SERET:
		var kotak := Rect2(_awal, _akhir - _awal).abs()
		draw_rect(kotak, Color(0.3, 1.0, 0.4, 0.12))
		draw_rect(kotak, Color(0.3, 1.0, 0.4), false, 1.5)
