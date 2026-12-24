class_name Unit
extends Node3D
## Satu unit: berjalan ke tujuan sambil menghindari rintangan dan unit lain.

const KECEPATAN := 6.0
const JARAK_SAMPAI := 0.25
const BATAS_MACET := 1.0  # detik tanpa kemajuan sebelum dianggap sampai
const JARAK_KEMBALI := 0.9  # terdorong sejauh ini dari tempatnya: jalan balik
const BATAS_DIAM := 3.0  # detik nyaris tidak berpindah, di mana pun, sebelum menyerah

# Unit berprioritas lebih rendah yang mengalah: yang diam minggir untuk yang jalan.
const PRIORITAS_DIAM := 0.4
const PRIORITAS_JALAN := 0.6

var terpilih := false:
	set(nilai):
		terpilih = nilai
		if _cincin:
			_cincin.visible = nilai
var berjalan := false

var _peta: Peta
var _agen := NavigationAgent3D.new()
var _cincin := MeshInstance3D.new()
var _jarak_terbaik := INF
var _lama_macet := 0.0
var _titik_cek := Vector3.ZERO
var _lama_diam := 0.0
var _lama_hitung_ulang := 0.0
var _pos_tinggal := Vector3.INF  # tempat berhenti terakhir
var _lama_tergeser := 0.0


func pasang(peta: Peta, warna: Color) -> void:
	_peta = peta
	var badan := CapsuleMesh.new()
	badan.radius = 0.4
	badan.height = 1.6
	_tambah_mesh(badan, Vector3(0, 0.8, 0), warna)
	var muka := BoxMesh.new()  # penanda arah hadap
	muka.size = Vector3(0.25, 0.2, 0.3)
	_tambah_mesh(muka, Vector3(0, 1.2, -0.42), Color(0.95, 0.85, 0.6))

	var cincin := TorusMesh.new()
	cincin.inner_radius = 0.6
	cincin.outer_radius = 0.75
	var bahan := StandardMaterial3D.new()
	bahan.albedo_color = Color(0.3, 1.0, 0.4)
	bahan.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	_cincin.mesh = cincin
	_cincin.material_override = bahan
	_cincin.position.y = 0.05
	_cincin.visible = false
	add_child(_cincin)

	_agen.radius = 0.55
	_agen.path_height_offset = Peta.TINGGI_JALUR
	_agen.max_speed = KECEPATAN
	_agen.path_desired_distance = 0.6
	_agen.path_max_distance = 1.2  # terdorong sejauh ini: hitung ulang jalur
	_agen.avoidance_priority = PRIORITAS_DIAM
	_agen.target_desired_distance = JARAK_SAMPAI
	_agen.avoidance_enabled = true
	_agen.neighbor_distance = 6.0
	_agen.time_horizon_agents = 0.6
	add_child(_agen)
	_agen.velocity_computed.connect(_geser)


func perintah_jalan(tujuan: Vector3) -> void:
	_agen.target_position = _peta.titik_jalan(tujuan)
	_jarak_terbaik = INF
	_lama_macet = 0.0
	_titik_cek = global_position
	_lama_diam = 0.0
	_agen.avoidance_priority = PRIORITAS_JALAN
	berjalan = true


func tujuan() -> Vector3:
	return _agen.target_position


func _physics_process(delta: float) -> void:
	var laju := Vector3.ZERO
	if berjalan:
		var sisa := _datar(_agen.target_position - global_position).length()
		if sisa < _jarak_terbaik - 0.2:
			_jarak_terbaik = sisa
			_lama_macet = 0.0
		else:
			_lama_macet += delta
		if global_position.distance_to(_titik_cek) > 0.6:
			_titik_cek = global_position
			_lama_diam = 0.0
		else:
			_lama_diam += delta
		# Tersangkut sebentar: hitung ulang jalur dari tempat sekarang.
		_lama_hitung_ulang += delta
		if _lama_diam > 0.5 and _lama_hitung_ulang > 0.5:
			_lama_hitung_ulang = 0.0
			_agen.target_position = _agen.target_position
		# Berhenti bila sampai, atau terhalang teman di dekat tujuan.
		if sisa <= JARAK_SAMPAI or _lama_diam > BATAS_DIAM \
				or (_lama_macet > BATAS_MACET and sisa < 1.5):
			berjalan = false
			_agen.avoidance_priority = PRIORITAS_DIAM
			_pos_tinggal = global_position
			_lama_tergeser = 0.0
		else:
			var berikut := _agen.get_next_path_position()
			var arah := _datar(berikut - global_position)
			laju = arah.normalized() * minf(KECEPATAN, sisa / delta)
	elif _pos_tinggal != Vector3.INF:
		if global_position.distance_to(_pos_tinggal) > JARAK_KEMBALI:
			_lama_tergeser += delta
			if _lama_tergeser > 1.0:
				perintah_jalan(_pos_tinggal)
		else:
			_lama_tergeser = 0.0
	_agen.set_velocity(laju)  # unit diam pun ikut, supaya mau minggir


func _geser(laju: Vector3) -> void:
	laju = _datar(laju)
	if laju.length() < 0.05:
		return
	var baru := global_position + laju * get_physics_process_delta_time()
	var di_jalan := _peta.titik_jalan(baru)
	global_position = Vector3(di_jalan.x, 0.0, di_jalan.z)
	if berjalan:
		rotation.y = lerp_angle(rotation.y, atan2(-laju.x, -laju.z), 0.25)


func _datar(v: Vector3) -> Vector3:
	return Vector3(v.x, 0.0, v.z)


func _tambah_mesh(mesh: Mesh, posisi: Vector3, warna: Color) -> void:
	var bahan := StandardMaterial3D.new()
	bahan.albedo_color = warna
	var node := MeshInstance3D.new()
	node.mesh = mesh
	node.material_override = bahan
	node.position = posisi
	add_child(node)
