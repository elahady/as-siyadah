class_name Modul
extends Node
## Dasar modul permainan. utama.gd memuat res://skrip/modul/*.gd sesuai urutan DAFTAR.

var dunia: Dunia
var ui: CanvasLayer


## Dipanggil sekali setelah peta, tim, dan bangunan awal ada.
func pasang(dunia_permainan: Dunia, lapisan_ui: CanvasLayer) -> void:
	dunia = dunia_permainan
	ui = lapisan_ui
