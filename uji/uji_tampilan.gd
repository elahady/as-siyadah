extends SceneTree
## Uji otomatis tahap 9 (tampilan, HUD, suara). Jalankan:
##   godot --headless --path . --fixed-fps 60 --script res://uji/uji_tampilan.gd

const MU := preload("res://skrip/modul/model_unit.gd")
const MB := preload("res://skrip/modul/model_bangunan.gd")
const MA := preload("res://skrip/modul/model_alam.gd")
const Sintesis := preload("res://skrip/modul/sintesis.gd")

var _gagal := 0
var _utama: Node3D
var _dunia: Dunia


func _initialize() -> void:
	_jalankan()


func _jalankan() -> void:
	_uji_model()
	_uji_suara()
	_utama = load("res://skenario/utama.tscn").instantiate()
	root.add_child(_utama)
	_utama.kamera.geser_tepi = false
	for i in 300:
		await physics_frame
		if _utama.modul.has("suara"):
			break
	_dunia = _utama.dunia
	_cek(_utama.modul.has("tampilan"), "modul tampilan dimuat")
	_cek(_utama.modul.has("suara"), "modul suara dimuat")
	await _tunggu(0.4)
	await _uji_pasang()
	await _uji_tempur()
	await _uji_nuklir()
	_uji_hud()
	print("GAGAL: %d" % _gagal if _gagal else "SEMUA LULUS")
	quit(1 if _gagal else 0)


func _uji_model() -> void:
	var warna := Color(0.7, 0.1, 0.1)
	for jenis: String in Data.UNIT:
		var n := MU.buat(jenis, warna)
		var ada := 0
		for m in n.find_children("*", "MeshInstance3D", true, false):
			ada += (m as MeshInstance3D).mesh.get_surface_count()
		_cek(ada > 0, "model unit %s punya mesh" % jenis)
		n.free()
	for jenis: String in Data.BANGUNAN:
		var m := MB.mesh(jenis, warna)
		_cek(m.get_surface_count() > 0 and m.get_aabb().size.length() > 1.0, "model bangunan %s punya mesh" % jenis)
	for bahan in Data.BAHAN:
		_cek(MA.sumber(bahan).get_surface_count() > 0, "model sumber %s punya mesh" % bahan)
	_cek(MA.tanah().get_surface_count() == 1, "tanah punya mesh")
	# Model tiap jenis berbeda satu dengan yang lain.
	var ukuran := {}
	for jenis: String in Data.BANGUNAN:
		var a := MB.mesh(jenis, warna).get_aabb()
		ukuran[jenis] = "%.1f/%.1f/%.1f" % [a.size.x, a.size.y, a.size.z]
	var unik := {}
	for v in ukuran.values():
		unik[v] = true
	_cek(unik.size() >= Data.BANGUNAN.size() - 1, "bentuk bangunan berbeda-beda (%d dari %d)" % [unik.size(), Data.BANGUNAN.size()])


func _uji_suara() -> void:
	var semua := Sintesis.semua()
	var ok := true
	for nama: String in semua:
		var w: AudioStreamWAV = semua[nama]
		if w.data.size() < 200 or w.get_length() <= 0.0:
			ok = false
			print("  efek kosong: ", nama)
	_cek(ok and semua.size() >= 20, "semua efek suara tersintesis (%d)" % semua.size())
	var damai := Sintesis.musik_damai()
	_cek(damai.get_length() > 20.0 and damai.loop_mode == AudioStreamWAV.LOOP_FORWARD, "musik damai tersintesis (%.0f detik, berulang)" % damai.get_length())
	var data := damai.data
	var puncak := 0
	for i in range(0, data.size(), 2):
		puncak = maxi(puncak, absi(data.decode_s16(i)))
	_cek(puncak > 3000 and puncak < 32767, "musik tidak sunyi dan tidak pecah (puncak %d)" % puncak)


func _uji_pasang() -> void:
	var semua_berhias := true
	for u in _dunia.unit:
		if u.get_node_or_null("Wujud") == null:
			semua_berhias = false
	for b in _dunia.bangunan:
		if b._badan.get_node_or_null("Model") == null:
			semua_berhias = false
	_cek(semua_berhias, "unit dan bangunan awal sudah bermodel")
	var asli := 0
	for u in _dunia.unit:
		for c in u.get_children():
			if c is MeshInstance3D and c != u._cincin:
				asli += 1
	_cek(asli == 0, "bentuk sederhana lama sudah dilepas")
	var baru := _dunia.buat_unit("tank", _dunia.pemain(), Vector3(10, 0, 30))
	_cek(baru.get_node_or_null("Wujud/Laras") != null, "unit baru ikut bermodel (tank punya laras)")
	var hero := _dunia.buat_unit("gajah_mada", _dunia.pemain(), Vector3(12, 0, 30))
	_cek((hero.get_node("Wujud") as Node3D).scale.x > 1.2, "pahlawan lebih besar")
	var rumah := _dunia.buat_bangunan("rumah", _dunia.pemain(), Vector3(16, 0, 28), false)
	_cek(rumah.get_node_or_null("Perancah") != null, "bangunan sedang dibangun berperancah")
	rumah.bangun(1.0)
	await _tunggu(0.5)
	_cek(rumah.get_node_or_null("Perancah") == null or rumah.get_node("Perancah").is_queued_for_deletion(), "perancah hilang setelah rampung")
	# Tanah lama diganti, hitbox navmesh tidak berubah.
	var ada_tanah := _utama.peta.get_node_or_null("Tanah") != null
	_cek(ada_tanah, "tanah baru terpasang")
	_cek(_utama.peta.rintangan.size() > 20, "rintangan navmesh tidak berubah (%d)" % _utama.peta.rintangan.size())
	baru.kena(9999)
	hero.kena(9999)
	rumah.kena(99999)
	await _tunggu(5)


func _uji_tempur() -> void:
	var tampilan: Node = _utama.modul["tampilan"]
	var peristiwa: Array[String] = []
	tampilan.peristiwa.connect(func(nama: String, _p: Vector3) -> void: peristiwa.append(nama))
	var a := _dunia.buat_unit("prajurit", _dunia.pemain(), Vector3(-30, 0, 0))
	var b := _dunia.buat_unit("prajurit", _dunia.musuh(), Vector3(-30, 0, -2))
	var t := _dunia.buat_unit("penembak", _dunia.pemain(), Vector3(-26, 0, 6))
	_utama.modul["tempur"].serang(a, b)
	_utama.modul["tempur"].serang(t, b)
	await _tunggu(8)
	_cek("pukul" in peristiwa or "tembak" in peristiwa, "serangan memicu peristiwa suara (%s)" % ", ".join(peristiwa.slice(0, 4)))
	_cek("kena_unit" in peristiwa, "luka memicu peristiwa")
	_cek("mati_unit" in peristiwa, "kematian unit memicu peristiwa")
	var efek := _dunia.get_node("Efek")
	_cek(efek.get_child_count() > 0, "mayat dan efek ada di node Efek")
	await _tunggu(10)
	var tangan := a.get_node_or_null("Wujud/LenganK") if is_instance_valid(a) else null
	if tangan:
		_cek(tangan is Node3D, "lengan unit bisa dianimasikan")
	# Bangunan hancur: runtuh.
	var bk := _dunia.buat_bangunan("barak", _dunia.musuh(), Vector3(-30, 0, -20))
	bk.kena(bk.hp_maks * 0.6)
	await _tunggu(2)
	var berasap := false
	for c in bk.get_children():
		if c is CPUParticles3D:
			berasap = true
	_cek(berasap, "bangunan rusak parah berasap")
	bk.kena(99999)
	await _tunggu(2)
	_cek("runtuh" in peristiwa, "bangunan runtuh memicu peristiwa")
	await _tunggu(3)


func _uji_nuklir() -> void:
	var per: Object = _utama.modul["peradaban"]
	var tim := _dunia.pemain()
	tim.zaman = 4
	tim.teknologi["nuklir"] = true
	tim.stok.uranium = 500
	tim.stok.emas = 500
	var peristiwa: Array[String] = []
	_utama.modul["tampilan"].peristiwa.connect(func(nama: String, _p: Vector3) -> void: peristiwa.append(nama))
	_cek(per.luncurkan_nuklir(tim, Vector3(0, 0, 0)), "rudal diluncurkan")
	await _tunggu(1)
	_cek("nuklir_luncur" in peristiwa, "peluncuran memicu peristiwa dan rudal tampak")
	await _tunggu(Data.NUKLIR.jatuh + 2.0)
	_cek("nuklir_ledak" in peristiwa, "ledakan nuklir memicu peristiwa")
	await _tunggu(2)


func _uji_hud() -> void:
	var hud: Control = _utama.modul["tampilan"].hud
	_cek(hud != null and hud.size.x > 100.0, "HUD memenuhi layar (%s)" % str(hud.size))
	var bar: Control = hud._bar
	_cek(bar.size.x > 300.0 and bar.get_rect().end.x <= hud.size.x, "bilah bahan muat di lebar layar")
	var mini: Control = hud._minimap
	_cek(mini.get_rect().end.x <= hud.size.x and mini.get_rect().end.y <= hud.size.y, "minimap di dalam layar")
	_cek(hud._tombol_peta != null and hud._tombol_peta.visible, "tombol kembali ke peta ada")
	var panel: Control = _utama._panel
	_cek(panel is HFlowContainer, "panel tombol membungkus baris")
	# Klik minimap memindahkan kamera.
	var kamera: KameraRts = _utama.kamera
	mini._ke(Vector2(30, 30))
	_cek(kamera.position.x < -30.0 and kamera.position.z < -30.0, "minimap memindahkan kamera")


func _tunggu(detik: float) -> void:
	for i in int(detik * 60):
		await physics_frame


func _cek(benar: bool, pesan: String) -> void:
	print(("lulus  " if benar else "GAGAL  ") + pesan)
	if not benar:
		_gagal += 1
