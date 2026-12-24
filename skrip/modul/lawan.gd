extends Modul
## Tahap 5: lawan komputer. Mengumpulkan, membangun, melatih, meriset, lalu menyerang
## bergelombang. Memakai modul ekonomi/markas/tempur/peradaban bila ada; bila tidak, punya cadangan.

const TUGAS_MARKAS := "res://skrip/modul/tugas_bangun.gd"
const SELANG := 1.0  # detik antar keputusan
const BARIS_WARGA := 8
const BOBOT := {"pangan": 4.0, "kayu": 3.0, "emas": 2.5, "batu": 1.0}
const SERANGAN_MIN := 180.0  # serangan pertama tidak pernah lebih cepat dari ini
const JARAK_BAHAYA := 20.0  # unit pemain sedekat ini ke bangunan lawan: dihadang
const BATAS_GELOMBANG := 25
const PASOKAN_CADANGAN := 0.8  # bahan per detik per warga bila tidak ada modul ekonomi
## Naik zaman bila tidak ada modul peradaban: zaman tujuan -> biaya.
const BIAYA_ZAMAN := {2: {"pangan": 300, "emas": 150}, 3: {"pangan": 500, "emas": 300}}

var waktu := 0.0
var tingkat := 0
var koalisi := 0  # 0 = pemain belum terlalu besar
var gelombang := 0
var serangan_berikut := 0.0

var _penyerang: Array[Unit] = []
var _bahan_warga := {}  # Unit -> bahan yang sedang dikumpulkan
var _sisa_bahan := {}  # bahan -> pecahan pasokan yang belum genap 1
var _latih_lagi := {}  # Bangunan -> waktu boleh melatih lagi
var _antre: Array[Dictionary] = []  # cadangan tanpa markas
var _menabung := false  # bahan disimpan untuk naik zaman
var _tunggu := 0.0


func pasang(dunia_permainan: Dunia, lapisan_ui: CanvasLayer) -> void:
	super.pasang(dunia_permainan, lapisan_ui)
	tingkat = Data.DAERAH[Sesi.daerah_lawan].tingkat
	koalisi = maxi(0, Sesi.dikuasai.size() - 2)
	serangan_berikut = maxf(SERANGAN_MIN, (330.0 - 25.0 * tingkat) * pow(0.95, koalisi))


func ukuran_gelombang() -> int:
	@warning_ignore("integer_division")
	return mini(BATAS_GELOMBANG, 3 + tingkat / 2 + gelombang * 2 + koalisi)


func selang_gelombang() -> float:
	return maxf(60.0, 130.0 - 10.0 * tingkat) / (1.0 + 0.15 * koalisi)


func _physics_process(delta: float) -> void:
	if dunia == null or dunia.berakhir:
		return
	waktu += delta
	_tunggu -= delta
	if _tunggu > 0.0:
		return
	_tunggu += SELANG
	_pasokan()
	_atur_warga()
	_urus_bangunan()
	_naik_zaman()
	_meriset()
	_nuklir()
	_latih()
	_latih_cadangan()
	_bertahan()
	_menyerang()


# ---------------------------------------------------------------- daftar

func _tim() -> Tim:
	return dunia.musuh()


func _mod(nama: String) -> Modul:
	var induk := get_parent()
	var daftar: Variant = induk.get("modul") if induk else null
	return daftar.get(nama) if daftar is Dictionary else null


func _warga() -> Array[Unit]:
	return dunia.unit.filter(func(u: Unit) -> bool: return u.tim == _tim() and u.jenis == "warga")


func _pasukan() -> Array[Unit]:
	return dunia.unit.filter(func(u: Unit) -> bool: return u.tim == _tim() and u.jenis != "warga")


func _bangunan(jenis := "") -> Array[Bangunan]:
	return dunia.bangunan.filter(func(b: Bangunan) -> bool:
		return b.tim == _tim() and (jenis == "" or b.jenis == jenis))


func _markas_pusat() -> Vector3:
	var balai := _bangunan("balai_kota")
	if not balai.is_empty():
		return balai[0].global_position
	var semua := _bangunan()
	return semua[0].global_position if not semua.is_empty() else Vector3(0, 0, -38)


func _biaya(jenis: String) -> Dictionary:
	var hasil := {}
	var dasar: Dictionary = Data.BANGUNAN[jenis].biaya
	for k in dasar:
		var kali := _tim().kali("biaya_bangunan")
		if k == "minyak":
			kali *= _tim().kali("biaya_minyak")
		hasil[k] = roundi(dasar[k] * kali)
	return hasil


# ---------------------------------------------------------------- ekonomi

func _tambah_pecahan(bahan: String, jumlah: float) -> void:
	_sisa_bahan[bahan] = _sisa_bahan.get(bahan, 0.0) + jumlah
	var utuh := int(_sisa_bahan[bahan])
	if utuh > 0:
		_sisa_bahan[bahan] -= utuh
		_tim().tambah(bahan, utuh)


func _ekonomi_nyata() -> bool:
	var e := _mod("ekonomi")
	return e != null and e.has_method("suruh_kumpul") and not dunia.sumber.is_empty()


func _pasokan() -> void:
	# Kelonggaran sesuai tingkat kesulitan dan besarnya koalisi.
	var bonus := (0.3 * tingkat + 0.4 * koalisi) * SELANG
	for k in ["pangan", "kayu", "emas"]:
		_tambah_pecahan(k, bonus)
	if not _ekonomi_nyata():
		var total := PASOKAN_CADANGAN * _warga().size() * _tim().kali("kumpul") * SELANG
		for k: String in BOBOT:
			_tambah_pecahan(k, total * BOBOT[k] / 10.5)
		if _tim().zaman >= 3:
			_tambah_pecahan("minyak", total * 0.15)


func _atur_warga() -> void:
	if not _ekonomi_nyata():
		return
	var ekonomi := _mod("ekonomi")
	var bobot := BOBOT.duplicate()
	if _tim().zaman >= 3:
		bobot["minyak"] = 2.0
	if _tim().zaman >= 4:
		bobot["uranium"] = 1.0
	var jumlah := {}
	var menganggur: Array[Unit] = []
	var baru := {}
	for u in _warga():
		if u.tugas == null and not u.berjalan:
			menganggur.append(u)
		elif _bahan_warga.has(u):
			baru[u] = _bahan_warga[u]
			jumlah[baru[u]] = jumlah.get(baru[u], 0) + 1
	_bahan_warga = baru
	var pusat := _markas_pusat()
	for u in menganggur:
		var pilih: SumberDaya = null
		var nilai := -INF
		for k: String in bobot:
			var s := _sumber_terdekat(k, pusat)
			if s == null:
				continue
			var n: float = bobot[k] / (jumlah.get(k, 0) + 1.0) - _tim().stok[k] * 0.001
			if n > nilai:
				nilai = n
				pilih = s
		if pilih:
			ekonomi.suruh_kumpul(u, pilih)
			_bahan_warga[u] = pilih.bahan
			jumlah[pilih.bahan] = jumlah.get(pilih.bahan, 0) + 1


func _sumber_terdekat(bahan: String, titik: Vector3) -> SumberDaya:
	var hasil: SumberDaya = null
	var terbaik := INF
	for s in dunia.sumber:
		if s.bahan == bahan and s.isi > 0:
			var d := s.position.distance_squared_to(titik)
			if d < terbaik:
				terbaik = d
				hasil = s
	return hasil


# ---------------------------------------------------------------- bangunan

func _urus_bangunan() -> void:
	var t := _tim()
	var belum := _bangunan().filter(func(b: Bangunan) -> bool: return not b.selesai())
	# Bangunan yang pekerjanya mati diberi pekerja lagi.
	for b: Bangunan in belum:
		var dikerjakan := _warga().any(func(u: Unit) -> bool:
			if not _membangun(u):
				return false
			var s: Variant = u.tugas.get("sasaran")
			return s.has(b) if s is Array else s == b)
		if not dikerjakan:
			for u in _pekerja(2):
				u.beri_tugas(_tugas_bangun(b))
	if belum.size() >= 2:
		return
	var sedang := func(jenis: String) -> bool:
		return belum.any(func(b: Bangunan) -> bool: return b.jenis == jenis)

	if _bangunan("balai_kota").is_empty():
		_dirikan("balai_kota")
	elif t.pop_batas < Data.POP_MAKS and t.pop_batas - t.pop <= 3 and not sedang.call("rumah"):
		_dirikan("rumah")
	elif _bangunan("barak").size() < (2 if tingkat >= 3 and waktu > 240.0 else 1) and waktu > 40.0:
		_dirikan("barak")
	elif t.zaman >= Data.BANGUNAN.bengkel.zaman and _bangunan("bengkel").is_empty():
		_dirikan("bengkel")
	elif t.zaman >= Data.BANGUNAN.menara.zaman and tingkat >= 1 and not sedang.call("menara") \
			and _bangunan("menara").size() < mini(4, 1 + tingkat / 2):
		_dirikan("menara")


## Berlaku untuk tugas bangun milik markas maupun cadangan.
func _membangun(u: Unit) -> bool:
	return u.tugas != null and "sasaran" in u.tugas


func _tugas_bangun(b: Bangunan) -> Tugas:
	if _mod("markas") and ResourceLoader.exists(TUGAS_MARKAS):
		return load(TUGAS_MARKAS).new([b])
	return TugasBangun.new(b)


func _pekerja(n: int) -> Array[Unit]:
	var warga := _warga().filter(func(u: Unit) -> bool: return not _membangun(u))
	return warga.slice(0, n)


## Markas memungut biayanya sendiri; cadangan membayar di sini.
func _dirikan(jenis: String) -> Bangunan:
	var t := _tim()
	var biaya := _biaya(jenis)
	var pekerja := _pekerja(3)
	if pekerja.is_empty() or not t.bisa_bayar(biaya):
		return null
	var titik: Variant = _cari_tempat(jenis)
	if titik == null:
		return null
	var markas := _mod("markas")
	if markas and markas.has_method("dirikan"):
		return markas.dirikan(t, jenis, titik, pekerja)
	t.bayar(biaya)
	var baru := dunia.buat_bangunan(jenis, t, titik, false)
	for u in pekerja:
		u.beri_tugas(TugasBangun.new(baru))
	return baru


## Petak kosong di sekitar markas; menara condong ke arah pemain (+z).
func _cari_tempat(jenis: String) -> Variant:
	var ukuran: float = Data.BANGUNAN[jenis].ukuran
	var pusat := _markas_pusat()
	var arah_awal := PI * 0.5 if jenis == "menara" else -PI * 0.5
	for cincin in range(10 if jenis != "menara" else 14, 40, 2):
		for i in 16:
			var sudut := arah_awal + TAU * ((i + 1) >> 1) / 16.0 * (1 if i % 2 else -1)
			var p := pusat + Vector3(cos(sudut), 0, sin(sudut)) * cincin
			var r := Rect2(Vector2(p.x, p.z) - Vector2.ONE * ukuran * 0.5, Vector2.ONE * ukuran)
			var markas := _mod("markas")
			if _petak_kosong(r) and (not markas or not markas.has_method("tempat_boleh") or markas.tempat_boleh(_tim(), jenis, p)):
				return p
	return null


func _petak_kosong(r: Rect2) -> bool:
	var batas := Peta.SETENGAH - 3.0
	if r.position.x < -batas or r.position.y < -batas or r.end.x > batas or r.end.y > batas:
		return false
	var lega := r.grow(1.5)
	for halangan in dunia.peta.rintangan:
		if lega.intersects(halangan):
			return false
	for s in dunia.sumber:
		if r.grow(s.radius + 1.0).has_point(Vector2(s.position.x, s.position.z)):
			return false
	return true


# ---------------------------------------------------------------- zaman dan riset

## Dengan modul peradaban: dirikan landmark. Tanpa itu: bayar lalu langsung naik.
func _naik_zaman() -> void:
	var t := _tim()
	_menabung = false
	var tujuan := t.zaman + 1
	var ambang: float = {2: 240.0 - 15.0 * tingkat, 3: 600.0 - 40.0 * tingkat, 4: 960.0 - 60.0 * tingkat}.get(tujuan, INF)
	if waktu < ambang:
		return
	var peradaban := _mod("peradaban")
	if peradaban and peradaban.has_method("naik_zaman"):
		if not peradaban.landmark_dibangun(t):
			_menabung = not peradaban.naik_zaman(t)
	elif BIAYA_ZAMAN.has(tujuan):
		if t.bayar(BIAYA_ZAMAN[tujuan]):
			t.zaman = tujuan
			t.berubah.emit()
			dunia.pesan.emit("%s naik ke zaman %d!" % [t.nama, tujuan])
		else:
			_menabung = true


func _meriset() -> void:
	var peradaban := _mod("peradaban")
	if _menabung or tingkat == 0 or waktu < 150.0 or not peradaban or not peradaban.has_method("riset"):
		return
	for nama: String in (Data as GDScript).get_script_constant_map().get("RISET", {}):
		if peradaban.riset(_tim(), nama):
			return


## Rudal hanya dipakai lawan yang berat, dan tidak ke dekat bangunannya sendiri.
func _nuklir() -> void:
	var peradaban := _mod("peradaban")
	if tingkat < 3 or not peradaban or not peradaban.has_method("luncurkan_nuklir") or not peradaban.bisa_nuklir(_tim()):
		return
	var titik: Variant = _sasaran(_markas_pusat())
	if titik != null and not _bangunan().any(func(b: Bangunan) -> bool: return b.global_position.distance_to(titik) < 20.0):
		peradaban.luncurkan_nuklir(_tim(), titik)


# ---------------------------------------------------------------- latih

func _latih() -> void:
	var t := _tim()
	var target_warga := mini(16, BARIS_WARGA + tingkat * 2)
	var markas := _mod("markas")
	# Sedang menabung dan sudah punya penjaga: tahan pasukan baru.
	var tahan := _menabung and _pasukan().size() >= 4
	for b in _bangunan():
		if not b.selesai() or waktu < _latih_lagi.get(b, 0.0):
			continue
		if markas and markas.has_method("antrean") and not markas.antrean(b).is_empty():
			continue
		var jenis := ""
		if b.jenis == "balai_kota" and _warga().size() < target_warga:
			jenis = "warga"
		elif tahan:
			continue
		elif b.jenis == "barak" and _pasukan().size() < ukuran_gelombang() + 4:
			jenis = "prajurit"
			if t.zaman >= Data.UNIT.penembak.zaman and randf() < 0.45:
				jenis = "penembak"
		elif b.jenis == "bengkel" and _pasukan().size() < ukuran_gelombang() + 4:
			jenis = "tank" if t.stok.minyak >= Data.UNIT.tank.biaya.minyak else "meriam"
		if jenis != "" and _latih_satu(b, jenis):
			if not markas:
				_latih_lagi[b] = waktu + Data.UNIT[jenis].waktu / t.kali("latih")


func _latih_satu(b: Bangunan, jenis: String) -> bool:
	var t := _tim()
	var d: Dictionary = Data.UNIT[jenis]
	if t.pop + d.pop > t.pop_batas:
		return false
	var markas := _mod("markas")
	if markas and markas.has_method("latih"):
		return markas.latih(b, jenis)
	if not t.bayar(d.biaya):
		return false
	_antre.append({"asal": b, "jenis": jenis, "siap": waktu + d.waktu / t.kali("latih")})
	return true


func _latih_cadangan() -> void:
	for a: Dictionary in _antre.duplicate():
		if waktu < a.siap:
			continue
		_antre.erase(a)
		if is_instance_valid(a.asal) and a.asal.hidup:
			var b: Bangunan = a.asal
			dunia.buat_unit(a.jenis, _tim(), b.global_position + Vector3(randf_range(-2, 2), 0, b.ukuran * 0.5 + 1.5))


# ---------------------------------------------------------------- perang

func _perintah_serang(kelompok: Array[Unit], titik: Vector3) -> void:
	var tempur := _mod("tempur")
	if tempur and tempur.has_method("serang_jalan"):
		tempur.serang_jalan(kelompok, titik)
	else:
		for u in kelompok:
			u.perintah_jalan(titik)


func _sasaran(dari: Vector3) -> Variant:
	var hasil: Variant = null
	var terbaik := INF
	for b in dunia.bangunan:
		if b.tim == dunia.pemain() and b.global_position.distance_to(dari) < terbaik:
			terbaik = b.global_position.distance_to(dari)
			hasil = b.global_position
	if hasil == null:
		for u in dunia.unit:
			if u.tim == dunia.pemain() and u.global_position.distance_to(dari) < terbaik:
				terbaik = u.global_position.distance_to(dari)
				hasil = u.global_position
	return hasil


func _bertahan() -> void:
	var milik := _bangunan()
	for musuh in dunia.unit:
		if musuh.tim != dunia.pemain():
			continue
		if milik.any(func(b: Bangunan) -> bool: return b.global_position.distance_to(musuh.global_position) < JARAK_BAHAYA):
			var jaga := _pasukan().filter(func(u: Unit) -> bool: return u.tugas == null and not u.berjalan)
			if not jaga.is_empty():
				_perintah_serang(jaga, musuh.global_position)
			return


func _menyerang() -> void:
	_penyerang = _penyerang.filter(func(u: Variant) -> bool: return is_instance_valid(u) and u.hidup)
	# Penyerang yang sudah menganggur diarahkan ke sasaran berikutnya.
	var menganggur := _penyerang.filter(func(u: Unit) -> bool: return u.tugas == null and not u.berjalan)
	if not menganggur.is_empty():
		var titik: Variant = _sasaran(menganggur[0].global_position)
		if titik != null:
			_perintah_serang(menganggur, titik)

	if waktu < serangan_berikut:
		return
	var siap := _pasukan().filter(func(u: Unit) -> bool: return not _penyerang.has(u))
	var cukup := siap.size() + 2 * koalisi >= ukuran_gelombang()
	if not cukup and (waktu < serangan_berikut + 60.0 or siap.size() + 2 * koalisi < 2):
		return
	siap.append_array(_bantuan_sekutu())
	var titik: Variant = _sasaran(_markas_pusat())
	if titik == null:
		return
	gelombang += 1
	serangan_berikut = waktu + selang_gelombang()
	_penyerang.append_array(siap)
	_perintah_serang(siap, titik)
	dunia.pesan.emit("%s menyerang! (gelombang %d)" % [_tim().nama, gelombang])


## Pemain terlalu besar: daerah lain mengirim pasukan dari tepi peta lawan.
func _bantuan_sekutu() -> Array[Unit]:
	var hasil: Array[Unit] = []
	if koalisi <= 0:
		return hasil
	for i in mini(12, koalisi * 2):
		var jenis := "penembak" if i % 3 == 2 else "prajurit"
		if koalisi >= 3 and i % 5 == 4:
			jenis = "tank"
		hasil.append(dunia.buat_unit(jenis, _tim(), Vector3((i % 6) * 2.0 - 5.0, 0, -46.0 + floorf(i / 6.0) * 2.0)))
	var sekutu: Array[String] = []
	for nama: String in Data.DAERAH:
		if nama != Sesi.daerah_lawan and not Sesi.dikuasai.has(nama):
			sekutu.append(Data.DAERAH[nama].nama)
	var siapa: String = " dan ".join(sekutu.slice(0, 2)) if not sekutu.is_empty() else "Koalisi"
	dunia.pesan.emit("%s bersekutu dengan %s melawanmu!" % [siapa, _tim().nama])
	return hasil


## Cadangan bila tidak ada modul markas.
class TugasBangun extends Tugas:
	var sasaran: Bangunan
	var _tunggu := 0.0

	func _init(b: Bangunan) -> void:
		sasaran = b

	func jalankan(u: Unit, delta: float) -> bool:
		if not is_instance_valid(sasaran) or not sasaran.hidup or sasaran.selesai():
			return false
		var r := sasaran.alas()
		var p := Vector2(u.global_position.x, u.global_position.z)
		if p.distance_to(p.clamp(r.position, r.end)) <= 1.6:
			if u.berjalan:
				u.berhenti()
			sasaran.bangun(delta / Data.BANGUNAN[sasaran.jenis].waktu)
			return true
		_tunggu -= delta
		if _tunggu <= 0.0 or not u.berjalan:
			_tunggu = 3.0
			var luar := r.grow(0.8)
			var dekat := p.clamp(luar.position, luar.end)
			u.perintah_jalan(Vector3(dekat.x, 0, dekat.y))
		return true
