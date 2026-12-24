extends Control
## Peta kampanye: pilih daerah yang diserang, lihat yang sudah dikuasai, simpan progres.
## Peta digambar sendiri dari titik perkiraan (bukan salinan peta mana pun).

const PERTEMPURAN := "res://skenario/utama.tscn"
const LEBAR_PANEL := 440.0
const UKURAN_PETA := Vector2(1000, 720)
const WARNA_KUASA := Color(0.8, 0.14, 0.12)

## Titik sudut bersama, supaya daerah bertetangga memakai garis batas yang sama.
const TITIK := {
	"a": Vector2(70, 130), "b": Vector2(340, 85), "c": Vector2(610, 100), "d": Vector2(870, 120),
	"e": Vector2(360, 295), "f": Vector2(65, 300), "g": Vector2(385, 475), "h": Vector2(330, 650),
	"i": Vector2(60, 570), "j": Vector2(625, 325), "k": Vector2(575, 455), "l": Vector2(945, 335),
	"m": Vector2(830, 590), "n": Vector2(590, 625),
}
const BATAS := {
	"tuban": ["a", "b", "e", "f"],
	"lamongan": ["b", "c", "j", "k", "g", "e"],
	"gresik": ["c", "d", "l", "j"],
	"bojonegoro": ["f", "e", "g", "h", "i"],
	"jombang": ["g", "k", "n", "h"],
	"mojokerto": ["j", "l", "m", "n", "k"],
}

## Berkas simpanan; uji menggantinya supaya progres asli tidak tertimpa.
static var berkas := "user://kampanye.json"

var pilihan_daerah := ""
var _poligon := {}  # daerah -> PackedVector2Array di koordinat peta
var _nama := Label.new()
var _rincian := Label.new()
var _serang := Button.new()
var _judul := Label.new()


static func simpan() -> void:
	var f := FileAccess.open(berkas, FileAccess.WRITE)
	if f == null:
		push_warning("Progres tidak bisa disimpan: %s" % berkas)
		return
	f.store_string(JSON.stringify({"dikuasai": Sesi.dikuasai}))


static func muat() -> void:
	if not FileAccess.file_exists(berkas):
		return
	var isi: Variant = JSON.parse_string(FileAccess.get_file_as_string(berkas))
	if not (isi is Dictionary) or not (isi.get("dikuasai") is Array):
		return
	var daftar: Array[String] = ["lamongan"]
	for nama: Variant in isi.dikuasai:
		if nama is String and Data.DAERAH.has(nama) and not daftar.has(nama):
			daftar.append(nama)
	Sesi.dikuasai = daftar


static func rebut(nama: String) -> void:
	if Data.DAERAH.has(nama) and not Sesi.dikuasai.has(nama):
		Sesi.dikuasai.append(nama)
	simpan()


static func mulai_ulang() -> void:
	Sesi.dikuasai = ["lamongan"]
	simpan()


## Harus bertetangga dengan daerah yang dikuasai, dan syaratnya (bila ada) terpenuhi.
static func bisa_diserang(nama: String) -> bool:
	if Sesi.dikuasai.has(nama):
		return false
	var d: Dictionary = Data.DAERAH[nama]
	for perlu: String in d.get("syarat", []):
		if not Sesi.dikuasai.has(perlu):
			return false
	return Sesi.dikuasai.any(func(milik: String) -> bool: return nama in Data.DAERAH[milik].tetangga)


func _ready() -> void:
	get_tree().paused = false
	muat()
	set_anchors_preset(Control.PRESET_FULL_RECT)
	for nama: String in BATAS:
		_poligon[nama] = _buat_poligon(BATAS[nama])
	_buat_panel()
	resized.connect(queue_redraw)
	var awal := "lamongan"
	for nama: String in Data.DAERAH:
		if bisa_diserang(nama):
			awal = nama
			break
	pilih(awal)


func pilih(nama: String) -> void:
	pilihan_daerah = nama
	var d: Dictionary = Data.DAERAH[nama]
	_nama.text = d.nama
	var baris := [
		"Komoditas: %s" % d.komoditas,
		"Bonus komoditas: %s" % _teks_bonus(d.bonus),
		"Kisah: %s" % d.cerita,
		"Ciri khas: %s. %s" % [d.khas.nama, d.khas.info],
	]
	if not d.bekal.is_empty():
		var bekal := []
		for b: String in d.bekal:
			bekal.append("%d %s" % [d.bekal[b], b])
		baris.append("Bekal bila dikuasai: %s" % ", ".join(bekal))
	if Sesi.dikuasai.has(nama):
		baris.append("Status: sudah dikuasai")
	elif bisa_diserang(nama):
		baris.append("Status: bisa diserang (tingkat %d)" % d.tingkat)
	elif d.has("syarat"):
		baris.append("Status: terkunci. Kuasai dulu semua daerah lain di Jawa Timur.")
	else:
		baris.append("Status: terkunci. Belum berbatasan dengan wilayahmu.")
	_rincian.text = "\n\n".join(baris)
	_serang.disabled = not bisa_diserang(nama)
	_judul.text = "Jawa Timur: %d dari %d daerah" % [Sesi.dikuasai.size(), Data.DAERAH.size()]
	if Sesi.dikuasai.size() == Data.DAERAH.size():
		_judul.text = "Seluruh Jawa Timur dikuasai. Babak pertama selesai."
	queue_redraw()


func serang() -> void:
	if not bisa_diserang(pilihan_daerah):
		return
	Sesi.daerah_lawan = pilihan_daerah
	get_tree().change_scene_to_file(PERTEMPURAN)


func _teks_bonus(bonus: Dictionary) -> String:
	const NAMA := {"latih": "laju latih", "pulih": "laju pulih", "hp_bangunan": "darah bangunan", "biaya_bangunan": "biaya bangunan", "biaya_minyak": "biaya minyak", "serang": "serangan", "kumpul": "laju kumpul"}
	var hasil := []
	for k: String in bonus:
		hasil.append("%s %+d%%" % [NAMA.get(k, k), roundi((bonus[k] - 1.0) * 100.0)])
	return ", ".join(hasil)


func _buat_panel() -> void:
	var panel := PanelContainer.new()
	panel.anchor_left = 1.0
	panel.anchor_right = 1.0
	panel.anchor_bottom = 1.0
	panel.offset_left = -LEBAR_PANEL
	add_child(panel)
	var tepi := MarginContainer.new()
	for sisi in ["left", "right", "top", "bottom"]:
		tepi.add_theme_constant_override("margin_" + sisi, 24)
	panel.add_child(tepi)
	var kotak := VBoxContainer.new()
	kotak.add_theme_constant_override("separation", 20)
	tepi.add_child(kotak)

	_judul.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	kotak.add_child(_judul)
	_nama.add_theme_font_size_override("font_size", 34)
	kotak.add_child(_nama)
	_rincian.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_rincian.size_flags_vertical = Control.SIZE_EXPAND_FILL
	kotak.add_child(_rincian)

	_serang.text = "Serang"
	_serang.custom_minimum_size.y = 64
	_serang.pressed.connect(serang)
	kotak.add_child(_serang)

	var ulang := Button.new()
	ulang.text = "Mulai dari awal"
	var tanya := ConfirmationDialog.new()
	tanya.dialog_text = "Hapus progres kampanye dan mulai dari Lamongan saja?"
	tanya.ok_button_text = "Ya, mulai ulang"
	tanya.cancel_button_text = "Batal"
	tanya.confirmed.connect(func() -> void:
		mulai_ulang()
		pilih("tuban"))
	add_child(tanya)
	ulang.pressed.connect(func() -> void: tanya.popup_centered())
	kotak.add_child(ulang)


## Garis batas dibuat berliku. Likunya ditentukan oleh pasangan titiknya,
## jadi dua daerah yang berbagi batas mendapat garis yang persis sama.
func _buat_poligon(sudut: Array) -> PackedVector2Array:
	var hasil := PackedVector2Array()
	for i in sudut.size():
		var a: String = sudut[i]
		var b: String = sudut[(i + 1) % sudut.size()]
		var balik := a > b
		var awal: Vector2 = TITIK[b if balik else a]
		var akhir: Vector2 = TITIK[a if balik else b]
		var acak := RandomNumberGenerator.new()
		acak.seed = hash(a + b if not balik else b + a)
		var normal := (akhir - awal).orthogonal().normalized()
		var ruas: Array[Vector2] = [awal]
		for n in range(1, 8):
			ruas.append(awal.lerp(akhir, n / 8.0) + normal * acak.randf_range(-9.0, 9.0))
		ruas.append(akhir)
		if balik:
			ruas.reverse()
		ruas.pop_back()  # titik akhir = titik awal ruas berikutnya
		hasil.append_array(PackedVector2Array(ruas))
	return hasil


func _transformasi() -> Transform2D:
	var ruang := Vector2(size.x - LEBAR_PANEL, size.y)
	var skala := minf(ruang.x / UKURAN_PETA.x, ruang.y / UKURAN_PETA.y)
	var geser := (ruang - UKURAN_PETA * skala) * 0.5
	return Transform2D(Vector2(skala, 0), Vector2(0, skala), geser)


## Nama daerah di posisi layar, atau "".
func daerah_di(posisi: Vector2) -> String:
	var titik := _transformasi().affine_inverse() * posisi
	for nama: String in _poligon:
		if Geometry2D.is_point_in_polygon(titik, _poligon[nama]):
			return nama
	return ""


func _gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		var nama := daerah_di(event.position)
		if nama != "":
			pilih(nama)


func _draw() -> void:
	draw_rect(Rect2(Vector2.ZERO, size), Color(0.1, 0.2, 0.32))
	draw_set_transform_matrix(_transformasi())
	var huruf := get_theme_default_font()
	for nama: String in _poligon:
		var d: Dictionary = Data.DAERAH[nama]
		var warna: Color = d.warna.lerp(Color(0.35, 0.35, 0.35), 0.75)  # terkunci
		if Sesi.dikuasai.has(nama):
			warna = WARNA_KUASA
		elif bisa_diserang(nama):
			warna = d.warna
		draw_colored_polygon(_poligon[nama], warna)
		var garis: PackedVector2Array = _poligon[nama].duplicate()
		garis.append(garis[0])
		draw_polyline(garis, Color(0.93, 0.89, 0.75), 3.0, true)
	if _poligon.has(pilihan_daerah):
		var sorot: PackedVector2Array = _poligon[pilihan_daerah].duplicate()
		sorot.append(sorot[0])
		draw_polyline(sorot, Color.WHITE, 7.0, true)
	for nama: String in _poligon:
		var pusat := Vector2.ZERO
		for s: String in BATAS[nama]:
			pusat += TITIK[s]
		pusat /= BATAS[nama].size()
		var teks: String = Data.DAERAH[nama].nama
		var sub := "milikmu" if Sesi.dikuasai.has(nama) else ("serang" if bisa_diserang(nama) else "terkunci")
		for isi: Array in [[teks, 30, 0.0], [sub, 18, 26.0]]:
			var lebar := huruf.get_string_size(isi[0], HORIZONTAL_ALIGNMENT_LEFT, -1, isi[1]).x
			var di := pusat + Vector2(-lebar * 0.5, isi[2])
			draw_string_outline(huruf, di, isi[0], HORIZONTAL_ALIGNMENT_LEFT, -1, isi[1], 8, Color.BLACK)
			draw_string(huruf, di, isi[0], HORIZONTAL_ALIGNMENT_LEFT, -1, isi[1])
