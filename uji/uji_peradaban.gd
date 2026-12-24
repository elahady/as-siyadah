extends SceneTree
## Uji otomatis zaman, riset, ciri khas, nuklir, dan kampanye. Jalankan:
##   godot --headless --path . --fixed-fps 60 --script res://uji/uji_peradaban.gd

const BERKAS_UJI := "user://uji_kampanye.json"

var _gagal := 0


func _initialize() -> void:
	_jalankan()


func _jalankan() -> void:
	var Kampanye: GDScript = load("res://skrip/kampanye.gd")
	Kampanye.berkas = BERKAS_UJI  # jangan sentuh progres asli
	if FileAccess.file_exists(BERKAS_UJI):
		DirAccess.remove_absolute(BERKAS_UJI)

	await process_frame  # _ready baru jalan setelah frame pertama
	_uji_kampanye(Kampanye)

	Sesi.dikuasai = ["lamongan", "gresik"]
	Sesi.daerah_lawan = "jombang"
	var utama: Node3D = load("res://skenario/utama.tscn").instantiate()
	root.add_child(utama)
	for i in 300:
		await physics_frame
		if utama.modul.has("peradaban"):
			break
	var p: Modul = utama.modul.get("peradaban")
	_cek(p != null, "modul peradaban termuat")
	if p == null:
		_tutup()
		return
	# Modul lain tidak boleh mengganggu angka yang diuji.
	for nama: String in utama.modul:
		if nama != "peradaban":
			utama.modul[nama].process_mode = Node.PROCESS_MODE_DISABLED
	var dunia: Dunia = utama.dunia
	var saya := dunia.pemain()
	var lawan := dunia.musuh()

	# Daerah yang dikuasai, bekal, ciri khas, pahlawan.
	_cek(is_equal_approx(saya.kali("latih"), 1.25) and is_equal_approx(saya.kali("hp_bangunan"), 1.3), "bonus komoditas Lamongan dan Gresik berlaku")
	_cek(saya.teknologi.has("khas_gresik") and saya.teknologi.has("khas_lamongan"), "teknologi daerah dikuasai jadi milik pemain")
	_cek(saya.stok.batu >= 150, "bekal dari Gresik (batu %d)" % saya.stok.batu)
	_cek(lawan.teknologi.has("khas_jombang") and is_equal_approx(lawan.kali("biaya_minyak"), 0.75), "lawan punya ciri khas dan komoditas Jombang")
	var warga_lawan: Unit = dunia.unit.filter(func(u: Unit) -> bool: return u.tim == lawan and u.jenis == "warga")[0]
	_cek(warga_lawan.laju_maks > Data.UNIT.warga.laju and warga_lawan.hp_maks > Data.UNIT.warga.hp, "Seruduk Kebo Kicak menguatkan unit lawan")
	_cek(is_instance_valid(p.pahlawan) and p.pahlawan.jenis == "roziq" and p.pahlawan.tim == saya, "Roziq hadir sebagai pahlawan")
	var balai: Bangunan = dunia.bangunan.filter(func(b: Bangunan) -> bool: return b.tim == saya and b.jenis == "balai_kota")[0]
	_cek(is_equal_approx(balai.hp_maks, 1500 * 1.3), "bonus darah bangunan mengenai balai kota awal")

	# Riset.
	_kosongkan(saya)
	_cek(not p.riset(saya, "irigasi"), "riset ditolak tanpa bahan")
	_isi(saya)
	_cek(not p.riset(saya, "nuklir"), "riset nuklir ditolak di zaman 1")
	_cek(p.riset(saya, "irigasi"), "riset irigasi dimulai")
	_cek(not p.riset(saya, "latihan"), "hanya satu riset sekaligus")
	await _tunggu(31.0)
	_cek(saya.teknologi.has("irigasi") and is_equal_approx(saya.kali("kumpul"), 1.15), "irigasi selesai dan bonusnya berlaku")

	# Naik zaman sampai 4.
	for zaman in [2, 3, 4]:
		_isi(saya)
		var sebelum: int = saya.stok.pangan
		_cek(p.pilihan_landmark(saya).size() == 2, "dua pilihan landmark menuju zaman %d" % zaman)
		_cek(p.naik_zaman(saya), "landmark zaman %d mulai dibangun" % zaman)
		_cek(saya.stok.pangan < sebelum, "biaya landmark terbayar")
		_cek(not p.naik_zaman(saya), "tidak bisa dua landmark sekaligus")
		var proyek: Bangunan = dunia.bangunan.filter(func(b: Bangunan) -> bool: return b.tim == saya and not b.selesai())[0]
		_cek(saya.zaman == zaman - 1, "zaman belum naik sebelum rampung")
		proyek.bangun(1.0)
		_cek(saya.zaman == zaman, "naik ke zaman %d" % zaman)
	_cek(not p.naik_zaman(saya), "tidak ada zaman 5")

	# Lawan komputer memakai fungsi yang sama.
	_isi(lawan)
	_cek(p.naik_zaman(lawan), "lawan bisa naik zaman")
	await _tunggu(61.0)
	_cek(lawan.zaman == 2, "landmark lawan rampung (zaman %d)" % lawan.zaman)
	_cek(p.riset(lawan, "baja"), "lawan bisa meriset")

	# Tombol di balai kota.
	var terpilih: Array[Entitas] = [balai]
	var teks := []
	for a: Dictionary in p._aksi(terpilih):
		teks.append(a.teks.replace("\n", " "))
	_cek("Riset: Program Nuklir" in teks, "tombol riset muncul di balai kota (%d tombol)" % teks.size())

	# Nuklir.
	_isi(saya)
	_cek(not p.luncurkan_nuklir(saya, Vector3.ZERO), "nuklir ditolak sebelum diriset")
	_cek(p.riset(saya, "nuklir"), "riset nuklir dimulai")
	await _tunggu(91.0)
	_cek(saya.teknologi.has("nuklir"), "program nuklir selesai")
	saya.stok.uranium = 0
	await _tunggu(5.0)
	_cek(saya.stok.uranium >= 1, "uranium diperkaya sendiri (%d)" % saya.stok.uranium)
	_isi(saya)
	var balai_lawan: Bangunan = dunia.bangunan.filter(func(b: Bangunan) -> bool: return b.tim == lawan and b.jenis == "balai_kota")[0]
	var sasaran := balai_lawan.position
	var hp_awal := balai_lawan.hp
	var uranium: int = saya.stok.uranium
	_cek(p.luncurkan_nuklir(saya, sasaran), "rudal diluncurkan")
	_cek(saya.stok.uranium == uranium - Data.NUKLIR.biaya.uranium, "uranium terpakai")
	_cek(not p.luncurkan_nuklir(saya, sasaran), "ada jeda antar peluncuran")
	await _tunggu(5.0)
	_cek(balai_lawan.hp == hp_awal, "belum meledak selama peringatan")
	await _tunggu(6.0)
	_cek(not is_instance_valid(balai_lawan) or balai_lawan.hp < hp_awal - 500, "ledakan melukai balai kota lawan")

	# Pahlawan kembali setelah gugur.
	p.pahlawan.kena(99999)
	await _tunggu(61.0)
	_cek(is_instance_valid(p.pahlawan) and p.pahlawan.hidup, "Roziq kembali setelah gugur")

	# Menang: daerah direbut dan tersimpan.
	dunia.berakhir = false
	dunia.akhiri(true)
	_cek("jombang" in Sesi.dikuasai, "Jombang direbut setelah menang")
	Sesi.dikuasai = ["lamongan"]
	Kampanye.muat()
	_cek("jombang" in Sesi.dikuasai and "gresik" in Sesi.dikuasai, "progres tersimpan dan terbaca")
	DirAccess.remove_absolute(BERKAS_UJI)
	_tutup()


func _uji_kampanye(Kampanye: GDScript) -> void:
	Sesi.dikuasai = ["lamongan"]
	_cek(Kampanye.bisa_diserang("tuban"), "tetangga bisa diserang")
	_cek(not Kampanye.bisa_diserang("lamongan"), "daerah sendiri tidak bisa diserang")
	_cek(not Kampanye.bisa_diserang("mojokerto"), "Mojokerto terkunci di awal")
	Sesi.dikuasai = ["lamongan", "tuban", "gresik", "bojonegoro", "jombang"]
	_cek(Kampanye.bisa_diserang("mojokerto"), "Mojokerto terbuka setelah empat daerah")
	Sesi.dikuasai = ["lamongan"]
	var peta: Control = load("res://skenario/kampanye.tscn").instantiate()
	root.add_child(peta)
	peta.set_anchors_preset(Control.PRESET_TOP_LEFT)
	peta.size = Vector2(1600, 900)
	var kena := {}
	for x in range(0, 1160, 10):
		for y in range(0, 900, 10):
			kena[peta.daerah_di(Vector2(x, y))] = true
	_cek(kena.size() == Data.DAERAH.size() + 1, "enam daerah bisa diklik")
	for nama: String in Data.DAERAH:
		for t: String in Data.DAERAH[nama].tetangga:
			var sama := Array(peta.BATAS[nama]).filter(func(s: String) -> bool: return s in peta.BATAS[t])
			_cek(sama.size() >= 2, "%s dan %s berbatasan di peta" % [nama, t])
	root.remove_child(peta)
	peta.free()


func _isi(t: Tim) -> void:
	for bahan in Data.BAHAN:
		t.stok[bahan] = 5000


func _kosongkan(t: Tim) -> void:
	for bahan in Data.BAHAN:
		t.stok[bahan] = 0


func _tunggu(detik: float) -> void:
	for i in int(detik * 60):
		await physics_frame


func _tutup() -> void:
	print("GAGAL: %d" % _gagal if _gagal else "SEMUA LULUS")
	quit(1 if _gagal else 0)


func _cek(benar: bool, pesan: String) -> void:
	print(("lulus  " if benar else "GAGAL  ") + pesan)
	if not benar:
		_gagal += 1
