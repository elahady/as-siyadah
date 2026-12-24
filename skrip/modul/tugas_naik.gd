extends Tugas
## Penembak berjalan ke satu ruas tembok lalu naik ke atasnya.

const TugasBangun := preload("res://skrip/modul/tugas_bangun.gd")

var sasaran: Variant  # Bangunan tembok; bisa sudah dihapus
var _percobaan := 0


func _init(tembok: Bangunan) -> void:
	sasaran = tembok


func jalankan(unit: Unit, _delta: float) -> bool:
	if not is_instance_valid(sasaran) or not sasaran.hidup:
		unit.berhenti()
		return false
	if unit.di_atas == sasaran:
		return false
	unit.turun()
	var alas: Rect2 = sasaran.alas()
	if TugasBangun.jarak_alas(alas, unit.global_position) <= TugasBangun.JANGKAUAN:
		for lain: Unit in (unit.get_parent() as Dunia).unit:
			if lain.di_atas == sasaran:  # keburu ditempati
				unit.berhenti()
				return false
		unit.naik(sasaran)
		return false
	if not unit.berjalan:
		_percobaan += 1
		if _percobaan > TugasBangun.PERCOBAAN_MAKS:
			return false
		unit.perintah_jalan(TugasBangun.titik_tepi(alas, unit.global_position, 0.8, _percobaan - 1))
	return true
