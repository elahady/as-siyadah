extends Modul
## Tahap 4: serang, darah, proyektil, menara, pulih, dan menang/kalah.
## Kontrak untuk modul lain: serang(), beri_luka(), serang_jalan().

const SELANG_PINDAI := 0.3
const JARAK_WASPADA := 10.0  # musuh sedekat ini diserang sendiri oleh pasukan
const JARAK_KEJAR := 18.0  # serangan otomatis menyerah bila sasaran sejauh ini
const JEDA_PULIH := 10.0  # detik tanpa diserang sebelum mulai pulih
const LAJU_PULIH := 1.5  # darah per detik
const LAJU_PELURU := 35.0
const LAYAR_KAMPANYE := "res://skenario/kampanye.tscn"

var waktu := 0.0

var _mode_serang_jalan := false
var _tunggu_pindai := 0.0
var _tunggu_pulih := 0.0
var _tunggu_peringatan := 0.0
var _bar := Control.new()


func pasang(dunia_permainan: Dunia, lapisan_ui: CanvasLayer) -> void:
	super.pasang(dunia_permainan, lapisan_ui)
	dunia.penangan_perintah.append(_perintah)
	dunia.penyedia_aksi.append(_aksi)
	dunia.entitas_hilang.connect(_cek_akhir)
	dunia.selesai.connect(_tampilkan_akhir)
	_bar.set_anchors_preset(Control.PRESET_FULL_RECT)
	_bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_bar.draw.connect(_gambar_bar)
	ui.add_child(_bar)
	ui.move_child(_bar, 0)


# ---------------------------------------------------------------- kontrak

## Perintahkan unit menyerang satu sasaran.
func serang(u: Unit, target: Entitas) -> void:
	if _sah(u) and _sah(target) and u.tim != target.tim:
		u.beri_tugas(TugasSerang.new(self, target, false))


## Berjalan ke titik sambil menyerang musuh yang ditemui. Warga hanya berjalan.
func serang_jalan(kelompok: Array[Unit], titik: Vector3) -> void:
	var kolom := ceili(sqrt(kelompok.size()))
	for i in kelompok.size():
		var u := kelompok[i]
		u.beri_tugas(null)  # penembak di tembok baru mau turun bila tanpa tugas
		@warning_ignore("integer_division")
		var geser := Vector3(i % kolom - (kolom - 1) / 2.0, 0, i / kolom - (kolom - 1) / 2.0) * 1.5
		u.perintah_jalan(titik + geser)
		u.beri_tugas(null if u.jenis == "warga" else TugasSerangJalan.new(self, u.tujuan()))


func beri_luka(target: Entitas, luka: float, penyerang: Entitas = null) -> void:
	if not _sah(target):
		return
	target.set_meta("kena_pada", waktu)
	_peringatkan(target)
	target.kena(luka)
	if not _sah(penyerang) or penyerang.tim == target.tim:
		return
	if target.hidup and target is Unit:
		_balas(target, penyerang)
	# Teman yang menganggur di dekatnya ikut membantu.
	for u in dunia.unit:
		if u != target and u.tim == target.tim and u.jenis != "warga" \
				and u.global_position.distance_to(target.global_position) < 8.0:
			_balas(u, penyerang)


# ---------------------------------------------------------------- bantuan

static func _sah(e: Variant) -> bool:
	return is_instance_valid(e) and e.hidup


## Jarak di bidang tanah dari titik ke tepi sasaran (bangunan dihitung kotak).
static func jarak_ke(e: Entitas, titik: Vector3) -> float:
	if e is Bangunan:
		var r: Rect2 = e.alas()
		var p := Vector2(titik.x, titik.z)
		return p.distance_to(p.clamp(r.position, r.end))
	return e.jarak_dari(titik)


## Jangkauan unit sekarang; modul markas menambahnya untuk yang di atas tembok.
static func jangkauan(u: Unit) -> float:
	return u.call("jangkauan") if u.has_method("jangkauan") else Data.UNIT[u.jenis].jangkauan


## Ruas tembok yang dinaiki sasaran, atau null. Petarung jarak dekat tidak bisa
## memukul ke atas: mereka harus meruntuhkan ruasnya.
static func tembok_dari(e: Entitas) -> Bangunan:
	return e.get("di_atas") as Bangunan if e is Unit else null


## Musuh terdekat dalam jarak; unit didahulukan daripada bangunan.
func cari_musuh(pihak: Tim, titik: Vector3, jarak_maks: float, bisa_ke_atas := true) -> Entitas:
	var hasil: Entitas = null
	var terbaik := jarak_maks
	for u in dunia.unit:
		if u.hidup and u.tim != pihak and (bisa_ke_atas or tembok_dari(u) == null):
			var d := jarak_ke(u, titik)
			if d < terbaik:
				terbaik = d
				hasil = u
	if hasil:
		return hasil
	for b in dunia.bangunan:
		if b.hidup and b.tim != pihak:
			var d := jarak_ke(b, titik)
			if d < terbaik:
				terbaik = d
				hasil = b
	return hasil


func jarak_waspada(u: Unit) -> float:
	if tembok_dari(u):
		return jangkauan(u)  # yang di tembok tidak mengejar
	return maxf(JARAK_WASPADA, jangkauan(u) + 2.0)


func cari_untuk(u: Unit) -> Entitas:
	return cari_musuh(u.tim, u.global_position, jarak_waspada(u), jangkauan(u) > 3.0)


func _balas(u: Unit, penyerang: Entitas) -> void:
	var t := u.tugas as TugasSerang
	if u.tugas == null and not u.berjalan:
		u.beri_tugas(TugasSerang.new(self, penyerang, true))
	elif t and t.otomatis and penyerang is Unit and _sah(t.target) and t.target is Bangunan:
		u.beri_tugas(TugasSerang.new(self, penyerang, true))


func _peringatkan(target: Entitas) -> void:
	if target.tim == dunia.pemain() and _tunggu_peringatan <= 0.0:
		_tunggu_peringatan = 15.0
		dunia.pesan.emit("Bangunanmu diserang!" if target is Bangunan else "Pasukanmu diserang!")


## Satu pukulan atau tembakan bila jedanya sudah lewat.
func pukul(penyerang: Entitas, target: Entitas, data: Dictionary) -> void:
	if waktu < penyerang.get_meta("siap_pada", 0.0):
		return
	penyerang.set_meta("siap_pada", waktu + data.jeda)
	var luka: float = data.serang * penyerang.tim.kali("serang")
	if target is Bangunan:
		luka *= data.get("kali_bangunan", 1.0)
	if data.jangkauan <= 3.0:
		beri_luka(target, luka, penyerang)
		return
	var p := Peluru.new()
	p.tempur = self
	p.target = target
	p.penyerang = penyerang
	p.luka = luka
	p.position = penyerang.global_position + Vector3(0, 5.5 if penyerang is Bangunan else 1.1, 0)
	dunia.add_child(p)


# ---------------------------------------------------------------- tiap frame

func _physics_process(delta: float) -> void:
	if dunia == null:
		return
	waktu += delta
	_tunggu_peringatan -= delta
	_tunggu_pindai -= delta
	if _tunggu_pindai <= 0.0:
		_tunggu_pindai = SELANG_PINDAI
		for u in dunia.unit:
			if u.hidup and u.jenis != "warga" and u.tugas == null and not u.berjalan:
				var m := cari_untuk(u)
				if m:
					u.beri_tugas(TugasSerang.new(self, m, true))
	for b in dunia.bangunan.duplicate():
		if not b.hidup or not b.selesai():
			continue
		var d: Dictionary = Data.BANGUNAN[b.jenis]
		if d.has("serang") and waktu >= b.get_meta("siap_pada", 0.0):
			var m := cari_musuh(b.tim, b.global_position, d.jangkauan)
			if m:
				pukul(b, m, d)
	_tunggu_pulih -= delta
	if _tunggu_pulih <= 0.0:
		_tunggu_pulih += 1.0
		for u in dunia.unit:
			if u.jenis != "warga" and u.hp < u.hp_maks and waktu - u.get_meta("kena_pada", -INF) >= JEDA_PULIH:
				u.pulihkan(LAJU_PULIH * u.tim.kali("pulih"))


func _process(_delta: float) -> void:
	_bar.queue_redraw()


func _gambar_bar() -> void:
	var kamera := get_viewport().get_camera_3d()
	if kamera == null or dunia == null:
		return
	for e in dunia.entitas():
		if not e.hidup or (e.hp >= e.hp_maks and not e.terpilih):
			continue
		var bangunan := e is Bangunan
		var tinggi := 2.0
		if bangunan:
			tinggi = 7.0 if e.jenis in ["menara", "balai_kota"] else 4.0
		var titik := e.global_position + Vector3(0, tinggi, 0)
		if kamera.is_position_behind(titik):
			continue
		var lebar := 70.0 if bangunan else 30.0
		var pojok := kamera.unproject_position(titik) - Vector2(lebar * 0.5, 0)
		_bar.draw_rect(Rect2(pojok - Vector2.ONE, Vector2(lebar + 2, 6)), Color(0, 0, 0, 0.7))
		var warna := Color(0.3, 0.9, 0.3) if e.tim == dunia.pemain() else Color(0.95, 0.3, 0.2)
		_bar.draw_rect(Rect2(pojok, Vector2(lebar * clampf(e.hp / e.hp_maks, 0.0, 1.0), 4)), warna)


# ---------------------------------------------------------------- perintah pemain

func _perintah(kelompok: Array[Unit], titik: Vector3) -> bool:
	if kelompok.is_empty():
		return false
	var musuh := _musuh_diklik(kelompok[0].tim, titik)
	if musuh:
		_mode_serang_jalan = false
		for u in kelompok:
			serang(u, musuh)
		return true
	if not (_mode_serang_jalan or Input.is_key_pressed(KEY_CTRL)):
		return false
	_mode_serang_jalan = false
	var pilihan: Variant = get_parent().get("pilihan")
	if pilihan and pilihan.terpilih() == kelompok:
		for u in kelompok:
			u.beri_tugas(null)
		pilihan.perintah_kelompok(titik)
		for u in kelompok:
			u.beri_tugas(null if u.jenis == "warga" else TugasSerangJalan.new(self, u.tujuan()))
	else:
		serang_jalan(kelompok, titik)
	return true


## Musuh di bawah kursor: di titik tanah, atau (klik dari tetikus) pada badannya di layar.
func _musuh_diklik(pihak: Tim, titik: Vector3) -> Entitas:
	var kamera := get_viewport().get_camera_3d()
	var tetikus := get_viewport().get_mouse_position()
	var asal := Vector3.ZERO
	var arah := Vector3.ZERO
	var dari_tetikus := false
	if kamera:
		asal = kamera.project_ray_origin(tetikus)
		arah = kamera.project_ray_normal(tetikus)
		var tanah: Variant = Plane(Vector3.UP, 0.0).intersects_ray(asal, arah)
		dari_tetikus = tanah != null and tanah.distance_to(titik) < 0.5
	var terbaik := 28.0
	var hasil: Entitas = null
	for u in dunia.unit:
		if u.tim == pihak or not u.hidup:
			continue
		if dari_tetikus:
			var d := kamera.unproject_position(u.global_position + Vector3(0, 0.8, 0)).distance_to(tetikus)
			if d < terbaik:
				terbaik = d
				hasil = u
		if hasil == null and u.jarak_dari(titik) < 0.6:
			hasil = u
	if hasil:
		return hasil
	for b in dunia.bangunan:
		if b.tim == pihak or not b.hidup:
			continue
		var r := b.alas()
		var kotak := AABB(Vector3(r.position.x, 0, r.position.y), Vector3(r.size.x, 3.0, r.size.y))
		if r.grow(0.5).has_point(Vector2(titik.x, titik.z)) \
				or (dari_tetikus and kotak.intersects_ray(asal, arah) != null):
			return b
	return null


func _aksi(terpilih: Array[Entitas]) -> Array:
	var ada := terpilih.any(func(e: Entitas) -> bool:
		return e is Unit and e.jenis != "warga" and e.tim == dunia.pemain())
	if not ada:
		_mode_serang_jalan = false
		return []
	return [{"teks": "Serang Jalan: klik kanan" if _mode_serang_jalan else "Serang Jalan", "aktif": true,
		"info": "Berjalan sambil menyerang musuh di jalan. Bisa juga Ctrl + klik kanan.",
		"panggil": func() -> void: _mode_serang_jalan = not _mode_serang_jalan}]


# ---------------------------------------------------------------- menang dan kalah

func _cek_akhir(e: Entitas) -> void:
	var t := e.tim
	if dunia.unit.any(func(u: Unit) -> bool: return u.tim == t) \
			or dunia.bangunan.any(func(b: Bangunan) -> bool: return b.tim == t):
		return
	dunia.akhiri(t != dunia.pemain())


func _tampilkan_akhir(menang: bool) -> void:
	var layar := Control.new()
	layar.name = "LayarAkhir"
	layar.set_anchors_preset(Control.PRESET_FULL_RECT)
	layar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui.add_child(layar)
	# Ada peta kampanye: modul peradaban yang mengurus tengah layar.
	var kampanye := ResourceLoader.exists(LAYAR_KAMPANYE)

	var judul := Label.new()
	judul.text = "MENANG" if menang else "KALAH"
	judul.add_theme_font_size_override("font_size", 72)
	judul.add_theme_color_override("font_color", Color(1.0, 0.85, 0.25) if menang else Color(1.0, 0.35, 0.3))
	judul.add_theme_color_override("font_outline_color", Color.BLACK)
	judul.add_theme_constant_override("outline_size", 12)
	judul.anchor_left = 0.5
	judul.anchor_right = 0.5
	judul.anchor_top = 0.3  # di bawah tombol "Kembali ke peta" milik peradaban
	judul.anchor_bottom = 0.3
	judul.grow_horizontal = Control.GROW_DIRECTION_BOTH
	layar.add_child(judul)

	var tombol := Button.new()
	tombol.text = "Main lagi"
	tombol.custom_minimum_size = Vector2(200, 60)
	tombol.anchor_left = 0.5
	tombol.anchor_right = 0.5
	tombol.anchor_top = 0.9 if kampanye else 0.55
	tombol.anchor_bottom = tombol.anchor_top
	tombol.grow_horizontal = Control.GROW_DIRECTION_BOTH
	tombol.pressed.connect(func() -> void: get_tree().reload_current_scene())
	layar.add_child(tombol)


# ---------------------------------------------------------------- tugas dan peluru

class TugasSerang extends Tugas:
	var tempur: Node
	var target: Entitas
	var otomatis: bool  # dimulai sendiri: menyerah bila sasaran kabur jauh
	var _tunggu := 0.0

	func _init(modul_tempur: Node, sasaran: Entitas, sendiri: bool) -> void:
		tempur = modul_tempur
		target = sasaran
		otomatis = sendiri

	func jalankan(u: Unit, delta: float) -> bool:
		if not is_instance_valid(target) or not target.hidup:
			if u.berjalan:
				u.berhenti()
			return false
		var d: Dictionary = Data.UNIT[u.jenis]
		var capai: float = tempur.jangkauan(u)
		if capai <= 3.0 and tempur.tembok_dari(target):
			target = tempur.tembok_dari(target)
		var jarak: float = tempur.jarak_ke(target, u.global_position)
		if jarak - u.radius <= capai:
			if u.berjalan:
				u.berhenti()
			var arah := target.global_position - u.global_position
			u.rotation.y = atan2(-arah.x, -arah.z)
			tempur.pukul(u, target, d)
			return true
		if tempur.tembok_dari(u):
			if otomatis:
				return false
			u.call("turun")  # diperintah menyerang yang di luar jangkauan
		if otomatis and jarak > maxf(tempur.JARAK_KEJAR, capai + 6.0):
			if u.berjalan:
				u.berhenti()
			return false
		_tunggu -= delta
		if _tunggu <= 0.0 or not u.berjalan:
			# Sudah berhenti tapi belum sampai: terhalang teman, cari sisi lain.
			var sisi := not u.berjalan and _tunggu > 0.0
			_tunggu = 0.6 if target is Unit else 2.0
			u.perintah_jalan(_titik_dekat(u, sisi))
		return true

	func _titik_dekat(u: Unit, sisi_lain: bool) -> Vector3:
		if target is Unit:
			return target.global_position
		var r: Rect2 = (target as Bangunan).alas().grow(0.6)
		var dari := Vector2(u.global_position.x, u.global_position.z)
		if sisi_lain:
			var pusat := r.get_center()
			dari = pusat + (dari - pusat).rotated(randf_range(-1.8, 1.8))
		var p := dari.clamp(r.position, r.end)
		return Vector3(p.x, 0, p.y)


class TugasSerangJalan extends Tugas:
	var tempur: Node
	var tujuan: Vector3
	var _serang: TugasSerang = null
	var _tunggu := 0.0
	var _ulang := 0

	func _init(modul_tempur: Node, titik: Vector3) -> void:
		tempur = modul_tempur
		tujuan = titik

	func jalankan(u: Unit, delta: float) -> bool:
		if _serang:
			if _serang.jalankan(u, delta):
				return true
			_serang = null
			_ulang = 0
			u.perintah_jalan(tujuan)
		_tunggu -= delta
		if _tunggu <= 0.0:
			_tunggu = tempur.SELANG_PINDAI
			var m: Entitas = tempur.cari_untuk(u)
			if m:
				_serang = TugasSerang.new(tempur, m, true)
				return true
		if not u.berjalan:
			if u.global_position.distance_to(tujuan) < 2.5 or _ulang >= 4:
				return false
			_ulang += 1
			u.perintah_jalan(tujuan)
		return true


class Peluru extends Node3D:
	var tempur: Node
	var target: Entitas
	var penyerang: Entitas
	var luka := 0.0
	var _tuju := Vector3.ZERO

	func _ready() -> void:
		var bola := SphereMesh.new()
		bola.radius = 0.15
		bola.height = 0.3
		var bahan := StandardMaterial3D.new()
		bahan.albedo_color = Color(1.0, 0.85, 0.3)
		bahan.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		var node := MeshInstance3D.new()
		node.mesh = bola
		node.material_override = bahan
		add_child(node)

	func _physics_process(delta: float) -> void:
		var masih := is_instance_valid(target) and target.hidup
		if masih:
			_tuju = target.global_position + Vector3(0, 1.0, 0)
		var langkah := tempur.LAJU_PELURU as float * delta
		if position.distance_to(_tuju) > langkah:
			position = position.move_toward(_tuju, langkah)
			return
		if masih:
			var asal: Entitas = null
			if is_instance_valid(penyerang):
				asal = penyerang
			tempur.beri_luka(target, luka, asal)
		queue_free()
