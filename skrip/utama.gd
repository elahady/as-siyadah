extends Node3D
## Tahap 1: peta, kamera, pilih unit, dan gerak.

const JUMLAH_UNIT := 20
const WARNA_UTSMANIYAH := Color(0.75, 0.12, 0.12)

var peta := Peta.new()
var kamera := KameraRts.new()
var pilihan := Pilihan.new()

var _info := Label.new()


func _ready() -> void:
	_buat_cahaya()
	add_child(peta)
	kamera.position = Vector3(0, 0, 14)
	add_child(kamera)

	for i in JUMLAH_UNIT:
		var unit := Unit.new()
		unit.position = Vector3((i % 5) * 1.6 - 3.2, 0, 10 + floorf(i / 5.0) * 1.6)
		add_child(unit)
		unit.pasang(peta, WARNA_UTSMANIYAH)
		pilihan.unit_semua.append(unit)

	var lapisan := CanvasLayer.new()
	add_child(lapisan)
	pilihan.kamera = kamera
	pilihan.peta = peta
	lapisan.add_child(pilihan)
	_info.position = Vector2(12, 8)
	_info.add_theme_color_override("font_outline_color", Color.BLACK)
	_info.add_theme_constant_override("outline_size", 6)
	lapisan.add_child(_info)


func _process(_delta: float) -> void:
	_info.text = "Klik / seret: pilih   Shift: tambah pilihan   Klik kanan: jalan   Esc: batal\n" \
		+ "WASD / tepi layar: geser   Q/E: putar   Roda mouse: zoom\n" \
		+ "Terpilih: %d / %d   FPS: %d" % [
			pilihan.terpilih().size(), pilihan.unit_semua.size(), Engine.get_frames_per_second()]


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
