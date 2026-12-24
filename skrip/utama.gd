extends Node3D
## Menyusun satu pertempuran: peta, tim, pasukan awal, lalu modul-modul.

## Urutan muat modul; berkas yang belum ada dilewati.
const DAFTAR := ["ekonomi", "markas", "tempur", "lawan", "peradaban", "tampilan", "suara"]
const WARNA_PEMAIN := Color(0.75, 0.12, 0.12)

var peta := Peta.new()
var kamera := KameraRts.new()
var pilihan := Pilihan.new()
var dunia := Dunia.new()
var modul := {}  # nama -> Modul

var _ui := CanvasLayer.new()
var _info := Label.new()
var _panel := HFlowContainer.new()  # membungkus ke baris baru bila tombol melebihi lebar layar
var _status := Label.new()
var _waktu_segar := 0.0


func _ready() -> void:
	_buat_cahaya()
	add_child(peta)
	kamera.position = Vector3(0, 0, 14 if Sesi.mode_uji else 30)
	add_child(kamera)
	add_child(dunia)
	dunia.peta = peta
	var lawan: Dictionary = Data.DAERAH[Sesi.daerah_lawan]
	dunia.tim = [Tim.new(Tim.PEMAIN, "Lamongan", WARNA_PEMAIN), Tim.new(Tim.MUSUH, lawan.nama, lawan.warna)]
	add_child(_ui)
	pilihan.kamera = kamera
	pilihan.peta = peta
	pilihan.dunia = dunia
	_ui.add_child(pilihan)
	_buat_hud()
	if Sesi.mode_uji:
		for i in 20:
			dunia.buat_unit("prajurit", dunia.pemain(), Vector3((i % 5) * 1.6 - 3.2, 0, 10 + floorf(i / 5.0) * 1.6))
		return
	_mulai.call_deferred()


func _mulai() -> void:
	for i in 120:
		await get_tree().physics_frame
		if peta.siap():
			break
	dunia.buat_bangunan("balai_kota", dunia.pemain(), Vector3(0, 0, 36))
	dunia.buat_bangunan("balai_kota", dunia.musuh(), Vector3(0, 0, -38))
	await get_tree().physics_frame
	await get_tree().physics_frame
	for i in 5:
		dunia.buat_unit("warga", dunia.pemain(), Vector3(i * 1.6 - 3.2, 0, 30))
		dunia.buat_unit("warga", dunia.musuh(), Vector3(i * 1.6 - 3.2, 0, -32))
	for nama in DAFTAR:
		var jalur := "res://skrip/modul/%s.gd" % nama
		if ResourceLoader.exists(jalur):
			var m: Modul = load(jalur).new()
			m.name = nama
			modul[nama] = m
			add_child(m)
			m.pasang(dunia, _ui)


func _buat_hud() -> void:
	_info.name = "InfoBantuan"
	_status.name = "Status"
	_info.position = Vector2(12, 40)
	_status.anchor_left = 0.5
	_status.anchor_right = 0.5
	_status.position.y = 90
	_status.grow_horizontal = Control.GROW_DIRECTION_BOTH
	for l: Label in [_info, _status]:
		l.add_theme_color_override("font_outline_color", Color.BLACK)
		l.add_theme_constant_override("outline_size", 6)
		l.mouse_filter = Control.MOUSE_FILTER_IGNORE
		_ui.add_child(l)
	_panel.anchor_top = 1.0
	_panel.anchor_bottom = 1.0
	_panel.anchor_right = 1.0
	_panel.offset_left = 12
	_panel.offset_right = -232  # sisakan tempat untuk minimap di kanan bawah
	_panel.offset_bottom = -12
	_panel.grow_vertical = Control.GROW_DIRECTION_BEGIN
	_panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_panel.add_theme_constant_override("h_separation", 6)
	_panel.add_theme_constant_override("v_separation", 6)
	_ui.add_child(_panel)
	dunia.pesan.connect(func(teks: String) -> void:
		_status.text = teks
		get_tree().create_timer(3.0).timeout.connect(func() -> void:
			if _status.text == teks:
				_status.text = ""))


func _process(delta: float) -> void:
	_info.text = "Klik / seret: pilih  |  Klik kanan: perintah  |  Esc: batal  |  WASD: geser  |  Q/E: putar  |  Roda: zoom  |  M: musik  |  FPS: %d" % Engine.get_frames_per_second()
	_waktu_segar -= delta
	if _waktu_segar <= 0.0:
		_waktu_segar = 0.25
		_segarkan_panel()


## Tombol dibuat ulang hanya bila jumlahnya berubah, supaya klik tidak hilang.
func _segarkan_panel() -> void:
	var aksi := []
	var terpilih := pilihan.entitas_terpilih()
	for p in dunia.penyedia_aksi:
		aksi.append_array(p.call(terpilih))
	while _panel.get_child_count() > aksi.size():
		var lama := _panel.get_child(-1)
		_panel.remove_child(lama)
		lama.queue_free()
	for i in aksi.size():
		if i >= _panel.get_child_count():
			var tombol := Button.new()
			tombol.custom_minimum_size = Vector2(130, 56)
			tombol.focus_mode = Control.FOCUS_NONE
			tombol.pressed.connect(func() -> void:
				var panggil: Callable = tombol.get_meta("panggil")
				if panggil.is_valid():
					panggil.call())
			_panel.add_child(tombol)
		var b: Button = _panel.get_child(i)
		b.text = aksi[i].teks
		b.disabled = not aksi[i].get("aktif", true)
		b.tooltip_text = aksi[i].get("info", "")
		b.set_meta("panggil", aksi[i].panggil)


func _buat_cahaya() -> void:
	var matahari := DirectionalLight3D.new()
	matahari.rotation_degrees = Vector3(-55, -40, 0)
	matahari.shadow_enabled = true
	matahari.directional_shadow_max_distance = 120.0
	add_child(matahari)
	var lingkungan := Environment.new()
	lingkungan.background_mode = Environment.BG_COLOR
	lingkungan.background_color = Color(0.55, 0.7, 0.85)
	lingkungan.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	lingkungan.ambient_light_color = Color(0.6, 0.65, 0.75)
	lingkungan.ambient_light_energy = 0.6
	var dunia := WorldEnvironment.new()
	dunia.environment = lingkungan
	add_child(dunia)
