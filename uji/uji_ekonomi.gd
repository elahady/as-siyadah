extends SceneTree
## Uji otomatis tahap 2 (ekonomi). Jalankan:
##   godot --headless --path . --fixed-fps 60 --script res://uji/uji_ekonomi.gd
## Memakai mode uji lalu memasang modul ekonomi sendiri, supaya modul lain tidak ikut.

var _gagal := 0
var _dunia: Dunia
var _eko: Modul


func _initialize() -> void:
	_jalankan()


func _jalankan() -> void:
	await _uji_dimuat_otomatis()

	Sesi.mode_uji = true
	var utama: Node3D = load("res://skenario/utama.tscn").instantiate()
	root.add_child(utama)
	_dunia = utama.dunia
	for i in 120:
		await physics_frame
		if utama.peta.siap():
			break
	_bubarkan()
	var balai := _dunia.buat_bangunan("balai_kota", _dunia.pemain(), Vector3(0, 0, 36))
	_dunia.buat_bangunan("balai_kota", _dunia.musuh(), Vector3(0, 0, -38))
	_eko = load("res://skrip/modul/ekonomi.gd").new()
	utama.add_child(_eko)
	_eko.pasang(_dunia, utama._ui)
	await _tunggu(0.2)

	_uji_letak(utama.peta)
	await _uji_setor()
	await _uji_habis()
	await _uji_pengubah()
	await _uji_klik_kanan()
	await _uji_tanpa_balai(balai)

	print("GAGAL: %d" % _gagal if _gagal else "SEMUA LULUS")
	quit(1 if _gagal else 0)


func _uji_dimuat_otomatis() -> void:
	Sesi.mode_uji = false
	var utama: Node3D = load("res://skenario/utama.tscn").instantiate()
	root.add_child(utama)
	await _tunggu(1.0)
	_cek(utama.modul.has("ekonomi") and utama.modul.ekonomi.has_method("suruh_kumpul"), "modul ekonomi dimuat utama.gd")
	utama.queue_free()
	await _tunggu(0.2)


func _uji_letak(peta: Peta) -> void:
	var terhalang := 0
	for s in _dunia.sumber:
		var t := peta.titik_jalan(s.position)
		var titik := Vector2(s.position.x, s.position.z)
		var di_batu := peta.rintangan.any(func(r: Rect2) -> bool: return r.grow(s.radius).has_point(titik))
		if di_batu or Vector2(t.x - s.position.x, t.z - s.position.z).length() > 0.5:
			terhalang += 1
			print("       terhalang: %s %s" % [s.bahan, s.position])
	_cek(terhalang == 0, "%d sumber bebas rintangan" % _dunia.sumber.size())
	for z in [36.0, -38.0]:
		for bahan in ["pangan", "kayu", "emas", "batu"]:
			_cek(_dunia.sumber.any(func(s: SumberDaya) -> bool:
				return s.bahan == bahan and s.position.distance_to(Vector3(0, 0, z)) < 20.0),
				"%s ada di dekat markas z=%d" % [bahan, z])
	var minyak := 0
	for s in _dunia.sumber:
		if s.bahan == "minyak":
			minyak += s.isi
	_cek(minyak == Data.DAERAH[Sesi.daerah_lawan].minyak, "minyak sesuai daerah lawan (%d)" % minyak)
	_cek(_dunia.sumber.any(func(s: SumberDaya) -> bool: return s.bahan == "uranium"), "uranium ada di tengah")


## Empat bahan dan kedua tim: stok bertambah, warga bolak-balik sendiri.
func _uji_setor() -> void:
	var warga: Array[Unit] = []
	var bahan: Array[String] = ["pangan", "kayu", "emas", "batu"]
	var awal := []
	for tim in _dunia.tim:
		var z := 30.0 if tim.id == Tim.PEMAIN else -32.0
		var markas := Vector3(0, 0, 36.0 if tim.id == Tim.PEMAIN else -38.0)
		awal.append(tim.stok.duplicate())
		for i in bahan.size() * 2:
			var w := _dunia.buat_unit("warga", tim, Vector3(i * 1.2 - 4.2, 0, z))
			warga.append(w)
			_eko.suruh_kumpul(w, _terdekat(bahan[i % 4], markas))
	await _tunggu(90.0)
	for tim in _dunia.tim:
		for b in bahan:
			var tambah: int = tim.stok[b] - awal[tim.id][b]
			# dua warga, 90 detik: minimal dua kali setor per warga
			_cek(tambah >= 40, "%s: stok %s bertambah %d" % [tim.nama, b, tambah])
	_cek(warga.all(func(w: Unit) -> bool: return w.tugas is TugasKumpul), "semua warga masih bekerja")
	var p := _dunia.pemain()
	_cek(_eko._baris.text.contains("Pangan %d" % p.stok.pangan) \
		and _eko._baris.text.contains("Penduduk %d/%d" % [p.pop, p.pop_batas]), "HUD: " + _eko._baris.text)
	_bubarkan()


func _uji_habis() -> void:
	var s := _terdekat("pangan", Vector3(-10, 0, 36))
	s.isi = 4
	var w := _dunia.buat_unit("warga", _dunia.pemain(), Vector3(-6, 0, 34))
	_eko.suruh_kumpul(w, s)
	var awal: int = _dunia.pemain().stok.pangan
	await _tunggu(40.0)
	var t := w.tugas as TugasKumpul
	_cek(not is_instance_valid(s), "sumber yang habis hilang")
	_cek(t != null and is_instance_valid(t.sumber) and t.sumber.bahan == "pangan", "warga pindah ke sumber pangan lain")
	_cek(_dunia.pemain().stok.pangan - awal >= 10, "setoran berlanjut setelah pindah (+%d)" % (_dunia.pemain().stok.pangan - awal))

	# Semua sumber sejenis habis: muatan terakhir diantar, lalu berhenti bekerja.
	var tersisa := t.sumber
	for x in _dunia.sumber.duplicate():
		if x.bahan == "pangan" and x != tersisa:
			x.ambil(x.isi)
	tersisa.isi = 3
	awal = _dunia.pemain().stok.pangan
	var muatan := t.muatan
	await _tunggu(40.0)
	_cek(w.tugas == null, "tanpa sumber sejenis, tugas selesai")
	var disetor: int = _dunia.pemain().stok.pangan - awal
	_cek(disetor == muatan + 3, "seluruh sisa disetor (%d dari %d)" % [disetor, muatan + 3])
	_bubarkan()


func _uji_pengubah() -> void:
	var hasil: Array[int] = []
	for pengali in [1.0, 2.0]:
		_dunia.pemain().pengubah["kumpul"] = pengali
		var s := _terdekat("emas", Vector3(-12, 0, 27))
		var w := _dunia.buat_unit("warga", _dunia.pemain(), s.position + Vector3(1.6, 0, 0))
		_eko.suruh_kumpul(w, s)
		await _tunggu(4.0)
		hasil.append((w.tugas as TugasKumpul).muatan)
		_bubarkan()
	_dunia.pemain().pengubah.erase("kumpul")
	_cek(hasil[0] >= 3 and hasil[1] >= hasil[0] * 2 - 1, "pengubah kumpul: %d lalu %d dalam 4 detik" % hasil)


func _uji_klik_kanan() -> void:
	var w := _dunia.buat_unit("warga", _dunia.pemain(), Vector3(4, 0, 30))
	var p := _dunia.buat_unit("prajurit", _dunia.pemain(), Vector3(6, 0, 30))
	var s := _terdekat("batu", Vector3(12, 0, 27))
	var kelompok: Array[Unit] = [w, p]
	var tentara: Array[Unit] = [p]
	var perintah: Callable = _dunia.penangan_perintah[0]
	_cek(not perintah.call(kelompok, Vector3(0, 0, 20)), "klik tanah kosong tidak diambil")
	_cek(not perintah.call(tentara, s.position), "prajurit saja: jalan biasa")
	_cek(perintah.call(kelompok, s.position + Vector3(0.5, 0, 0.5)), "klik sumber dengan warga diambil")
	_cek(w.tugas is TugasKumpul and p.tugas == null and p.berjalan, "warga mengumpulkan, prajurit berjalan")
	await _tunggu(1.0)
	_bubarkan()


func _uji_tanpa_balai(balai: Bangunan) -> void:
	balai.kena(99999)
	var s := _terdekat("batu", Vector3(12, 0, 27))
	var w := _dunia.buat_unit("warga", _dunia.pemain(), s.position + Vector3(-1.6, 0, 0))
	_eko.suruh_kumpul(w, s)
	var awal: int = _dunia.pemain().stok.batu
	await _tunggu(20.0)
	_cek(_dunia.pemain().stok.batu == awal and (w.tugas as TugasKumpul).muatan == 10, "tanpa balai kota: muatan ditahan")
	_dunia.buat_bangunan("balai_kota", _dunia.pemain(), Vector3(0, 0, 36))
	await _tunggu(20.0)
	_cek(_dunia.pemain().stok.batu >= awal + 10, "balai kota baru: muatan disetor")
	_bubarkan()


func _terdekat(bahan: String, titik: Vector3) -> SumberDaya:
	var hasil: SumberDaya = null
	for s in _dunia.sumber:
		if s.bahan == bahan and (hasil == null or s.position.distance_to(titik) < hasil.position.distance_to(titik)):
			hasil = s
	return hasil


func _bubarkan() -> void:
	for u in _dunia.unit.duplicate():
		u.kena(9999)


func _tunggu(detik: float) -> void:
	for i in int(detik * 60):
		await physics_frame


func _cek(benar: bool, pesan: String) -> void:
	print(("lulus  " if benar else "GAGAL  ") + pesan)
	if not benar:
		_gagal += 1
