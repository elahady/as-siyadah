class_name Entitas
extends Node3D
## Dasar unit dan bangunan: milik tim, punya darah, bisa mati.

signal mati(entitas: Entitas)

var jenis := ""
var tim: Tim
var hp := 1.0
var hp_maks := 1.0
var radius := 0.5  # jari-jari badan, untuk jangkauan serang dan klik
var hidup := true
var terpilih := false:
	set(nilai):
		terpilih = nilai
		if _cincin:
			_cincin.visible = nilai

var _cincin: MeshInstance3D


func kena(luka: float) -> void:
	if not hidup:
		return
	hp -= luka
	if hp <= 0.0:
		hp = 0.0
		hidup = false
		mati.emit(self)
		queue_free()


func pulihkan(jumlah: float) -> void:
	hp = minf(hp_maks, hp + jumlah)


## Jarak di bidang tanah dari titik ke tepi badan.
func jarak_dari(titik: Vector3) -> float:
	var d := global_position - titik
	d.y = 0.0
	return maxf(0.0, d.length() - radius)


func _buat_cincin(jari: float) -> void:
	var cincin := TorusMesh.new()
	cincin.inner_radius = jari
	cincin.outer_radius = jari + 0.15
	var bahan := StandardMaterial3D.new()
	bahan.albedo_color = Color(0.3, 1.0, 0.4)
	bahan.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	_cincin = MeshInstance3D.new()
	_cincin.mesh = cincin
	_cincin.material_override = bahan
	_cincin.position.y = 0.05
	_cincin.visible = terpilih
	add_child(_cincin)


func _tambah_mesh(mesh: Mesh, posisi: Vector3, warna: Color) -> MeshInstance3D:
	var bahan := StandardMaterial3D.new()
	bahan.albedo_color = warna
	var node := MeshInstance3D.new()
	node.mesh = mesh
	node.material_override = bahan
	node.position = posisi
	add_child(node)
	return node
