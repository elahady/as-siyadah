class_name Tugas
extends RefCounted
## Pekerjaan berkelanjutan sebuah unit (kumpul, bangun, serang).
## Turunannya memakai unit.perintah_jalan() untuk bergerak.

## Dipanggil tiap frame fisika. Kembalikan false bila tugas selesai.
func jalankan(_unit: Unit, _delta: float) -> bool:
	return false
