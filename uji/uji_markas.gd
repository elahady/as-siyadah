extends SceneTree
## Uji otomatis markas dan tembok (tahap 3 dan 7). Jalankan:
##   godot --headless --path . --fixed-fps 60 --script res://uji/uji_markas.gd

var _gagal := 0
var _utama: Node3D
var _dunia: Dunia
var _markas: Modul


func _initialize() -> void:
	_jalankan()


func _jalankan() -> void:
	_utama = load("res://skenario/utama.tscn").instantiate()
	root.add_child(_utama)
	_utama.kamera.geser_tepi = false
	for i in 300:
		await physics_frame
		if _utama.modul.has("markas"):
			break
	_dunia = _utama.dunia
	_markas = _utama.modul.get("markas")
	_cek(_markas != null, "modul markas dimuat")
	if _markas == null:
		quit(1)
		return
	await _tunggu(10)
	await _uji_dirikan()
	await _uji_latih()
	await _uji_tembok()
	await _uji_input()
	print("GAGAL: %d" % _gagal if _gagal else "SEMUA LULUS")
	quit(1 if _gagal else 0)


func _uji_dirikan() -> void:
	var tim := _dunia.pemain()
	var warga := _warga(tim)
	tim.stok.kayu = 1000
	tim.stok.batu = 1000
	var kayu: int = tim.stok.kayu
	var batas := tim.pop_batas
	var rumah: Bangunan = _markas.dirikan(tim, "rumah", Vector3(14, 0, 32), warga)
	_cek(rumah != null and not rumah.selesai(), "rumah diletakkan, belum jadi")
	_cek(kayu - tim.stok.kayu == 50, "biaya rumah 50 kayu dibayar")
	_cek(_markas.dirikan(tim, "rumah", Vector3(15, 0, 32), warga) == null, "tumpang tindih ditolak")
	_cek(_markas.dirikan(tim, "rumah", Vector3(-12, 0, -24), warga) == null, "di atas batu ditolak")
	_cek(_markas.dirikan(tim, "rumah", Vector3(60, 0, 0), warga) == null, "luar peta ditolak")
	_cek(_markas.dirikan(tim, "bengkel", Vector3(20, 0, 40), warga) == null, "bengkel terkunci di zaman 1")
	await _sampai(func() -> bool: return rumah.selesai(), 30)
	_cek(rumah.selesai(), "warga menyelesaikan rumah")
	_cek(tim.pop_batas == batas + 10, "batas penduduk bertambah")

	rumah.kena(100)
	var luka := rumah.hp
	var pekerja: Array[Unit] = [warga[0]]
	var ditangani: bool = _dunia.penangan_perintah.any(
		func(p: Callable) -> bool: return p.call(pekerja, rumah.position))
	_cek(ditangani, "klik kanan bangunan rusak ditangani")
	await _sampai(func() -> bool: return rumah.hp >= rumah.hp_maks, 30)
	_cek(rumah.hp > luka and rumah.hp >= rumah.hp_maks, "diperbaiki sampai penuh")

	tim.pengubah["biaya_bangunan"] = 0.8
	kayu = tim.stok.kayu
	var rumah2: Bangunan = _markas.dirikan(tim, "rumah", Vector3(-14, 0, 32), [] as Array[Unit])
	_cek(rumah2 != null and kayu - tim.stok.kayu == 40, "pengubah biaya_bangunan dipakai")
	tim.pengubah.erase("biaya_bangunan")

	# Komputer memakai jalur yang sama.
	var lawan := _dunia.musuh()
	lawan.stok.kayu = 500
	var barak: Bangunan = _markas.dirikan(lawan, "barak", Vector3(14, 0, -36), _warga(lawan))
	_cek(barak != null, "komputer bisa mendirikan barak")
	await _sampai(func() -> bool: return barak.selesai(), 45)
	_cek(barak.selesai(), "warga komputer menyelesaikan barak")


func _uji_latih() -> void:
	var tim := _dunia.pemain()
	var balai := _cari("balai_kota", tim)
	tim.stok.pangan = 5000
	var awal := _warga(tim).size()
	var pangan: int = tim.stok.pangan
	_cek(not _markas.latih(balai, "prajurit"), "prajurit tidak bisa dilatih di balai kota")
	_cek(_markas.latih(balai, "warga"), "warga masuk antrean")
	_cek(pangan - tim.stok.pangan == 50, "biaya warga dibayar")
	tim.pengubah.erase("latih")  # bonus komoditas Lamongan diuji terpisah
	_markas.latih(balai, "warga")
	_markas.batal_latih(balai)
	_cek(_markas.antrean(balai).size() == 1 and pangan - tim.stok.pangan == 50, "batal mengembalikan biaya")
	await _tunggu(60 * 10)
	_cek(_warga(tim).size() == awal, "belum keluar sebelum 12 detik")
	await _tunggu(60 * 3)
	_cek(_warga(tim).size() == awal + 1, "warga keluar setelah 12 detik")
	var baru: Unit = _warga(tim).back()
	_cek(not balai.alas().has_point(Vector2(baru.position.x, baru.position.z)), "keluar di luar bangunan")

	tim.pengubah["latih"] = 2.0
	_markas.latih(balai, "warga")
	await _tunggu(60 * 7)
	_cek(_warga(tim).size() == awal + 2, "pengubah latih mempercepat (2x)")
	tim.pengubah.erase("latih")

	var batas := tim.pop_batas
	tim.pop_batas = tim.pop + 2
	_cek(_markas.latih(balai, "warga") and _markas.latih(balai, "warga"), "dua pesanan muat")
	_cek(not _markas.latih(balai, "warga"), "antrean ikut dihitung dalam batas penduduk")
	_markas.batal_latih(balai)
	_markas.batal_latih(balai)
	tim.pop_batas = batas

	var lawan := _dunia.musuh()
	var barak := _cari("barak", lawan)
	lawan.stok.pangan = 500
	lawan.stok.kayu = 500
	lawan.stok.emas = 500
	_cek(not _markas.latih(barak, "penembak"), "penembak terkunci di zaman 1")
	_cek(_markas.latih(barak, "prajurit"), "komputer melatih prajurit")
	var pangan_lawan: int = lawan.stok.pangan
	barak.kena(100000)
	_cek(lawan.stok.pangan == pangan_lawan + 60, "barak hancur: biaya antrean kembali")
	await physics_frame


func _uji_tembok() -> void:
	var tim := _dunia.pemain()
	tim.stok.batu = 1000
	var batu: int = tim.stok.batu
	var warga := _warga(tim)
	var tembok: Array[Bangunan] = _markas.dirikan_tembok(tim, Vector3(-8, 0, 20), Vector3(8, 0, 20), warga)
	_cek(tembok.size() == 9 and batu - tim.stok.batu == 180, "tembok 9 ruas, 180 batu (%d ruas)" % tembok.size())
	var miring: Array[Vector3] = _markas.petak_tembok(Vector3.ZERO, Vector3(8, 0, 6))
	var rapat := true
	for i in range(1, miring.size()):
		rapat = rapat and is_equal_approx(miring[i].distance_to(miring[i - 1]), 2.0)
	_cek(rapat and miring.size() == 8, "tembok miring tidak bercelah")
	await _sampai(func() -> bool: return tembok.all(func(b: Bangunan) -> bool: return b.selesai()), 90)
	_cek(tembok.all(func(b: Bangunan) -> bool: return b.selesai()), "warga menyelesaikan seluruh tembok")

	var penembak := _dunia.buat_unit("penembak", tim, Vector3(0, 0, 25))
	var prajurit := _dunia.buat_unit("prajurit", tim, Vector3(3, 0, 25))
	var ruas: Bangunan = tembok[4]
	_cek(not _markas.naik(prajurit, ruas), "prajurit tidak bisa naik")
	var pilih: Array[Unit] = [penembak]
	var ditangani: bool = _dunia.penangan_perintah.any(
		func(p: Callable) -> bool: return p.call(pilih, ruas.position))
	_cek(ditangani, "klik kanan tembok dengan penembak ditangani")
	await _sampai(func() -> bool: return penembak.di_atas != null, 15)
	_cek(penembak.di_atas == ruas and is_equal_approx(penembak.global_position.y, 2.0), "penembak di atas tembok")
	await _tunggu(120)
	_cek(penembak.di_atas == ruas and is_equal_approx(penembak.global_position.y, 2.0), "tetap di atas")
	_cek(penembak.jangkauan() > Data.UNIT.penembak.jangkauan, "jangkauan bertambah")
	var hp := penembak.hp
	penembak.kena(10)
	_cek(is_equal_approx(hp - penembak.hp, 5.0), "luka berkurang separuh")

	var penembak2 := _dunia.buat_unit("penembak", tim, Vector3(0, 0, 25))
	_cek(not _markas.naik(penembak2, ruas), "satu ruas satu penembak")

	penembak.beri_tugas(Tugas.new())
	penembak.perintah_jalan(Vector3(0, 0, 30))
	_cek(penembak.di_atas == ruas, "tugas lain tidak menariknya turun")
	penembak.beri_tugas(null)
	penembak.perintah_jalan(Vector3(0, 0, 30))
	_cek(penembak.di_atas == null and is_zero_approx(penembak.global_position.y), "perintah jalan: turun")
	_cek(penembak.global_position.z > 20.5, "turun di sisi tempat naik")
	await _sampai(func() -> bool: return not penembak.berjalan, 15)
	_cek(penembak.global_position.distance_to(Vector3(0, 0, 30)) < 2.0, "berjalan sesudah turun")

	_markas.naik(penembak, ruas)
	await _sampai(func() -> bool: return penembak.di_atas != null, 15)
	hp = penembak.hp
	ruas.kena(100000)
	_cek(penembak.hidup and penembak.di_atas == null and is_zero_approx(penembak.global_position.y), "tembok runtuh: jatuh")
	_cek(penembak.hp < hp, "jatuh melukai")
	await _tunggu(10)

	_markas.naik(penembak, tembok[2])
	await _sampai(func() -> bool: return penembak.di_atas != null, 15)
	var pop := tim.pop
	penembak.kena(100000)
	await _tunggu(5)
	_cek(tim.pop == pop - 1 and _markas.penghuni(tembok[2]) == null, "mati di atas tembok aman")


## Klik dan tombol tiruan: input penempatan tidak boleh bocor ke pemilihan unit.
func _uji_input() -> void:
	var tim := _dunia.pemain()
	tim.stok.kayu = 1000
	for u in _dunia.unit:
		u.terpilih = false
	var w: Unit = _warga(tim)[0]
	w.terpilih = true
	w.beri_tugas(null)
	w.berhenti()
	_utama.kamera.position = Vector3(-24, 0, 36)
	await _tunggu(3)
	var layar := root.get_visible_rect().size * 0.5
	var jumlah := _dunia.bangunan.size()
	var tujuan := w.tujuan()

	_markas.mulai_taruh("rumah")
	_tombol(MOUSE_BUTTON_RIGHT, true, layar)
	_cek(_markas.mode_taruh() == "" and w.tujuan() == tujuan and not w.berjalan, "klik kanan membatalkan tanpa menyuruh jalan")

	_markas.mulai_taruh("rumah")
	var esc := InputEventKey.new()
	esc.physical_keycode = KEY_ESCAPE
	esc.pressed = true
	root.push_input(esc, true)
	_cek(_markas.mode_taruh() == "" and w.terpilih, "Esc membatalkan tanpa melepas pilihan")

	_markas.mulai_taruh("rumah")
	_tombol(MOUSE_BUTTON_LEFT, true, layar)
	_tombol(MOUSE_BUTTON_LEFT, false, layar)
	_cek(_dunia.bangunan.size() == jumlah + 1, "klik kiri menaruh bangunan")
	_cek(w.terpilih and _markas.mode_taruh() == "", "warga tetap terpilih, mode selesai")

	jumlah = _dunia.bangunan.size()
	tim.stok.batu = 1000
	_utama.kamera.position = Vector3(24, 0, 36)
	await _tunggu(3)
	_markas.mulai_taruh("tembok")
	_tombol(MOUSE_BUTTON_LEFT, true, layar)
	var gerak := InputEventMouseMotion.new()
	gerak.position = layar + Vector2(200, 0)
	root.push_input(gerak, true)
	await _tunggu(2)
	_tombol(MOUSE_BUTTON_LEFT, false, layar + Vector2(200, 0))
	_cek(_dunia.bangunan.size() >= jumlah + 2, "seret menaruh beberapa ruas (%d)" % (_dunia.bangunan.size() - jumlah))

	var aksi: Array = []
	for p in _dunia.penyedia_aksi:
		aksi.append_array(p.call(_utama.pilihan.entitas_terpilih()))
	_cek(aksi.any(func(a: Dictionary) -> bool: return a.teks.begins_with("Rumah")), "warga punya tombol dirikan")
	var balai: Array[Entitas] = [_cari("balai_kota", tim)]
	aksi = []
	for p in _dunia.penyedia_aksi:
		aksi.append_array(p.call(balai))
	_cek(aksi.any(func(a: Dictionary) -> bool: return a.teks.begins_with("Latih Warga")), "balai kota punya tombol latih")


func _tombol(tombol: MouseButton, ditekan: bool, posisi: Vector2) -> void:
	var e := InputEventMouseButton.new()
	e.button_index = tombol
	e.pressed = ditekan
	e.position = posisi
	root.push_input(e, true)


func _warga(tim: Tim) -> Array[Unit]:
	return _dunia.unit.filter(func(u: Unit) -> bool: return u.tim == tim and u.jenis == "warga")


func _cari(jenis: String, tim: Tim) -> Bangunan:
	for b in _dunia.bangunan:
		if b.jenis == jenis and b.tim == tim:
			return b
	return null


func _tunggu(n: int) -> void:
	for i in n:
		await physics_frame


func _sampai(syarat: Callable, detik: int) -> void:
	for i in detik * 60:
		if syarat.call():
			return
		await physics_frame


func _cek(benar: bool, pesan: String) -> void:
	print(("lulus  " if benar else "GAGAL  ") + pesan)
	if not benar:
		_gagal += 1
