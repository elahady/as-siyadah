extends Modul
## Markas (tahap 3) dan tembok (tahap 7): mendirikan bangunan, melatih unit, naik tembok.

const TugasBangun := preload("res://skrip/modul/tugas_bangun.gd")
const TugasNaik := preload("res://skrip/modul/tugas_naik.gd")

const ANTREAN_MAKS := 10
const UKURAN_KOTAK := 2.0  # tembok menempel ke petak ini supaya rapat
const LUKA_JATUH := 0.25  # porsi hp maks saat tembok runtuh
const HIJAU := Color(0.2, 1.0, 0.3, 0.4)
const MERAH := Color(1.0, 0.2, 0.15, 0.4)

var _antrean := {}  # Bangunan -> Array berisi {"jenis", "maju", "biaya"}
var _usir: Array[Dictionary] = []  # menunggu navmesh dipanggang ulang

var _mode := ""  # jenis bangunan yang sedang ditaruh
var _awal_tembok: Variant = null
var _tetikus := Vector2.ZERO
var _pratinjau := Node3D.new()
var _bahan_hijau := StandardMaterial3D.new()
var _bahan_merah := StandardMaterial3D.new()


func pasang(dunia_permainan: Dunia, lapisan_ui: CanvasLayer) -> void:
	super.pasang(dunia_permainan, lapisan_ui)
	dunia.entitas_hilang.connect(_hilang)
	dunia.penyedia_aksi.append(_aksi)
	dunia.penangan_perintah.append(_perintah)
	for pasangan: Array in [[_bahan_hijau, HIJAU], [_bahan_merah, MERAH]]:
		var bahan: StandardMaterial3D = pasangan[0]
		bahan.albedo_color = pasangan[1]
		bahan.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		bahan.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	add_child(_pratinjau)


# --- Mendirikan bangunan ----------------------------------------------------

func biaya_bangunan(pemilik: Tim, jenis: String) -> Dictionary:
	var hasil := {}
	var dasar: Dictionary = Data.BANGUNAN[jenis].biaya
	for k in dasar:
		hasil[k] = roundi(dasar[k] * pemilik.kali("biaya_bangunan"))
	return hasil


## Titik tempat bangunan akan benar-benar berdiri.
func tempel(jenis: String, titik: Vector3) -> Vector3:
	var petak := UKURAN_KOTAK if jenis == "tembok" else 1.0
	return Vector3(snappedf(titik.x, petak), 0.0, snappedf(titik.z, petak))


## Apakah tempatnya kosong (biaya tidak diperiksa).
func tempat_boleh(pemilik: Tim, jenis: String, titik: Vector3) -> bool:
	var ukuran: float = Data.BANGUNAN[jenis].ukuran
	var p := tempel(jenis, titik)
	var alas := Rect2(Vector2(p.x, p.z) - Vector2.ONE * ukuran * 0.5, Vector2.ONE * ukuran)
	var batas := Rect2(Vector2.ONE * -Peta.SETENGAH, Vector2.ONE * Peta.SETENGAH * 2.0)
	if not batas.encloses(alas):
		return false
	for r in dunia.peta.rintangan:
		if r.intersects(alas):
			return false
	for s in dunia.sumber:
		if TugasBangun.jarak_alas(alas, s.position) < s.radius + 0.3:
			return false
	for u in dunia.unit:
		if u.tim != pemilik and alas.has_point(Vector2(u.global_position.x, u.global_position.z)):
			return false
	return true


func dirikan(pemilik: Tim, jenis: String, titik: Vector3, pekerja: Array[Unit]) -> Bangunan:
	var b := _taruh(pemilik, jenis, titik)
	if b:
		_tugaskan(pekerja, pemilik, [b])
	return b


## Ruas tembok berurutan dari awal ke akhir; tiap ruas bersisian dengan ruas sebelumnya.
func petak_tembok(awal: Vector3, akhir: Vector3) -> Array[Vector3]:
	var a := Vector2i((Vector2(awal.x, awal.z) / UKURAN_KOTAK).round())
	var z := Vector2i((Vector2(akhir.x, akhir.z) / UKURAN_KOTAK).round())
	var jumlah := (z - a).abs()
	var arah := (z - a).sign()
	var kini := a
	var hasil: Array[Vector3] = []
	var x := 0
	var y := 0
	while true:
		hasil.append(Vector3(kini.x * UKURAN_KOTAK, 0.0, kini.y * UKURAN_KOTAK))
		if x >= jumlah.x and y >= jumlah.y:
			break
		if y >= jumlah.y or (x < jumlah.x and (1 + 2 * x) * jumlah.y < (1 + 2 * y) * jumlah.x):
			kini.x += arah.x
			x += 1
		else:
			kini.y += arah.y
			y += 1
	return hasil


## Menarik tembok memanjang: ruas yang terhalang dilewati, berhenti bila bahan habis.
func dirikan_tembok(pemilik: Tim, awal: Vector3, akhir: Vector3, pekerja: Array[Unit]) -> Array[Bangunan]:
	var hasil: Array[Bangunan] = []
	for p in petak_tembok(awal, akhir):
		var b := _taruh(pemilik, "tembok", p)
		if b:
			hasil.append(b)
	if not hasil.is_empty():
		_tugaskan(pekerja, pemilik, hasil)
	return hasil


func _taruh(pemilik: Tim, jenis: String, titik: Vector3) -> Bangunan:
	if pemilik.zaman < Data.BANGUNAN[jenis].zaman or not tempat_boleh(pemilik, jenis, titik):
		return null
	if not pemilik.bayar(biaya_bangunan(pemilik, jenis)):
		return null
	var b := dunia.buat_bangunan(jenis, pemilik, tempel(jenis, titik), false)
	_usir.append({"alas": b.alas(), "frame": 3})
	return b


func _tugaskan(pekerja: Array[Unit], pemilik: Tim, sasaran: Array) -> void:
	for u in pekerja:
		if is_instance_valid(u) and u.hidup and u.tim == pemilik and u.jenis == "warga":
			u.beri_tugas(TugasBangun.new(sasaran))


# --- Melatih unit -----------------------------------------------------------

func biaya_latih(pemilik: Tim, jenis: String) -> Dictionary:
	var hasil: Dictionary = Data.UNIT[jenis].biaya.duplicate()
	if hasil.has("minyak"):
		hasil.minyak = roundi(hasil.minyak * pemilik.kali("biaya_minyak"))
	return hasil


func antrean(b: Bangunan) -> Array:
	return _antrean.get(b, [])


## Penduduk yang sedang dipesan di semua antrean milik tim.
func pop_antrean(pemilik: Tim) -> int:
	var jumlah := 0
	for b: Bangunan in _antrean:
		if b.tim == pemilik:
			for pesanan: Dictionary in _antrean[b]:
				jumlah += Data.UNIT[pesanan.jenis].pop
	return jumlah


func latih(b: Bangunan, jenis: String) -> bool:
	if not is_instance_valid(b) or not b.hidup or not b.selesai():
		return false
	var d: Dictionary = Data.UNIT[jenis]
	var pemilik := b.tim
	if d.asal != b.jenis or pemilik.zaman < d.zaman or antrean(b).size() >= ANTREAN_MAKS:
		return false
	if pemilik.pop + pop_antrean(pemilik) + d.pop > pemilik.pop_batas:
		return false
	var biaya := biaya_latih(pemilik, jenis)
	if not pemilik.bayar(biaya):
		return false
	if not _antrean.has(b):
		_antrean[b] = []
	_antrean[b].append({"jenis": jenis, "maju": 0.0, "biaya": biaya})
	return true


## Membatalkan pesanan terakhir; biayanya kembali.
func batal_latih(b: Bangunan) -> void:
	if antrean(b).is_empty():
		return
	_kembalikan(b.tim, _antrean[b].pop_back())
	if _antrean[b].is_empty():
		_antrean.erase(b)


func _kembalikan(pemilik: Tim, pesanan: Dictionary) -> void:
	for k in pesanan.biaya:
		pemilik.tambah(k, pesanan.biaya[k])


## "latih" adalah pengali laju: 1.25 berarti 25% lebih cepat.
func _majukan_latihan(delta: float) -> void:
	for b: Bangunan in _antrean.keys():
		var pesanan: Dictionary = _antrean[b][0]
		var d: Dictionary = Data.UNIT[pesanan.jenis]
		pesanan.maju = minf(1.0, pesanan.maju + delta * b.tim.kali("latih") / d.waktu)
		# Rumah hancur di tengah jalan: unit jadi tetap menunggu tempat.
		if pesanan.maju >= 1.0 and b.tim.pop + d.pop <= b.tim.pop_batas:
			_antrean[b].pop_front()
			if _antrean[b].is_empty():
				_antrean.erase(b)
			dunia.buat_unit(pesanan.jenis, b.tim, _titik_keluar(b))


## Di depan bangunan (sisi yang menghadap tengah peta), atau sisi lain bila terhalang.
func _titik_keluar(b: Bangunan) -> Vector3:
	var alas := b.alas()
	var depan := Vector3(b.position.x, 0, b.position.z - signf(b.position.z + 0.01) * 10.0)
	for i in 8:
		var calon := TugasBangun.titik_tepi(alas, depan, 1.0, i)
		if dunia.peta.titik_jalan(calon).distance_to(calon) < 1.0:
			return calon
	return TugasBangun.titik_tepi(alas, depan, 1.0)


func _hilang(e: Entitas) -> void:
	if not e is Bangunan:
		return
	var b := e as Bangunan
	for pesanan: Dictionary in antrean(b):
		_kembalikan(b.tim, pesanan)
	_antrean.erase(b)
	for u: Unit in dunia.unit.duplicate():
		if u.di_atas == b:
			u.turun()
			u.kena(u.hp_maks * LUKA_JATUH)


# --- Naik tembok ------------------------------------------------------------

func penghuni(tembok: Bangunan) -> Unit:
	for u in dunia.unit:
		if u.di_atas == tembok:
			return u
	return null


## Menyuruh penembak berjalan ke tembok sendiri lalu naik. Berlaku juga untuk komputer.
func naik(u: Unit, tembok: Bangunan) -> bool:
	if not is_instance_valid(u) or not u.hidup or u.jenis != "penembak":
		return false
	if not is_instance_valid(tembok) or not tembok.hidup or tembok.jenis != "tembok" \
			or not tembok.selesai() or tembok.tim != u.tim or penghuni(tembok) != null:
		return false
	u.beri_tugas(TugasNaik.new(tembok))
	return true


func turun(u: Unit) -> void:
	if is_instance_valid(u) and u.hidup:
		u.beri_tugas(null)
		u.turun()


## Ruas kosong yang belum dituju siapa pun, terdekat dari titik.
func _ruas_kosong(pemilik: Tim, titik: Vector3, jarak_maks: float) -> Bangunan:
	var dipakai := {}
	for u in dunia.unit:
		if u.di_atas != null:
			dipakai[u.di_atas] = true
		elif u.tugas is TugasNaik and is_instance_valid(u.tugas.sasaran):
			dipakai[u.tugas.sasaran] = true
	var hasil: Bangunan = null
	var terbaik := jarak_maks
	for b in dunia.bangunan:
		if b.tim == pemilik and b.jenis == "tembok" and b.selesai() and not dipakai.has(b):
			var d := TugasBangun.jarak_alas(b.alas(), titik)
			if d < terbaik:
				terbaik = d
				hasil = b
	return hasil


# --- Perintah klik kanan dan tombol -----------------------------------------

## Klik kanan di bangunan sendiri: warga membangun/memperbaiki, penembak naik tembok.
func _perintah(terpilih: Array[Unit], titik: Vector3) -> bool:
	var sasaran: Bangunan = null
	for b in dunia.bangunan:
		if b.tim == dunia.pemain() and b.alas().has_point(Vector2(titik.x, titik.z)):
			sasaran = b
	if sasaran == null:
		return false
	var bisa_naik := sasaran.jenis == "tembok" and sasaran.selesai()
	var lain: Array[Unit] = []
	var ditangani := false
	for u in terpilih:
		if u.jenis == "warga" and TugasBangun.perlu_dikerjakan(sasaran):
			u.beri_tugas(TugasBangun.new([sasaran]))
			ditangani = true
			continue
		if u.jenis == "penembak" and bisa_naik:
			if u.di_atas == sasaran:
				ditangani = true
				continue
			u.beri_tugas(null)
			var ruas := _ruas_kosong(u.tim, titik, 8.0)
			if ruas and naik(u, ruas):
				ditangani = true
				continue
		lain.append(u)
	if ditangani:
		for u in lain:
			u.beri_tugas(null)
			u.perintah_jalan(titik)
	return ditangani


func _aksi(terpilih: Array[Entitas]) -> Array:
	var hasil := []
	var pemain := dunia.pemain()
	var ada_warga := false
	var di_tembok: Array[Unit] = []
	var bangunan: Bangunan = null
	for e in terpilih:
		if e.tim != pemain:
			continue
		if e is Bangunan:
			bangunan = e
		elif e.jenis == "warga":
			ada_warga = true
		elif (e as Unit).di_atas != null:
			di_tembok.append(e)
	if ada_warga:
		for jenis: String in Data.BANGUNAN:
			var d: Dictionary = Data.BANGUNAN[jenis]
			if d.get("landmark", false):
				continue  # didirikan lewat naik zaman
			var biaya := biaya_bangunan(pemain, jenis)
			var terbuka: bool = pemain.zaman >= d.zaman
			var info := "Klik kiri: taruh (Shift: taruh lagi). Klik kanan: batal"
			if jenis == "tembok":
				info = "Tarik untuk memanjangkan. Klik kanan: batal"
			if not terbuka:
				info = "Perlu zaman %d" % d.zaman
			hasil.append({
				"teks": "%s\n%s" % [d.nama, _teks_biaya(biaya)],
				"aktif": terbuka and pemain.bisa_bayar(biaya),
				"info": info,
				"panggil": mulai_taruh.bind(jenis),
			})
	if not di_tembok.is_empty():
		hasil.append({"teks": "Turun", "aktif": true, "info": "Turun dari tembok",
			"panggil": func() -> void:
				for u in di_tembok:
					if is_instance_valid(u):
						turun(u)})
	if bangunan:
		_aksi_bangunan(bangunan, hasil)
	return hasil


func _aksi_bangunan(b: Bangunan, hasil: Array) -> void:
	if not b.selesai():
		hasil.append({"teks": "Dibangun %d%%" % int(b.kemajuan * 100), "aktif": false,
			"info": "Pilih warga lalu klik kanan bangunan ini", "panggil": Callable()})
		return
	var pemilik := b.tim
	for jenis: String in Data.UNIT:
		var d: Dictionary = Data.UNIT[jenis]
		if d.asal != b.jenis:
			continue
		var biaya := biaya_latih(pemilik, jenis)
		var info := ""
		if pemilik.zaman < d.zaman:
			info = "Perlu zaman %d" % d.zaman
		elif pemilik.pop + pop_antrean(pemilik) + d.pop > pemilik.pop_batas:
			info = "Penduduk penuh: dirikan rumah"
		hasil.append({
			"teks": "Latih %s\n%s" % [d.nama, _teks_biaya(biaya)],
			"aktif": info == "" and pemilik.bisa_bayar(biaya) and antrean(b).size() < ANTREAN_MAKS,
			"info": info,
			"panggil": func() -> void:
				if is_instance_valid(b):
					latih(b, jenis),
		})
	var daftar := antrean(b)
	if not daftar.is_empty():
		var nama: String = Data.UNIT[daftar[0].jenis].nama
		hasil.append({
			"teks": "Batal (%d antre)\n%s %d%%" % [daftar.size(), nama, int(daftar[0].maju * 100)],
			"aktif": true,
			"info": "Batalkan pesanan terakhir",
			"panggil": func() -> void:
				if is_instance_valid(b):
					batal_latih(b),
		})


func _teks_biaya(biaya: Dictionary) -> String:
	return ", ".join(biaya.keys().map(func(k: String) -> String: return "%d %s" % [biaya[k], k]))


# --- Mode menaruh bangunan --------------------------------------------------

func mode_taruh() -> String:
	return _mode


func mulai_taruh(jenis: String) -> void:
	_mode = jenis
	_awal_tembok = null
	_tetikus = get_viewport().get_mouse_position()
	_segarkan_pratinjau()


func batal_taruh() -> void:
	_mode = ""
	_awal_tembok = null
	_segarkan_pratinjau()


func _warga_terpilih() -> Array[Unit]:
	return dunia.unit.filter(func(u: Unit) -> bool:
		return u.terpilih and u.jenis == "warga" and u.tim == dunia.pemain())


func _titik_tanah(layar: Vector2) -> Variant:
	var kamera := get_viewport().get_camera_3d()
	if kamera == null:
		return null
	return Plane(Vector3.UP, 0.0).intersects_ray(
		kamera.project_ray_origin(layar), kamera.project_ray_normal(layar))


## Modul menerima input lebih dulu daripada Pilihan; yang dipakai di sini ditandai sudah ditangani.
func _unhandled_input(event: InputEvent) -> void:
	if _mode == "":
		return
	if event is InputEventMouseMotion:
		_tetikus = event.position
	elif event is InputEventKey and event.pressed and event.physical_keycode == KEY_ESCAPE:
		get_viewport().set_input_as_handled()
		batal_taruh()
	elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_RIGHT:
		get_viewport().set_input_as_handled()
		if event.pressed:
			batal_taruh()
	elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		get_viewport().set_input_as_handled()
		_tetikus = event.position
		var titik: Variant = _titik_tanah(event.position)
		if titik != null:
			_klik_taruh(titik, event.pressed, event.shift_pressed)


func _klik_taruh(titik: Vector3, ditekan: bool, lagi: bool) -> void:
	var pemain := dunia.pemain()
	if _mode == "tembok":
		if ditekan:
			_awal_tembok = titik
		elif _awal_tembok != null:
			if dirikan_tembok(pemain, _awal_tembok, titik, _warga_terpilih()).is_empty():
				dunia.pesan.emit("Tembok tidak bisa didirikan di situ")
			_awal_tembok = null
			if not lagi:
				batal_taruh()
	elif ditekan:
		if dirikan(pemain, _mode, titik, _warga_terpilih()) == null:
			dunia.pesan.emit("Bahan tidak cukup" if tempat_boleh(pemain, _mode, titik) else "Tempat terhalang")
		elif not lagi:
			batal_taruh()


func _process(_delta: float) -> void:
	if _mode != "":
		if _warga_terpilih().is_empty():
			batal_taruh()
		else:
			_segarkan_pratinjau()


## Kotak bayangan di bawah tetikus: hijau bila bisa ditaruh, merah bila tidak.
func _segarkan_pratinjau() -> void:
	var titik: Variant = _titik_tanah(_tetikus) if _mode != "" else null
	var daftar: Array[Vector3] = []
	if titik != null:
		if _mode == "tembok" and _awal_tembok != null:
			daftar = petak_tembok(_awal_tembok, titik)
		else:
			daftar = [tempel(_mode, titik)]
	while _pratinjau.get_child_count() < daftar.size():
		var baru := MeshInstance3D.new()
		baru.mesh = BoxMesh.new()
		_pratinjau.add_child(baru)
	var sisa: Dictionary = dunia.pemain().stok.duplicate()
	for i in _pratinjau.get_child_count():
		var kotak: MeshInstance3D = _pratinjau.get_child(i)
		kotak.visible = i < daftar.size()
		if not kotak.visible:
			continue
		var ukuran: float = Data.BANGUNAN[_mode].ukuran
		(kotak.mesh as BoxMesh).size = Vector3(ukuran, 2.0, ukuran)
		kotak.position = daftar[i] + Vector3(0, 1.0, 0)
		var boleh := tempat_boleh(dunia.pemain(), _mode, daftar[i])
		if boleh:
			var biaya := biaya_bangunan(dunia.pemain(), _mode)
			boleh = biaya.keys().all(func(k: String) -> bool: return sisa[k] >= biaya[k])
			if boleh:
				for k in biaya:
					sisa[k] -= biaya[k]
		kotak.material_override = _bahan_hijau if boleh else _bahan_merah


# --- Tiap frame fisika ------------------------------------------------------

func _physics_process(delta: float) -> void:
	if dunia == null or dunia.berakhir:
		return
	_majukan_latihan(delta)
	for i in range(_usir.size() - 1, -1, -1):
		_usir[i].frame -= 1
		if _usir[i].frame <= 0:
			_keluarkan(_usir[i].alas)
			_usir.remove_at(i)


## Unit yang tertimpa alas bangunan baru disuruh keluar.
func _keluarkan(alas: Rect2) -> void:
	for u in dunia.unit:
		if u.di_atas == null and alas.has_point(Vector2(u.global_position.x, u.global_position.z)):
			u.perintah_jalan(TugasBangun.titik_tepi(alas, u.global_position, 0.8))
