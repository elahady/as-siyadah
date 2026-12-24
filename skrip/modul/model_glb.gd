extends RefCounted
## Model unit buatan Blender (berkas .glb di aset/model/), dipakai menggantikan model buatan kode
## untuk jenis yang terdaftar di BERKAS. Sumber dan cara membuatnya: seni/blender/ dan docs/RENCANA-GRAFIS.md.
##
## Kontrak model: menghadap -Z, kaki di y=0, material bernama "WARNA_TIM" diganti warna tim,
## AnimationPlayer dengan animasi Diam, Jalan (berulang), Serang, Mati (sekali main).

const BERKAS := {"prajurit": "res://aset/model/prajurit.glb"}
const MATERIAL_TIM := "WARNA_TIM"

static var _paket := {}
static var _warna := {}  # "jenis/warna" -> StandardMaterial3D


static func ada(jenis: String) -> bool:
	return BERKAS.has(jenis) and ResourceLoader.exists(BERKAS[jenis])


## Simpul baru berisi model, sudah diwarnai. Meta "glb" = true.
static func buat(jenis: String, warna: Color) -> Node3D:
	if not _paket.has(jenis):
		_paket[jenis] = load(BERKAS[jenis])
	var akar: Node3D = (_paket[jenis] as PackedScene).instantiate()
	akar.name = "Wujud"
	akar.set_meta("glb", true)
	for c in akar.find_children("*", "MeshInstance3D", true, false):
		var m: MeshInstance3D = c
		for i in m.mesh.get_surface_count():
			var b := m.mesh.surface_get_material(i)
			if b != null and b.resource_name == MATERIAL_TIM:
				m.set_surface_override_material(i, _bahan_tim(jenis, warna, b))
	return akar


static func pemutar(akar: Node) -> AnimationPlayer:
	return akar.find_child("AnimationPlayer", true, false)


static func _bahan_tim(jenis: String, warna: Color, dasar: Material) -> Material:
	var kunci := "%s/%s" % [jenis, warna.to_html()]
	if not _warna.has(kunci):
		var d: StandardMaterial3D = (dasar as StandardMaterial3D).duplicate()
		d.albedo_color = warna
		_warna[kunci] = d
	return _warna[kunci]
