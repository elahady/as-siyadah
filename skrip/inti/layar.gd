extends Node
## Layar penuh bawaan (diatur di project.godot, window/size/mode). F11 atau Alt+Enter bolak-balik
## ke jendela biasa. Tampilan mengikuti lebar layar (stretch expand), jadi layar ultra lebar
## melihat peta lebih luas di kiri-kanan, bukan batang hitam.


func _unhandled_key_input(event: InputEvent) -> void:
	if not (event is InputEventKey and event.pressed and not event.echo):
		return
	var k := (event as InputEventKey).physical_keycode
	if k == KEY_F11 or (k == KEY_ENTER and (event as InputEventKey).alt_pressed):
		var penuh := DisplayServer.window_get_mode() == DisplayServer.WINDOW_MODE_FULLSCREEN
		DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED if penuh else DisplayServer.WINDOW_MODE_FULLSCREEN)
		get_viewport().set_input_as_handled()
