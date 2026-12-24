"""Prajurit modern As-Siyadah (acuan: docs/grafis/referensi-prajurit-modern.jpg). Jalankan tanpa jendela:

  blender -b --factory-startup -P seni/blender/prajurit.py -- --render <folder PNG> --glb aset/model/prajurit.glb

Menghadap +Y di Blender (jadi -Z di Godot setelah ekspor glTF). Tinggi sekitar 1,78 m, kaki di z=0.
Kanan prajurit = +X (akhiran _K), kiri = -X (akhiran _N). Material "WARNA_TIM" diganti warna tim oleh game.
Warna tim ada di tempat yang terlihat dari kamera atas: tutup ransel, garis helm, emblem dada, lencana lengan.
"""
import bpy, bmesh, math, sys, os
from mathutils import Vector, Quaternion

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


def camo_gambar(n=512):
    """Kamuflase bergaya multicam: dasar pasir, bercak hijau, cokelat, dan zaitun gelap. Bisa disambung (tile)."""
    import numpy as np
    rng = np.random.default_rng(11)

    def fbm(sel):
        acc = np.zeros((n, n))
        amp, tot = 1.0, 0.0
        for o in sel:
            g = rng.random((o + 1, o + 1))
            g[-1, :] = g[0, :]
            g[:, -1] = g[:, 0]
            xs = np.linspace(0, o, n, endpoint=False)
            i0 = xs.astype(int)
            f = xs - i0
            f = f * f * (3 - 2 * f)
            a = g[np.ix_(i0, i0)]
            b = g[np.ix_(i0 + 1, i0)]
            c = g[np.ix_(i0, i0 + 1)]
            d = g[np.ix_(i0 + 1, i0 + 1)]
            fx, fy = f[:, None], f[None, :]
            acc += (a * (1 - fx) * (1 - fy) + b * fx * (1 - fy) + c * (1 - fx) * fy + d * fx * fy) * amp
            tot += amp
            amp *= 0.5
        return acc / tot

    A = fbm([3, 6, 12])
    B = fbm([4, 8, 16])
    C = fbm([5, 10, 20])
    img = np.zeros((n, n, 4))
    img[:, :] = (0.60, 0.54, 0.41, 1)                  # pasir
    img[A > 0.54] = (0.42, 0.45, 0.30, 1)               # hijau
    img[(B > 0.58) & (A <= 0.54)] = (0.34, 0.27, 0.19, 1)   # cokelat
    img[(C > 0.62) & (A > 0.54)] = (0.22, 0.27, 0.17, 1)    # zaitun gelap
    img[(C < 0.34) & (B < 0.45)] = (0.66, 0.60, 0.46, 1)    # pasir terang
    return img


def mat_camo(nama="Kamuflase"):
    if nama in MATS:
        return MATS[nama]
    img = bpy.data.images.new("Kamuflase", 512, 512, alpha=False)
    img.pixels = camo_gambar(512).flatten().tolist()
    img.pack()
    img.update()
    m = bpy.data.materials.new(nama)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = img
    t.interpolation = "Linear"
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.92
    m.diffuse_color = (0.42, 0.40, 0.28, 1)
    MATS[nama] = m
    return m


def uv_tiga_arah(o, k=3.0):
    """UV dari koordinat dunia menurut sumbu dominan muka: pola kamuflase menyambung di bentuk organik."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    uv = bm.loops.layers.uv.verify()
    mw = o.matrix_world
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = mw @ l.vert.co
            u, v = ((p.y, p.z), (p.x, p.z), (p.x, p.y))[ax]
            l[uv].uv = (u * k, v * k)
    bm.to_mesh(o.data)
    bm.free()


KULIT = mat("Kulit", (0.78, 0.56, 0.42), 0.55)
CAMO = mat_camo()
SEPATU = mat("Sepatu", (0.42, 0.34, 0.24), 0.7)               # bot cokelat gurun
SARUNG = mat("SarungTangan", (0.14, 0.14, 0.15), 0.7)
HELM = mat("Helm", (0.33, 0.36, 0.25), 0.55, 0.1)
HITAM = mat("Hitam", (0.05, 0.05, 0.06), 0.45, 0.2)
KACA = mat("Kaca", (0.03, 0.04, 0.05), 0.12, 0.6)
COYOTE = mat("Coyote", (0.42, 0.35, 0.24), 0.85)
COYOTE_GELAP = mat("CoyoteGelap", (0.30, 0.25, 0.17), 0.85)
OLIVE = mat("Olive", (0.27, 0.30, 0.20), 0.9)
LOGAM = mat("Logam", (0.42, 0.43, 0.45), 0.4, 0.85)
TIM = mat("WARNA_TIM", (0.80, 0.10, 0.10), 0.85)
BUSA = mat("Busa", (0.12, 0.12, 0.13), 0.9)
PISTOL = mat("Pistol", (0.2, 0.2, 0.21), 0.4, 0.8)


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


def selesai(o, camo=False):
    if camo:
        uv_tiga_arah(o)
    halus(o)
    return o


def kotak(nama, pos, ukuran, bahan, rot=(0, 0, 0), lebar=0.012, camo=False):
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
    return selesai(o, camo)


def silinder(nama, pos, r1, r2, tinggi, bahan, rot=(0, 0, 0), sisi=24, skala=(1, 1, 1), lebar=0.008, camo=False):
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
    return selesai(o, camo)


def bola(nama, pos, skala, bahan, rot=(0, 0, 0), seg=24, ring=14, camo=False):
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
    return selesai(o, camo)


def cangkang(nama, z, tinggi, rx, ry, bahan, depan, tebal=0.02):
    """Setengah silinder yang membalut dada atau punggung."""
    o = silinder(nama, (0, 0.0, z), 1.0, 1.0, tinggi, bahan, sisi=32, skala=(rx, ry, 1), lebar=0)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0),
                           plane_no=(0, 1 if depan else -1, 0), clear_inner=True)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if abs(f.normal.z) > 0.9], context="FACES")
    bm.to_mesh(o.data)
    bm.free()
    so = o.modifiers.new("Tebal", "SOLIDIFY")
    so.thickness = tebal
    so.offset = 1
    bevel(o, 0.006, 2)
    terapkan(o)
    return selesai(o)


# ------------------------------------------------------------------ badan (modifier Skin), A-pose seperti acuan
TULANG = [
    (0, (0, 0, 0.98), 0.180, 0.120),    # panggul
    (1, (0, 0, 1.16), 0.165, 0.112),    # perut
    (2, (0, 0, 1.36), 0.215, 0.135),    # dada
    (3, (0, 0.01, 1.54), 0.056, 0.056),  # leher
    (4, (0, 0.02, 1.60), 0.050, 0.050),
]
edges = [(0, 1), (1, 2), (2, 3), (3, 4)]
verts = [t[1] for t in TULANG]
rads = [(t[2], t[3]) for t in TULANG]
TITIK = {}


def tambah(pos, rx, ry=None):
    verts.append(pos)
    rads.append((rx, ry if ry else rx))
    return len(verts) - 1


for s in (-1, 1):
    bahu = tambah((s * 0.235, 0.0, 1.455), 0.086)
    siku = tambah((s * 0.395, 0.0, 1.175), 0.074)
    pergel = tambah((s * 0.505, 0.06, 0.925), 0.058)
    tangan = tambah((s * 0.545, 0.09, 0.845), 0.066, 0.058)
    edges += [(2, bahu), (bahu, siku), (siku, pergel), (pergel, tangan)]
    pinggul = tambah((s * 0.11, 0.0, 0.93), 0.122)
    lutut = tambah((s * 0.13, 0.02, 0.52), 0.092)
    mata_kaki = tambah((s * 0.138, 0.0, 0.12), 0.078)
    kaki = tambah((s * 0.138, 0.095, 0.014), 0.082, 0.125)
    edges += [(0, pinggul), (pinggul, lutut), (lutut, mata_kaki), (mata_kaki, kaki)]
    TITIK[s] = {"bahu": (s * 0.235, 0.0, 1.455), "siku": (s * 0.395, 0.0, 1.175), "pergel": (s * 0.505, 0.06, 0.925),
                "tangan": (s * 0.545, 0.09, 0.845), "pinggul": (s * 0.10, 0.0, 0.93), "lutut": (s * 0.125, 0.02, 0.52),
                "kaki_atas": (s * 0.135, 0.0, 0.11)}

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

for m_ in (KULIT, CAMO, SEPATU, SARUNG):
    badan.data.materials.append(m_)
IDX = {"kulit": 0, "camo": 1, "sepatu": 2, "sarung": 3}
TANGAN_POS = [Vector(TITIK[s]["tangan"]) for s in (-1, 1)]
for p in badan.data.polygons:
    c = p.center
    if c.z > 1.50 and abs(c.x) < 0.11:
        k = "kulit"
    elif any((c - t).length < 0.105 for t in TANGAN_POS):
        k = "sarung"
    elif c.z < 0.31:
        k = "sepatu"
    else:
        k = "camo"
    p.material_index = IDX[k]
uv_tiga_arah(badan)

# ------------------------------------------------------------------ kepala
bola("Kepala", (0, 0.02, 1.665), (0.100, 0.112, 0.124), KULIT)
bola("Hidung", (0, 0.127, 1.655), (0.016, 0.024, 0.026), KULIT)
bola("Telinga", (-0.101, 0.0, 1.66), (0.016, 0.022, 0.035), KULIT)
bola("Telinga2", (0.101, 0.0, 1.66), (0.016, 0.022, 0.035), KULIT)
kotak("Rahang", (0, 0.075, 1.595), (0.15, 0.1, 0.05), KULIT, lebar=0.02)
# kacamata pelindung
kotak("Kacamata", (0, 0.122, 1.682), (0.158, 0.028, 0.044), KACA, lebar=0.012)
for sg in (-1, 1):
    kotak("KacamataTangkai", (sg * 0.101, 0.07, 1.682), (0.012, 0.11, 0.014), HITAM, lebar=0.003)
# syal leher
silinder("SyalLeher", (0, 0.012, 1.525), 0.082, 0.088, 0.075, OLIVE, sisi=24, lebar=0.01)

# helm taktis: kubah olive, penyangga night-vision, rel samping, garis dan pelat warna tim
helm = bola("Helm", (0, 0.015, 1.695), (0.122, 0.133, 0.105), HELM)
bm = bmesh.new()
bm.from_mesh(helm.data)
bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 1.672), plane_no=(0, 0, 1),
                       clear_inner=True)
bm.to_mesh(helm.data)
bm.free()
silinder("HelmTepi", (0, 0.015, 1.676), 0.128, 0.122, 0.018, HELM, sisi=32, skala=(1, 1.07, 1), lebar=0.004)
kotak("PenyanggaNVG", (0, 0.138, 1.775), (0.07, 0.035, 0.05), HITAM, lebar=0.008)
kotak("PenyanggaNVG2", (0, 0.158, 1.752), (0.04, 0.03, 0.035), LOGAM, lebar=0.006)
for sg in (-1, 1):
    kotak("RelHelm", (sg * 0.128, 0.02, 1.705), (0.012, 0.14, 0.03), HITAM, lebar=0.004)
kotak("HelmGarisTim", (0, 0.0, 1.8), (0.034, 0.215, 0.012), TIM, lebar=0.004)
kotak("HelmPelatTim", (0, -0.133, 1.715), (0.09, 0.014, 0.05), TIM, lebar=0.005)

# headset dan mikrofon
for sg in (-1, 1):
    silinder("Headset", (sg * 0.112, 0.0, 1.655), 0.046, 0.046, 0.04, HITAM, rot=(0, 90, 0), sisi=20, lebar=0.006)
    silinder("HeadsetBantalan", (sg * 0.094, 0.0, 1.655), 0.04, 0.04, 0.012, BUSA, rot=(0, 90, 0), sisi=20, lebar=0.003)
silinder("MikLengan", (-0.1, 0.075, 1.64), 0.005, 0.005, 0.16, HITAM, rot=(80, 0, 15), sisi=8, lebar=0)
silinder("MikUjung", (-0.04, 0.147, 1.615), 0.01, 0.01, 0.02, HITAM, sisi=10, lebar=0)

# ------------------------------------------------------------------ perlengkapan
silinder("Sabuk", (0, 0.0, 1.02), 0.205, 0.205, 0.065, COYOTE_GELAP, sisi=32, skala=(1, 0.68, 1), lebar=0.006)
kotak("SabukGesper", (0, 0.143, 1.02), (0.07, 0.016, 0.05), LOGAM, lebar=0.005)
# plate carrier
cangkang("RompiDada", 1.335, 0.30, 0.228, 0.156, COYOTE, True, 0.024)
cangkang("RompiPunggung", 1.335, 0.30, 0.228, 0.156, COYOTE, False, 0.024)
for sg in (-1, 1):
    kotak("RompiTali", (sg * 0.145, 0.0, 1.535), (0.075, 0.2, 0.02), COYOTE, rot=(0, sg * -8, 0), lebar=0.006)
    kotak("RompiSisi", (sg * 0.232, 0.0, 1.17), (0.03, 0.2, 0.17), COYOTE_GELAP, lebar=0.008)
# kantong magasin
for x in (-0.085, 0.0, 0.085):
    kotak("KantongMagasin", (x, 0.205, 1.235), (0.072, 0.055, 0.125), COYOTE_GELAP, lebar=0.008)
    kotak("Magasin", (x, 0.208, 1.325), (0.048, 0.04, 0.045), HITAM, lebar=0.005)
    kotak("KantongPenutup", (x, 0.235, 1.265), (0.062, 0.012, 0.05), COYOTE, lebar=0.004)
# emblem dada, radio, lencana lengan
kotak("EmblemTim", (0, 0.192, 1.43), (0.17, 0.014, 0.085), TIM, lebar=0.005)
kotak("Radio", (0.155, 0.19, 1.40), (0.05, 0.04, 0.12), HITAM, lebar=0.008)
silinder("Antena", (0.165, 0.19, 1.54), 0.007, 0.005, 0.30, HITAM, sisi=8, lebar=0)
kotak("PTT", (-0.06, 0.2, 1.50), (0.04, 0.025, 0.05), HITAM, lebar=0.006)
for sg in (-1, 1):
    kotak("LencanaLengan", (sg * 0.355, 0.03, 1.255), (0.012, 0.075, 0.075), TIM, rot=(0, sg * 28, 0), lebar=0.003)
# ransel dengan tutup berwarna tim
kotak("Ransel", (0, -0.235, 1.27), (0.32, 0.16, 0.42), COYOTE, lebar=0.03)
kotak("RanselTutup", (0, -0.235, 1.50), (0.30, 0.17, 0.06), COYOTE, lebar=0.02)
kotak("RanselPelatTim", (0, -0.235, 1.534), (0.17, 0.11, 0.012), TIM, lebar=0.004)
kotak("RanselKantongBawah", (0, -0.31, 1.15), (0.24, 0.05, 0.2), COYOTE_GELAP, lebar=0.015)
for sg in (-1, 1):
    kotak("RanselSamping", (sg * 0.185, -0.235, 1.2), (0.05, 0.12, 0.25), COYOTE_GELAP, lebar=0.012)
# kantong sabuk dan holster paha kanan
for sg in (-1, 1):
    kotak("KantongSabuk", (sg * 0.215, 0.07, 1.0), (0.075, 0.1, 0.13), COYOTE_GELAP, lebar=0.01)
    kotak("KantongSabukBelakang", (sg * 0.11, -0.145, 1.0), (0.085, 0.07, 0.12), COYOTE_GELAP, lebar=0.01)
kotak("Holster", (0.235, 0.05, 0.78), (0.055, 0.12, 0.22), HITAM, lebar=0.012)
kotak("HolsterPistol", (0.235, 0.075, 0.86), (0.03, 0.1, 0.05), PISTOL, lebar=0.004)
kotak("HolsterTali", (0.19, 0.02, 0.84), (0.11, 0.1, 0.03), HITAM, lebar=0.006)
# saku celana, pelindung lutut, manset bot
for sg in (-1, 1):
    kotak("SakuPaha", (sg * 0.225, 0.0, 0.7), (0.05, 0.11, 0.17), CAMO, lebar=0.012, camo=True)
    kotak("SakuPahaTutup", (sg * 0.248, 0.0, 0.735), (0.012, 0.1, 0.07), CAMO, lebar=0.005, camo=True)
    kotak("PelindungSiku", (sg * 0.40, -0.06, 1.17), (0.075, 0.04, 0.09), OLIVE, rot=(0, 0, sg * 12), lebar=0.014)
    kotak("PelindungLutut", (sg * 0.13, 0.12, 0.535), (0.11, 0.045, 0.15), OLIVE, lebar=0.02)
    silinder("ManisetBot", (sg * 0.138, 0.0, 0.305), 0.098, 0.09, 0.05, COYOTE_GELAP, sisi=20, lebar=0.006)

# ukur: titik terendah dan tinggi total (harus kaki di z=0)
_z = [(o.matrix_world @ v.co).z for o in bpy.data.objects if o.type == "MESH" for v in o.data.vertices]
_xs = [(o.matrix_world @ v.co).x for o in bpy.data.objects if o.type == "MESH" for v in o.data.vertices]
print("UKUR zmin=%.3f zmax=%.3f xmin=%.3f xmax=%.3f" % (min(_z), max(_z), min(_xs), max(_xs)))

# ------------------------------------------------------------------ rangka
if bpy.context.object and bpy.context.object.mode != "OBJECT":
    bpy.ops.object.mode_set(mode="OBJECT")
arm_d = bpy.data.armatures.new("Rangka")
arm = baru("Rangka", arm_d)
aktifkan(arm)
bpy.ops.object.mode_set(mode="EDIT")
EB = arm_d.edit_bones


def tulang(nama, kepala, ekor, induk=None):
    t = EB.new(nama)
    t.head = Vector(kepala)
    t.tail = Vector(ekor)
    if induk:
        t.parent = EB[induk]
        t.use_connect = False
    return t


tulang("Akar", (0, 0, 0), (0, 0, 0.12))
tulang("Panggul", (0, 0, 0.98), (0, 0, 1.12), "Akar")
tulang("Perut", (0, 0, 1.12), (0, 0, 1.36), "Panggul")
tulang("Dada", (0, 0, 1.36), (0, 0, 1.52), "Perut")
tulang("Kepala", (0, 0.01, 1.52), (0, 0.02, 1.84), "Dada")
for sfx, sg in (("K", 1), ("N", -1)):
    T = TITIK[sg]
    tulang("LenganAtas_" + sfx, T["bahu"], T["siku"], "Dada")
    tulang("LenganBawah_" + sfx, T["siku"], T["pergel"], "LenganAtas_" + sfx)
    tulang("Tangan_" + sfx, T["pergel"], (T["tangan"][0] * 1.03, T["tangan"][1] + 0.08, T["tangan"][2] - 0.07), "LenganBawah_" + sfx)
    tulang("Paha_" + sfx, T["pinggul"], T["lutut"], "Panggul")
    tulang("Betis_" + sfx, T["lutut"], T["kaki_atas"], "Paha_" + sfx)
    tulang("Kaki_" + sfx, T["kaki_atas"], (sg * 0.138, 0.18, 0.01), "Betis_" + sfx)
bpy.ops.object.mode_set(mode="OBJECT")

aktifkan(badan)
arm.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.parent_set(type="ARMATURE_AUTO")

PETA = {"Kepala": "Kepala", "Hidung": "Kepala", "Telinga": "Kepala", "Telinga2": "Kepala", "Rahang": "Kepala",
        "Kacamata": "Kepala", "KacamataTangkai": "Kepala", "SyalLeher": "Kepala", "Helm": "Kepala", "HelmTepi": "Kepala",
        "PenyanggaNVG": "Kepala", "PenyanggaNVG2": "Kepala", "RelHelm": "Kepala", "HelmGarisTim": "Kepala",
        "HelmPelatTim": "Kepala", "Headset": "Kepala", "HeadsetBantalan": "Kepala", "MikLengan": "Kepala", "MikUjung": "Kepala",
        "Sabuk": "Panggul", "SabukGesper": "Panggul", "KantongSabuk": "Panggul", "KantongSabukBelakang": "Panggul",
        "RompiDada": "Dada", "RompiPunggung": "Dada", "RompiTali": "Dada", "RompiSisi": "Perut",
        "KantongMagasin": "Dada", "Magasin": "Dada", "KantongPenutup": "Dada", "EmblemTim": "Dada", "Radio": "Dada",
        "Antena": "Dada", "PTT": "Dada", "Ransel": "Dada", "RanselTutup": "Dada", "RanselPelatTim": "Dada",
        "RanselKantongBawah": "Dada", "RanselSamping": "Dada"}
for o in list(bpy.data.objects):
    if o.type != "MESH" or o == badan:
        continue
    n = o.name.split(".")[0]
    sisi = "K" if o.location.x > 0 else "N"
    if n == "LencanaLengan":
        t = "LenganAtas_" + sisi
    elif n in ("SakuPaha", "SakuPahaTutup", "PelindungLutut"):
        t = "Paha_" + sisi
    elif n == "ManisetBot":
        t = "Betis_" + sisi
    elif n in ("Holster", "HolsterPistol", "HolsterTali"):
        t = "Paha_K"
    elif n == "BukuJari":
        t = "Tangan_" + sisi
    elif n == "PelindungSiku":
        t = "LenganAtas_" + sisi
    else:
        t = PETA.get(n, "Dada")
    vg = o.vertex_groups.new(name=t)
    vg.add([v.index for v in o.data.vertices], 1.0, "REPLACE")
    md = o.modifiers.new("Rangka", "ARMATURE")
    md.object = arm
    o.parent = arm

# ------------------------------------------------------------------ animasi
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

aksi_baru("Diam-loop")
for fr in range(1, 50, 6):
    t = (fr - 1) / 48 * 2 * pi
    kunci(fr, {"Dada": [(X, -1.5 * sin(t))], "Kepala": [(X, 1.0 * sin(t))],
               "LenganAtas_K": [(X, 2 * sin(t))], "LenganAtas_N": [(X, -2 * sin(t))],
               "Panggul": [("geser", (0, 0, 0.004 * sin(t)))]})

aksi_baru("Jalan-loop")
for fr in range(1, 26, 2):
    ph = (fr - 1) / 24 * 2 * pi
    pose = {"Panggul": [("geser", (0, 0, 0.035 * abs(sin(ph)) - 0.02)), (Z, 5 * sin(ph))],
            "Perut": [(X, -5), (Z, -6 * sin(ph))],
            "Kepala": [(X, 3), (Z, 4 * sin(ph))]}
    for sfx, off in (("K", 0.0), ("N", pi)):
        p2 = ph + off
        pose["Paha_" + sfx] = [(X, 34 * sin(p2))]
        pose["Betis_" + sfx] = [(X, -max(0.0, 60 * cos(p2)) - 4)]
        pose["Kaki_" + sfx] = [(X, 12 * sin(p2 + 0.8) + max(0.0, 10 * cos(p2)))]
    pose["LenganAtas_K"] = [(X, 16 * sin(ph + pi))]
    pose["LenganAtas_N"] = [(X, 16 * sin(ph))]
    kunci(fr, pose)

# Serang: membidik dan menembak (dua lengan terangkat ke depan, sentakan balik), sekali main
aksi_baru("Serang")
TEMBAK = {1: (0, 0, 0), 6: (78, 0, -3), 8: (80, 4, -3), 10: (78, 0, -3), 13: (80, 4, -3), 16: (78, 0, -3), 22: (0, 0, 0)}
for fr, (naik, sentak, condong) in TEMBAK.items():
    kunci(fr, {"LenganAtas_K": [(X, naik + sentak)], "LenganAtas_N": [(X, naik * 0.85 + sentak)],
               "LenganBawah_K": [(X, -naik * 0.35)], "LenganBawah_N": [(X, -naik * 0.35)],
               "Dada": [(X, condong - sentak)], "Kepala": [(X, -condong * 1.5)],
               "Paha_K": [(X, 8 if naik else 0)], "Paha_N": [(X, -10 if naik else 0)]})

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
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [
        e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.render.resolution_x = 760
    scene.render.resolution_y = 900
    lantai = bpy.data.meshes.new("Lantai")
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=6)
    bm.to_mesh(lantai)
    bm.free()
    lo = baru("Lantai", lantai)
    lo.data.materials.append(mat("Tanah", (0.30, 0.38, 0.20), 1.0))
    w = bpy.data.worlds.new("Dunia")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.74, 0.88, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.45
    scene.world = w
    for nama, tipe, lok, rot, energi in [("Matahari", "SUN", (3, -4, 6), (50, 0, 35), 5.0), ("Isi", "SUN", (-4, 3, 3), (65, 0, -140), 0.7)]:
        l = bpy.data.lights.new(nama, tipe)
        l.energy = energi
        lo_ = baru(nama, l)
        lo_.location = lok
        lo_.rotation_euler = [math.radians(a) for a in rot]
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
    for nama, lok in [("depan34", (3.4, 5.2, 1.6)), ("depan", (0.0, 6.5, 1.1)), ("belakang34", (-3.6, -5.0, 1.9)),
                      ("samping", (6.4, 0.2, 1.3)), ("atas", (2.0, 3.2, 5.5))]:
        cam.location = lok
        scene.render.filepath = os.path.join(OUT, f"prajurit-{nama}.png")
        bpy.ops.render.render(write_still=True)
    print("RENDER_SELESAI", OUT)
