extends Modul
## Tahap 9: tampilan. Mengganti bentuk sederhana dengan model low-poly buatan sendiri,
## menggerakkan unit (jalan, memukul, bekerja), menambah efek (percikan, debu, asap, runtuh,
## ledakan nuklir), memperindah tanah dan langit, dan memasang HUD (hud.gd).
## Tidak mengubah aturan main, angka, hitbox, atau navmesh: semua murni visual.
##
## Sinyal "peristiwa" dipakai modul suara; nama: pukul, tembak, meriam, kena_unit, kena_bangunan,
## mati_unit, runtuh, ledak, bangun, tebang, tambang, selesai_bangun, nuklir_luncur, nuklir_ledak.

const MU := preload("res://skrip/modul/model_unit.gd")
const MG := preload("res://skrip/modul/model_glb.gd")
const MB := preload("res://skrip/modul/model_bangunan.gd")
const MA := preload("res://skrip/modul/model_alam.gd")
const Rakit := preload("res://skrip/modul/rakit.gd")
const Hud := preload("res://skrip/modul/hud.gd")

signal peristiwa(nama: String, posisi: Vector3)

const LAMA_SERANG := 0.42
const BATAS_PARTIKEL := 48
const SELANG_SUMBER := 0.5
const BANGUNAN_BERASAP := ["bengkel", "pabrik_baja", "reaktor"]

var hud: Control

var _wujud := {}  # id instance entitas -> Wujud
var _sumber := {}  # id instance sumber -> {"simpul", "awal"}
var _fx := Node3D.new()
var _partikel: Array[CPUParticles3D] = []
var _kabut := StandardMaterial3D.new()
var _kilat := StandardMaterial3D.new()
var _kelabu := StandardMaterial3D.new()
var _kamera: KameraRts
var _guncang := 0.0
var _peluru: Array[Dictionary] = []
var _rudal := {}  # titik (String) -> Node3D
var _waktu_sumber := 0.0
var _gradien := {}
var _kurva_susut := Curve.new()
var _kurva_tumbuh := Curve.new()
var _waktu_nuklir := 0.0


class Wujud extends RefCounted:
	var e: Entitas
	var akar: Node3D
	var meshes: Array[MeshInstance3D] = []
	var manusia := false
	var badan: Node3D
	var kaki_k: Node3D
	var kaki_n: Node3D
	var leng_k: Node3D
	var leng_n: Node3D
	var karung: Node3D
	var laras: Node3D
	var roda_k: Node3D
	var roda_n: Node3D
	var gaya := "tebas"
	var sudut_k := 0.0
	var sudut_n := 0.0
	var fase := 0.0
	var gerak := 0.0
	var serang := 0.0
	var siap_lama := 0.0
	var kena_lama := -1.0
	var pos_lama := Vector3.INF
	var kerja := 0.0
	var kerja_n := 0
	var kilat := 0.0
	var asap: CPUParticles3D
	var api: CPUParticles3D
	var kebul: CPUParticles3D
	var perancah: Node3D
	var ap: AnimationPlayer  # hanya untuk model .glb
	var anim := ""
	var ulang_serang := false


func pasang(dunia_permainan: Dunia, lapisan_ui: CanvasLayer) -> void:
	super.pasang(dunia_permainan, lapisan_ui)
	_kamera = get_parent().kamera
	_fx.name = "Efek"
	dunia.add_child(_fx)
	_siapkan_partikel()
	_ganti_alam()
	_ganti_langit()
	for e in dunia.entitas():
		_hias(e)
	dunia.entitas_ditambah.connect(_hias)
	dunia.entitas_hilang.connect(_hilang)
	dunia.child_entered_tree.connect(func(n: Node) -> void: _hias_peluru.call_deferred(n))
	_hias_sumber()
	dunia.selesai.connect(func(_menang: bool) -> void:
		for r: Node in _rudal.values():
			if is_instance_valid(r):
				r.queue_free()
		_rudal.clear())
	var peradaban: Variant = get_parent().modul.get("peradaban")
	if peradaban and peradaban.has_signal("nuklir_luncur"):
		peradaban.nuklir_luncur.connect(_rudal_luncur)
		peradaban.nuklir_jatuh.connect(_rudal_jatuh)
	hud = Hud.new()
	hud.name = "Hud"
	ui.add_child(hud)
	hud.pasang(dunia, ui, _kamera, self)


## Cache model bersifat statis; dilepas saat keluar supaya tidak tersisa saat permainan ditutup.
func _exit_tree() -> void:
	MU._cache.clear()
	MB._cache.clear()
	MA._cache.clear()
	Rakit._bahan.clear()


# ---------------------------------------------------------------- alam

func _ganti_alam() -> void:
	var peta := dunia.peta
	var pohon: Array[Vector2] = []
	var batu: Array[Rect2] = []
	for c in peta.get_children():
		if not c is MeshInstance3D:
			continue
		var m: Mesh = c.mesh
		if m is BoxMesh:
			batu.append(Rect2(c.position.x - m.size.x * 0.5, c.position.z - m.size.z * 0.5, m.size.x, m.size.z))
		elif m is CylinderMesh and is_equal_approx(m.bottom_radius, 0.3):
			pohon.append(Vector2(c.position.x, c.position.z))
		c.queue_free()

	var tanah := MeshInstance3D.new()
	tanah.name = "Tanah"
	tanah.mesh = MA.tanah()
	tanah.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	peta.add_child(tanah)
	var luar := MeshInstance3D.new()
	var bidang := PlaneMesh.new()
	bidang.size = Vector2.ONE * 900.0
	luar.mesh = bidang
	luar.position.y = -0.06
	var bahan_luar := StandardMaterial3D.new()
	bahan_luar.albedo_color = Color(0.3, 0.42, 0.24)
	bahan_luar.roughness = 1.0
	luar.material_override = bahan_luar
	luar.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	peta.add_child(luar)
	for i in 26:  # pegunungan latar
		var a := TAU * i / 26.0 + sin(i * 2.3) * 0.08
		var jarak := 135.0 + (i % 4) * 22.0
		var g := MeshInstance3D.new()
		g.mesh = MA.gunung(i % 7 + 1)
		g.position = Vector3(sin(a) * jarak, -1.0, cos(a) * jarak)
		g.rotation.y = i
		g.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		peta.add_child(g)

	for i in batu.size():
		var t := MeshInstance3D.new()
		t.mesh = MA.tebing(batu[i], 100 + i)
		var pusat := batu[i].get_center()
		t.position = Vector3(pusat.x, 0, pusat.y)
		peta.add_child(t)
	_sebar_pohon(peta, pohon)
	_sebar_hiasan(peta)


func _sebar_pohon(peta: Node3D, titik: Array[Vector2]) -> void:
	var acak := RandomNumberGenerator.new()
	acak.seed = 9
	var kelompok: Array = [[], [], []]
	for p in titik:
		kelompok[acak.randi() % 3 if acak.randf() < 0.85 else 1].append(p)
	for v in 3:
		if kelompok[v].is_empty():
			continue
		var mm := MultiMesh.new()
		mm.transform_format = MultiMesh.TRANSFORM_3D
		mm.mesh = MA.pohon(v)
		mm.instance_count = kelompok[v].size()
		for i in kelompok[v].size():
			var p: Vector2 = kelompok[v][i]
			var skala := acak.randf_range(0.85, 1.3)
			var b := Basis.from_euler(Vector3(0, acak.randf() * TAU, 0)) * Basis.from_scale(Vector3(skala, skala * acak.randf_range(0.9, 1.2), skala))
			mm.set_instance_transform(i, Transform3D(b, Vector3(p.x, 0, p.y)))
		var node := MultiMeshInstance3D.new()
		node.multimesh = mm
		peta.add_child(node)


## Rumput, bunga, dan batu kecil di tempat kosong: hanya hiasan, tidak punya hitbox.
func _sebar_hiasan(peta: Peta) -> void:
	var acak := RandomNumberGenerator.new()
	acak.seed = 21
	var jenis := [[MA.rumput(), 520, false], [MA.bunga(Color(0.95, 0.9, 0.3)), 70, false], [MA.bunga(Color(0.95, 0.95, 0.95)), 70, false],
		[MA.bunga(Color(0.85, 0.35, 0.6)), 50, false], [MA.batu_kecil(), 70, true]]
	for entri: Array in jenis:
		var titik: Array[Vector3] = []
		var percobaan := 0
		while titik.size() < entri[1] and percobaan < 4000:
			percobaan += 1
			var x := acak.randf_range(-47.0, 47.0)
			var z := acak.randf_range(-47.0, 47.0)
			var p := Vector2(x, z)
			if peta.rintangan.any(func(r: Rect2) -> bool: return r.grow(0.4).has_point(p)):
				continue
			titik.append(Vector3(x, 0, z))
		var mm := MultiMesh.new()
		mm.transform_format = MultiMesh.TRANSFORM_3D
		mm.mesh = entri[0]
		mm.instance_count = titik.size()
		for i in titik.size():
			var s := acak.randf_range(0.7, 1.4)
			mm.set_instance_transform(i, Transform3D(Basis.from_euler(Vector3(0, acak.randf() * TAU, 0)) * Basis.from_scale(Vector3.ONE * s), titik[i]))
		var node := MultiMeshInstance3D.new()
		node.multimesh = mm
		node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if entri[2] else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		peta.add_child(node)


func _ganti_langit() -> void:
	for c in get_parent().get_children():
		if c is WorldEnvironment:
			var env: Environment = c.environment
			var langit := ProceduralSkyMaterial.new()
			langit.sky_top_color = Color(0.22, 0.46, 0.82)
			langit.sky_horizon_color = Color(0.72, 0.83, 0.93)
			langit.ground_horizon_color = Color(0.72, 0.83, 0.93)
			langit.ground_bottom_color = Color(0.35, 0.45, 0.3)
			langit.sun_angle_max = 25.0
			var sky := Sky.new()
			sky.sky_material = langit
			env.sky = sky
			env.background_mode = Environment.BG_SKY
			env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
			env.ambient_light_energy = 0.4
			env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
			env.tonemap_exposure = 0.8
			env.fog_enabled = false
			env.fog_light_color = Color(0.72, 0.83, 0.93)
			env.fog_density = 0.0016
			env.glow_enabled = true
			env.glow_intensity = 0.35
			env.glow_bloom = 0.04
			env.glow_hdr_threshold = 1.5
		elif c is DirectionalLight3D:
			c.light_color = Color(1.0, 0.95, 0.85)
			c.light_energy = 1.2
			c.shadow_opacity = 0.75


# ---------------------------------------------------------------- unit dan bangunan

func _hias(e: Entitas) -> void:
	if _wujud.has(e.get_instance_id()):
		return
	if e is Unit:
		_hias_unit(e)
	elif e is Bangunan:
		_hias_bangunan(e)


func _hias_unit(u: Unit) -> void:
	for c in u.get_children():
		if c is MeshInstance3D and c != u._cincin:
			u.remove_child(c)
			c.queue_free()
	var w := Wujud.new()
	w.e = u
	if MG.ada(u.jenis):
		w.akar = MG.buat(u.jenis, u.tim.warna)
		u.add_child(w.akar)
		w.ap = MG.pemutar(w.akar)
		w.ap.play("Diam")
		w.ap.seek(randf() * w.ap.current_animation_length)
		w.anim = "Diam"
		_kumpulkan_mesh(w)
		w.fase = randf() * TAU
		_wujud[u.get_instance_id()] = w
		if is_instance_valid(u.tim) and u.tim == dunia.pemain() and Time.get_ticks_msec() > 4000 and not dunia.berakhir:
			peristiwa.emit("latih", u.global_position)
		return
	w.akar = MU.buat(u.jenis, u.tim.warna)
	u.add_child(w.akar)
	w.manusia = w.akar.get_meta("tipe") == "manusia"
	w.gaya = w.akar.get_meta("gaya")
	w.sudut_k = w.akar.get_meta("sudut_k")
	w.sudut_n = w.akar.get_meta("sudut_n")
	w.badan = w.akar.get_node_or_null("Badan")
	w.kaki_k = w.akar.get_node_or_null("KakiK")
	w.kaki_n = w.akar.get_node_or_null("KakiN")
	w.leng_k = w.akar.get_node_or_null("LenganK")
	w.leng_n = w.akar.get_node_or_null("LenganN")
	w.karung = w.akar.get_node_or_null("Karung")
	w.laras = w.akar.get_node_or_null("Laras")
	w.roda_k = w.akar.get_node_or_null("RodaK")
	w.roda_n = w.akar.get_node_or_null("RodaN")
	_kumpulkan_mesh(w)
	if w.karung:
		w.karung.visible = false
	w.fase = randf() * TAU
	_wujud[u.get_instance_id()] = w
	if is_instance_valid(u.tim) and u.tim == dunia.pemain() and Time.get_ticks_msec() > 4000 and not dunia.berakhir:
		if not u.jenis in ["roziq", "gajah_mada"]:
			peristiwa.emit("latih", u.global_position)


func _kumpulkan_mesh(w: Wujud) -> void:
	for c in w.akar.find_children("*", "MeshInstance3D", true, false):
		w.meshes.append(c)


func _hias_bangunan(b: Bangunan) -> void:
	for c in b._badan.get_children():
		if c is MeshInstance3D:
			b._badan.remove_child(c)
			c.queue_free()
	var w := Wujud.new()
	w.e = b
	w.akar = MB.node(b.jenis, b.tim.warna)
	b._badan.add_child(w.akar)
	_kumpulkan_mesh(w)
	_wujud[b.get_instance_id()] = w
	if not b.selesai():
		var p := MeshInstance3D.new()
		p.name = "Perancah"
		p.mesh = MB.perancah(b.ukuran)
		b.add_child(p)
		w.perancah = p
		b.rampung.connect(_bangunan_rampung)
	else:
		_pasang_kebul(b, w)


func _bangunan_rampung(b: Bangunan) -> void:
	var w: Wujud = _wujud.get(b.get_instance_id())
	if w == null:
		return
	if is_instance_valid(w.perancah):
		w.perancah.queue_free()
		w.perancah = null
	_letus(b.global_position + Vector3(0, 0.5, 0), "debu", 14, b.ukuran * 0.4)
	peristiwa.emit("selesai_bangun", b.global_position)
	_pasang_kebul(b, w)


## Asap cerobong untuk bangunan industri yang sudah jadi.
func _pasang_kebul(b: Bangunan, w: Wujud) -> void:
	if not b.jenis in BANGUNAN_BERASAP or w.kebul != null:
		return
	var p := _buat_pemancar("asap", 7, 3.0)
	p.one_shot = false
	p.explosiveness = 0.0
	p.initial_velocity_min = 0.8
	p.initial_velocity_max = 1.4
	p.gravity = Vector3(0.3, 0.8, 0)
	p.direction = Vector3.UP
	p.spread = 12.0
	p.scale_amount_min = 0.9
	p.scale_amount_max = 1.6
	match b.jenis:
		"bengkel":
			p.position = Vector3(1.7, 4.95, -1.6)
		"pabrik_baja":
			p.position = Vector3(0, 5.9, -2.1)
		_:
			p.position = Vector3(-1.7, 6.5, -1.3)
			p.scale_amount_min = 1.6
			p.scale_amount_max = 2.6
			p.color_ramp = _gradien["uap"]
	b.add_child(p)
	p.emitting = true
	w.kebul = p


func _hias_sumber() -> void:
	for s in dunia.sumber:
		if _sumber.has(s.get_instance_id()):
			continue
		for c in s.get_children():
			if c is MeshInstance3D:
				c.queue_free()
		var m := MeshInstance3D.new()
		m.mesh = MA.sumber(s.bahan)
		m.rotation.y = fmod(s.position.x * 7.3 + s.position.z * 3.1, TAU)
		s.add_child(m)
		_sumber[s.get_instance_id()] = {"simpul": m, "awal": maxf(1.0, float(s.isi))}


func _sesuaikan_sumber() -> void:
	_hias_sumber()
	for id: int in _sumber.keys():
		var d: Dictionary = _sumber[id]
		var s: Variant = instance_from_id(id)
		if s == null or not is_instance_valid(s) or not is_instance_valid(d.simpul):
			_sumber.erase(id)
			continue
		var sisa := clampf(float(s.isi) / d.awal, 0.0, 1.0)
		var k := lerpf(0.55, 1.0, sisa)
		d.simpul.scale = Vector3(k, k, k)


# ---------------------------------------------------------------- animasi (tiap tik fisika)

func _physics_process(delta: float) -> void:
	if dunia == null:
		return
	for id: int in _wujud.keys():
		var w: Wujud = _wujud[id]
		if not is_instance_valid(w.e):
			_wujud.erase(id)
			continue
		if w.e is Unit:
			_animasi_unit(w, delta)
		else:
			_animasi_bangunan(w, delta)
	var i := _peluru.size() - 1
	while i >= 0:
		var d: Dictionary = _peluru[i]
		if not is_instance_valid(d.simpul):
			_peluru.remove_at(i)
		else:
			var arah: Vector3 = d.simpul.position - d.lama
			d.lama = d.simpul.position
			if arah.length() > 0.001 and is_instance_valid(d.jejak):
				d.jejak.global_transform.basis = Basis.looking_at(arah.normalized(), Vector3.UP)
		i -= 1


func _process(delta: float) -> void:
	if dunia == null:
		return
	_waktu_sumber -= delta
	if _waktu_sumber <= 0.0:
		_waktu_sumber = SELANG_SUMBER
		_sesuaikan_sumber()
	if _guncang > 0.0:
		_guncang = maxf(0.0, _guncang - delta)
		var k := _guncang * 0.5
		_kamera.kamera.h_offset = randf_range(-k, k)
		_kamera.kamera.v_offset = randf_range(-k, k)
	elif _kamera.kamera.h_offset != 0.0:
		_kamera.kamera.h_offset = 0.0
		_kamera.kamera.v_offset = 0.0


func _animasi_unit(w: Wujud, delta: float) -> void:
	var u := w.e as Unit
	var pos := u.global_position
	var laju := 0.0
	if w.pos_lama != Vector3.INF:
		laju = Vector2(pos.x - w.pos_lama.x, pos.z - w.pos_lama.z).length() / delta
	w.pos_lama = pos
	var jalan := laju > 0.7
	w.gerak = move_toward(w.gerak, 1.0 if jalan else 0.0, delta * 8.0)
	if jalan:
		w.fase += minf(laju, 8.0) * delta * 2.1

	# Tanda serangan dan luka dari modul tempur (meta), tanpa mengubah modulnya.
	var siap: float = u.get_meta("siap_pada", 0.0)
	if siap != w.siap_lama:
		w.siap_lama = siap
		if siap > 0.0:
			_mulai_serang(w)
	_cek_kena(w)
	if w.kilat > 0.0:
		w.kilat -= delta
		if w.kilat <= 0.0:
			for m in w.meshes:
				m.material_overlay = null
	w.serang = maxf(0.0, w.serang - delta)

	var kerja := false
	if w.manusia and u.jenis == "warga" and not jalan and not u.berjalan and u.tugas != null:
		kerja = u.tugas is TugasKumpul or _tugas_bangun(u.tugas)
	if w.karung:
		var muatan := 0
		if u.tugas is TugasKumpul:
			muatan = (u.tugas as TugasKumpul).muatan
		w.karung.visible = muatan > 0

	if w.ap != null:
		_animasi_glb(w, jalan, laju)
	if w.manusia:
		var s := sin(w.fase)
		var ayun := w.gerak * 0.8
		w.kaki_k.rotation.x = s * ayun
		w.kaki_n.rotation.x = -s * ayun
		var ayun_tangan := w.gerak * (0.12 if w.gaya == "tembak" else 0.5)
		var k := w.sudut_k - s * ayun_tangan * (0.4 if w.gaya != "kerja" else 1.0)
		w.leng_n.rotation.x = w.sudut_n + s * ayun_tangan
		if w.serang > 0.0:
			var t := 1.0 - w.serang / LAMA_SERANG
			if w.gaya == "tembak":
				k += sin(t * PI) * 0.3
				w.leng_n.rotation.x += sin(t * PI) * 0.2
			else:
				if t < 0.4:
					k = lerpf(k, k + 0.9, t / 0.4)
				elif t < 0.65:
					k = lerpf(k + 0.9, k - 1.4, (t - 0.4) / 0.25)
				else:
					k = lerpf(k - 1.4, k, (t - 0.65) / 0.35)
		elif kerja:
			w.kerja += delta * 4.6
			k = 1.25 + cos(w.kerja) * 1.0
			var n := int((w.kerja + PI) / TAU)
			if n != w.kerja_n:
				w.kerja_n = n
				_bunyi_kerja(u)
		w.leng_k.rotation.x = k
		w.badan.position.y = absf(s) * 0.035 * w.gerak
	else:
		if w.badan:
			w.badan.position.y = sin(w.fase * 3.0) * 0.015 * w.gerak
		if w.laras:
			w.laras.position.z = (-0.3 if u.jenis == "tank" else 0.2) + sin((1.0 - w.serang / LAMA_SERANG) * PI) * 0.3 * (1.0 if w.serang > 0.0 else 0.0)
		if w.roda_k and jalan:
			var putar := laju * delta / 0.55
			w.roda_k.rotation.x -= putar
			w.roda_n.rotation.x -= putar


## Model .glb: pilih klip menurut keadaan (serang, jalan, diam); laju jalan mengikuti laju unit.
func _animasi_glb(w: Wujud, jalan: bool, laju: float) -> void:
	var mau := "Diam"
	if w.serang > 0.0:
		mau = "Serang"
	elif jalan:
		mau = "Jalan"
	if mau != w.anim or (mau == "Serang" and w.ulang_serang):
		w.anim = mau
		w.ulang_serang = false
		w.ap.play(mau, 0.12)
		if mau == "Serang":
			w.ap.speed_scale = w.ap.get_animation("Serang").length / LAMA_SERANG
		elif mau != "Jalan":
			w.ap.speed_scale = 1.0
	if mau == "Jalan":
		w.ap.speed_scale = clampf(laju / 3.2, 0.6, 2.4)


func _tugas_bangun(t: Tugas) -> bool:
	var skrip: Script = t.get_script()
	return skrip != null and skrip.resource_path.ends_with("tugas_bangun.gd")


func _bunyi_kerja(u: Unit) -> void:
	var tujuan := "bangun"
	if u.tugas is TugasKumpul:
		tujuan = {"kayu": "tebang", "emas": "tambang", "batu": "tambang", "uranium": "tambang", "minyak": "tambang"}.get((u.tugas as TugasKumpul).bahan, "petik")
	peristiwa.emit(tujuan, u.global_position)
	var depan := -u.global_transform.basis.z
	_letus(u.global_position + depan * 0.9 + Vector3(0, 0.3, 0), "serpih", 3, 0.5)


func _mulai_serang(w: Wujud) -> void:
	var u := w.e as Unit
	w.serang = LAMA_SERANG
	w.ulang_serang = true
	var d: Dictionary = Data.UNIT[u.jenis]
	var depan := -u.global_transform.basis.z
	if d.jangkauan <= 3.0:
		peristiwa.emit("pukul", u.global_position)
		return
	var moncong := u.global_position + depan * (1.6 if u.jenis in ["tank", "meriam"] else 1.0) + Vector3(0, 1.0 if u.jenis != "tank" else 1.1, 0)
	if u.jenis in ["tank", "meriam"]:
		_letus(moncong, "kilat", 10, 1.8)
		_letus(moncong, "asap", 5, 0.8)
		peristiwa.emit("meriam", u.global_position)
	else:
		_letus(moncong, "kilat", 4, 0.7)
		peristiwa.emit("tembak", u.global_position)


func _cek_kena(w: Wujud) -> void:
	var kena: float = w.e.get_meta("kena_pada", -1.0)
	if kena == w.kena_lama:
		return
	w.kena_lama = kena
	if kena < 0.0:
		return
	var pos := w.e.global_position
	if w.e is Unit:
		_letus(pos + Vector3(0, 1.0, 0), "darah", 6, 0.8)
		w.kilat = 0.09
		for m in w.meshes:
			m.material_overlay = _kilat
		peristiwa.emit("kena_unit", pos)
	else:
		var b := w.e as Bangunan
		_letus(pos + Vector3(randf_range(-1, 1), 1.0 + randf() * 1.5, randf_range(-1, 1)) * b.ukuran * 0.3, "debu", 3, b.ukuran * 0.25)
		_letus(pos + Vector3(0, 1.5, 0), "serpih", 3, 0.7)
		peristiwa.emit("kena_bangunan", pos)


func _animasi_bangunan(w: Wujud, _delta: float) -> void:
	var b := w.e as Bangunan
	var siap: float = b.get_meta("siap_pada", 0.0)
	if siap != w.siap_lama:
		w.siap_lama = siap
		if siap > 0.0:
			_letus(b.global_position + Vector3(0, 5.2, 0), "kilat", 3, 0.7)
			peristiwa.emit("tembak", b.global_position)
	_cek_kena(w)
	if b.selesai() and is_instance_valid(w.perancah):
		w.perancah.queue_free()
		w.perancah = null
	# Rusak parah: berasap, lalu berapi.
	var porsi := b.hp / maxf(1.0, b.hp_maks)
	if porsi < 0.5 and w.asap == null:
		w.asap = _buat_pemancar("asap", 6, 2.4)
		w.asap.one_shot = false
		w.asap.explosiveness = 0.0
		w.asap.initial_velocity_min = 0.6
		w.asap.initial_velocity_max = 1.2
		w.asap.gravity = Vector3(0.2, 0.9, 0)
		w.asap.direction = Vector3.UP
		w.asap.spread = 15.0
		w.asap.scale_amount_min = 0.8
		w.asap.scale_amount_max = 1.5
		w.asap.position = Vector3(b.ukuran * 0.15, 2.2, 0)
		b.add_child(w.asap)
		w.asap.emitting = true
	if porsi < 0.25 and w.api == null:
		w.api = _buat_pemancar("api", 8, 0.9)
		w.api.one_shot = false
		w.api.explosiveness = 0.0
		w.api.initial_velocity_min = 0.6
		w.api.initial_velocity_max = 1.4
		w.api.gravity = Vector3(0, 2.0, 0)
		w.api.direction = Vector3.UP
		w.api.spread = 20.0
		w.api.scale_amount_min = 0.8
		w.api.scale_amount_max = 1.4
		w.api.position = Vector3(-b.ukuran * 0.2, 1.6, b.ukuran * 0.15)
		b.add_child(w.api)
		w.api.emitting = true
	if porsi >= 0.5 and w.asap != null:  # diperbaiki
		w.asap.queue_free()
		w.asap = null
		if w.api:
			w.api.queue_free()
			w.api = null


# ---------------------------------------------------------------- mati dan runtuh

func _hilang(e: Entitas) -> void:
	var w: Wujud = _wujud.get(e.get_instance_id())
	_wujud.erase(e.get_instance_id())
	if w == null:
		return
	if e is Unit:
		_mayat(e, w)
	else:
		_runtuh(e, w)


func _mayat(u: Unit, w: Wujud) -> void:
	var pos := u.global_position
	if w.ap != null:
		var m := MG.buat(u.jenis, u.tim.warna)
		_fx.add_child(m)
		m.global_position = pos
		m.rotation.y = u.rotation.y
		peristiwa.emit("mati_unit", pos)
		_letus(pos + Vector3(0, 0.9, 0), "darah", 10, 1.0)
		var pemutar := MG.pemutar(m)
		pemutar.play("Mati")
		var t := m.create_tween()
		t.tween_interval(4.5)
		t.tween_property(m, "position:y", -0.8, 1.2)
		t.tween_callback(m.queue_free)
		return
	var mayat := MU.buat(u.jenis, u.tim.warna)
	_fx.add_child(mayat)
	mayat.global_position = pos
	mayat.rotation.y = u.rotation.y
	if w.manusia:
		peristiwa.emit("mati_unit", pos)
		_letus(pos + Vector3(0, 0.9, 0), "darah", 10, 1.0)
		var sisi := 1.0 if randf() < 0.5 else -1.0
		var gerak := mayat.create_tween()
		gerak.set_parallel(true)
		gerak.tween_property(mayat, "rotation:x", mayat.rotation.x + PI * 0.5 * 0.97, 0.35).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
		gerak.tween_property(mayat, "rotation:z", mayat.rotation.z + sisi * 0.25, 0.35)
		gerak.tween_property(mayat, "position:y", 0.12, 0.35)
		gerak.chain().tween_interval(3.5)
		gerak.chain().tween_property(mayat, "position:y", -0.8, 1.2)
		gerak.chain().tween_callback(mayat.queue_free)
	else:
		peristiwa.emit("ledak", pos)
		_letus(pos + Vector3(0, 0.6, 0), "api", 20, 2.2)
		_letus(pos + Vector3(0, 0.8, 0), "asap", 14, 2.2)
		_letus(pos + Vector3(0, 0.6, 0), "serpih", 14, 1.6)
		for m in mayat.find_children("*", "MeshInstance3D", true, false):
			(m as MeshInstance3D).material_overlay = _kelabu
		var gerak := mayat.create_tween()
		gerak.tween_property(mayat, "position:y", mayat.position.y + 0.25, 0.25).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
		gerak.tween_property(mayat, "position:y", mayat.position.y, 0.25)
		gerak.tween_interval(6.0)
		gerak.tween_property(mayat, "position:y", -1.2, 1.5)
		gerak.tween_callback(mayat.queue_free)
		var asap := _buat_pemancar("asap", 5, 2.0)
		asap.one_shot = false
		asap.explosiveness = 0.0
		asap.direction = Vector3.UP
		asap.spread = 15.0
		asap.initial_velocity_min = 0.6
		asap.initial_velocity_max = 1.1
		asap.gravity = Vector3(0.2, 0.8, 0)
		asap.position = Vector3(0, 1.0, 0)
		mayat.add_child(asap)
		asap.emitting = true


func _runtuh(b: Bangunan, w: Wujud) -> void:
	var pos := b.global_position
	var puing := Node3D.new()
	_fx.add_child(puing)
	puing.global_position = pos
	var model := MB.node(b.jenis, b.tim.warna)
	puing.add_child(model)
	for m in model.find_children("*", "MeshInstance3D", true, false):
		(m as MeshInstance3D).material_overlay = null
	peristiwa.emit("runtuh", pos)
	var luas := b.ukuran
	_letus(pos + Vector3(0, 1.0, 0), "debu", 26, luas * 0.5)
	_letus(pos + Vector3(0, 2.0, 0), "debu", 16, luas * 0.4)
	_letus(pos + Vector3(0, 1.0, 0), "serpih", 24, luas * 0.5)
	_letus(pos + Vector3(0, 1.0, 0), "asap", 10, luas * 0.5)
	_guncang = maxf(_guncang, 0.25 + minf(0.4, luas * 0.05))
	# Reruntuhan: tumpukan balok tersisa setelah bangunan ambruk.
	var sisa := Rakit.new(int(pos.x * 13.0 + pos.z))
	var acak := RandomNumberGenerator.new()
	acak.seed = int(pos.x * 31.0 + pos.z * 17.0)
	for i in int(luas * 2.5):
		var p := Vector3(acak.randf_range(-0.45, 0.45), 0, acak.randf_range(-0.45, 0.45)) * luas
		sisa.kotak(p, Vector3(acak.randf_range(0.3, 0.9), acak.randf_range(0.15, 0.5), acak.randf_range(0.3, 0.9)),
			Color(0.45, 0.4, 0.35).lerp(b.tim.warna, acak.randf() * 0.3), Vector3(acak.randf() * 0.3, acak.randf() * TAU, acak.randf() * 0.3))
	var tumpukan := MeshInstance3D.new()
	tumpukan.mesh = sisa.ke_mesh()
	tumpukan.scale = Vector3(1, 0.01, 1)
	puing.add_child(tumpukan)
	var gerak := puing.create_tween()
	gerak.set_parallel(true)
	gerak.tween_property(model, "scale:y", 0.08, 1.1).set_trans(Tween.TRANS_BOUNCE).set_ease(Tween.EASE_OUT)
	gerak.tween_property(model, "rotation:z", acak.randf_range(-0.08, 0.08), 1.1)
	gerak.tween_property(model, "position:y", -0.2, 1.1)
	gerak.tween_property(tumpukan, "scale:y", 1.0, 0.9)
	gerak.chain().tween_interval(9.0)
	gerak.chain().tween_property(puing, "position:y", pos.y - 1.0, 2.0)
	gerak.chain().tween_callback(puing.queue_free)


# ---------------------------------------------------------------- peluru

func _hias_peluru(n: Node) -> void:
	if not is_instance_valid(n) or not ("luka" in n and "penyerang" in n):
		return
	var luka: float = n.get("luka")
	for c in n.get_children():
		if c is MeshInstance3D:
			c.queue_free()
	var berat := luka > 24.0
	var jejak := MeshInstance3D.new()
	var r := Rakit.new(5)
	r.mode = Rakit.CAHAYA
	if berat:
		r.bola(Vector3.ZERO, 0.28, Color(1.0, 0.65, 0.2), 6, 3)
		r.silinder_antara(Vector3(0, 0, 0.1), Vector3(0, 0, 1.6), 0.2, 0.0, 5, Color(1.0, 0.45, 0.1))
	else:
		r.silinder_antara(Vector3(0, 0, 0.0), Vector3(0, 0, 0.9), 0.06, 0.0, 4, Color(1.0, 0.85, 0.35))
		r.bola(Vector3.ZERO, 0.09, Color(1.0, 0.97, 0.8), 4, 3)
	jejak.mesh = r.ke_mesh()
	jejak.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	n.add_child(jejak)
	if berat:
		var asap := _buat_pemancar("asap", 14, 0.9)
		asap.one_shot = false
		asap.explosiveness = 0.0
		asap.local_coords = false
		asap.initial_velocity_min = 0.0
		asap.initial_velocity_max = 0.3
		asap.gravity = Vector3(0, 0.3, 0)
		asap.scale_amount_min = 0.5
		asap.scale_amount_max = 0.9
		n.add_child(asap)
		asap.emitting = true
	_peluru.append({"simpul": n, "jejak": jejak, "lama": n.position})


# ---------------------------------------------------------------- nuklir

func _rudal_luncur(titik: Vector3, detik: float) -> void:
	peristiwa.emit("nuklir_luncur", titik)
	var r := Rakit.new(8)
	r.silinder(Vector3.ZERO, 0.55, 0.55, 5.0, 8, Color(0.92, 0.92, 0.9))
	r.silinder(Vector3(0, 5.0, 0), 0.55, 0.0, 1.8, 8, Color(0.85, 0.15, 0.1))
	r.silinder(Vector3(0, 2.0, 0), 0.58, 0.58, 0.5, 8, Color(0.15, 0.15, 0.17))
	for i in 4:
		var a := TAU * i / 4.0
		r.kotak(Vector3(sin(a) * 0.6, 0, cos(a) * 0.6), Vector3(0.1, 1.4, 0.7), Color(0.3, 0.3, 0.33), Vector3(0, a, 0))
	r.mode = Rakit.CAHAYA
	r.silinder(Vector3(0, -1.6, 0), 0.0, 0.4, 1.6, 7, Color(1.0, 0.65, 0.15))
	var rudal := MeshInstance3D.new()
	rudal.mesh = r.ke_mesh()
	rudal.rotation.x = PI  # menukik: ujung merah ke bawah
	rudal.position = titik + Vector3(0, 170.0, 0)
	rudal.scale = Vector3.ONE * 1.6
	rudal.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var jejak := _buat_pemancar("api", 40, 2.2)
	jejak.one_shot = false
	jejak.explosiveness = 0.0
	jejak.local_coords = false
	jejak.initial_velocity_min = 0.0
	jejak.initial_velocity_max = 1.0
	jejak.gravity = Vector3.ZERO
	jejak.scale_amount_min = 2.0
	jejak.scale_amount_max = 3.5
	jejak.color_ramp = _gradien["asap"]
	jejak.position = Vector3(0, 2.0, 0)
	rudal.add_child(jejak)
	_fx.add_child(rudal)
	jejak.emitting = true
	_rudal[str(titik)] = rudal
	var gerak := rudal.create_tween()
	gerak.tween_property(rudal, "position:y", 2.0, detik).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)


func _rudal_jatuh(titik: Vector3) -> void:
	var rudal: Node3D = _rudal.get(str(titik))
	_rudal.erase(str(titik))
	if is_instance_valid(rudal):
		rudal.queue_free()
	var radius: float = Data.NUKLIR.radius
	peristiwa.emit("nuklir_ledak", titik)
	_guncang = 1.6
	hud.kilat_putih(1.0)
	# Bola api.
	var api := _mesh_efek(_bola_api(), titik + Vector3(0, 1.0, 0))
	api.scale = Vector3.ONE * 0.5
	var g := api.create_tween()
	g.set_parallel(true)
	g.tween_property(api, "scale", Vector3.ONE * radius * 0.9, 0.7).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	g.tween_property(api.material_override, "albedo_color:a", 0.0, 1.6).set_delay(0.4)
	g.chain().tween_callback(api.queue_free)
	# Gelombang kejut.
	var cincin := _mesh_efek(_cincin_kejut(), titik + Vector3(0, 0.4, 0))
	cincin.scale = Vector3.ONE * 0.5
	var k := cincin.create_tween()
	k.set_parallel(true)
	k.tween_property(cincin, "scale", Vector3.ONE * radius * 1.5, 1.4).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
	k.tween_property(cincin.material_override, "albedo_color:a", 0.0, 1.4)
	k.chain().tween_callback(cincin.queue_free)
	# Awan jamur.
	var jamur := _mesh_efek(_awan_jamur(), titik)
	jamur.scale = Vector3.ONE * 0.15
	var j := jamur.create_tween()
	j.tween_property(jamur, "scale", Vector3.ONE * radius / 14.0, 4.5).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	j.tween_interval(3.0)
	j.tween_property(jamur.material_override, "albedo_color:a", 0.0, 5.0)
	j.tween_callback(jamur.queue_free)
	# Bekas ledakan.
	var bekas := MeshInstance3D.new()
	var cakram := CylinderMesh.new()
	cakram.top_radius = radius * 0.75
	cakram.bottom_radius = radius * 0.75
	cakram.height = 0.02
	cakram.radial_segments = 14
	bekas.mesh = cakram
	var bahan := StandardMaterial3D.new()
	bahan.albedo_color = Color(0.08, 0.06, 0.05, 0.6)
	bahan.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	bekas.material_override = bahan
	bekas.position = titik + Vector3(0, 0.04, 0)
	bekas.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_fx.add_child(bekas)
	var h := bekas.create_tween()
	h.tween_interval(40.0)
	h.tween_property(bahan, "albedo_color:a", 0.0, 20.0)
	h.tween_callback(bekas.queue_free)
	for i in 3:
		_letus(titik + Vector3(0, 1.0 + i * 2.0, 0), "api", 30, radius * 0.25)
		_letus(titik + Vector3(0, 2.0 + i * 3.0, 0), "asap", 24, radius * 0.3)
	_letus(titik + Vector3(0, 1.0, 0), "debu", 40, radius * 0.4)
	_letus(titik + Vector3(0, 1.0, 0), "serpih", 40, radius * 0.5)


func _mesh_efek(mesh: Mesh, titik: Vector3) -> MeshInstance3D:
	var m := MeshInstance3D.new()
	m.mesh = mesh
	var bahan := StandardMaterial3D.new()
	bahan.vertex_color_use_as_albedo = true
	bahan.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	bahan.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	bahan.cull_mode = BaseMaterial3D.CULL_DISABLED
	m.material_override = bahan
	m.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	m.position = titik
	_fx.add_child(m)
	return m


func _bola_api() -> ArrayMesh:
	var r := Rakit.new(81)
	r.bola(Vector3.ZERO, 1.0, Color(1.0, 0.75, 0.25), 10, 6)
	return r.ke_mesh()


func _cincin_kejut() -> ArrayMesh:
	var r := Rakit.new(82)
	r.silinder(Vector3.ZERO, 1.0, 1.0, 0.5, 18, Color(1.0, 0.95, 0.85, 0.9), Vector3.ZERO, false)
	return r.ke_mesh()


func _awan_jamur() -> ArrayMesh:
	var r := Rakit.new(83)
	r.silinder(Vector3.ZERO, 3.2, 1.6, 9.0, 9, Color(0.95, 0.5, 0.15))
	r.silinder(Vector3(0, 9.0, 0), 1.6, 1.4, 4.0, 9, Color(0.5, 0.3, 0.2))
	r.bola(Vector3(0, 14.5, 0), 6.0, Color(0.9, 0.42, 0.12), 10, 5, Vector3(1.3, 0.7, 1.3))
	r.bola(Vector3(0, 16.3, 0), 4.2, Color(0.35, 0.22, 0.18), 9, 4, Vector3(1.2, 0.6, 1.2))
	return r.ke_mesh()


# ---------------------------------------------------------------- partikel

func _siapkan_partikel() -> void:
	_kurva_susut.add_point(Vector2(0, 1))
	_kurva_susut.add_point(Vector2(1, 0.1))
	_kurva_tumbuh.add_point(Vector2(0, 0.4))
	_kurva_tumbuh.add_point(Vector2(1, 1.5))
	var teks := GradientTexture2D.new()
	var lembut := Gradient.new()
	lembut.set_color(0, Color.WHITE)
	lembut.set_color(1, Color(1, 1, 1, 0))
	teks.gradient = lembut
	teks.fill = GradientTexture2D.FILL_RADIAL
	teks.fill_from = Vector2(0.5, 0.5)
	teks.fill_to = Vector2(1.0, 0.5)
	teks.width = 64
	teks.height = 64
	_kabut.albedo_texture = teks
	_kabut.vertex_color_use_as_albedo = true
	_kabut.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	_kabut.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	_kabut.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
	_kabut.billboard_keep_scale = true
	_kilat.albedo_color = Color(1, 1, 1, 0.55)
	_kilat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	_kilat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	_kelabu.albedo_color = Color(0.05, 0.05, 0.05, 0.78)
	_kelabu.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	_gradien = {
		"darah": _buat_gradien([[0.0, Color(0.8, 0.05, 0.05, 1)], [1.0, Color(0.4, 0.0, 0.0, 0)]]),
		"debu": _buat_gradien([[0.0, Color(0.72, 0.64, 0.5, 0.75)], [1.0, Color(0.72, 0.64, 0.5, 0)]]),
		"asap": _buat_gradien([[0.0, Color(0.22, 0.22, 0.24, 0.7)], [0.6, Color(0.35, 0.35, 0.37, 0.45)], [1.0, Color(0.5, 0.5, 0.52, 0)]]),
		"uap": _buat_gradien([[0.0, Color(0.95, 0.95, 0.95, 0.55)], [1.0, Color(1, 1, 1, 0)]]),
		"api": _buat_gradien([[0.0, Color(1.0, 0.9, 0.4, 1)], [0.4, Color(1.0, 0.45, 0.1, 0.9)], [1.0, Color(0.3, 0.1, 0.05, 0)]]),
		"serpih": _buat_gradien([[0.0, Color(0.35, 0.3, 0.25, 1)], [1.0, Color(0.3, 0.25, 0.2, 0)]]),
		"kilat": _buat_gradien([[0.0, Color(1.0, 0.95, 0.6, 1)], [1.0, Color(1.0, 0.5, 0.1, 0)]]),
	}


func _buat_gradien(titik: Array) -> Gradient:
	var g := Gradient.new()
	g.offsets = PackedFloat32Array([titik[0][0]])
	g.colors = PackedColorArray([titik[0][1]])
	for i in range(1, titik.size()):
		g.add_point(titik[i][0], titik[i][1])
	return g


func _buat_pemancar(jenis: String, jumlah: int, umur: float) -> CPUParticles3D:
	var p := CPUParticles3D.new()
	var kuad := QuadMesh.new()
	kuad.size = Vector2.ONE
	kuad.material = _kabut
	p.mesh = kuad
	p.amount = jumlah
	p.lifetime = umur
	p.color_ramp = _gradien[jenis]
	p.scale_amount_curve = _kurva_tumbuh if jenis in ["asap", "uap", "debu"] else _kurva_susut
	p.emitting = false
	p.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	return p


## Letusan sekali pakai dari kumpulan pemancar yang dipakai ulang.
func _letus(titik: Vector3, jenis: String, jumlah: int, skala := 1.0) -> void:
	var p: CPUParticles3D = null
	for kandidat in _partikel:
		if not kandidat.emitting:
			p = kandidat
			break
	if p == null:
		if _partikel.size() >= BATAS_PARTIKEL:
			return
		p = _buat_pemancar("debu", 8, 1.0)
		p.one_shot = true
		p.emission_shape = CPUParticles3D.EMISSION_SHAPE_SPHERE
		_fx.add_child(p)
		_partikel.append(p)
	p.emitting = false
	p.global_position = titik
	p.amount = jumlah
	p.one_shot = true
	p.explosiveness = 0.9
	p.color_ramp = _gradien[jenis]
	p.direction = Vector3.UP
	p.spread = 70.0
	p.emission_sphere_radius = 0.2 * skala
	match jenis:
		"darah":
			p.lifetime = 0.6
			p.initial_velocity_min = 2.0
			p.initial_velocity_max = 4.0
			p.gravity = Vector3(0, -9, 0)
			p.scale_amount_min = 0.12
			p.scale_amount_max = 0.22
			p.scale_amount_curve = _kurva_susut
		"debu":
			p.lifetime = 1.8
			p.initial_velocity_min = 0.6 * skala
			p.initial_velocity_max = 2.2 * skala
			p.gravity = Vector3(0, 0.3, 0)
			p.scale_amount_min = 0.8 * skala
			p.scale_amount_max = 1.8 * skala
			p.scale_amount_curve = _kurva_tumbuh
			p.spread = 100.0
		"asap":
			p.lifetime = 2.4
			p.initial_velocity_min = 0.5
			p.initial_velocity_max = 1.6
			p.gravity = Vector3(0.2, 1.0, 0)
			p.scale_amount_min = 0.8 * skala
			p.scale_amount_max = 1.6 * skala
			p.scale_amount_curve = _kurva_tumbuh
			p.spread = 40.0
		"api":
			p.lifetime = 1.0
			p.initial_velocity_min = 1.0 * skala
			p.initial_velocity_max = 3.0 * skala
			p.gravity = Vector3(0, 1.5, 0)
			p.scale_amount_min = 0.7 * skala
			p.scale_amount_max = 1.4 * skala
			p.scale_amount_curve = _kurva_susut
			p.spread = 90.0
		"serpih":
			p.lifetime = 0.9
			p.initial_velocity_min = 3.0 * skala
			p.initial_velocity_max = 7.0 * skala
			p.gravity = Vector3(0, -14, 0)
			p.scale_amount_min = 0.12
			p.scale_amount_max = 0.3
			p.scale_amount_curve = _kurva_susut
			p.spread = 80.0
		"kilat":
			p.lifetime = 0.16
			p.initial_velocity_min = 0.5
			p.initial_velocity_max = 2.5 * skala
			p.gravity = Vector3.ZERO
			p.scale_amount_min = 0.3 * skala
			p.scale_amount_max = 0.7 * skala
			p.scale_amount_curve = _kurva_susut
			p.spread = 180.0
	p.restart()
	p.emitting = true


func ada_partikel_aktif() -> int:
	return _partikel.filter(func(p: CPUParticles3D) -> bool: return p.emitting).size()
