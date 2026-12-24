"""Prajurit As-Siyadah (pilot grafis). Jalankan tanpa jendela:

  blender -b --factory-startup -P seni/blender/prajurit.py -- --render <folder PNG>

Menghadap +Y di Blender (jadi -Z di Godot setelah ekspor glTF). Tinggi sekitar 1,78 m, kaki di z=0.
Material bernama "WARNA_TIM" diganti warna tim oleh game.
"""
import bpy, bmesh, math, sys, os
from mathutils import Vector

ARGV = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = ARGV[ARGV.index("--render") + 1] if "--render" in ARGV else None
GLB = ARGV[ARGV.index("--glb") + 1] if "--glb" in ARGV else None

# ------------------------------------------------------------------ dasar
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
MATS = {}


def mat(nama, warna, kasar=0.7, logam=0.0):
    if nama in MATS:
        return MATS[nama]
    m = bpy.data.materials.new(nama)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*warna, 1)
    b.inputs["Roughness"].default_value = kasar
    b.inputs["Metallic"].default_value = logam
    m.diffuse_color = (*warna, 1)
    MATS[nama] = m
    return m


KULIT = mat("Kulit", (0.80, 0.58, 0.42), 0.55)
BAJU = mat("Baju", (0.42, 0.40, 0.28), 0.9)          # kain hijau zaitun kusam
CELANA = mat("Celana", (0.22, 0.24, 0.18), 0.9)
SEPATU = mat("Sepatu", (0.12, 0.09, 0.07), 0.6)
KULIT_OLAH = mat("KulitOlah", (0.28, 0.17, 0.09), 0.6)
SARUNG = mat("Sarung", (0.16, 0.13, 0.11), 0.8)
BAJA = mat("Baja", (0.50, 0.52, 0.55), 0.38, 0.85)
BAJA_GELAP = mat("BajaGelap", (0.20, 0.23, 0.22), 0.45, 0.7)
KUNINGAN = mat("Kuningan", (0.85, 0.62, 0.2), 0.35, 0.9)
KAYU = mat("Kayu", (0.35, 0.22, 0.12), 0.8)
TIM = mat("WARNA_TIM", (0.80, 0.10, 0.10), 0.85)
MATA = mat("Mata", (0.03, 0.03, 0.04), 0.3)
PUTIH = mat("Putih", (0.9, 0.9, 0.88), 0.5)


def aktifkan(o):
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


def terapkan(o, modifier=None):
    aktifkan(o)
    for m in list(o.modifiers):
        if modifier is None or m.name == modifier:
            bpy.ops.object.modifier_apply(modifier=m.name)


def baru(nama, mesh):
    o = bpy.data.objects.new(nama, mesh)
    scene.collection.objects.link(o)
    return o


def halus(o):
    for p in o.data.polygons:
        p.use_smooth = True


def bevel(o, lebar=0.012, seg=2):
    m = o.modifiers.new("Bevel", "BEVEL")
    m.width = lebar
    m.segments = seg
    m.limit_method = "ANGLE"
    m.angle_limit = math.radians(35)
    return m


def kotak(nama, pos, ukuran, bahan, rot=(0, 0, 0), lebar=0.012):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    me = bpy.data.meshes.new(nama)
    bm.to_mesh(me)
    bm.free()
    o = baru(nama, me)
    o.scale = ukuran
    o.location = pos
    o.rotation_euler = [math.radians(a) for a in rot]
    o.data.materials.append(bahan)
    aktifkan(o)
    bpy.ops.object.transform_apply(scale=True)
    bevel(o, lebar)
    terapkan(o)
    halus(o)
    return o


def silinder(nama, pos, r1, r2, tinggi, bahan, rot=(0, 0, 0), sisi=24, skala=(1, 1, 1), lebar=0.008):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=sisi, radius1=r1, radius2=r2, depth=tinggi)
    me = bpy.data.meshes.new(nama)
    bm.to_mesh(me)
    bm.free()
    o = baru(nama, me)
    o.scale = skala
    o.location = pos
    o.rotation_euler = [math.radians(a) for a in rot]
    o.data.materials.append(bahan)
    aktifkan(o)
    bpy.ops.object.transform_apply(scale=True)
    if lebar:
        bevel(o, lebar)
        terapkan(o)
    halus(o)
    return o


def bola(nama, pos, skala, bahan, rot=(0, 0, 0), seg=24, ring=14):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=ring, radius=1.0)
    me = bpy.data.meshes.new(nama)
    bm.to_mesh(me)
    bm.free()
    o = baru(nama, me)
    o.scale = skala
    o.location = pos
    o.rotation_euler = [math.radians(a) for a in rot]
    o.data.materials.append(bahan)
    aktifkan(o)
    bpy.ops.object.transform_apply(scale=True)
    halus(o)
    return o


# ------------------------------------------------------------------ badan (modifier Skin)
TULANG = [  # (indeks, posisi, radius x, radius y)
    (0, (0, 0, 0.98), 0.180, 0.120),   # panggul
    (1, (0, 0, 1.16), 0.165, 0.112),   # perut
    (2, (0, 0, 1.36), 0.215, 0.135),   # dada
    (3, (0, 0.01, 1.54), 0.052, 0.052),  # leher
    (4, (0, 0.02, 1.60), 0.050, 0.050),
]
SISI = {}
edges = [(0, 1), (1, 2), (2, 3), (3, 4)]
verts = [t[1] for t in TULANG]
rads = [(t[2], t[3]) for t in TULANG]


def tambah(pos, rx, ry=None):
    verts.append(pos)
    rads.append((rx, ry if ry else rx))
    return len(verts) - 1


for s in (-1, 1):
    bahu = tambah((s * 0.235, 0.0, 1.455), 0.072)
    siku = tambah((s * 0.305, 0.02, 1.21), 0.060)
    pergel = tambah((s * 0.315, 0.15, 1.08), 0.048)
    tangan = tambah((s * 0.315, 0.215, 1.06), 0.052, 0.048)
    edges += [(2, bahu), (bahu, siku), (siku, pergel), (pergel, tangan)]
    pinggul = tambah((s * 0.10, 0.0, 0.93), 0.100)
    lutut = tambah((s * 0.105, 0.03, 0.52), 0.072)
    mata_kaki = tambah((s * 0.105, 0.0, 0.11), 0.058)
    kaki = tambah((s * 0.105, 0.08, 0.06), 0.060, 0.090)
    edges += [(0, pinggul), (pinggul, lutut), (lutut, mata_kaki), (mata_kaki, kaki)]

bm = bmesh.new()
capa = bm.verts.layers.skin.verify()
bv = [bm.verts.new(v) for v in verts]
for a_, b_ in edges:
    bm.edges.new((bv[a_], bv[b_]))
for i, (rx, ry) in enumerate(rads):
    bv[i][capa].radius = (rx, ry)
    bv[i][capa].use_root = i == 0
me = bpy.data.meshes.new("BadanMesh")
bm.to_mesh(me)
bm.free()
badan = baru("Badan", me)
sk = badan.modifiers.new("Skin", "SKIN")
sk.use_smooth_shade = True
sub = badan.modifiers.new("Sub", "SUBSURF")
sub.levels = 2
sub.render_levels = 2
terapkan(badan)
halus(badan)

# bahan per bagian tubuh menurut letak (tunik, celana, sepatu, sarung tangan, kulit)
for m_ in (KULIT, BAJU, CELANA, SEPATU, KULIT_OLAH):
    badan.data.materials.append(m_)
IDX = {"kulit": 0, "baju": 1, "celana": 2, "sepatu": 3, "sarung": 4}
TANGAN_POS = [Vector(v) for v, r in zip(verts, rads) if v[1] > 0.2 and 1.0 < v[2] < 1.1]
for p in badan.data.polygons:
    c = p.center
    ax = abs(c.x)
    z = c.z
    if z > 1.50 and ax < 0.11:
        k = "kulit"                                   # leher
    elif any((c - t).length < 0.085 for t in TANGAN_POS):
        k = "sarung"                                  # tangan bersarung kulit
    elif z < 0.27:
        k = "sepatu"
    elif z > 0.97 or (ax > 0.21 and z > 0.97):
        k = "baju"                                    # tunik dan lengan panjang
    else:
        k = "celana"
    p.material_index = IDX[k]

# ------------------------------------------------------------------ kepala
kepala = bola("Kepala", (0, 0.02, 1.665), (0.100, 0.112, 0.124), KULIT)
bola("Telinga", (-0.101, 0.0, 1.66), (0.016, 0.022, 0.035), KULIT)
bola("Telinga2", (0.101, 0.0, 1.66), (0.016, 0.022, 0.035), KULIT)
bola("Hidung", (0, 0.127, 1.655), (0.016, 0.024, 0.026), KULIT)
for s in (-1, 1):
    bola("Mata", (s * 0.038, 0.118, 1.678), (0.0115, 0.008, 0.013), MATA)
    kotak("Alis", (s * 0.038, 0.121, 1.706), (0.036, 0.008, 0.008), SARUNG, rot=(0, 0, -s * 8), lebar=0.002)
kotak("Mulut", (0, 0.122, 1.620), (0.04, 0.006, 0.006), mat("Mulut", (0.5, 0.25, 0.22), 0.5), lebar=0.002)

# helm baja dengan pinggiran dan jambul warna tim
helm = bola("Helm", (0, 0.015, 1.69), (0.118, 0.128, 0.100), BAJA_GELAP)
bm = bmesh.new()
bm.from_mesh(helm.data)
bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 1.675), plane_no=(0, 0, 1),
                       clear_inner=True)
bm.to_mesh(helm.data)
bm.free()
silinder("HelmPinggiran", (0, 0.015, 1.678), 0.150, 0.128, 0.02, BAJA_GELAP, sisi=32, skala=(1, 1.03, 1), lebar=0.004)
kotak("HelmJambul", (0, 0.0, 1.79), (0.03, 0.20, 0.06), TIM, lebar=0.008)
silinder("HelmTali", (0, 0.035, 1.64), 0.1, 0.1, 0.01, KULIT_OLAH, sisi=24, skala=(1, 1.1, 1), lebar=0)

# ------------------------------------------------------------------ pakaian dan perlengkapan
# sabuk dan gesper
silinder("Sabuk", (0, 0.0, 1.02), 0.205, 0.205, 0.075, KULIT_OLAH, sisi=32, skala=(1, 0.68, 1), lebar=0.006)
kotak("Gesper", (0, 0.143, 1.02), (0.06, 0.016, 0.055), KUNINGAN, lebar=0.006)
# rompi pelindung: cangkang setengah silinder yang membalut dada dan punggung
def cangkang(nama, z, tinggi, rx, ry, bahan, depan, tebal=0.02):
    o = silinder(nama, (0, 0.0, z), 1.0, 1.0, tinggi, bahan, sisi=32, skala=(rx, ry, 1), lebar=0)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0), plane_no=(0, 1 if depan else -1, 0), clear_inner=True)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if abs(f.normal.z) > 0.9], context="FACES")
    bm.to_mesh(o.data)
    bm.free()
    so = o.modifiers.new("Tebal", "SOLIDIFY")
    so.thickness = tebal
    so.offset = 1
    bevel(o, 0.006, 2)
    terapkan(o)
    halus(o)
    return o


cangkang("PelindungDada", 1.345, 0.27, 0.222, 0.150, BAJA_GELAP, True, 0.022)
cangkang("PelindungPunggung", 1.345, 0.27, 0.222, 0.150, BAJA_GELAP, False, 0.022)
kotak("PelindungDadaPlat", (0, 0.172, 1.37), (0.15, 0.014, 0.12), BAJA, lebar=0.005)
# pundak dan selempang warna tim
for s in (-1, 1):
    bola("Pundak", (s * 0.275, 0.0, 1.50), (0.105, 0.095, 0.048), TIM, rot=(0, s * 20, 0))
# kain panji warna tim di depan dan belakang sabuk
kotak("KainDepan", (0, 0.152, 0.84), (0.2, 0.02, 0.33), TIM, rot=(-3, 0, 0), lebar=0.005)
kotak("KainBelakang", (0, -0.152, 0.85), (0.22, 0.02, 0.30), TIM, rot=(3, 0, 0), lebar=0.005)
# pelindung lutut dan tulang kering
for s in (-1, 1):
    bola("Lutut", (s * 0.105, 0.088, 0.53), (0.062, 0.036, 0.07), BAJA_GELAP)
    silinder("MansetSepatu", (s * 0.105, 0.0, 0.265), 0.075, 0.068, 0.045, KULIT_OLAH, sisi=20, lebar=0.005)

# parang di tangan kanan (+X)
tx, ty, tz = 0.315, 0.215, 1.06
silinder("ParangGagang", (tx, ty + 0.02, tz), 0.018, 0.018, 0.15, KAYU, rot=(90, 0, 0), sisi=12, lebar=0)
kotak("ParangPenahan", (tx, ty + 0.105, tz), (0.07, 0.016, 0.03), KUNINGAN, lebar=0.004)
bilah = kotak("ParangBilah", (tx, ty + 0.36, tz + 0.01), (0.014, 0.50, 0.075), BAJA, rot=(0, 0, 0), lebar=0.003)
# ujung runcing: geser dua titik paling depan sisi atas
bm = bmesh.new()
bm.from_mesh(bilah.data)
ymax = max(v.co.y for v in bm.verts)
for v in bm.verts:
    if v.co.y > ymax - 0.0001:
        v.co.z -= 0.0 if v.co.z < 0 else 0.045
        v.co.y += 0.03
bm.to_mesh(bilah.data)
bm.free()
halus(bilah)

# perisai bundar di lengan kiri (-X): muka warna tim, tepi baja
sx, sy, sz = -0.41, 0.12, 1.12
silinder("PerisaiMuka", (sx, sy, sz), 0.215, 0.215, 0.035, TIM, rot=(0, 90, 0), sisi=40, lebar=0.01)
silinder("PerisaiTepi", (sx - 0.002, sy, sz), 0.228, 0.228, 0.045, BAJA, rot=(0, 90, 0), sisi=40, lebar=0.008)
silinder("PerisaiBelakang", (sx + 0.025, sy, sz), 0.2, 0.2, 0.02, KAYU, rot=(0, 90, 0), sisi=40, lebar=0.005)
silinder("PerisaiBoss", (sx - 0.045, sy, sz), 0.07, 0.03, 0.05, BAJA, rot=(0, 90, 0), sisi=24, lebar=0.006)
silinder("PerisaiHiasan", (sx - 0.022, sy, sz), 0.17, 0.17, 0.006, KUNINGAN, rot=(0, 90, 0), sisi=40, lebar=0.002)

# ------------------------------------------------------------------ rangka
if bpy.context.object and bpy.context.object.mode != "OBJECT":
    bpy.ops.object.mode_set(mode="OBJECT")
arm_d = bpy.data.armatures.new("Rangka")
arm = baru("Rangka", arm_d)
aktifkan(arm)
bpy.ops.object.mode_set(mode="EDIT")
EB = arm_d.edit_bones


def tulang(nama, kepala, ekor, induk=None, roll=0.0):
    t = EB.new(nama)
    t.head = Vector(kepala)
    t.tail = Vector(ekor)
    t.roll = roll
    if induk:
        t.parent = EB[induk]
        t.use_connect = False
    return t


tulang("Akar", (0, 0, 0), (0, 0, 0.12))
tulang("Panggul", (0, 0, 0.98), (0, 0, 1.12), "Akar")
tulang("Perut", (0, 0, 1.12), (0, 0, 1.36), "Panggul")
tulang("Dada", (0, 0, 1.36), (0, 0, 1.52), "Perut")
tulang("Kepala", (0, 0.01, 1.52), (0, 0.02, 1.82), "Dada")
for sfx, sg in (("K", 1), ("N", -1)):
    tulang("LenganAtas_" + sfx, (sg * 0.235, 0, 1.455), (sg * 0.305, 0.02, 1.21), "Dada")
    tulang("LenganBawah_" + sfx, (sg * 0.305, 0.02, 1.21), (sg * 0.315, 0.15, 1.08), "LenganAtas_" + sfx)
    tulang("Tangan_" + sfx, (sg * 0.315, 0.15, 1.08), (sg * 0.315, 0.25, 1.05), "LenganBawah_" + sfx)
    tulang("Paha_" + sfx, (sg * 0.10, 0, 0.93), (sg * 0.105, 0.03, 0.52), "Panggul")
    tulang("Betis_" + sfx, (sg * 0.105, 0.03, 0.52), (sg * 0.105, 0.0, 0.11), "Paha_" + sfx)
    tulang("Kaki_" + sfx, (sg * 0.105, 0.0, 0.11), (sg * 0.105, 0.16, 0.04), "Betis_" + sfx)
bpy.ops.object.mode_set(mode="OBJECT")

# badan: bobot otomatis
aktifkan(badan)
arm.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.parent_set(type="ARMATURE_AUTO")

# benda keras: ikut satu tulang (bobot 100%)
PETA = {"Kepala": "Kepala", "Telinga": "Kepala", "Telinga2": "Kepala", "Hidung": "Kepala", "Mata": "Kepala", "Alis": "Kepala",
        "Mulut": "Kepala", "Helm": "Kepala", "HelmPinggiran": "Kepala", "HelmJambul": "Kepala", "HelmTali": "Kepala",
        "Sabuk": "Panggul", "Gesper": "Panggul", "KainDepan": "Panggul", "KainBelakang": "Panggul",
        "PelindungDada": "Dada", "PelindungPunggung": "Dada", "PelindungDadaPlat": "Dada",
        "ParangGagang": "Tangan_K", "ParangPenahan": "Tangan_K", "ParangBilah": "Tangan_K",
        "PerisaiMuka": "LenganBawah_N", "PerisaiTepi": "LenganBawah_N", "PerisaiBelakang": "LenganBawah_N",
        "PerisaiBoss": "LenganBawah_N", "PerisaiHiasan": "LenganBawah_N"}
for o in list(bpy.data.objects):
    if o.type != "MESH" or o == badan:
        continue
    n = o.name.split(".")[0]
    if n == "Pundak":
        t = "LenganAtas_K" if o.location.x > 0 else "LenganAtas_N"
    elif n == "Lutut":
        t = "Paha_K" if o.location.x > 0 else "Paha_N"
    elif n == "MansetSepatu":
        t = "Betis_K" if o.location.x > 0 else "Betis_N"
    else:
        t = PETA.get(n, "Dada")
    vg = o.vertex_groups.new(name=t)
    vg.add([v.index for v in o.data.vertices], 1.0, "REPLACE")
    md = o.modifiers.new("Rangka", "ARMATURE")
    md.object = arm
    o.parent = arm

# ------------------------------------------------------------------ animasi
from mathutils import Quaternion

FPS = 24
scene.render.fps = FPS
aktifkan(arm)
bpy.ops.object.mode_set(mode="POSE")
PB = arm.pose.bones
for pb in PB:
    pb.rotation_mode = "QUATERNION"
LOK = {pb.name: arm_d.bones[pb.name].matrix_local.to_3x3() for pb in PB}


def putar(nama, sumbu, derajat):
    """Putar tulang mengelilingi sumbu dunia (X = ayun maju/mundur, Z = putar badan)."""
    lokal = LOK[nama].inverted() @ Vector(sumbu)
    return Quaternion(lokal.normalized(), math.radians(derajat))


def kunci(frame, pose):
    for pb in PB:
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)
    for nama, perintah in pose.items():
        pb = PB[nama]
        q = pb.rotation_quaternion.copy()
        for p in perintah:
            if p[0] == "geser":
                pb.location = LOK[nama].inverted() @ Vector(p[1])
            else:
                q = putar(nama, p[0], p[1]) @ q
        pb.rotation_quaternion = q
    for pb in PB:
        pb.keyframe_insert("rotation_quaternion", frame=frame)
        pb.keyframe_insert("location", frame=frame)


X, Z = (1, 0, 0), (0, 0, 1)
aksi = {}


def aksi_baru(nama):
    a = bpy.data.actions.new(nama)
    arm.animation_data_create().action = a
    aksi[nama] = a
    return a


sin, cos, pi = math.sin, math.cos, math.pi

# Diam (bernapas), berulang
aksi_baru("Diam-loop")
for fr in range(1, 50, 6):
    t = (fr - 1) / 48 * 2 * pi
    kunci(fr, {"Dada": [(X, -1.5 * sin(t))], "Kepala": [(X, 1.0 * sin(t))],
               "LenganAtas_K": [(X, 2 * sin(t))], "LenganAtas_N": [(X, -2 * sin(t))],
               "Panggul": [("geser", (0, 0, 0.004 * sin(t)))]})

# Jalan, berulang
aksi_baru("Jalan-loop")
for fr in range(1, 26, 2):
    ph = (fr - 1) / 24 * 2 * pi
    pose = {"Panggul": [("geser", (0, 0, 0.035 * abs(sin(ph)) - 0.02)), (Z, 5 * sin(ph))],
            "Perut": [(X, -5), (Z, -6 * sin(ph))],
            "Kepala": [(X, 3), (Z, 4 * sin(ph))]}
    for sfx, off in (("K", 0.0), ("N", pi)):
        p2 = ph + off
        pose["Paha_" + sfx] = [(X, 36 * sin(p2))]
        pose["Betis_" + sfx] = [(X, -max(0.0, 62 * cos(p2)) - 4)]
        pose["Kaki_" + sfx] = [(X, 12 * sin(p2 + 0.8) + max(0.0, 10 * cos(p2)))]
    pose["LenganAtas_K"] = [(X, 14 * sin(ph + pi))]
    pose["LenganAtas_N"] = [(X, 10 * sin(ph))]
    kunci(fr, pose)

# Serang: tebas parang dari atas ke bawah, sekali main
aksi_baru("Serang")
SERANG = {1: (0, 0, 0, 0), 5: (150, 14, -6, -35), 7: (160, 20, -8, -30), 11: (28, -26, 14, -12),
          15: (10, -16, 10, -5), 22: (0, 0, 0, 0)}
for fr, (ang_l, putar_b, condong, ang_sik) in SERANG.items():
    kuat = fr in (11, 15)
    kunci(fr, {"LenganAtas_K": [(X, ang_l)], "LenganBawah_K": [(X, ang_sik)], "Perut": [(Z, putar_b), (X, condong)],
               "Dada": [(Z, putar_b * 0.6)], "Kepala": [(X, -condong * 0.4)],
               "Panggul": [(Z, -putar_b * 0.4), ("geser", (0, 0.03 * max(0, -putar_b / 26), 0))],
               "Paha_K": [(X, 10 if kuat else 0)], "Paha_N": [(X, -12 if kuat else 0)],
               "LenganAtas_N": [(X, 20 if fr in (5, 7) else 0)]})

# Mati: roboh ke belakang, sekali main
aksi_baru("Mati")
MATI = {1: (0, 0, 0), 6: (-8, -0.04, 25), 14: (-60, -0.12, 40), 22: (-90, -0.2, 8), 26: (-90, -0.2, 0)}
for fr, (sudut, turun, lutut) in MATI.items():
    kunci(fr, {"Akar": [(X, sudut), ("geser", (0, 0, turun))], "Paha_K": [(X, lutut)], "Paha_N": [(X, lutut * 0.6)],
               "Betis_K": [(X, -lutut * 1.4)], "LenganAtas_K": [(X, 30 if fr > 5 else 0)],
               "LenganAtas_N": [(X, 40 if fr > 5 else 0)], "Kepala": [(X, 20 if fr > 8 else 0)]})

bpy.ops.object.mode_set(mode="OBJECT")
ad = arm.animation_data
ad.action = None
for nama, a in aksi.items():
    a.use_fake_user = True
    tr = ad.nla_tracks.new()
    tr.name = nama
    tr.strips.new(nama, int(a.frame_range[0]), a)
scene.frame_set(1)

# ------------------------------------------------------------------ ekspor glTF
if GLB:
    os.makedirs(os.path.dirname(GLB), exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.gltf(filepath=GLB, export_format="GLB", use_selection=True, export_apply=False,
                              export_animations=True, export_animation_mode="NLA_TRACKS", export_force_sampling=True,
                              export_yup=True, export_materials="EXPORT")
    print("GLB_SELESAI", GLB)

# ------------------------------------------------------------------ render pratinjau
if OUT:
    os.makedirs(OUT, exist_ok=True)
    scene.render.engine = "BLENDER_EEVEE_NEXT" if hasattr(bpy.types, "SceneEEVEE") and "BLENDER_EEVEE_NEXT" in [
        e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.render.resolution_x = 760
    scene.render.resolution_y = 900
    scene.render.film_transparent = False
    # lantai
    lantai = bpy.data.meshes.new("Lantai")
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=6)
    bm.to_mesh(lantai)
    bm.free()
    lo = baru("Lantai", lantai)
    lo.data.materials.append(mat("Tanah", (0.30, 0.38, 0.20), 1.0))
    # langit
    w = bpy.data.worlds.new("Dunia")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.74, 0.88, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.45
    scene.world = w
    # matahari dan cahaya isi
    for nama, tipe, lok, rot, energi in [("Matahari", "SUN", (3, -4, 6), (50, 0, 35), 5.0), ("Isi", "SUN", (-4, 3, 3), (65, 0, -140), 0.7)]:
        l = bpy.data.lights.new(nama, tipe)
        l.energy = energi
        lo_ = baru(nama, l)
        lo_.location = lok
        lo_.rotation_euler = [math.radians(a) for a in rot]
    # kamera
    cam_d = bpy.data.cameras.new("Kamera")
    cam_d.lens = 70
    cam = baru("Kamera", cam_d)
    scene.camera = cam
    target = bpy.data.objects.new("Target", None)
    scene.collection.objects.link(target)
    target.location = (0, 0, 0.88)
    tc = cam.constraints.new("TRACK_TO")
    tc.target = target
    tc.track_axis = "TRACK_NEGATIVE_Z"
    tc.up_axis = "UP_Y"
    for nama, lok in [("depan34", (3.4, 5.2, 1.6)), ("belakang34", (-3.6, -5.0, 1.9)), ("samping", (6.4, 0.2, 1.3)),
                      ("atas", (2.0, 3.2, 5.5))]:
        cam.location = lok
        scene.render.filepath = os.path.join(OUT, f"prajurit-{nama}.png")
        bpy.ops.render.render(write_still=True)
    print("RENDER_SELESAI", OUT)
