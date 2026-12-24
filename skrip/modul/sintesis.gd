extends RefCounted
## Sintesis suara dan musik dari kode: gelombang sinus, derau, dan lonceng bernada gamelan.
## Tidak ada berkas audio dari luar. Semua fungsi mengembalikan AudioStreamWAV mono 16 bit.

const LAJU := 22050
const LAJU_MUSIK := 16000


static func _wav(s: PackedFloat32Array, laju := LAJU, ulang := false) -> AudioStreamWAV:
	var w := AudioStreamWAV.new()
	w.format = AudioStreamWAV.FORMAT_16_BITS
	w.mix_rate = laju
	w.stereo = false
	var data := PackedByteArray()
	data.resize(s.size() * 2)
	for i in s.size():
		data.encode_s16(i * 2, int(clampf(s[i], -1.0, 1.0) * 32000.0))
	w.data = data
	if ulang:
		w.loop_mode = AudioStreamWAV.LOOP_FORWARD
		w.loop_begin = 0
		w.loop_end = s.size()
	return w


static func _kosong(detik: float, laju := LAJU) -> PackedFloat32Array:
	var s := PackedFloat32Array()
	s.resize(int(detik * laju))
	return s


## Derau yang dilunakkan (a kecil = lebih berat).
static func _derau(s: PackedFloat32Array, acak: RandomNumberGenerator, a: float, amp: float, mulai := 0.0, susut := 20.0, laju := LAJU) -> void:
	var y := 0.0
	var awal := int(mulai * laju)
	for i in range(awal, s.size()):
		var t := float(i - awal) / laju
		y += a * (acak.randf_range(-1.0, 1.0) - y)
		s[i] += y * amp * exp(-t * susut)


## Sinus dengan frekuensi meluncur dari f0 ke f1.
static func _nada(s: PackedFloat32Array, f0: float, f1: float, dur: float, amp: float, mulai := 0.0, susut := 8.0, laju := LAJU) -> void:
	var awal := int(mulai * laju)
	var n := int(dur * laju)
	var fase := 0.0
	for k in n:
		var i := awal + k
		if i >= s.size():
			break
		var t := float(k) / n
		fase += TAU * lerpf(f0, f1, t) / laju
		s[i] += sin(fase) * amp * exp(-t * dur * susut)


static func _lonceng(s: PackedFloat32Array, f: float, mulai: float, dur: float, amp: float, laju := LAJU, lingkar := false) -> void:
	var awal := int(mulai * laju)
	var n := int(dur * laju)
	var bagian := [[1.0, 1.0, 1.0], [2.76, 0.45, 1.8], [5.4, 0.2, 3.0]]
	for p: Array in bagian:
		var w: float = TAU * f * p[0] / laju
		var a: float = amp * p[1]
		var d: float = p[2] * 4.5 / dur
		for k in n:
			var i := awal + k
			if i >= s.size():
				if not lingkar:
					break
				i %= s.size()
			var t := float(k) / laju
			s[i] += sin(w * k) * a * exp(-t * d) * minf(1.0, k / 40.0)


static func _acak(benih: int) -> RandomNumberGenerator:
	var a := RandomNumberGenerator.new()
	a.seed = benih
	return a


# ---------------------------------------------------------------- efek

static func semua() -> Dictionary:
	return {
		"pukul": pukul(), "tembak": tembak(), "meriam": meriam(), "kena_unit": kena(), "kena_bangunan": kena_batu(),
		"mati_unit": mati(), "runtuh": runtuh(), "ledak": ledak(), "bangun": bangun(), "tebang": tebang(),
		"tambang": tambang(), "petik": petik(), "selesai_bangun": selesai(), "latih": latih(), "klik": klik(),
		"pilih": pilih(), "perintah": perintah(), "peringatan": peringatan(), "pesan": pesan(), "zaman": zaman(),
		"menang": menang(), "kalah": kalah(), "sirene": sirene(), "nuklir_ledak": nuklir(),
	}


static func pukul() -> AudioStreamWAV:
	var s := _kosong(0.16)
	var a := _acak(1)
	_derau(s, a, 0.35, 0.8, 0.0, 28.0)
	_nada(s, 220, 120, 0.12, 0.5, 0.0, 10.0)
	_nada(s, 2400, 1800, 0.05, 0.15, 0.0, 14.0)
	return _wav(s)


static func tembak() -> AudioStreamWAV:
	var s := _kosong(0.3)
	var a := _acak(2)
	_derau(s, a, 0.8, 0.9, 0.0, 22.0)
	_nada(s, 1100, 160, 0.18, 0.5, 0.0, 9.0)
	return _wav(s)


static func meriam() -> AudioStreamWAV:
	var s := _kosong(1.1)
	var a := _acak(3)
	_derau(s, a, 0.05, 2.2, 0.0, 4.0)
	_derau(s, a, 0.6, 0.6, 0.0, 14.0)
	_nada(s, 90, 28, 0.9, 0.9, 0.0, 4.0)
	return _wav(s)


static func kena() -> AudioStreamWAV:
	var s := _kosong(0.12)
	_derau(s, _acak(4), 0.25, 0.7, 0.0, 30.0)
	_nada(s, 320, 200, 0.08, 0.35, 0.0, 12.0)
	return _wav(s)


static func kena_batu() -> AudioStreamWAV:
	var s := _kosong(0.22)
	var a := _acak(5)
	_derau(s, a, 0.12, 1.2, 0.0, 18.0)
	_nada(s, 140, 70, 0.18, 0.6, 0.0, 9.0)
	return _wav(s)


static func mati() -> AudioStreamWAV:
	var s := _kosong(0.5)
	_nada(s, 380, 110, 0.4, 0.4, 0.0, 5.0)
	_derau(s, _acak(6), 0.2, 0.5, 0.0, 14.0)
	return _wav(s)


static func runtuh() -> AudioStreamWAV:
	var s := _kosong(2.0)
	var a := _acak(7)
	var y := 0.0
	for i in s.size():
		var t := float(i) / LAJU
		y += 0.04 * (a.randf_range(-1.0, 1.0) - y)
		var env := minf(1.0, t * 20.0) * exp(-t * 1.6)
		s[i] += y * 3.0 * env
	for k in 14:  # batu-batu berjatuhan
		_derau(s, a, 0.3, 0.5, a.randf_range(0.1, 1.4), 25.0)
	_nada(s, 70, 35, 1.2, 0.5, 0.0, 3.0)
	return _wav(s)


static func ledak() -> AudioStreamWAV:
	var s := _kosong(1.4)
	var a := _acak(8)
	_derau(s, a, 0.08, 2.0, 0.0, 3.2)
	_derau(s, a, 0.7, 0.9, 0.0, 12.0)
	_nada(s, 120, 30, 1.0, 0.9, 0.0, 3.5)
	return _wav(s)


static func bangun() -> AudioStreamWAV:
	var s := _kosong(0.25)
	var a := _acak(9)
	_derau(s, a, 0.5, 0.7, 0.0, 45.0)
	_nada(s, 900, 700, 0.06, 0.3, 0.0, 25.0)
	_derau(s, a, 0.5, 0.5, 0.11, 45.0)
	return _wav(s)


static func tebang() -> AudioStreamWAV:
	var s := _kosong(0.2)
	_nada(s, 210, 90, 0.14, 0.8, 0.0, 9.0)
	_derau(s, _acak(10), 0.3, 0.7, 0.0, 35.0)
	return _wav(s)


static func tambang() -> AudioStreamWAV:
	var s := _kosong(0.35)
	_nada(s, 1450, 1450, 0.3, 0.3, 0.0, 9.0)
	_nada(s, 2300, 2300, 0.2, 0.18, 0.0, 14.0)
	_derau(s, _acak(11), 0.6, 0.4, 0.0, 60.0)
	return _wav(s)


static func petik() -> AudioStreamWAV:
	var s := _kosong(0.18)
	_derau(s, _acak(12), 0.9, 0.35, 0.0, 16.0)
	_nada(s, 500, 800, 0.08, 0.12, 0.0, 12.0)
	return _wav(s)


static func selesai() -> AudioStreamWAV:
	var s := _kosong(1.3)
	for i in 3:
		_lonceng(s, 523.25 * pow(2.0, [0, 4, 7][i] / 12.0), i * 0.12, 1.0, 0.3)
	return _wav(s)


static func latih() -> AudioStreamWAV:
	var s := _kosong(0.5)
	_lonceng(s, 660, 0.0, 0.35, 0.3)
	_lonceng(s, 880, 0.1, 0.4, 0.3)
	return _wav(s)


static func klik() -> AudioStreamWAV:
	var s := _kosong(0.06)
	_nada(s, 1300, 900, 0.04, 0.35, 0.0, 30.0)
	_derau(s, _acak(13), 0.7, 0.2, 0.0, 80.0)
	return _wav(s)


static func pilih() -> AudioStreamWAV:
	var s := _kosong(0.12)
	_nada(s, 620, 760, 0.08, 0.3, 0.0, 14.0)
	return _wav(s)


static func perintah() -> AudioStreamWAV:
	var s := _kosong(0.14)
	_nada(s, 420, 500, 0.1, 0.35, 0.0, 12.0)
	_derau(s, _acak(14), 0.3, 0.2, 0.0, 40.0)
	return _wav(s)


static func peringatan() -> AudioStreamWAV:
	var s := _kosong(0.8)
	for i in 2:
		_nada(s, 760, 760, 0.28, 0.35, i * 0.4, 2.5)
		_nada(s, 560, 560, 0.1, 0.3, i * 0.4 + 0.28, 6.0)
	return _wav(s)


static func pesan() -> AudioStreamWAV:
	var s := _kosong(0.4)
	_lonceng(s, 784, 0.0, 0.35, 0.28)
	return _wav(s)


static func zaman() -> AudioStreamWAV:
	var s := _kosong(2.6)
	var nada := [0, 4, 7, 12, 16]
	for i in nada.size():
		_lonceng(s, 392.0 * pow(2.0, nada[i] / 12.0), i * 0.18, 1.6, 0.3)
	_nada(s, 98, 98, 2.2, 0.25, 0.0, 1.6)
	return _wav(s)


static func menang() -> AudioStreamWAV:
	var s := _kosong(3.2)
	var urut := [[0, 0.0], [4, 0.2], [7, 0.4], [12, 0.7], [7, 1.0], [12, 1.2], [16, 1.5]]
	for p: Array in urut:
		_lonceng(s, 392.0 * pow(2.0, p[0] / 12.0), p[1], 1.5, 0.3)
	_nada(s, 130.8, 130.8, 3.0, 0.2, 0.0, 1.2)
	_nada(s, 196.0, 196.0, 3.0, 0.15, 0.0, 1.2)
	return _wav(s)


static func kalah() -> AudioStreamWAV:
	var s := _kosong(3.0)
	var urut := [[0, 0.0], [-2, 0.5], [-5, 1.0], [-9, 1.6]]
	for p: Array in urut:
		_lonceng(s, 330.0 * pow(2.0, p[0] / 12.0), p[1], 1.5, 0.3)
	_nada(s, 82, 70, 2.8, 0.3, 0.0, 1.0)
	return _wav(s)


## Sirene peringatan nuklir; berulang mulus.
static func sirene() -> AudioStreamWAV:
	var dur := 2.0
	var s := _kosong(dur)
	var fase := 0.0
	for i in s.size():
		var t := float(i) / LAJU
		var f := 640.0 + 260.0 * sin(TAU * t / dur)
		fase += TAU * f / LAJU
		s[i] = (sin(fase) + 0.3 * sin(2.0 * fase)) * 0.32
	return _wav(s, LAJU, true)


static func nuklir() -> AudioStreamWAV:
	var s := _kosong(5.0)
	var a := _acak(15)
	_derau(s, a, 0.9, 1.4, 0.0, 14.0)
	_derau(s, a, 0.03, 4.0, 0.05, 1.0)
	_derau(s, a, 0.1, 1.2, 0.3, 0.8)
	_nada(s, 80, 22, 4.0, 1.0, 0.0, 0.9)
	_nada(s, 42, 30, 4.0, 0.7, 0.2, 0.7)
	return _wav(s)


# ---------------------------------------------------------------- musik

## Skala lima nada sama jarak (mirip slendro) mulai dari 220 Hz; derajat boleh negatif.
static func _frek(derajat: int) -> float:
	return 220.0 * pow(2.0, derajat / 5.0)


## Musik damai: lonceng saron bergantian, kenong, gong, dan dengung lembut.
static func musik_damai() -> AudioStreamWAV:
	var laju := LAJU_MUSIK
	var ketuk := 0.62
	var bar := 16
	var s := _kosong(ketuk * 4.0 * bar, laju)
	var a := _acak(31)
	var motif := [0, 2, 4, 2, 3, 1, 2, 0]
	for b in bar:
		var geser: int = [0, 0, 1, 0, 2, 0, 1, -1][b % 8]
		for k in 4:
			var d: int = motif[(b * 4 + k) % motif.size()] + geser
			if a.randf() < 0.18:
				d += [-1, 1, 2][a.randi() % 3]
			_lonceng(s, _frek(d), (b * 4 + k) * ketuk, 1.9, 0.2, laju, true)
			if k % 2 == 0:
				_lonceng(s, _frek(d - 5) * 0.5, (b * 4 + k) * ketuk + 0.31, 2.4, 0.12, laju, true)
		_lonceng(s, _frek(-5 + geser) * 0.5, b * 4 * ketuk, 3.0, 0.22, laju, true)
		if b % 4 == 0:
			_lonceng(s, 55.0, b * 4 * ketuk, 6.0, 0.35, laju, true)
	var n := s.size()
	for i in n:  # dengung lembut berdenyut
		var t := float(i) / laju
		var env := 0.5 + 0.5 * sin(TAU * t / (ketuk * 16.0))
		s[i] += (sin(TAU * 110.0 * t) * 0.05 + sin(TAU * 164.8 * t) * 0.03) * env
	return _wav(_normal(s, 0.7), laju, true)


## Musik tempur: kendang berdegup, saron cepat, dengung minor.
static func musik_perang() -> AudioStreamWAV:
	var laju := LAJU_MUSIK
	var ketuk := 0.3
	var bar := 16
	var s := _kosong(ketuk * 4.0 * bar, laju)
	var a := _acak(32)
	var ostinato := [0, 0, 2, 0, 3, 0, 2, 1]
	for b in bar:
		var geser: int = [0, 0, -1, 0, 1, 0, -1, -2][b % 8]
		for k in 8:
			var waktu := (b * 8 + k) * ketuk * 0.5
			var d: int = ostinato[k] + geser
			_lonceng(s, _frek(d), waktu, 0.9, 0.17 if k % 2 == 0 else 0.1, laju, true)
		for k in 4:
			var waktu := (b * 4 + k) * ketuk
			_nada(s, 130, 52, 0.3, 0.9 if k % 2 == 0 else 0.55, waktu, 9.0, laju)
			_derau(s, a, 0.5, 0.18, waktu + ketuk * 0.5, 40.0, laju)
		_lonceng(s, _frek(-10 + geser) , b * 4 * ketuk, 2.0, 0.3, laju, true)
	var n := s.size()
	for i in n:
		var t := float(i) / laju
		s[i] += (sin(TAU * 55.0 * t) * 0.09 + sin(TAU * 58.3 * t) * 0.07)
	return _wav(_normal(s, 0.75), laju, true)


static func _normal(s: PackedFloat32Array, puncak: float) -> PackedFloat32Array:
	var m := 0.0001
	for v in s:
		m = maxf(m, absf(v))
	var k := puncak / m
	for i in s.size():
		s[i] *= k
	return s
