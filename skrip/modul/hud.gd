extends Control
## HUD pertempuran: bilah bahan yang membungkus baris, minimap, tombol kembali ke peta dan suara,
## info pilihan, serta tema tampilan. Dipasang oleh modul tampilan.

const KAMPANYE := "res://skenario/kampanye.tscn"
const UKURAN_MINIMAP := 200.0
const WARNA_BAHAN := {
	"pangan": Color(0.9, 0.25, 0.32), "kayu": Color(0.62, 0.42, 0.2), "emas": Color(1.0, 0.8, 0.2),
	"batu": Color(0.72, 0.72, 0.76), "minyak": Color(0.12, 0.12, 0.18), "uranium": Color(0.45, 1.0, 0.25),
}

var dunia: Dunia
var ui: CanvasLayer
var kamera: KameraRts
var tampilan: Node
var pilihan: Pilihan

var _bar := PanelContainer.new()
var _chip := {}  # bahan -> Label
var _pop := Label.new()
var _pop_ikon: Control
var _terpilih := Label.new()
var _tombol_peta := Button.new()
var _tombol_suara := Button.new()
var _putih := ColorRect.new()
var _status: Label
var _peringatan: Label
var _minimap: Control
var _tema := Theme.new()
var _yakin := 0.0
var _segar := 0.0


## Ikon kecil bahan, digambar dari bentuk dasar.
class Ikon extends Control:
	var jenis := ""

	func _init(j: String) -> void:
		jenis = j
		custom_minimum_size = Vector2(20, 20)
		mouse_filter = Control.MOUSE_FILTER_IGNORE

	func _draw() -> void:
		var c := Vector2(10, 10)
		match jenis:
			"pangan":
				draw_circle(c + Vector2(0, 1), 7, Color(0.9, 0.2, 0.28))
				draw_circle(c + Vector2(-2, -1), 2, Color(1, 0.7, 0.7, 0.8))
				draw_colored_polygon(PackedVector2Array([Vector2(10, 4), Vector2(15, 1), Vector2(13, 6)]), Color(0.3, 0.75, 0.3))
			"kayu":
				draw_rect(Rect2(2, 6, 16, 9), Color(0.55, 0.36, 0.18))
				draw_rect(Rect2(2, 6, 16, 2), Color(0.7, 0.5, 0.26))
				draw_circle(Vector2(3, 10.5), 4.5, Color(0.82, 0.62, 0.34))
				draw_circle(Vector2(3, 10.5), 2, Color(0.6, 0.42, 0.2))
			"emas":
				draw_circle(c, 8, Color(0.75, 0.55, 0.1))
				draw_circle(c, 6.5, Color(1.0, 0.82, 0.25))
				draw_circle(c, 3.5, Color(0.9, 0.7, 0.15))
			"batu":
				draw_colored_polygon(PackedVector2Array([Vector2(2, 14), Vector2(4, 6), Vector2(9, 3), Vector2(15, 5), Vector2(18, 13), Vector2(12, 16)]), Color(0.62, 0.62, 0.66))
				draw_colored_polygon(PackedVector2Array([Vector2(4, 6), Vector2(9, 3), Vector2(15, 5), Vector2(10, 9)]), Color(0.8, 0.8, 0.84))
			"minyak":
				draw_circle(Vector2(10, 12), 6, Color(0.1, 0.1, 0.16))
				draw_colored_polygon(PackedVector2Array([Vector2(10, 2), Vector2(5, 11), Vector2(15, 11)]), Color(0.1, 0.1, 0.16))
				draw_circle(Vector2(8, 12), 1.8, Color(0.6, 0.65, 0.8, 0.8))
			"uranium":
				var p := PackedVector2Array()
				for i in 6:
					p.append(c + Vector2(sin(TAU * i / 6.0), cos(TAU * i / 6.0)) * 8)
				draw_colored_polygon(p, Color(0.3, 0.85, 0.2))
				draw_circle(c, 3.5, Color(0.08, 0.2, 0.06))
				draw_circle(c, 1.6, Color(0.7, 1.0, 0.4))
			"pop":
				draw_circle(Vector2(10, 5.5), 3.6, Color(0.95, 0.8, 0.65))
				draw_colored_polygon(PackedVector2Array([Vector2(3, 18), Vector2(4, 11), Vector2(8, 9.5), Vector2(12, 9.5), Vector2(16, 11), Vector2(17, 18)]), Color(0.55, 0.72, 0.95))


## Peta mini: tanah, rintangan, sumber, bangunan, unit, dan sudut pandang kamera.
class Minimap extends Control:
	var hud: Control
	var medan: Array[Rect2] = []
	var _tarik := false

	func _init() -> void:
		custom_minimum_size = Vector2(UKURAN_MINIMAP, UKURAN_MINIMAP)
		mouse_filter = Control.MOUSE_FILTER_STOP

	func _titik(x: float, z: float) -> Vector2:
		var f := UKURAN_MINIMAP / (Peta.SETENGAH * 2.0)
		return Vector2((x + Peta.SETENGAH) * f, (z + Peta.SETENGAH) * f)

	func _dunia(p: Vector2) -> Vector3:
		var f := (Peta.SETENGAH * 2.0) / UKURAN_MINIMAP
		return Vector3(clampf(p.x * f - Peta.SETENGAH, -Peta.SETENGAH, Peta.SETENGAH), 0, clampf(p.y * f - Peta.SETENGAH, -Peta.SETENGAH, Peta.SETENGAH))

	func _draw() -> void:
		var d: Dunia = hud.dunia
		if d == null:
			return
		var kotak := Rect2(Vector2.ZERO, size)
		draw_rect(kotak, Color(0.27, 0.4, 0.2))
		for tengah: float in [36.0, -38.0]:
			draw_circle(_titik(0, tengah), 14, Color(0.42, 0.36, 0.24))
		for r in medan:
			var a := _titik(r.position.x, r.position.y)
			var b := _titik(r.end.x, r.end.y)
			if r.size.x < 1.5:
				draw_circle((a + b) * 0.5, 1.6, Color(0.12, 0.3, 0.14))
			else:
				draw_rect(Rect2(a, b - a), Color(0.52, 0.5, 0.48))
		for s in d.sumber:
			draw_rect(Rect2(_titik(s.position.x, s.position.z) - Vector2(1.5, 1.5), Vector2(3, 3)), WARNA_BAHAN[s.bahan].lightened(0.15))
		for b in d.bangunan:
			var warna: Color = b.tim.warna.lightened(0.2)
			var sisi := maxf(4.0, b.ukuran * 2.0 * 0.8)
			draw_rect(Rect2(_titik(b.position.x, b.position.z) - Vector2.ONE * sisi * 0.5, Vector2.ONE * sisi), warna)
			draw_rect(Rect2(_titik(b.position.x, b.position.z) - Vector2.ONE * sisi * 0.5, Vector2.ONE * sisi), Color(0, 0, 0, 0.7), false, 1.0)
		for u in d.unit:
			var pahlawan: bool = Data.UNIT[u.jenis].get("pahlawan", false)
			var p := _titik(u.global_position.x, u.global_position.z)
			var warna: Color = u.tim.warna.lightened(0.35)
			draw_circle(p, 3.2 if pahlawan else 2.0, Color.WHITE if pahlawan else Color(0, 0, 0, 0.6))
			draw_circle(p, 2.4 if pahlawan else 1.4, warna)
		var sudut: Array[Vector2] = []
		var layar: Vector2 = get_viewport().get_visible_rect().size
		for pojok: Vector2 in [Vector2.ZERO, Vector2(layar.x, 0), layar, Vector2(0, layar.y)]:
			var t: Variant = hud.kamera.titik_tanah(pojok)
			if t != null:
				var q := _titik(t.x, t.z)
				sudut.append(q.clamp(Vector2.ZERO, size))
		if sudut.size() == 4:
			sudut.append(sudut[0])
			draw_polyline(PackedVector2Array(sudut), Color(1, 1, 1, 0.9), 1.5)
		draw_rect(kotak, Color(0.9, 0.9, 0.95, 0.7), false, 2.0)

	func _gui_input(event: InputEvent) -> void:
		if event is InputEventMouseButton:
			if event.button_index == MOUSE_BUTTON_LEFT:
				_tarik = event.pressed
				if event.pressed:
					_ke(event.position)
				accept_event()
			elif event.button_index == MOUSE_BUTTON_RIGHT and event.pressed:
				hud.perintah_dari_minimap(_dunia(event.position))
				accept_event()
		elif event is InputEventMouseMotion and _tarik:
			_ke(event.position)
			accept_event()

	func _ke(p: Vector2) -> void:
		var t := _dunia(p)
		hud.kamera.position.x = t.x
		hud.kamera.position.z = t.z


func pasang(dunia_permainan: Dunia, lapisan: CanvasLayer, kamera_rts: KameraRts, modul_tampilan: Node) -> void:
	dunia = dunia_permainan
	ui = lapisan
	kamera = kamera_rts
	tampilan = modul_tampilan
	pilihan = ui.get_parent().pilihan
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_buat_tema()
	_buat_bilah()
	_buat_tombol()
	_buat_minimap()
	_putih.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_putih.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_putih.color = Color(1, 1, 1, 0)
	add_child(_putih)
	dunia.pemain().berubah.connect(_segarkan)
	dunia.selesai.connect(func(_menang: bool) -> void: _tombol_peta.visible = false)
	tree_exiting.connect(func() -> void:
		if get_window() and get_window().theme == _tema:
			get_window().theme = null)
	_status = ui.get_node_or_null("Status")
	_peringatan = ui.get_node_or_null("PeringatanNuklir")
	_segarkan()


func kilat_putih(lama: float) -> void:
	_putih.color = Color(1, 1, 1, 1)
	var t := create_tween()
	t.tween_property(_putih, "color:a", 0.0, lama).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)


## Klik kanan di minimap: perintah yang sama dengan klik kanan di peta.
func perintah_dari_minimap(titik: Vector3) -> void:
	var kelompok := pilihan.terpilih()
	if kelompok.is_empty():
		return
	var ditangani := dunia.penangan_perintah.any(func(p: Callable) -> bool: return p.call(kelompok, titik))
	if not ditangani:
		for u in kelompok:
			u.beri_tugas(null)
		pilihan.perintah_kelompok(titik)


# ---------------------------------------------------------------- susunan

func _buat_tema() -> void:
	var latar := StyleBoxFlat.new()
	latar.bg_color = Color(0.05, 0.07, 0.09, 0.8)
	latar.border_color = Color(1, 1, 1, 0.14)
	latar.set_border_width_all(1)
	latar.set_corner_radius_all(8)
	latar.content_margin_left = 10
	latar.content_margin_right = 10
	latar.content_margin_top = 6
	latar.content_margin_bottom = 6
	_tema.set_stylebox("panel", "PanelContainer", latar)
	_tema.set_stylebox("panel", "TooltipPanel", latar)
	var gaya := {
		"normal": Color(0.1, 0.14, 0.17, 0.9), "hover": Color(0.16, 0.23, 0.27, 0.95),
		"pressed": Color(0.2, 0.32, 0.26, 0.95), "disabled": Color(0.08, 0.08, 0.09, 0.7), "focus": Color(0, 0, 0, 0),
	}
	for nama: String in gaya:
		var s := StyleBoxFlat.new()
		s.bg_color = gaya[nama]
		s.border_color = Color(0.5, 0.62, 0.68, 0.7 if nama != "disabled" else 0.2)
		s.set_border_width_all(1 if nama != "focus" else 0)
		s.set_corner_radius_all(6)
		s.content_margin_left = 8
		s.content_margin_right = 8
		s.content_margin_top = 4
		s.content_margin_bottom = 4
		_tema.set_stylebox(nama, "Button", s)
	_tema.set_font_size("font_size", "Button", 15)
	_tema.set_color("font_color", "Button", Color(0.94, 0.96, 0.98))
	_tema.set_color("font_hover_color", "Button", Color.WHITE)
	_tema.set_color("font_disabled_color", "Button", Color(0.5, 0.52, 0.55))
	_tema.set_font_size("font_size", "Label", 16)
	_tema.set_font_size("font_size", "TooltipLabel", 14)
	get_window().theme = _tema


func _buat_bilah() -> void:
	_bar.anchor_right = 1.0
	_bar.offset_left = 8
	_bar.offset_top = 8
	_bar.offset_right = -(UKURAN_MINIMAP * 0.0 + 190)
	_bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_bar)
	var kolom := VBoxContainer.new()
	kolom.add_theme_constant_override("separation", 3)
	kolom.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_bar.add_child(kolom)

	var baris_bahan := HFlowContainer.new()
	baris_bahan.add_theme_constant_override("h_separation", 16)
	baris_bahan.add_theme_constant_override("v_separation", 2)
	baris_bahan.mouse_filter = Control.MOUSE_FILTER_IGNORE
	kolom.add_child(baris_bahan)
	for bahan in Data.BAHAN:
		var kotak := HBoxContainer.new()
		kotak.add_theme_constant_override("separation", 4)
		kotak.mouse_filter = Control.MOUSE_FILTER_IGNORE
		kotak.add_child(Ikon.new(bahan))
		var l := _label_angka()
		kotak.add_child(l)
		kotak.tooltip_text = bahan.capitalize()
		kotak.mouse_filter = Control.MOUSE_FILTER_PASS
		baris_bahan.add_child(kotak)
		_chip[bahan] = l
	var kp := HBoxContainer.new()
	kp.add_theme_constant_override("separation", 4)
	kp.mouse_filter = Control.MOUSE_FILTER_PASS
	kp.tooltip_text = "Penduduk / batas penduduk"
	_pop_ikon = Ikon.new("pop")
	kp.add_child(_pop_ikon)
	_pop = _label_angka()
	_pop.custom_minimum_size.x = 64
	kp.add_child(_pop)
	baris_bahan.add_child(kp)

	var baris_info := HBoxContainer.new()
	baris_info.mouse_filter = Control.MOUSE_FILTER_IGNORE
	kolom.add_child(baris_info)
	var zaman := ui.get_node_or_null("BarisZaman") as Label
	if zaman:
		zaman.reparent(baris_info)
		zaman.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		zaman.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		zaman.custom_minimum_size.x = 120
		zaman.add_theme_color_override("font_color", Color(1.0, 0.9, 0.55))
		zaman.add_theme_constant_override("outline_size", 0)
	_terpilih.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_terpilih.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_terpilih.custom_minimum_size.x = 120
	_terpilih.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	_terpilih.add_theme_color_override("font_color", Color(0.75, 0.95, 0.8))
	_terpilih.mouse_filter = Control.MOUSE_FILTER_IGNORE
	baris_info.add_child(_terpilih)

	var bantuan := ui.get_node_or_null("InfoBantuan") as Label
	if bantuan:
		bantuan.reparent(kolom)
		bantuan.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		bantuan.custom_minimum_size.x = 120
		bantuan.add_theme_font_size_override("font_size", 13)
		bantuan.add_theme_color_override("font_color", Color(0.72, 0.78, 0.82))
		bantuan.add_theme_constant_override("outline_size", 0)
	# Baris bahan milik modul ekonomi digantikan bilah ini.
	var lama := ui.get_node_or_null("BarisBahan") as Label
	if lama:
		lama.visible = false


func _label_angka() -> Label:
	var l := Label.new()
	l.custom_minimum_size.x = 48
	l.add_theme_font_size_override("font_size", 17)
	l.add_theme_color_override("font_outline_color", Color.BLACK)
	l.add_theme_constant_override("outline_size", 3)
	l.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return l


func _buat_tombol() -> void:
	var kotak := HBoxContainer.new()
	kotak.anchor_left = 1.0
	kotak.anchor_right = 1.0
	kotak.offset_left = -176
	kotak.offset_top = 8
	kotak.offset_right = -8
	kotak.grow_horizontal = Control.GROW_DIRECTION_BEGIN
	kotak.mouse_filter = Control.MOUSE_FILTER_IGNORE
	kotak.add_theme_constant_override("separation", 6)
	add_child(kotak)
	_tombol_peta.text = "Peta"
	_tombol_peta.focus_mode = Control.FOCUS_NONE
	_tombol_peta.custom_minimum_size = Vector2(80, 34)
	_tombol_peta.tooltip_text = "Kembali ke peta kampanye. Pertempuran ini ditinggalkan dan daerahnya tidak direbut."
	_tombol_peta.pressed.connect(_klik_peta)
	kotak.add_child(_tombol_peta)
	_tombol_suara.focus_mode = Control.FOCUS_NONE
	_tombol_suara.custom_minimum_size = Vector2(82, 34)
	_tombol_suara.tooltip_text = "Suara dan musik nyala atau mati (tombol M)"
	_tombol_suara.pressed.connect(func() -> void:
		AudioServer.set_bus_mute(0, not AudioServer.is_bus_mute(0))
		_segarkan_suara())
	kotak.add_child(_tombol_suara)
	_segarkan_suara()


func _klik_peta() -> void:
	if _yakin > 0.0:
		get_tree().paused = false
		get_tree().change_scene_to_file(KAMPANYE)
		return
	_yakin = 3.0
	_tombol_peta.text = "Yakin?"


func _segarkan_suara() -> void:
	_tombol_suara.text = "Suara: mati" if AudioServer.is_bus_mute(0) else "Suara: nyala"


func _buat_minimap() -> void:
	var m := Minimap.new()
	m.hud = self
	m.anchor_left = 1.0
	m.anchor_right = 1.0
	m.anchor_top = 1.0
	m.anchor_bottom = 1.0
	m.offset_left = -UKURAN_MINIMAP - 12
	m.offset_right = -12
	m.offset_top = -UKURAN_MINIMAP - 12
	m.offset_bottom = -12
	m.tooltip_text = "Klik atau seret: pindah kamera. Klik kanan: perintah jalan."
	add_child(m)
	_minimap = m
	for r in dunia.peta.rintangan:
		if not dunia.bangunan.any(func(b: Bangunan) -> bool: return b.alas() == r):
			m.medan.append(r)


# ---------------------------------------------------------------- tiap frame

func _process(delta: float) -> void:
	if dunia == null:
		return
	if _yakin > 0.0:
		_yakin -= delta
		if _yakin <= 0.0:
			_tombol_peta.text = "Peta"
	_segar -= delta
	if _segar <= 0.0:
		_segar = 0.12
		_segarkan()
		_segarkan_suara()
		_minimap.queue_redraw()
		_info_pilihan()
	# Pesan di tengah atas ikut turun bila bilah membungkus jadi beberapa baris.
	var bawah := _bar.position.y + _bar.size.y + 10.0
	if _status:
		_status.position.y = bawah
	if _peringatan:
		_peringatan.position.y = bawah + 36.0


func _segarkan() -> void:
	var tim := dunia.pemain()
	for bahan in Data.BAHAN:
		(_chip[bahan] as Label).text = str(tim.stok[bahan])
	_pop.text = "%d/%d" % [tim.pop, tim.pop_batas]
	var penuh := tim.pop >= tim.pop_batas
	_pop.add_theme_color_override("font_color", Color(1.0, 0.6, 0.3) if penuh else Color.WHITE)


func _info_pilihan() -> void:
	var daftar := pilihan.entitas_terpilih()
	if daftar.is_empty():
		_terpilih.text = ""
		return
	if daftar.size() == 1 and daftar[0] is Bangunan:
		var b := daftar[0] as Bangunan
		var teks := "%s  %d/%d" % [Data.BANGUNAN[b.jenis].nama, ceili(b.hp), ceili(b.hp_maks)]
		if not b.selesai():
			teks += "  dibangun %d%%" % int(b.kemajuan * 100.0)
		_terpilih.text = teks
		return
	var hitung := {}
	for e in daftar:
		hitung[e.jenis] = hitung.get(e.jenis, 0) + 1
	var bagian: Array[String] = []
	for j: String in hitung:
		bagian.append("%d %s" % [hitung[j], Data.UNIT[j].nama])
	_terpilih.text = "Dipilih %d: %s" % [daftar.size(), ", ".join(bagian)]
