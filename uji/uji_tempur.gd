extends SceneTree
## Uji otomatis tahap 4. Jalankan:
##   godot --headless --path . --fixed-fps 60 --script res://uji/uji_tempur.gd

var _gagal := 0
var dunia: Dunia
var tempur: Modul


func _initialize() -> void:
	_jalankan()


func _jalankan() -> void:
	Sesi.mode_uji = true  # tanpa modul lain; tempur dipasang sendiri
	var utama: Node3D = load("res://skenario/utama.tscn").instantiate()
	root.add_child(utama)
	dunia = utama.dunia
	for i in 120:
		await physics_frame
		if utama.peta.siap():
			break
	var awal := dunia.unit.duplicate()
	var bk_pemain := dunia.buat_bangunan("balai_kota", dunia.pemain(), Vector3(-40, 0, 40))
	var bk_musuh := dunia.buat_bangunan("balai_kota", dunia.musuh(), Vector3(40, 0, -40))
	for u: Unit in awal:
		u.kena(9999)
	tempur = load("res://skrip/modul/tempur.gd").new()
	utama.modul["tempur"] = tempur
	utama.add_child(tempur)
	tempur.pasang(dunia, utama._ui)
	await _tunggu(1.0)

	# Serang jarak dekat, pengali serang, dan balas.
	dunia.pemain().pengubah["serang"] = 2.0
	var a := dunia.buat_unit("prajurit", dunia.pemain(), Vector3(-5, 0, 10))
	var w := dunia.buat_unit("warga", dunia.musuh(), Vector3(5, 0, 10))
	tempur.serang(a, w)
	await _tunggu_sampai(func() -> bool: return is_instance_valid(w) and w.hp < w.hp_maks, 6.0)
	_cek(is_instance_valid(w) and w.hp == 20.0, "pukulan pertama = serang x kali(serang)")
	await _tunggu(3.0)
	_cek(not is_instance_valid(w), "sasaran mati")
	dunia.pemain().pengubah.erase("serang")
	_hapus_unit()

	# Otomatis: prajurit menyerang, warga tidak.
	var p := dunia.buat_unit("prajurit", dunia.pemain(), Vector3(0, 0, 8))
	var warga := dunia.buat_unit("warga", dunia.pemain(), Vector3(3, 0, 8))
	var target := dunia.buat_unit("warga", dunia.musuh(), Vector3(0, 0, 14))
	await _tunggu(0.5)
	_cek(p.tugas != null, "prajurit menyerang sendiri musuh dekat")
	_cek(warga.tugas == null, "warga tidak menyerang sendiri")
	await _tunggu(8.0)
	_cek(not is_instance_valid(target), "musuh dekat mati")
	_hapus_unit()

	# Penembak memakai peluru.
	var t := dunia.buat_unit("penembak", dunia.pemain(), Vector3(0, 0, 8))
	var s := dunia.buat_unit("warga", dunia.musuh(), Vector3(0, 0, 16))
	await _tunggu(1.0)
	_cek(is_instance_valid(s) and s.hp < s.hp_maks, "penembak melukai dari jauh")
	_cek(t.global_position.distance_to(Vector3(0, 0, 8)) < 1.5, "penembak tidak maju (dalam jangkauan)")
	_hapus_unit()

	# Menara.
	var menara := dunia.buat_bangunan("menara", dunia.pemain(), Vector3(0, 0, 20))
	var k := dunia.buat_unit("warga", dunia.musuh(), Vector3(0, 0, 30))
	await _tunggu(1.0)
	_cek(is_instance_valid(k) and k.hp < k.hp_maks, "menara menembak")
	menara.kena(9999)
	_hapus_unit()

	# Pulih pasukan.
	var q := dunia.buat_unit("prajurit", dunia.pemain(), Vector3(0, 0, 10))
	tempur.beri_luka(q, 30.0)
	await _tunggu(5.0)
	_cek(q.hp == 60.0, "belum pulih sebelum jeda")
	await _tunggu(10.0)
	_cek(q.hp > 60.0, "pulih pelan setelah lama tak diserang (%.1f)" % q.hp)
	_hapus_unit()

	# Meriam kali_bangunan dan bangunan hancur.
	var rumah := dunia.buat_bangunan("rumah", dunia.musuh(), Vector3(12, 0, 12))
	var m := dunia.buat_unit("meriam", dunia.pemain(), Vector3(0, 0, 12))
	tempur.serang(m, rumah)
	await _tunggu_sampai(func() -> bool: return rumah.hp < rumah.hp_maks, 3.0)
	_cek(rumah.hp == 300.0 - 210.0, "kali_bangunan meriam (%.0f)" % rumah.hp)
	await _tunggu(7.0)
	_cek(not is_instance_valid(rumah), "bangunan hancur")
	_hapus_unit()

	# Klik kanan pada musuh, dan serang sambil jalan.
	var r := dunia.buat_unit("prajurit", dunia.pemain(), Vector3(-20, 0, 8))
	var jauh := dunia.buat_unit("warga", dunia.musuh(), Vector3(20, 0, 8))
	var kel: Array[Unit] = [r]
	_cek(dunia.penangan_perintah[0].call(kel, jauh.global_position), "klik kanan pada musuh ditangani")
	_cek(not dunia.penangan_perintah[0].call(kel, Vector3(0, 0, 25)), "klik tanah dibiarkan")
	r.beri_tugas(null)
	tempur.serang_jalan(kel, Vector3(30, 0, 8))
	await _tunggu(16.0)
	_cek(not is_instance_valid(jauh), "serang jalan menyerang musuh di jalan")
	_cek(r.global_position.distance_to(Vector3(30, 0, 8)) < 3.5, "lalu lanjut ke tujuan")
	_hapus_unit()

	await _uji_tembok()

	# Menang dan kalah.
	var hasil := []
	dunia.selesai.connect(func(menang: bool) -> void: hasil.append(menang))
	var sisa := dunia.buat_unit("warga", dunia.musuh(), Vector3(0, 0, -20))
	bk_musuh.kena(99999)
	_cek(hasil.is_empty(), "belum menang selama masih ada unit musuh")
	tempur.beri_luka(sisa, 999)
	_cek(hasil == [true], "menang bila unit dan bangunan musuh habis")
	_cek(utama._ui.has_node("LayarAkhir"), "layar akhir tampil")
	dunia.berakhir = false
	utama._ui.get_node("LayarAkhir").free()
	dunia.buat_unit("warga", dunia.musuh(), Vector3(0, 0, -20))
	bk_pemain.kena(99999)
	_cek(hasil == [true, false], "kalah bila unit dan bangunan pemain habis")

	print("GAGAL: %d" % _gagal if _gagal else "SEMUA LULUS")
	quit(1 if _gagal else 0)


## Hanya bila unit.gd sudah mendukung tembok (tahap 7).
func _uji_tembok() -> void:
	var penembak := dunia.buat_unit("penembak", dunia.musuh(), Vector3(0, 0, 13))
	if not penembak.has_method("naik"):
		print("lewati  tembok: unit.gd belum mendukung")
		_hapus_unit()
		return
	var tembok := dunia.buat_bangunan("tembok", dunia.musuh(), Vector3(0, 0, 14))
	await _tunggu(0.2)
	penembak.call("naik", tembok)
	var pedang := dunia.buat_unit("prajurit", dunia.pemain(), Vector3(0, 0, 11))
	tempur.serang(pedang, penembak)
	await _tunggu(3.0)
	_cek(is_instance_valid(penembak) and penembak.hp == penembak.hp_maks, "jarak dekat tidak memukul unit di tembok")
	_cek(tembok.hp < tembok.hp_maks, "jarak dekat beralih menyerang temboknya")
	tembok.kena(99999)
	_hapus_unit()


func _hapus_unit() -> void:
	for u: Unit in dunia.unit.duplicate():
		u.kena(99999)


func _tunggu(detik: float) -> void:
	for i in int(detik * 60):
		await physics_frame


func _tunggu_sampai(syarat: Callable, batas: float) -> void:
	for i in int(batas * 60):
		if syarat.call():
			return
		await physics_frame


func _cek(benar: bool, pesan: String) -> void:
	print(("lulus  " if benar else "GAGAL  ") + pesan)
	if not benar:
		_gagal += 1
