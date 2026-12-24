extends SceneTree
## Uji otomatis tahap 5: pertempuran utuh, pemain diam. Jalankan:
##   godot --headless --path . --fixed-fps 60 --script res://uji/uji_lawan.gd

var _gagal := 0


func _initialize() -> void:
	_jalankan()


func _jalankan() -> void:
	Sesi.mode_uji = false
	Sesi.daerah_lawan = "gresik"
	var utama: Node3D = load("res://skenario/utama.tscn").instantiate()
	root.add_child(utama)
	var dunia: Dunia = utama.dunia
	for i in 300:
		await physics_frame
		if utama.modul.has("lawan"):
			break
	var lawan: Node = utama.modul["lawan"]
	_cek(lawan.serangan_berikut >= 180.0, "serangan pertama paling cepat menit ke-3 (%.0f s)" % lawan.serangan_berikut)
	var hasil := []
	dunia.selesai.connect(func(menang: bool) -> void: hasil.append(menang))

	var pertama := -1.0
	var diserang := -1.0
	while lawan.waktu < 900.0 and hasil.is_empty():
		await physics_frame
		if pertama < 0.0 and lawan.gelombang > 0:
			pertama = lawan.waktu
			_laporan(dunia, lawan)
		if diserang < 0.0 and dunia.entitas().any(func(e: Entitas) -> bool: return e.tim == dunia.pemain() and e.hp < e.hp_maks):
			diserang = lawan.waktu
	_laporan(dunia, lawan)
	var t := dunia.musuh()
	_cek(dunia.unit.filter(func(u: Unit) -> bool: return u.tim == t and u.jenis == "warga").size() > 5, "lawan menambah warga")
	for jenis in ["rumah", "barak"]:
		_cek(dunia.bangunan.any(func(b: Bangunan) -> bool: return b.tim == t and b.jenis == jenis and b.selesai()), "lawan membangun %s" % jenis)
	_cek(t.zaman >= 2, "lawan naik zaman (%d)" % t.zaman)
	_cek(pertama >= 180.0, "gelombang pertama pada %.0f s" % pertama)
	_cek(diserang > 0.0, "pemain diserang pada %.0f s" % diserang)
	_cek(hasil == [false], "pemain yang diam akhirnya kalah (%.0f s)" % lawan.waktu)

	# Koalisi: pemain sudah besar.
	utama.free()
	Sesi.dikuasai = ["lamongan", "tuban", "bojonegoro", "jombang", "gresik"]
	Sesi.daerah_lawan = "mojokerto"
	utama = load("res://skenario/utama.tscn").instantiate()
	root.add_child(utama)
	dunia = utama.dunia
	for i in 300:
		await physics_frame
		if utama.modul.has("lawan"):
			break
	lawan = utama.modul["lawan"]
	_cek(lawan.koalisi == 3, "koalisi aktif (%d)" % lawan.koalisi)
	_cek(lawan.serangan_berikut >= 180.0, "tetap ada waktu membangun (%.0f s)" % lawan.serangan_berikut)
	lawan.waktu = lawan.serangan_berikut + 60.0  # tentara sendiri masih kosong
	for i in 90:
		await physics_frame
	var pasukan := dunia.unit.filter(func(u: Unit) -> bool: return u.tim == dunia.musuh() and u.jenis != "warga")
	_cek(lawan.gelombang == 1 and pasukan.size() >= 6, "sekutu mengirim pasukan (%d)" % pasukan.size())

	print("GAGAL: %d" % _gagal if _gagal else "SEMUA LULUS")
	quit(1 if _gagal else 0)


func _laporan(dunia: Dunia, lawan: Node) -> void:
	var t := dunia.musuh()
	var jenis := {}
	for e in dunia.entitas():
		if e.tim == t:
			jenis[e.jenis] = jenis.get(e.jenis, 0) + 1
	print("  [%.0f s] gelombang %d, zaman %d, lawan %s, stok %s" % [lawan.waktu, lawan.gelombang, t.zaman, jenis, t.stok])


func _cek(benar: bool, pesan: String) -> void:
	print(("lulus  " if benar else "GAGAL  ") + pesan)
	if not benar:
		_gagal += 1
