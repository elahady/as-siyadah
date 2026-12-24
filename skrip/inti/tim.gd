class_name Tim
extends RefCounted
## Satu pihak yang bermain: stok bahan, penduduk, pengubah, teknologi.

signal berubah

const PEMAIN := 0
const MUSUH := 1

var id: int
var nama: String
var warna: Color
var stok := {"pangan": 200, "kayu": 200, "emas": 100, "batu": 0, "minyak": 0, "uranium": 0}
var zaman := 1
var teknologi := {}  # nama -> true
var pop := 0
var pop_batas := 0
## Pengali; kunci yang tidak ada bernilai 1.
var pengubah := {}


func _init(id_tim: int, nama_tim: String, warna_tim: Color) -> void:
	id = id_tim
	nama = nama_tim
	warna = warna_tim


func kali(kunci: String) -> float:
	return pengubah.get(kunci, 1.0)


func gabung_pengubah(baru: Dictionary) -> void:
	for k in baru:
		pengubah[k] = kali(k) * baru[k]
	berubah.emit()


func bisa_bayar(biaya: Dictionary) -> bool:
	return biaya.keys().all(func(k: String) -> bool: return stok[k] >= biaya[k])


## Mengurangi stok bila cukup; mengembalikan false bila tidak.
func bayar(biaya: Dictionary) -> bool:
	if not bisa_bayar(biaya):
		return false
	for k in biaya:
		stok[k] -= biaya[k]
	berubah.emit()
	return true


func tambah(bahan: String, jumlah: int) -> void:
	stok[bahan] += jumlah
	berubah.emit()
