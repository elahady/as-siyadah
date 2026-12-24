extends SceneTree
## Uji lewat input mouse tiruan di jendela sungguhan, lalu simpan tangkapan layar.
##   godot --path . --script res://uji/tangkap.gd


func _initialize() -> void:
	_jalankan()


func _jalankan() -> void:
	Sesi.mode_uji = true
	var utama: Node3D = load("res://skenario/utama.tscn").instantiate()
	root.add_child(utama)
	utama.kamera.geser_tepi = false
	await _tunggu(30)

	var layar := root.get_visible_rect().size
	_tombol(MOUSE_BUTTON_LEFT, true, Vector2(5, 90))
	_gerak(layar - Vector2(5, 5))
	await _tunggu(2)
	_simpan("uji/1-seret.png")
	_tombol(MOUSE_BUTTON_LEFT, false, layar - Vector2(5, 5))
	await _tunggu(2)
	print("terpilih lewat seret: ", utama.pilihan.terpilih().size())

	_tombol(MOUSE_BUTTON_RIGHT, true, Vector2(layar.x * 0.55, layar.y * 0.2))
	await _tunggu(100)
	_simpan("uji/2-jalan.png")
	await _tunggu(500)
	_simpan("uji/3-tiba.png")
	quit()


func _tunggu(n: int) -> void:
	for i in n:
		await physics_frame
	await process_frame


func _tombol(tombol: MouseButton, ditekan: bool, posisi: Vector2) -> void:
	var e := InputEventMouseButton.new()
	e.button_index = tombol
	e.pressed = ditekan
	e.position = posisi
	root.push_input(e, true)


func _gerak(posisi: Vector2) -> void:
	var e := InputEventMouseMotion.new()
	e.position = posisi
	root.push_input(e, true)


func _simpan(berkas: String) -> void:
	root.get_texture().get_image().save_png("res://" + berkas)
