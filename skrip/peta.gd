class_name Peta
extends NavigationRegion3D
## Tanah datar, rintangan, dan daerah yang bisa dilalui (navmesh).

const SETENGAH := 50.0  # peta 100 x 100 meter
const RADIUS_JALAN := 0.5
const TINGGI_JALUR := 0.5  # navmesh hasil panggang berada segini di atas tanah
const JARAK_POHON := 1.8

## Rintangan kotak di bidang XZ: Rect2(x, z, lebar, panjang).
var rintangan: Array[Rect2] = []


func _ready() -> void:
	_buat_tanah()
	# Tembok panjang bercelah, supaya terlihat unit mencari jalan.
	_buat_batu(Rect2(-22, -4, 18, 3))
	_buat_batu(Rect2(2, -4, 20, 3))
	_buat_batu(Rect2(-32, 14, 5, 5))
	_buat_batu(Rect2(26, -22, 8, 4))
	_buat_batu(Rect2(-12, -24, 4, 10))
	_buat_hutan(Vector2(30, 18), 7.0)
	_buat_hutan(Vector2(-34, -20), 6.0)
	_panggang_navmesh()


var _perlu_panggang := false


func tambah_rintangan(r: Rect2) -> void:
	rintangan.append(r)
	_minta_panggang()


func hapus_rintangan(r: Rect2) -> void:
	rintangan.erase(r)
	_minta_panggang()


## Panggang sekali di akhir frame walau banyak bangunan berubah.
func _minta_panggang() -> void:
	if not _perlu_panggang:
		_perlu_panggang = true
		(func() -> void:
			_perlu_panggang = false
			_panggang_navmesh()).call_deferred()


## Titik terdekat yang bisa diinjak unit.
func titik_jalan(titik: Vector3) -> Vector3:
	return NavigationServer3D.map_get_closest_point(get_navigation_map(), titik)


func siap() -> bool:
	return NavigationServer3D.map_get_iteration_id(get_navigation_map()) > 0 \
		and titik_jalan(Vector3(10, 0, 10)).distance_to(Vector3(10, 0, 10)) < 1.0


func _buat_tanah() -> void:
	var bidang := PlaneMesh.new()
	bidang.size = Vector2.ONE * SETENGAH * 2.0
	_tambah_mesh(bidang, Vector3.ZERO, Color(0.42, 0.55, 0.27))


func _buat_batu(r: Rect2) -> void:
	rintangan.append(r)
	var kotak := BoxMesh.new()
	kotak.size = Vector3(r.size.x, 2.5, r.size.y)
	var tengah := r.get_center()
	_tambah_mesh(kotak, Vector3(tengah.x, 1.25, tengah.y), Color(0.55, 0.53, 0.5))


## Pohon berjajar rapat: hutan tidak bisa ditembus, unit memutarinya.
func _buat_hutan(pusat: Vector2, radius: float) -> void:
	var acak := RandomNumberGenerator.new()
	acak.seed = hash(pusat)  # hutan selalu sama tiap dijalankan
	var n := int(radius / JARAK_POHON)
	for x in range(-n, n + 1):
		for z in range(-n, n + 1):
			var geser := Vector2(x, z) * JARAK_POHON
			if geser.length() > radius:
				continue
			var goyang := Vector2(acak.randf_range(-0.2, 0.2), acak.randf_range(-0.2, 0.2))
			_buat_pohon(pusat + geser + goyang)


func _buat_pohon(titik: Vector2) -> void:
	rintangan.append(Rect2(titik - Vector2(0.6, 0.6), Vector2(1.2, 1.2)))
	var batang := CylinderMesh.new()
	batang.top_radius = 0.25
	batang.bottom_radius = 0.3
	batang.height = 1.2
	_tambah_mesh(batang, Vector3(titik.x, 0.6, titik.y), Color(0.4, 0.27, 0.16))
	var daun := CylinderMesh.new()  # kerucut
	daun.top_radius = 0.0
	daun.bottom_radius = 1.1
	daun.height = 2.6
	daun.radial_segments = 7
	_tambah_mesh(daun, Vector3(titik.x, 2.4, titik.y), Color(0.18, 0.38, 0.2))


func _tambah_mesh(mesh: Mesh, posisi: Vector3, warna: Color) -> void:
	var bahan := StandardMaterial3D.new()
	bahan.albedo_color = warna
	bahan.roughness = 1.0
	var node := MeshInstance3D.new()
	node.mesh = mesh
	node.material_override = bahan
	node.position = posisi
	add_child(node)


func _panggang_navmesh() -> void:
	var nav := NavigationMesh.new()
	nav.cell_size = 0.25
	nav.cell_height = 0.25
	nav.agent_radius = RADIUS_JALAN
	nav.agent_height = 2.0

	var sumber := NavigationMeshSourceGeometryData3D.new()
	var s := SETENGAH
	sumber.add_faces(PackedVector3Array([
		Vector3(-s, 0, -s), Vector3(s, 0, -s), Vector3(s, 0, s),
		Vector3(-s, 0, -s), Vector3(s, 0, s), Vector3(-s, 0, s),
	]), Transform3D.IDENTITY)
	for r in rintangan:
		sumber.add_projected_obstruction(PackedVector3Array([
			Vector3(r.position.x, 0, r.position.y), Vector3(r.end.x, 0, r.position.y),
			Vector3(r.end.x, 0, r.end.y), Vector3(r.position.x, 0, r.end.y),
		]), -1.0, 4.0, false)
	NavigationServer3D.bake_from_source_geometry_data(nav, sumber)
	navigation_mesh = nav
