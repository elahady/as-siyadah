extends Modul
## Zaman dan landmark, riset, teknologi daerah, bonus komoditas, pahlawan, dan rudal nuklir.
## Dipakai pemain (tombol) maupun lawan komputer: naik_zaman(), riset(), luncurkan_nuklir().

const Kampanye := preload("res://skrip/kampanye.gd")
const BATAS_RUSAK := 0.5  # Amuk Ranggalawe: darah bangunan di bawah porsi ini
const JEDA_PALAPA := 90.0
const JEDA_PAHLAWAN := 60.0  # Roziq kembali sesudah gugur
const JARAK_AURA := 8.0
const AURA_PULIH := 2.0  # darah per detik di sekitar Roziq

## Untuk modul tampilan dan suara: rudal meluncur (jatuh dalam "detik") dan rudal jatuh.
signal nuklir_luncur(titik: Vector3, detik: float)
signal nuklir_jatuh(titik: Vector3)

var pahlawan: Unit = null

var _riset_jalan := {}  # id tim -> {"nama", "sisa"}
var _jeda_nuklir := {}  # id tim -> detik tersisa
var _rudal: Array[Dictionary] = []  # {"titik", "sisa", "tanda"}
var _proyek: Array[Bangunan] = []  # landmark yang dibangun tanpa modul markas
var _landmark_jadi: Array[Bangunan] = []
var _pecahan := {}  # "id/bahan" -> sisa pecahan hasil pasif
var _sudah_amuk := {}
var _waktu_palapa := {}
var _waktu_pahlawan := 0.0
var _mode_tempat := ""  # "" , nama landmark, atau "nuklir"
var _label := Label.new()
var _peringatan := Label.new()


func pasang(dunia_permainan: Dunia, lapisan_ui: CanvasLayer) -> void:
	super.pasang(dunia_permainan, lapisan_ui)
	dunia.entitas_ditambah.connect(_entitas_baru)
	dunia.penyedia_aksi.append(_aksi)
	dunia.selesai.connect(_selesai)
	_buat_label()

	var pemain := dunia.pemain()
	var lawan := dunia.musuh()
	for daerah in Sesi.dikuasai:
		beri_bonus(pemain, Data.DAERAH[daerah].bonus)
		beri_teknologi(pemain, "khas_" + daerah)
		var bekal: Dictionary = Data.DAERAH[daerah].bekal
		for bahan: String in bekal:
			pemain.tambah(bahan, bekal[bahan])
	beri_bonus(lawan, Data.DAERAH[Sesi.daerah_lawan].bonus)
	beri_teknologi(lawan, "khas_" + Sesi.daerah_lawan)

	_panggil_roziq()
	if Sesi.daerah_lawan == "mojokerto":
		_buat_dekat_markas("gajah_mada", lawan)


# --- Antarmuka untuk modul lain -------------------------------------------

## Mulai mendirikan landmark untuk zaman berikutnya (pilihan acak, di dekat balai kota).
## true bila pembangunan dimulai; zaman baru berlaku setelah landmark rampung.
func naik_zaman(tim: Tim) -> bool:
	if tim.zaman >= Data.ZAMAN.size() or landmark_dibangun(tim):
		return false
	var opsi := pilihan_landmark(tim)
	opsi.shuffle()
	for jenis: String in opsi:
		if not tim.bisa_bayar(biaya_bangun(tim, jenis)):
			continue
		var titik: Variant = _cari_tempat(tim, jenis)
		if titik != null and dirikan_landmark(tim, jenis, titik):
			return true
	return false


## Mulai riset; false bila belum waktunya, tidak mampu, atau masih meriset yang lain.
func riset(tim: Tim, nama: String) -> bool:
	if not bisa_riset(tim, nama) or not tim.bayar(biaya_riset(tim, nama)):
		return false
	_riset_jalan[tim.id] = {"nama": nama, "sisa": float(Data.RISET[nama].waktu)}
	return true


func bisa_riset(tim: Tim, nama: String) -> bool:
	return Data.RISET.has(nama) and not tim.teknologi.has(nama) \
		and not _riset_jalan.has(tim.id) and tim.zaman >= Data.RISET[nama].zaman \
		and not _tempat_riset(tim).is_empty()


func sedang_meriset(tim: Tim) -> String:
	return _riset_jalan.get(tim.id, {}).get("nama", "")


func pilihan_landmark(tim: Tim) -> Array:
	return Data.BANGUNAN.keys().filter(func(j: String) -> bool:
		return Data.BANGUNAN[j].get("landmark", false) and Data.BANGUNAN[j].naik_ke == tim.zaman + 1)


func landmark_dibangun(tim: Tim) -> bool:
	return dunia.bangunan.any(func(b: Bangunan) -> bool:
		return b.tim == tim and b.hidup and not b.selesai() \
			and Data.BANGUNAN[b.jenis].get("naik_ke", 0) == tim.zaman + 1)


func dirikan_landmark(tim: Tim, jenis: String, titik: Vector3) -> bool:
	if not jenis in pilihan_landmark(tim) or landmark_dibangun(tim):
		return false
	var warga := _warga_terdekat(tim, titik, 4)
	var markas: Object = _modul("markas")
	if markas and markas.has_method("dirikan"):
		return markas.dirikan(tim, jenis, titik, warga) != null
	# Tanpa modul markas: bayar sendiri, bangunan rampung sendiri seiring waktu.
	if not tim.bayar(biaya_bangun(tim, jenis)):
		return false
	_proyek.append(dunia.buat_bangunan(jenis, tim, titik, false))
	return true


func biaya_bangun(tim: Tim, jenis: String) -> Dictionary:
	return _kali_biaya(tim, Data.BANGUNAN[jenis].biaya, tim.kali("biaya_bangunan"))


func biaya_riset(tim: Tim, nama: String) -> Dictionary:
	return _kali_biaya(tim, Data.RISET[nama].biaya, 1.0)


## Pengali baru; "hp_bangunan" juga diterapkan ke bangunan yang sudah berdiri.
func beri_bonus(tim: Tim, bonus: Dictionary) -> void:
	tim.gabung_pengubah(bonus)
	var k: float = bonus.get("hp_bangunan", 1.0)
	if k != 1.0:
		for b in dunia.bangunan:
			if b.tim == tim:
				b.hp_maks *= k
				b.hp *= k


## Termasuk ciri khas daerah ("khas_<daerah>").
func beri_teknologi(tim: Tim, nama: String) -> void:
	if tim.teknologi.has(nama):
		return
	tim.teknologi[nama] = true
	if Data.RISET.has(nama):
		beri_bonus(tim, Data.RISET[nama].get("bonus", {}))
	if nama == "khas_jombang":
		for u in dunia.unit:
			if u.tim == tim:
				_perkuat(u)
	tim.berubah.emit()


func jeda_nuklir(tim: Tim) -> float:
	return _jeda_nuklir.get(tim.id, 0.0)


func bisa_nuklir(tim: Tim) -> bool:
	return tim.zaman >= 4 and tim.teknologi.has("nuklir") and jeda_nuklir(tim) <= 0.0 \
		and tim.bisa_bayar(Data.NUKLIR.biaya) and not dunia.berakhir


## Rudal jatuh setelah jeda peringatan dan melukai SEMUA yang kena, kawan maupun lawan.
func luncurkan_nuklir(tim: Tim, titik: Vector3) -> bool:
	if not bisa_nuklir(tim):
		return false
	tim.bayar(Data.NUKLIR.biaya)
	_jeda_nuklir[tim.id] = Data.NUKLIR.jeda
	titik.y = 0.0
	var cincin := TorusMesh.new()
	cincin.inner_radius = Data.NUKLIR.radius - 0.5
	cincin.outer_radius = Data.NUKLIR.radius
	var tanda := _buat_efek(cincin, titik + Vector3(0, 0.3, 0), Color(1, 0.1, 0.05))
	_rudal.append({"titik": titik, "sisa": Data.NUKLIR.jatuh, "tanda": tanda})
	dunia.pesan.emit("PERINGATAN! %s meluncurkan rudal nuklir!" % tim.nama)
	nuklir_luncur.emit(titik, Data.NUKLIR.jatuh)
	return true


# --- Jalannya waktu --------------------------------------------------------

func _physics_process(delta: float) -> void:
	if dunia == null or dunia.berakhir:
		return
	for t in dunia.tim:
		_jalankan_riset(t, delta)
		_jalankan_hasil(t, delta)
		_jalankan_khas(t, delta)
		if _jeda_nuklir.has(t.id):
			_jeda_nuklir[t.id] = maxf(0.0, _jeda_nuklir[t.id] - delta)
	_jalankan_proyek(delta)
	_jalankan_pahlawan(delta)
	_jalankan_rudal(delta)


func _process(_delta: float) -> void:
	if dunia == null:
		return
	var t := dunia.pemain()
	var teks := "%s (%d/%d)" % [Data.ZAMAN[t.zaman - 1], t.zaman, Data.ZAMAN.size()]
	if _riset_jalan.has(t.id):
		var r: Dictionary = _riset_jalan[t.id]
		var d: Dictionary = Data.RISET[r.nama]
		teks += "   Riset %s %d%%" % [d.nama, int(100.0 * (1.0 - r.sisa / d.waktu))]
	if t.teknologi.has("nuklir"):
		teks += "   Nuklir: %s" % ("siap" if jeda_nuklir(t) <= 0.0 else "%d detik" % ceili(jeda_nuklir(t)))
	if _mode_tempat != "":
		teks += "   [Klik kiri: tentukan tempat, klik kanan atau Esc: batal]"
	_label.text = teks
	var sisa := INF
	for r in _rudal:
		sisa = minf(sisa, r.sisa)
	_peringatan.text = "" if sisa == INF else "RUDAL NUKLIR JATUH DALAM %d DETIK" % ceili(sisa)


func _jalankan_riset(t: Tim, delta: float) -> void:
	# Tanpa balai kota atau landmark, riset tertunda.
	if not _riset_jalan.has(t.id) or _tempat_riset(t).is_empty():
		return
	var r: Dictionary = _riset_jalan[t.id]
	r.sisa -= delta
	if r.sisa <= 0.0:
		_riset_jalan.erase(t.id)
		beri_teknologi(t, r.nama)
		if t == dunia.pemain():
			dunia.pesan.emit("Riset selesai: %s" % Data.RISET[r.nama].nama)


func _jalankan_hasil(t: Tim, delta: float) -> void:
	var laju := {}
	if t.teknologi.has("khas_lamongan"):
		laju["pangan"] = 0.5
	if t.teknologi.has("khas_gresik"):
		laju["emas"] = 1.0
	for nama: String in t.teknologi:
		if Data.RISET.has(nama):
			_tambah_laju(laju, Data.RISET[nama].get("hasil", {}))
	for b in dunia.bangunan:
		if b.tim == t and b.selesai():
			_tambah_laju(laju, Data.BANGUNAN[b.jenis].get("hasil", {}))
	for bahan: String in laju:
		var kunci := "%d/%s" % [t.id, bahan]
		var total: float = _pecahan.get(kunci, 0.0) + laju[bahan] * delta
		if total >= 1.0:
			t.tambah(bahan, int(total))
		_pecahan[kunci] = fmod(total, 1.0)


func _tambah_laju(laju: Dictionary, hasil: Dictionary) -> void:
	for bahan: String in hasil:
		laju[bahan] = laju.get(bahan, 0.0) + hasil[bahan]


func _jalankan_khas(t: Tim, delta: float) -> void:
	if t.teknologi.has("khas_tuban") and not _sudah_amuk.has(t.id):
		if dunia.bangunan.any(func(b: Bangunan) -> bool:
				return b.tim == t and b.selesai() and b.hp < b.hp_maks * BATAS_RUSAK):
			_sudah_amuk[t.id] = true
			t.gabung_pengubah({"serang": 1.3})
			dunia.pesan.emit("Amuk Ranggalawe! Serangan %s menguat." % t.nama)
	if t.teknologi.has("khas_bojonegoro"):
		for u in dunia.unit:
			if u.tim == t:
				u.pulihkan(1.5 * delta)
	if t.teknologi.has("khas_mojokerto"):
		var waktu: float = _waktu_palapa.get(t.id, JEDA_PALAPA) - delta
		if waktu <= 0.0:
			waktu = JEDA_PALAPA
			for i in 2:
				if t.pop < t.pop_batas:
					var u := _buat_dekat_markas("prajurit", t)
					if u:
						u.hp_maks *= 1.4
						u.hp = u.hp_maks
		_waktu_palapa[t.id] = waktu


func _jalankan_proyek(delta: float) -> void:
	for i in range(_proyek.size() - 1, -1, -1):
		var b := _proyek[i]
		if not is_instance_valid(b) or not b.hidup or b.selesai():
			_proyek.remove_at(i)
		else:
			b.bangun(delta / Data.BANGUNAN[b.jenis].waktu)


func _jalankan_pahlawan(delta: float) -> void:
	if is_instance_valid(pahlawan) and pahlawan.hidup:
		for u in dunia.unit:
			if u.tim == pahlawan.tim and u.global_position.distance_to(pahlawan.global_position) <= JARAK_AURA:
				u.pulihkan(AURA_PULIH * pahlawan.tim.kali("pulih") * delta)
		return
	_waktu_pahlawan -= delta
	if _waktu_pahlawan <= 0.0:
		_panggil_roziq()


func _jalankan_rudal(delta: float) -> void:
	for i in range(_rudal.size() - 1, -1, -1):
		var r: Dictionary = _rudal[i]
		r.sisa -= delta
		if r.sisa <= 0.0:
			_rudal.remove_at(i)
			r.tanda.queue_free()
			_ledakkan(r.titik)


func _ledakkan(titik: Vector3) -> void:
	nuklir_jatuh.emit(titik)
	var radius: float = Data.NUKLIR.radius
	var tempur: Object = _modul("tempur")
	for e: Entitas in dunia.entitas():
		var jarak := e.jarak_dari(titik)
		if not e.hidup or jarak > radius:
			continue
		var luka: float = Data.NUKLIR.luka * (1.0 - 0.6 * jarak / radius)
		if tempur and tempur.has_method("beri_luka"):
			tempur.beri_luka(e, luka, null)
		else:
			e.kena(luka)
	var bola := SphereMesh.new()
	bola.radius = 1.0
	bola.height = 2.0
	var api := _buat_efek(bola, titik, Color(1.0, 0.7, 0.2, 0.85))
	var gerak := api.create_tween()
	gerak.tween_property(api, "scale", Vector3.ONE * radius, 0.6)
	gerak.tween_property(api.material_override, "albedo_color:a", 0.0, 0.8)
	gerak.tween_callback(api.queue_free)


func _buat_efek(mesh: Mesh, posisi: Vector3, warna: Color) -> MeshInstance3D:
	var bahan := StandardMaterial3D.new()
	bahan.albedo_color = warna
	bahan.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	bahan.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	var node := MeshInstance3D.new()
	node.mesh = mesh
	node.material_override = bahan
	node.position = posisi
	dunia.add_child(node)
	return node


# --- Unit dan bangunan baru ------------------------------------------------

func _entitas_baru(e: Entitas) -> void:
	if e is Unit:
		if e.tim.teknologi.has("khas_jombang"):
			_perkuat(e)
		return
	var d: Dictionary = Data.BANGUNAN[e.jenis]
	if not d.get("landmark", false):
		return
	var b := e as Bangunan
	_hias_landmark(b)
	if b.selesai():
		_landmark_rampung(b)
	else:
		b.rampung.connect(_landmark_rampung)


func _landmark_rampung(b: Bangunan) -> void:
	var d: Dictionary = Data.BANGUNAN[b.jenis]
	# Landmark kedua untuk zaman yang sama tidak memberi apa-apa.
	if b in _landmark_jadi or d.naik_ke != b.tim.zaman + 1:
		return
	_landmark_jadi.append(b)
	b.tim.zaman = d.naik_ke
	beri_bonus(b.tim, d.get("bonus", {}))
	b.tim.berubah.emit()
	dunia.pesan.emit("%s memasuki %s." % [b.tim.nama, Data.ZAMAN[b.tim.zaman - 1]])


func _hias_landmark(b: Bangunan) -> void:
	var tugu := CylinderMesh.new()
	tugu.top_radius = 0.15
	tugu.bottom_radius = 0.45
	tugu.height = 6.0
	var m := b._tambah_mesh(tugu, Vector3(b.ukuran * 0.42, 3.0, b.ukuran * 0.42), Color(0.95, 0.8, 0.25))
	# Ikut "tumbuh" bersama bangunan selama didirikan.
	b.remove_child(m)
	b._badan.add_child(m)


## Seruduk Kebo Kicak.
func _perkuat(u: Unit) -> void:
	u.laju_maks *= 1.2
	u._agen.max_speed = u.laju_maks
	u.hp_maks *= 1.15
	u.hp *= 1.15


func _panggil_roziq() -> void:
	pahlawan = _buat_dekat_markas("roziq", dunia.pemain())
	if pahlawan == null:
		return
	_waktu_pahlawan = JEDA_PAHLAWAN
	var nama := Label3D.new()
	nama.text = "Roziq"
	nama.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	nama.pixel_size = 0.012
	nama.outline_size = 12
	nama.modulate = Color(1.0, 0.85, 0.3)
	nama.position.y = 2.6
	pahlawan.add_child(nama)
	pahlawan.mati.connect(func(_e: Entitas) -> void:
		_waktu_pahlawan = JEDA_PAHLAWAN
		dunia.pesan.emit("Roziq terluka parah. Ia kembali dalam %d detik." % int(JEDA_PAHLAWAN)))


## null bila tim sudah tidak punya balai kota.
func _buat_dekat_markas(jenis: String, tim: Tim) -> Unit:
	for b in dunia.bangunan:
		if b.tim == tim and b.jenis == "balai_kota" and b.selesai() and b.hidup:
			var arah := -signf(b.position.z) if b.position.z != 0.0 else 1.0
			return dunia.buat_unit(jenis, tim, b.position + Vector3(4.0, 0, arah * 5.0))
	return null


# --- Tombol dan penempatan -------------------------------------------------

func _aksi(terpilih: Array[Entitas]) -> Array:
	var hasil := []
	if terpilih.size() != 1 or not terpilih[0] is Bangunan or dunia.berakhir:
		return hasil
	var b := terpilih[0] as Bangunan
	var t := dunia.pemain()
	if b.tim != t or not b.selesai() or not _tempat_bisa_riset(b):
		return hasil

	if t.zaman < Data.ZAMAN.size() and not landmark_dibangun(t):
		for jenis: String in pilihan_landmark(t):
			var d: Dictionary = Data.BANGUNAN[jenis]
			var biaya := biaya_bangun(t, jenis)
			hasil.append({"teks": "Naik zaman:\n%s" % d.nama, "aktif": t.bisa_bayar(biaya),
				"info": "%s\nMenuju %s. %s\nBiaya: %s" % [d.nama, Data.ZAMAN[d.naik_ke - 1], _teks_hadiah(d), _teks_biaya(biaya)],
				"panggil": func() -> void: _mode_tempat = jenis})
	for nama: String in Data.RISET:
		var d: Dictionary = Data.RISET[nama]
		if t.teknologi.has(nama) or t.zaman < d.zaman or sedang_meriset(t) == nama:
			continue
		var biaya := biaya_riset(t, nama)
		hasil.append({"teks": "Riset:\n%s" % d.nama, "aktif": bisa_riset(t, nama) and t.bisa_bayar(biaya),
			"info": "%s\n%s\nBiaya: %s, %d detik" % [d.nama, _teks_hadiah(d), _teks_biaya(biaya), d.waktu],
			"panggil": func() -> void: riset(t, nama)})
	if t.teknologi.has("nuklir"):
		hasil.append({"teks": "Rudal Nuklir" if jeda_nuklir(t) <= 0.0 else "Nuklir %d dtk" % ceili(jeda_nuklir(t)),
			"aktif": bisa_nuklir(t),
			"info": "Biaya: %s. Melukai kawan dan lawan di daerah ledakan." % _teks_biaya(Data.NUKLIR.biaya),
			"panggil": func() -> void: _mode_tempat = "nuklir"})
	return hasil


func _unhandled_input(event: InputEvent) -> void:
	if _mode_tempat == "":
		return
	if event is InputEventKey and event.pressed and event.physical_keycode == KEY_ESCAPE:
		_mode_tempat = ""
		get_viewport().set_input_as_handled()
	elif event is InputEventMouseButton and event.pressed:
		if event.button_index == MOUSE_BUTTON_RIGHT:
			_mode_tempat = ""
			get_viewport().set_input_as_handled()
		elif event.button_index == MOUSE_BUTTON_LEFT:
			get_viewport().set_input_as_handled()
			var kamera := get_viewport().get_camera_3d()
			var titik: Variant = Plane(Vector3.UP, 0.0).intersects_ray(
				kamera.project_ray_origin(event.position), kamera.project_ray_normal(event.position))
			if titik != null:
				_tempatkan(titik)


func _tempatkan(titik: Vector3) -> void:
	if _mode_tempat == "nuklir":
		luncurkan_nuklir(dunia.pemain(), titik)
		_mode_tempat = ""
	elif not tempat_kosong(_mode_tempat, titik):
		dunia.pesan.emit("Tempat itu terhalang.")
	else:
		if not dirikan_landmark(dunia.pemain(), _mode_tempat, titik):
			dunia.pesan.emit("Landmark belum bisa didirikan.")
		_mode_tempat = ""


func tempat_kosong(jenis: String, titik: Vector3) -> bool:
	var ukuran: float = Data.BANGUNAN[jenis].ukuran
	var alas := Rect2(Vector2(titik.x, titik.z) - Vector2.ONE * ukuran * 0.5, Vector2.ONE * ukuran).grow(1.0)
	if not Rect2(Vector2.ONE * -Peta.SETENGAH, Vector2.ONE * Peta.SETENGAH * 2.0).encloses(alas):
		return false
	if dunia.peta.rintangan.any(func(r: Rect2) -> bool: return r.intersects(alas)):
		return false
	return not dunia.sumber.any(func(s: SumberDaya) -> bool:
		return alas.grow(s.radius).has_point(Vector2(s.position.x, s.position.z)))


func _cari_tempat(tim: Tim, jenis: String) -> Variant:
	for pusat in dunia.bangunan:
		if pusat.tim == tim and pusat.jenis == "balai_kota":
			for jari: float in [11.0, 15.0, 19.0, 24.0]:
				for i in 12:
					var titik := pusat.position + Vector3(jari, 0, 0).rotated(Vector3.UP, TAU * i / 12.0)
					if tempat_kosong(jenis, titik):
						return titik
	return null


func _warga_terdekat(tim: Tim, titik: Vector3, banyak: int) -> Array[Unit]:
	var warga: Array[Unit] = []
	warga.assign(dunia.unit.filter(func(u: Unit) -> bool: return u.tim == tim and u.jenis == "warga"))
	# Yang menganggur didahulukan, lalu yang terdekat.
	warga.sort_custom(func(a: Unit, b: Unit) -> bool:
		if (a.tugas == null) != (b.tugas == null):
			return a.tugas == null
		return a.position.distance_squared_to(titik) < b.position.distance_squared_to(titik))
	return warga.slice(0, banyak)


# --- Pembantu --------------------------------------------------------------

func _modul(nama: String) -> Object:
	var induk := get_parent()
	return induk.modul.get(nama) if induk and "modul" in induk else null


func _tempat_bisa_riset(b: Bangunan) -> bool:
	return b.jenis == "balai_kota" or Data.BANGUNAN[b.jenis].get("landmark", false)


func _tempat_riset(tim: Tim) -> Array:
	return dunia.bangunan.filter(func(b: Bangunan) -> bool:
		return b.tim == tim and b.hidup and b.selesai() and _tempat_bisa_riset(b))


func _kali_biaya(tim: Tim, biaya: Dictionary, kali: float) -> Dictionary:
	var hasil := {}
	for bahan: String in biaya:
		var k := kali * (tim.kali("biaya_minyak") if bahan == "minyak" else 1.0)
		hasil[bahan] = roundi(biaya[bahan] * k)
	return hasil


func _teks_biaya(biaya: Dictionary) -> String:
	return ", ".join(biaya.keys().map(func(k: String) -> String: return "%d %s" % [biaya[k], k]))


func _teks_hadiah(d: Dictionary) -> String:
	const NAMA := {"latih": "laju latih", "pulih": "laju pulih", "hp_bangunan": "darah bangunan", "biaya_bangunan": "biaya bangunan", "biaya_minyak": "biaya minyak", "serang": "serangan", "kumpul": "laju kumpul"}
	var hasil := []
	for k: String in d.get("bonus", {}):
		hasil.append("%s %+d%%" % [NAMA.get(k, k), roundi((d.bonus[k] - 1.0) * 100.0)])
	for bahan: String in d.get("hasil", {}):
		hasil.append("menghasilkan %s" % bahan)
	return "Manfaat: %s." % ", ".join(hasil)


func _buat_label() -> void:
	_label.name = "BarisZaman"
	_peringatan.name = "PeringatanNuklir"
	_label.position = Vector2(12, 66)
	_peringatan.anchor_left = 0.5
	_peringatan.anchor_right = 0.5
	_peringatan.position.y = 120
	_peringatan.grow_horizontal = Control.GROW_DIRECTION_BOTH
	_peringatan.add_theme_color_override("font_color", Color(1.0, 0.25, 0.2))
	_peringatan.add_theme_font_size_override("font_size", 28)
	for l: Label in [_label, _peringatan]:
		l.add_theme_color_override("font_outline_color", Color.BLACK)
		l.add_theme_constant_override("outline_size", 6)
		l.mouse_filter = Control.MOUSE_FILTER_IGNORE
		ui.add_child(l)


## Menang: daerah jadi milik pemain dan disimpan. Menang atau kalah, bisa kembali ke peta.
func _selesai(pemain_menang: bool) -> void:
	_mode_tempat = ""
	for r in _rudal:  # rudal yang masih di udara dibatalkan
		r.tanda.queue_free()
	_rudal.clear()
	if pemain_menang:
		Kampanye.rebut(Sesi.daerah_lawan)
		dunia.pesan.emit("%s kini milikmu!" % Data.DAERAH[Sesi.daerah_lawan].nama)
	var tombol := Button.new()
	tombol.text = "Kembali ke peta"
	tombol.custom_minimum_size = Vector2(240, 56)
	tombol.anchor_left = 0.5
	tombol.anchor_right = 0.5
	tombol.offset_left = -120
	tombol.offset_right = 120
	tombol.offset_top = 160
	tombol.offset_bottom = 216
	tombol.process_mode = Node.PROCESS_MODE_ALWAYS  # tetap bisa diklik bila permainan dijeda
	tombol.pressed.connect(func() -> void:
		get_tree().paused = false
		get_tree().change_scene_to_file("res://skenario/kampanye.tscn"))
	ui.add_child(tombol)
