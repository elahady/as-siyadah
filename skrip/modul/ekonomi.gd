extends Modul
## Sumber bahan di peta, pengumpulan oleh warga, dan baris bahan di HUD.

const JARAK_KLIK := 0.8  # kelonggaran klik di luar badan sumber
const CERMIN_Z := -2.0  # titik tengah dua markas (36 dan -38): z' = CERMIN_Z - z

## Sisi pemain; sisi musuh dicerminkan. [bahan, isi, titik-titik (x, z)]
const DEKAT_MARKAS := [
	["pangan", 150, [Vector2(-10, 37), Vector2(-12.5, 37), Vector2(-10, 39.5), Vector2(-12.5, 39.5), Vector2(-15, 38)]],
	["kayu", 120, [Vector2(11, 39), Vector2(13.2, 39), Vector2(15.4, 39), Vector2(11, 41.2), Vector2(13.2, 41.2), Vector2(15.4, 41.2), Vector2(13.2, 43.4)]],
	["emas", 400, [Vector2(-12, 27), Vector2(-14.5, 27), Vector2(-13, 24.5)]],
	["batu", 300, [Vector2(12, 27), Vector2(14.5, 27), Vector2(13, 24.5)]],
]
## Tengah peta, juga dicerminkan.
const TENGAH := [
	["pangan", 200, [Vector2(-16, 7), Vector2(-18.5, 7)]],
	["kayu", 200, [Vector2(17, 7), Vector2(19.5, 7)]],
	["emas", 600, [Vector2(9, 8)]],
	["batu", 500, [Vector2(-9, 8)]],
	["uranium", 100, [Vector2(0, 7)]],
]
const SUMUR_MINYAK: Array[Vector2] = [Vector2(-36, -1), Vector2(36, -1)]

var _baris := Label.new()


func pasang(dunia_permainan: Dunia, lapisan_ui: CanvasLayer) -> void:
	super(dunia_permainan, lapisan_ui)
	_letakkan_sumber()
	dunia.penangan_perintah.append(_perintah)

	_baris.name = "BarisBahan"
	_baris.position = Vector2(12, 8)
	_baris.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_baris.add_theme_color_override("font_outline_color", Color.BLACK)
	_baris.add_theme_constant_override("outline_size", 6)
	ui.add_child(_baris)
	dunia.pemain().berubah.connect(_segarkan)
	_segarkan()


## Suruh warga mengumpulkan dari sumber ini. Unit lain diabaikan.
func suruh_kumpul(u: Unit, s: SumberDaya) -> void:
	if u.jenis != "warga" or not is_instance_valid(s) or s.isi <= 0:
		return
	var tugas := TugasKumpul.new(dunia, s)
	var lama := u.tugas as TugasKumpul
	if lama and lama.bahan == s.bahan:
		tugas.muatan = lama.muatan
	u.beri_tugas(tugas)


## Sumber yang kena klik di titik tanah ini, atau null.
func sumber_di(titik: Vector3) -> SumberDaya:
	var hasil: SumberDaya = null
	var terbaik := INF
	for s in dunia.sumber:
		var d := Vector2(titik.x - s.position.x, titik.z - s.position.z).length()
		if d <= s.radius + JARAK_KLIK and d < terbaik:
			terbaik = d
			hasil = s
	return hasil


## Klik kanan: warga mengumpulkan, unit lain di rombongan tetap berjalan ke sana.
func _perintah(kelompok: Array[Unit], titik: Vector3) -> bool:
	var s := sumber_di(titik)
	if s == null or dunia.musuh_terdekat(dunia.pemain(), titik, 0.6) != null:
		return false  # musuh di atas sumber: biar modul tempur yang menangani
	if not kelompok.any(func(u: Unit) -> bool: return u.jenis == "warga"):
		return false
	var lain := 0
	for u in kelompok:
		if u.jenis == "warga":
			suruh_kumpul(u, s)
		else:
			u.beri_tugas(null)
			@warning_ignore("integer_division")
			u.perintah_jalan(titik + Vector3((lain % 4) - 1.5, 0, 1.5 + lain / 4) * 1.4)
			lain += 1
	return true


func _letakkan_sumber() -> void:
	for kelompok: Array in DEKAT_MARKAS + TENGAH:
		for p: Vector2 in kelompok[2]:
			for z: float in [p.y, CERMIN_Z - p.y]:
				dunia.buat_sumber(kelompok[0], Vector3(p.x, 0, z), kelompok[1])
	# Cadangan minyak daerah lawan dibagi rata ke sumur-sumur.
	var minyak: int = Data.DAERAH[Sesi.daerah_lawan].minyak
	if minyak > 0:
		for p in SUMUR_MINYAK:
			@warning_ignore("integer_division")
			dunia.buat_sumber("minyak", Vector3(p.x, 0, p.y), minyak / SUMUR_MINYAK.size())


func _segarkan() -> void:
	var tim := dunia.pemain()
	var bagian: Array[String] = []
	for b in Data.BAHAN:
		bagian.append("%s %d" % [b.capitalize(), tim.stok[b]])
	bagian.append("Penduduk %d/%d" % [tim.pop, tim.pop_batas])
	_baris.text = "     ".join(bagian)
