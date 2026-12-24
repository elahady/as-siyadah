extends Modul
## Tahap 9: suara dan musik yang disintesis sendiri (sintesis.gd). Mendengarkan sinyal
## "peristiwa" dari modul tampilan dan sinyal dunia; tidak mengubah aturan main.
## Tombol M: musik nyala atau mati.

const Sintesis := preload("res://skrip/modul/sintesis.gd")

const KOLAM := 18
const VOLUME_MUSIK := -15.0
## peristiwa -> [nama efek, volume dB, jeda minimum antar bunyi (detik)]
const PETA := {
	"pukul": ["pukul", -6.0, 0.06], "tembak": ["tembak", -7.0, 0.07], "meriam": ["meriam", -2.0, 0.2],
	"kena_unit": ["kena_unit", -10.0, 0.08], "kena_bangunan": ["kena_bangunan", -8.0, 0.1],
	"mati_unit": ["mati_unit", -6.0, 0.1], "runtuh": ["runtuh", 0.0, 0.3], "ledak": ["ledak", -1.0, 0.2],
	"bangun": ["bangun", -9.0, 0.12], "tebang": ["tebang", -10.0, 0.15], "tambang": ["tambang", -12.0, 0.15],
	"petik": ["petik", -14.0, 0.2], "selesai_bangun": ["selesai_bangun", -4.0, 0.3], "latih": ["latih", -4.0, 0.15],
}

var musik_nyala := true

var _sfx := {}
var _kolam: Array[AudioStreamPlayer3D] = []
var _ui: AudioStreamPlayer
var _sirene: AudioStreamPlayer
var _damai: AudioStreamPlayer
var _perang: AudioStreamPlayer
var _benang: Thread
var _musik := {}
var _terakhir := {}
var _sisa_perang := 0.0
var _campur := 0.0  # 0 = damai, 1 = tempur
var _pilih_lama := 0
var _waktu_pilih := 0.0
var _selesai := false


func pasang(dunia_permainan: Dunia, lapisan_ui: CanvasLayer) -> void:
	super.pasang(dunia_permainan, lapisan_ui)
	_sfx = Sintesis.semua()
	for i in KOLAM:
		var p := AudioStreamPlayer3D.new()
		p.unit_size = 14.0
		p.max_distance = 100.0
		p.attenuation_model = AudioStreamPlayer3D.ATTENUATION_INVERSE_DISTANCE
		add_child(p)
		_kolam.append(p)
	_ui = AudioStreamPlayer.new()
	add_child(_ui)
	_sirene = AudioStreamPlayer.new()
	_sirene.stream = _sfx["sirene"]
	_sirene.volume_db = -8.0
	add_child(_sirene)
	var tampilan: Variant = get_parent().modul.get("tampilan")
	if tampilan:
		tampilan.peristiwa.connect(_dengar)
	dunia.pesan.connect(_pesan)
	dunia.selesai.connect(_akhir)
	get_tree().node_added.connect(_node_baru)
	for t in ui.find_children("*", "BaseButton", true, false):
		_sambung(t)
	# Musik dibuat di benang lain supaya permainan tidak tersendat saat mulai.
	if DisplayServer.get_name() != "headless":
		_benang = Thread.new()
		_benang.start(_buat_musik)


func _exit_tree() -> void:
	if _benang and _benang.is_started():
		_benang.wait_to_finish()
	if get_tree() and get_tree().node_added.is_connected(_node_baru):
		get_tree().node_added.disconnect(_node_baru)


func _buat_musik() -> void:
	_musik = {"damai": Sintesis.musik_damai(), "perang": Sintesis.musik_perang()}


# ---------------------------------------------------------------- pemutaran

func _dengar(nama: String, posisi: Vector3) -> void:
	match nama:
		"nuklir_luncur":
			_sirene.play()
			_main_ui("peringatan", -4.0)
			return
		"nuklir_ledak":
			_sirene.stop()
			_main_ui("nuklir_ledak", 2.0)
			_sisa_perang = 20.0
			return
		"kena_unit", "kena_bangunan", "tembak", "meriam", "pukul":
			_sisa_perang = 8.0
	if not PETA.has(nama):
		return
	var d: Array = PETA[nama]
	var sekarang := Time.get_ticks_msec() / 1000.0
	if sekarang - _terakhir.get(nama, -10.0) < d[2]:
		return
	_terakhir[nama] = sekarang
	var berkas: String = d[0]
	if berkas == "kena_unit":
		berkas = "kena_unit"
	_main_3d(berkas, posisi, d[1])


func _main_3d(nama: String, posisi: Vector3, db: float) -> void:
	var stream: AudioStream = _sfx.get(nama)
	if stream == null:
		return
	var p: AudioStreamPlayer3D = null
	for k in _kolam:
		if not k.playing:
			p = k
			break
	if p == null:
		return
	p.stream = stream
	p.global_position = posisi
	p.volume_db = db
	p.pitch_scale = randf_range(0.93, 1.07)
	p.play()


func _main_ui(nama: String, db := -6.0) -> void:
	var stream: AudioStream = _sfx.get(nama)
	if stream == null:
		return
	_ui.stream = stream
	_ui.volume_db = db
	_ui.play()


func _pesan(teks: String) -> void:
	if teks.contains("diserang"):
		_main_ui("peringatan", -6.0)
	elif teks.contains("memasuki"):
		_main_ui("zaman", -3.0)
	elif not teks.contains("nuklir"):
		_main_ui("pesan", -8.0)


func _akhir(menang: bool) -> void:
	_selesai = true
	_sirene.stop()
	_main_ui("menang" if menang else "kalah", -2.0)


func _node_baru(n: Node) -> void:
	if n is BaseButton:
		_sambung(n)


func _sambung(t: BaseButton) -> void:
	if t.has_meta("bunyi_klik"):
		return
	t.set_meta("bunyi_klik", true)
	t.pressed.connect(func() -> void: _main_ui("klik", -8.0))


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo and event.physical_keycode == KEY_M:
		musik_nyala = not musik_nyala
		dunia.pesan.emit("Musik nyala" if musik_nyala else "Musik mati")
	elif event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_RIGHT:
		var pilihan: Variant = get_parent().get("pilihan")
		if pilihan and not pilihan.terpilih().is_empty():
			_main_ui("perintah", -9.0)


# ---------------------------------------------------------------- tiap frame

func _process(delta: float) -> void:
	if dunia == null:
		return
	# Suara pilihan: berbunyi saat jumlah terpilih bertambah.
	_waktu_pilih -= delta
	if _waktu_pilih <= 0.0:
		_waktu_pilih = 0.1
		var pilihan: Variant = get_parent().get("pilihan")
		if pilihan:
			var n: int = pilihan.entitas_terpilih().size()
			if n > _pilih_lama:
				_main_ui("pilih", -9.0)
			_pilih_lama = n
	# Musik dimulai begitu benang selesai.
	if _benang and _benang.is_started() and not _benang.is_alive():
		_benang.wait_to_finish()
		if _musik.has("damai"):
			_damai = _putar_musik(_musik["damai"])
			_perang = _putar_musik(_musik["perang"])
	if _damai == null:
		return
	_sisa_perang = maxf(0.0, _sisa_perang - delta)
	_campur = move_toward(_campur, 1.0 if _sisa_perang > 0.0 else 0.0, delta * 0.35)
	var induk := 1.0 if musik_nyala else 0.0
	if _selesai:
		induk *= 0.35
	_damai.volume_db = _db((1.0 - _campur) * induk)
	_perang.volume_db = _db(_campur * induk)


func _putar_musik(stream: AudioStream) -> AudioStreamPlayer:
	var p := AudioStreamPlayer.new()
	p.stream = stream
	p.volume_db = -80.0
	add_child(p)
	p.play()
	return p


func _db(linear: float) -> float:
	return VOLUME_MUSIK + linear_to_db(maxf(linear, 0.0001))
