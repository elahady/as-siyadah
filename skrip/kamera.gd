class_name KameraRts
extends Node3D
## Kamera RTS: geser (WASD/panah/tepi layar), putar (Q/E), zoom (roda mouse).

const LAJU_GESER := 1.0  # kali jarak kamera per detik
const LAJU_PUTAR := 1.8
const JARAK_MIN := 12.0
const JARAK_MAKS := 60.0
const SUDUT := 52.0
const TEPI := 8.0

var geser_tepi := true
var kamera := Camera3D.new()
var jarak := 32.0


func _ready() -> void:
	kamera.fov = 50.0
	add_child(kamera)
	_atur()


func _process(delta: float) -> void:
	var arah := Vector2.ZERO
	if Input.is_physical_key_pressed(KEY_A) or Input.is_physical_key_pressed(KEY_LEFT):
		arah.x -= 1
	if Input.is_physical_key_pressed(KEY_D) or Input.is_physical_key_pressed(KEY_RIGHT):
		arah.x += 1
	if Input.is_physical_key_pressed(KEY_W) or Input.is_physical_key_pressed(KEY_UP):
		arah.y -= 1
	if Input.is_physical_key_pressed(KEY_S) or Input.is_physical_key_pressed(KEY_DOWN):
		arah.y += 1
	if geser_tepi and get_window().has_focus():
		var tetikus := get_viewport().get_mouse_position()
		var layar := get_viewport().get_visible_rect().size
		if Rect2(Vector2.ZERO, layar).has_point(tetikus):
			if tetikus.x < TEPI:
				arah.x -= 1
			elif tetikus.x > layar.x - TEPI:
				arah.x += 1
			if tetikus.y < TEPI:
				arah.y -= 1
			elif tetikus.y > layar.y - TEPI:
				arah.y += 1
	if arah != Vector2.ZERO:
		var gerak := Vector3(arah.x, 0, arah.y).normalized().rotated(Vector3.UP, rotation.y)
		position += gerak * jarak * LAJU_GESER * delta
		position.x = clampf(position.x, -Peta.SETENGAH, Peta.SETENGAH)
		position.z = clampf(position.z, -Peta.SETENGAH, Peta.SETENGAH)
	if Input.is_physical_key_pressed(KEY_Q):
		rotate_y(LAJU_PUTAR * delta)
	if Input.is_physical_key_pressed(KEY_E):
		rotate_y(-LAJU_PUTAR * delta)


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed:
		if event.button_index == MOUSE_BUTTON_WHEEL_UP:
			jarak = maxf(JARAK_MIN, jarak * 0.9)
			_atur()
		elif event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			jarak = minf(JARAK_MAKS, jarak * 1.1)
			_atur()


## Titik tanah di bawah koordinat layar.
func titik_tanah(layar: Vector2) -> Variant:
	var asal := kamera.project_ray_origin(layar)
	var arah := kamera.project_ray_normal(layar)
	return Plane(Vector3.UP, 0.0).intersects_ray(asal, arah)


func _atur() -> void:
	var sudut := deg_to_rad(SUDUT)
	kamera.position = Vector3(0, sin(sudut), cos(sudut)) * jarak
	kamera.rotation = Vector3(-sudut, 0, 0)
