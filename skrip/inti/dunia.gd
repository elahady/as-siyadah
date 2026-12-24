class_name Dunia
extends Node3D
## Daftar semua isi pertempuran dan titik sambung antar modul.

signal entitas_ditambah(e: Entitas)
signal entitas_hilang(e: Entitas)
signal pesan(teks: String)  # tampilkan ke pemain
signal selesai(pemain_menang: bool)

var peta: Peta
var tim: Array[Tim] = []
var unit: Array[Unit] = []
var bangunan: Array[Bangunan] = []
var sumber: Array[SumberDaya] = []
var berakhir := false

## func(unit_terpilih: Array[Unit], titik: Vector3) -> bool; true bila perintah sudah ditangani.
var penangan_perintah: Array[Callable] = []
## func(terpilih: Array[Entitas]) -> Array berisi {"teks": String, "aktif": bool, "info": String, "panggil": Callable}
var penyedia_aksi: Array[Callable] = []


func pemain() -> Tim:
	return tim[Tim.PEMAIN]


func musuh() -> Tim:
	return tim[Tim.MUSUH]


func buat_unit(jenis: String, pemilik: Tim, titik: Vector3) -> Unit:
	var u := Unit.new()
	u.position = peta.titik_jalan(titik) if peta.siap() else titik
	u.position.y = 0.0
	add_child(u)
	u.pasang(peta, pemilik.warna, jenis, pemilik)
	unit.append(u)
	pemilik.pop += Data.UNIT[jenis].pop
	pemilik.berubah.emit()
	u.mati.connect(_hilang)
	entitas_ditambah.emit(u)
	return u


func buat_bangunan(jenis: String, pemilik: Tim, titik: Vector3, sudah_jadi := true) -> Bangunan:
	var b := Bangunan.new()
	b.position = Vector3(titik.x, 0, titik.z)
	add_child(b)
	b.pasang(jenis, pemilik, sudah_jadi)
	bangunan.append(b)
	peta.tambah_rintangan(b.alas())
	b.mati.connect(_hilang)
	if sudah_jadi:
		_tambah_batas(b)
	else:
		b.rampung.connect(_tambah_batas)
	entitas_ditambah.emit(b)
	return b


func buat_sumber(bahan: String, titik: Vector3, jumlah: int) -> SumberDaya:
	var s := SumberDaya.new()
	s.position = titik
	add_child(s)
	s.pasang(bahan, jumlah)
	sumber.append(s)
	s.habis.connect(func(x: SumberDaya) -> void: sumber.erase(x))
	return s


func entitas() -> Array[Entitas]:
	var semua: Array[Entitas] = []
	semua.append_array(unit)
	semua.append_array(bangunan)
	return semua


## Entitas musuh (bagi "pihak") terdekat dalam radius, atau null.
func musuh_terdekat(pihak: Tim, titik: Vector3, jarak_maks := INF) -> Entitas:
	var hasil: Entitas = null
	var terbaik := jarak_maks
	for e in entitas():
		if e.hidup and e.tim != pihak:
			var d := e.jarak_dari(titik)
			if d < terbaik:
				terbaik = d
				hasil = e
	return hasil


func akhiri(pemain_menang: bool) -> void:
	if berakhir:
		return
	berakhir = true
	selesai.emit(pemain_menang)


func _tambah_batas(b: Bangunan) -> void:
	b.tim.pop_batas = mini(Data.POP_MAKS, b.tim.pop_batas + Data.BANGUNAN[b.jenis].pop)
	b.tim.berubah.emit()


func _hilang(e: Entitas) -> void:
	if e is Unit:
		unit.erase(e)
		e.tim.pop -= Data.UNIT[e.jenis].pop
	else:
		var b := e as Bangunan
		bangunan.erase(b)
		peta.hapus_rintangan(b.alas())
		if b.selesai():
			b.tim.pop_batas = maxi(0, b.tim.pop_batas - Data.BANGUNAN[b.jenis].pop)
	e.tim.berubah.emit()
	entitas_hilang.emit(e)
