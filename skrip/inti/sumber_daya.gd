class_name SumberDaya
extends Node3D
## Sumber bahan di peta: semak, pohon, tambang, sumur minyak.

signal habis(sumber: SumberDaya)

var bahan := "pangan"
var isi := 0
var radius := 1.0


func pasang(jenis_bahan: String, jumlah: int) -> void:
	bahan = jenis_bahan
	isi = jumlah
	var warna := {"pangan": Color(0.8, 0.2, 0.35), "kayu": Color(0.1, 0.3, 0.12), "emas": Color(0.95, 0.75, 0.1), "batu": Color(0.7, 0.7, 0.72), "minyak": Color(0.05, 0.05, 0.05), "uranium": Color(0.4, 1.0, 0.2)}
	var mesh: PrimitiveMesh
	if bahan == "kayu":
		var k := CylinderMesh.new()
		k.top_radius = 0.0
		k.bottom_radius = 1.0
		k.height = 2.6
		k.radial_segments = 7
		mesh = k
	else:
		var s := SphereMesh.new()
		s.radius = radius
		s.height = radius * 1.4
		s.radial_segments = 8
		s.rings = 4
		mesh = s
	var m := StandardMaterial3D.new()
	m.albedo_color = warna[bahan]
	var node := MeshInstance3D.new()
	node.mesh = mesh
	node.material_override = m
	node.position.y = 1.3 if bahan == "kayu" else 0.5
	add_child(node)


## Mengambil paling banyak "jumlah"; mengembalikan yang benar-benar terambil.
func ambil(jumlah: int) -> int:
	var dapat := mini(jumlah, isi)
	isi -= dapat
	if isi <= 0 and not is_queued_for_deletion():
		habis.emit(self)
		queue_free()
	return dapat
