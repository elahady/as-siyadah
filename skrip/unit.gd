class_name Unit
extends Entitas
## Satu unit: berjalan ke tujuan sambil menghindari rintangan dan unit lain.

const JARAK_SAMPAI := 0.25
const BATAS_MACET := 1.0  # detik tanpa kemajuan sebelum dianggap sampai
const JARAK_KEMBALI := 0.9  # terdorong sejauh ini dari tempatnya: jalan balik
const BATAS_DIAM := 3.0  # detik nyaris tidak berpindah, di mana pun, sebelum menyerah

# Unit berprioritas lebih rendah yang mengalah: yang diam minggir untuk yang jalan.
const PRIORITAS_DIAM := 0.4
const PRIORITAS_JALAN := 0.6

var laju_maks := 6.0
var berjalan := false
var tugas: Tugas = null
## Ruas tembok yang sedang dinaiki (null = di tanah). Diatur modul markas.
var di_atas: Bangunan = null

const TINGGI_TEMBOK := 2.0
const BONUS_JANGKAUAN := 4.0
const LUKA_DI_TEMBOK := 0.5  # pengali luka yang diterima

var _pijakan := Vector3.ZERO  # tempat naik; turun selalu ke sisi itu

var _peta: Peta
var _agen := NavigationAgent3D.new()
var _jarak_terbaik := INF
var _lama_macet := 0.0
var _titik_cek := Vector3.ZERO
var _lama_diam := 0.0
var _lama_hitung_ulang := 0.0
var _pos_tinggal := Vector3.INF  # tempat berhenti terakhir
var _lama_tergeser := 0.0


func pasang(peta: Peta, warna: Color, jenis_unit := "prajurit", pemilik: Tim = null) -> void:
	_peta = peta
	jenis = jenis_unit
	tim = pemilik
	var d: Dictionary = Data.UNIT[jenis]
	hp_maks = d.hp
	hp = hp_maks
	laju_maks = d.laju
	radius = 0.9 if jenis in ["tank", "meriam"] else 0.4

	if jenis in ["tank", "meriam"]:
		var lambung := BoxMesh.new()
		lambung.size = Vector3(1.2, 0.7, 1.6)
		_tambah_mesh(lambung, Vector3(0, 0.45, 0), warna)
		var laras := BoxMesh.new()
		laras.size = Vector3(0.2, 0.2, 1.4 if jenis == "tank" else 2.0)
		_tambah_mesh(laras, Vector3(0, 0.95, -0.7), Color(0.2, 0.2, 0.2))
	else:
		var badan := CapsuleMesh.new()
		badan.radius = 0.4 if jenis != "warga" else 0.33
		badan.height = 1.6 if jenis != "warga" else 1.3
		_tambah_mesh(badan, Vector3(0, badan.height * 0.5, 0), warna if jenis != "warga" else warna.lightened(0.45))
		var muka := BoxMesh.new()  # penanda arah hadap
		muka.size = Vector3(0.25, 0.2, 0.3 if jenis != "penembak" else 0.8)
		_tambah_mesh(muka, Vector3(0, badan.height * 0.75, -0.42), Color(0.95, 0.85, 0.6))
	_buat_cincin(maxf(0.6, radius))

	_agen.radius = 0.55
	_agen.path_height_offset = Peta.TINGGI_JALUR
	_agen.max_speed = laju_maks
	_agen.path_desired_distance = 0.6
	_agen.path_max_distance = 1.2  # terdorong sejauh ini: hitung ulang jalur
	_agen.avoidance_priority = PRIORITAS_DIAM
	_agen.target_desired_distance = JARAK_SAMPAI
	_agen.avoidance_enabled = true
	_agen.neighbor_distance = 6.0
	_agen.time_horizon_agents = 0.6
	add_child(_agen)
	_agen.velocity_computed.connect(_geser)


## Ganti pekerjaan; null = tidak ada.
func beri_tugas(baru: Tugas) -> void:
	tugas = baru


## Jangkauan serang saat ini, termasuk bonus di atas tembok.
func jangkauan() -> float:
	return Data.UNIT[jenis].jangkauan + (BONUS_JANGKAUAN if di_atas != null else 0.0)


func kena(luka: float) -> void:
	super.kena(luka * (LUKA_DI_TEMBOK if di_atas != null else 1.0))


func naik(tembok: Bangunan) -> void:
	berhenti()
	_pijakan = global_position
	di_atas = tembok
	_agen.avoidance_enabled = false
	_pos_tinggal = Vector3.INF
	global_position = Vector3(tembok.global_position.x, TINGGI_TEMBOK, tembok.global_position.z)


func turun() -> void:
	if di_atas == null:
		return
	di_atas = null
	var titik := _peta.titik_jalan(_pijakan)
	global_position = Vector3(titik.x, 0.0, titik.z)
	_agen.avoidance_enabled = true
	berhenti()


func berhenti() -> void:
	berjalan = false
	_agen.avoidance_priority = PRIORITAS_DIAM
	_pos_tinggal = global_position
	_lama_tergeser = 0.0


## Di atas tembok: perintah jalan biasa membuat turun dulu; tugas (mis. serang) tidak bisa menariknya turun.
func perintah_jalan(tujuan: Vector3) -> void:
	if di_atas != null:
		if tugas:
			return
		turun()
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
	if tugas and not tugas.jalankan(self, delta):
		tugas = null
	if di_atas != null:
		return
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
			berhenti()
		else:
			var berikut := _agen.get_next_path_position()
			var arah := _datar(berikut - global_position)
			laju = arah.normalized() * minf(laju_maks, sisa / delta)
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
	if di_atas != null:
		return
	if laju.length() < 0.05:
		return
	var baru := global_position + laju * get_physics_process_delta_time()
	var di_jalan := _peta.titik_jalan(baru)
	global_position = Vector3(di_jalan.x, 0.0, di_jalan.z)
	if berjalan:
		rotation.y = lerp_angle(rotation.y, atan2(-laju.x, -laju.z), 0.25)


func _datar(v: Vector3) -> Vector3:
	return Vector3(v.x, 0.0, v.z)

