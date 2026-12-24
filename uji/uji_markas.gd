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
	_markas._tugaskan(pekerja, tim, [rumah])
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
