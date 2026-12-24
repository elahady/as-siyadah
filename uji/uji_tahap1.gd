extends SceneTree
## Uji otomatis tahap 1. Jalankan:
##   godot --headless --path . --fixed-fps 60 --script res://uji/uji_tahap1.gd

var _gagal := 0


func _initialize() -> void:
	_jalankan()


func _jalankan() -> void:
	Sesi.mode_uji = true
	var utama: Node3D = load("res://skenario/utama.tscn").instantiate()
	root.add_child(utama)
	var peta: Peta = utama.peta
	var pilihan: Pilihan = utama.pilihan
	for i in 120:
		await physics_frame
		if peta.siap():
			break
	_cek(peta.siap(), "navmesh siap")

	for u in pilihan.unit_semua:
		u.terpilih = true
	_cek(pilihan.terpilih().size() == 20, "20 unit terpilih")

	# Ke seberang tembok, lalu ke tengah hutan, lalu ke dalam batu.
	await _uji_jalan(peta, pilihan, Vector3(0, 0, -16), "seberang tembok", 5.0)
	await _uji_jalan(peta, pilihan, Vector3(30, 0, 18), "tengah hutan", 10.0)
	await _uji_jalan(peta, pilihan, Vector3(-13, 0, -2.5), "di dalam batu", 8.0)

	print("GAGAL: %d" % _gagal if _gagal else "SEMUA LULUS")
	quit(1 if _gagal else 0)


func _uji_jalan(peta: Peta, pilihan: Pilihan, titik: Vector3, nama: String, toleransi: float) -> void:
	pilihan.perintah_kelompok(titik)
	var menembus := 0
	var frame := 0
	var tenang := 0  # frame berturut-turut tanpa unit berjalan
	while frame < 60 * 30:
		await physics_frame
		frame += 1
		var bergerak := 0
		for u in pilihan.unit_semua:
			if u.berjalan:
				bergerak += 1
			var p := Vector2(u.global_position.x, u.global_position.z)
			for r in peta.rintangan:
				if r.has_point(p):
					menembus += 1
		tenang = tenang + 1 if bergerak == 0 else 0
		if tenang >= 180:
			break
	_cek(frame < 60 * 30, "%s: semua berhenti (%.1f detik)" % [nama, (frame - tenang) / 60.0])
	_cek(menembus == 0, "%s: tidak menembus rintangan (%d kali)" % [nama, menembus])

	var jauh_dari_slot := 0
	for u in pilihan.unit_semua:
		var selisih := u.tujuan() - u.global_position
		if Vector2(selisih.x, selisih.z).length() > 2.5:
			jauh_dari_slot += 1
	_cek(jauh_dari_slot == 0, "%s: tiap unit tiba di tempatnya (%d tertinggal)" % [nama, jauh_dari_slot])

	var terjauh := 0.0
	var terdekat_antar := INF
	for u in pilihan.unit_semua:
		terjauh = maxf(terjauh, u.global_position.distance_to(peta.titik_jalan(titik)))
		for v in pilihan.unit_semua:
			if u != v:
				terdekat_antar = minf(terdekat_antar, u.global_position.distance_to(v.global_position))
	_cek(terjauh <= toleransi, "%s: unit terjauh %.1f m dari tujuan" % [nama, terjauh])
	_cek(terdekat_antar > 0.5, "%s: tidak bertumpuk (jarak terdekat %.2f m)" % [nama, terdekat_antar])


func _cek(benar: bool, pesan: String) -> void:
	print(("lulus  " if benar else "GAGAL  ") + pesan)
	if not benar:
		_gagal += 1
