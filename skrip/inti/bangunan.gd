class_name Bangunan
extends Entitas
## Bangunan. "kemajuan" 0..1; baru berfungsi setelah selesai.

signal rampung(bangunan: Bangunan)

var kemajuan := 1.0
var ukuran := 3.0
var _badan: Node3D


func selesai() -> bool:
	return kemajuan >= 1.0


func pasang(jenis_bangunan: String, tim_pemilik: Tim, sudah_jadi: bool) -> void:
	jenis = jenis_bangunan
	tim = tim_pemilik
	var d: Dictionary = Data.BANGUNAN[jenis]
	ukuran = d.ukuran
	radius = ukuran * 0.5
	hp_maks = d.hp * tim.kali("hp_bangunan")
	kemajuan = 1.0 if sudah_jadi else 0.0
	hp = hp_maks if sudah_jadi else hp_maks * 0.1

	_badan = Node3D.new()
	add_child(_badan)
	var tinggi := 2.0 if jenis != "menara" else 5.0
	var dinding := BoxMesh.new()
	dinding.size = Vector3(ukuran, tinggi, ukuran)
	var m := _tambah_mesh(dinding, Vector3(0, tinggi * 0.5, 0), tim.warna.lerp(Color(0.75, 0.7, 0.6), 0.55))
	m.reparent(_badan)
	if jenis != "tembok":
		var atap := CylinderMesh.new()
		atap.top_radius = 0.0
		atap.bottom_radius = ukuran * 0.68
		atap.height = 1.6 if jenis != "balai_kota" else 3.0
		atap.radial_segments = 4
		var a := _tambah_mesh(atap, Vector3(0, tinggi + atap.height * 0.5, 0), tim.warna)
		a.rotation.y = PI / 4.0
		a.reparent(_badan)
	_buat_cincin(radius * 1.35)
	_atur_tinggi()


## Menambah kemajuan pembangunan (0..1).
func bangun(porsi: float) -> void:
	if selesai():
		return
	kemajuan = minf(1.0, kemajuan + porsi)
	pulihkan(hp_maks * 0.9 * porsi)
	_atur_tinggi()
	if selesai():
		rampung.emit(self)


func _atur_tinggi() -> void:
	_badan.scale.y = lerpf(0.15, 1.0, kemajuan)


## Alas di bidang XZ (Rect2), untuk rintangan navmesh.
func alas() -> Rect2:
	return Rect2(Vector2(position.x, position.z) - Vector2.ONE * ukuran * 0.5, Vector2.ONE * ukuran)
