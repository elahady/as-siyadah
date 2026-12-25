"""Roziq (tokoh sentral) dari lembar acuan pemilik (docs/referensi-karakter/referensi-roziq.jpeg), dibentuk dan diberi
tekstur LANGSUNG dari gambar itu (metode baku, docs/METODE-MODEL-KARAKTER.md). Salinan nyai_ageng_pinatih.py; yang
berbeda: folder acuan, titik sendi, batas tas selempang, bobot lengan, dan warna tim. Siapkan data sekali dengan
`py -3.11 seni/blender/siapkan_acuan_roziq.py`, lalu:

  blender -b --factory-startup -P seni/blender/roziq.py -- --fbx <jalur absolut>/roziq.fbx --render <folder absolut>

Menghadap +Y (FBX diputar 180 derajat supaya menghadap +Z di Unity). Kanan karakter = +X (akhiran _K). Kaki di z=0.
Warna tim: puncak peci (permukaan badan sendiri diberi material WARNA_TIM, jadi tidak melayang saat animasi).
"""
import bpy, bmesh, math, sys, os, json
import numpy as np
from mathutils import Vector, Quaternion

ARGV = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = ARGV[ARGV.index("--render") + 1] if "--render" in ARGV else None
GLB = ARGV[ARGV.index("--glb") + 1] if "--glb" in ARGV else None
FBX = ARGV[ARGV.index("--fbx") + 1] if "--fbx" in ARGV else None   # untuk Unity
SEGIEMPAT = int(ARGV[ARGV.index("--segiempat") + 1]) if "--segiempat" in ARGV else 6800   # sasaran jumlah segiempat badan (6800 = model penuh, ~13,6 ribu segitiga)
GABUNG = "--gabung" in ARGV
TAJAM = float(ARGV[ARGV.index("--tajam") + 1]) if "--tajam" in ARGV else 14.0   # pangkat bobot proyeksi menurut normal; makin besar makin sempit zona campur   # FBX: gabung semua mesh jadi satu SkinnedMeshRenderer (2 submesh: Seragam dan WARNA_TIM)
SKRIP = next((sys.argv[i + 1] for i, a in enumerate(sys.argv) if a in ("-P", "--python")), None)
HERE = os.path.dirname(os.path.abspath(SKRIP)) if SKRIP else os.getcwd()
ACUAN = os.path.join(HERE, "acuan", "roziq")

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


TIM = mat("WARNA_TIM", (0.80, 0.10, 0.10), 0.85)


def aktifkan(o):
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


def terapkan(o):
    aktifkan(o)
    for m in list(o.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)


def baru(nama, mesh):
    o = bpy.data.objects.new(nama, mesh)
    scene.collection.objects.link(o)
    return o


def halus(o):
    for p in o.data.polygons:
        p.use_smooth = True


def kotak(nama, pos, ukuran, bahan, rot=(0, 0, 0), lebar=0.006):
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
    m = o.modifiers.new("Bevel", "BEVEL")
    m.width = lebar
    m.segments = 2
    terapkan(o)
    halus(o)
    return o


# ================================================================== 1. bentuk dari siluet
M = json.load(open(os.path.join(ACUAN, "metrik.json")))
S = M["skala"]
T = M["tampak"]
Z = np.load(os.path.join(ACUAN, "siluet.npz"))

VOX = 0.01
xs = np.arange(-0.60, 0.60, VOX) + VOX / 2
ys = np.arange(-0.45, 0.45, VOX) + VOX / 2
zs = np.arange(0.0, 1.85, VOX) + VOX / 2
nx, ny, nz = len(xs), len(ys), len(zs)


def ambil(mask, rows, cols):
    rows, cols = np.broadcast_arrays(rows, cols)
    r = np.round(rows).astype(int)
    c = np.round(cols).astype(int)
    ok = (r >= 0) & (r < mask.shape[0]) & (c >= 0) & (c < mask.shape[1])
    out = np.zeros(r.shape, bool)
    out[ok] = mask[r[ok], c[ok]]
    return out


d, sd, bk = T["depan"], T["samping"], T["belakang"]
# depan: kanan prajurit (+X) ada di kiri gambar; belakang: sebaliknya; samping: menghadap kanan (+Y ke kanan)
Fm = ambil(Z["depan"], (d["base"] - zs * S)[None, :], (d["pusat"] - xs * S)[:, None])        # (nx, nz)
Bm = ambil(Z["belakang"], (bk["base"] - zs * S)[None, :], (bk["pusat"] + xs * S)[:, None])    # (nx, nz)
Sm = ambil(Z["samping"], (sd["base"] - zs * S)[None, :], (sd["pusat"] + ys * S)[:, None])     # (ny, nz)

XX, ZZ = np.meshgrid(xs, zs, indexing="ij")
# titik sendi (meter), diukur dari gambar depan
LENGAN = [(0.19, 1.40), (0.305, 1.13), (0.405, 0.945), (0.435, 0.78)]      # bahu, siku, pergelangan, ujung jari (lengan lurus, pose A)
LENGAN_R = [0.080, 0.068, 0.048, 0.050]
LENGAN_Y = [-0.03, -0.01, 0.05, 0.085]


def zona_lengan(sg):
    P = np.array([(sg * x, z) for x, z in LENGAN])
    bd = np.full(XX.shape, 9.0)
    bt = np.zeros(XX.shape)
    for i in range(3):
        a, b = P[i], P[i + 1]
        ab = b - a
        ax_, az_ = XX - a[0], ZZ - a[1]
        u = np.clip((ax_ * ab[0] + az_ * ab[1]) / (ab @ ab), 0, 1)
        dist = np.hypot(ax_ - u * ab[0], az_ - u * ab[1])
        m_ = dist < bd
        bd[m_] = dist[m_]
        bt[m_] = i + u[m_]
    return bd, bt


dR, tR = zona_lengan(1)
dL, tL = zona_lengan(-1)
dist_l = np.where(XX >= 0, dR, dL)
t_l = np.where(XX >= 0, tR, tL)
zona = dist_l <= 0.115
r_t = np.interp(t_l, range(4), LENGAN_R)
yc_t = np.interp(t_l, range(4), LENGAN_Y)

badan3 = Fm[:, None, :] & Bm[:, None, :] & Sm[None, :, :]
# tas selempang (kanan) dan kantong sabuk menjorok sampai |x| ~0,32: batas badan lebih lebar di bawah 1,10 m
BATAS_X = np.where(ZZ < 1.10, 0.315, 0.255)
badan3 &= ~(zona & (np.abs(XX) > BATAS_X))[:, None, :]
# tas menonjol ke belakang di tampak samping: hanya sisi tas (x > 0,16) yang boleh sedalam itu, punggung jaket tidak
badan3 &= ~((XX < 0.16) & (ZZ > 0.72) & (ZZ < 1.20))[:, None, :] | (ys[None, :, None] >= -0.145)
lengan3 = (zona & Fm & Bm)[:, None, :] & (np.abs(ys[None, :, None] - yc_t[:, None, :]) <= r_t[:, None, :])
occ = badan3 | lengan3
# kepala dan peci dibulatkan (irisan siluet murni memberi penampang kotak, sehingga foto samping tampak sebagai "wajah kedua")
for k in np.where(zs > 1.53)[0]:
    ix, iy = np.where(occ[:, :, k])
    if len(ix) == 0:
        continue
    cx, cy = (xs[ix].min() + xs[ix].max()) / 2, (ys[iy].min() + ys[iy].max()) / 2
    ax_ = (xs[ix].max() - xs[ix].min() + VOX) / 2
    ay_ = (ys[iy].max() - ys[iy].min() + VOX) / 2
    occ[:, :, k] &= ((xs[:, None] - cx) / ax_) ** 2 + ((ys[None, :] - cy) / ay_) ** 2 <= 1.08
print("VOXEL terisi:", int(occ.sum()))


# bangun mesh: tetapkan pola belitan menurut sumbu dan arah
verts_idx = {}
vlist = []
faces = []


def vid(p):
    key = (int(p[0]), int(p[1]), int(p[2]))
    v = verts_idx.get(key)
    if v is None:
        v = len(vlist)
        verts_idx[key] = v
        vlist.append(key)
    return v


pad = np.pad(occ, 1)
BELIT = {  # (sumbu, arah): urutan sudut (da, db) pada bidang (a_, b_) agar normal keluar
    (0, 1): ((0, 0), (1, 0), (1, 1), (0, 1)),      # a=y,b=z: y x z = +x
    (0, -1): ((0, 0), (0, 1), (1, 1), (1, 0)),
    (1, 1): ((0, 0), (0, 1), (1, 1), (1, 0)),      # a=x,b=z: z x x = +y... (diatur: lihat uji normal)
    (1, -1): ((0, 0), (1, 0), (1, 1), (0, 1)),
    (2, 1): ((0, 0), (1, 0), (1, 1), (0, 1)),      # a=x,b=y: x x y = +z
    (2, -1): ((0, 0), (0, 1), (1, 1), (1, 0)),
}
for sumbu in range(3):
    for arah in (1, -1):
        n_ = np.roll(pad, -arah, axis=sumbu)
        buka = (pad & ~n_)[1:-1, 1:-1, 1:-1]
        idx = np.argwhere(buka)
        a_, b_ = [s for s in range(3) if s != sumbu]
        for ijk in idx:
            base = ijk.copy()
            if arah == 1:
                base[sumbu] += 1
            ids = []
            for da, db in BELIT[(sumbu, arah)]:
                v = base.copy()
                v[a_] += da
                v[b_] += db
                ids.append(vid(v))
            faces.append(ids)
print("VOXEL permukaan: titik", len(vlist), "muka", len(faces))
pos = [(xs[0] - VOX / 2 + p[0] * VOX, ys[0] - VOX / 2 + p[1] * VOX, zs[0] - VOX / 2 + p[2] * VOX) for p in vlist]
me = bpy.data.meshes.new("RoziqMesh")
me.from_pydata(pos, [], faces)
me.update()
badan = baru("Roziq", me)
bm = bmesh.new()
bm.from_mesh(me)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
bm.to_mesh(me)
bm.free()
# buang serpihan terlepas (potongan tusuk konde tipis yang tak tersambung ke badan); simpan pulau terbesar
bm = bmesh.new()
bm.from_mesh(me)
bm.verts.ensure_lookup_table()
tengok = [False] * len(bm.verts)
pulau = []
for v0 in bm.verts:
    if tengok[v0.index]:
        continue
    tengok[v0.index] = True
    tumpuk, grup = [v0], []
    while tumpuk:
        v_ = tumpuk.pop()
        grup.append(v_)
        for e_ in v_.link_edges:
            w_ = e_.other_vert(v_)
            if not tengok[w_.index]:
                tengok[w_.index] = True
                tumpuk.append(w_)
    pulau.append(grup)
pulau.sort(key=len, reverse=True)
print("PULAU:", len(pulau), "ukuran terbesar", len(pulau[0]), "dibuang:", [len(g) for g in pulau[1:]][:12])
if len(pulau) > 1:
    bmesh.ops.delete(bm, geom=[v_ for g in pulau[1:] for v_ in g], context="VERTS")
bm.to_mesh(me)
bm.free()
aktifkan(badan)
bpy.ops.object.shade_smooth()

# haluskan tangga voxel, lalu sederhanakan
ls = badan.modifiers.new("Haluskan", "LAPLACIANSMOOTH")
ls.iterations = 28
ls.lambda_factor = 0.6
ls.use_volume_preserve = True
terapkan(badan)
sasaran = SEGIEMPAT
dm = badan.modifiers.new("Sederhana", "DECIMATE")
dm.ratio = min(1.0, sasaran / max(1, len(badan.data.polygons)))
terapkan(badan)
bm = bmesh.new()
bm.from_mesh(badan.data)
bmesh.ops.triangulate(bm, faces=bm.faces)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
bm.to_mesh(badan.data)
bm.free()
halus(badan)
print("MODEL segitiga:", len(badan.data.polygons))
zmin = min(v.co.z for v in badan.data.vertices)
print("UKUR zmin=%.3f zmax=%.3f" % (zmin, max(v.co.z for v in badan.data.vertices)))

# ================================================================== 2. tekstur: proyeksi tiga tampak lalu bake
aktifkan(badan)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.004)
bpy.ops.object.mode_set(mode="OBJECT")

ATLAS = 2048
atlas = bpy.data.images.new("RoziqAtlas", ATLAS, ATLAS, alpha=False)
mp = bpy.data.materials.new("Proyeksi")
mp.use_nodes = True
nt = mp.node_tree
for n_ in list(nt.nodes):
    if n_.type != "OUTPUT_MATERIAL":
        nt.nodes.remove(n_)
keluar = nt.nodes["Material Output"]
prin = nt.nodes.new("ShaderNodeBsdfPrincipled")
nt.links.new(prin.outputs["BSDF"], keluar.inputs["Surface"])
geo = nt.nodes.new("ShaderNodeNewGeometry")
pos_ = nt.nodes.new("ShaderNodeSeparateXYZ")
nt.links.new(geo.outputs["Position"], pos_.inputs["Vector"])
nor_ = nt.nodes.new("ShaderNodeSeparateXYZ")
nt.links.new(geo.outputs["Normal"], nor_.inputs["Vector"])


def mat_node(op, a=None, b=None, c=None, nilai=None):
    n_ = nt.nodes.new("ShaderNodeMath")
    n_.operation = op
    if a is not None:
        (nt.links.new(a, n_.inputs[0]) if not isinstance(a, (int, float)) else n_.inputs[0].__setattr__("default_value", a))
    if b is not None:
        (nt.links.new(b, n_.inputs[1]) if not isinstance(b, (int, float)) else n_.inputs[1].__setattr__("default_value", b))
    if c is not None:
        (nt.links.new(c, n_.inputs[2]) if not isinstance(c, (int, float)) else n_.inputs[2].__setattr__("default_value", c))
    return n_.outputs[0]


def proyeksi(nama_gambar, info, sumbu_u, kali_u, sumbu_v="Z"):
    img = bpy.data.images.load(os.path.join(ACUAN, nama_gambar + ".png"))
    img.colorspace_settings.name = "sRGB"
    W, H = info["w"], info["h"]
    u = mat_node("MULTIPLY_ADD", pos_.outputs[sumbu_u], kali_u * S / W, (info["pusat"] / W))
    v = mat_node("MULTIPLY_ADD", pos_.outputs[sumbu_v], S / H, 1.0 - info["base"] / H)
    kom = nt.nodes.new("ShaderNodeCombineXYZ")
    nt.links.new(u, kom.inputs["X"])
    nt.links.new(v, kom.inputs["Y"])
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.extension = "EXTEND"
    tex.interpolation = "Linear"
    nt.links.new(kom.outputs["Vector"], tex.inputs["Vector"])
    return tex.outputs["Color"]


c_depan = proyeksi("depan", d, "X", -1.0)
c_belakang = proyeksi("belakang", bk, "X", 1.0)
c_samping_lengan = proyeksi("samping", sd, "Y", 1.0)
c_samping_badan = proyeksi("samping_badan", sd, "Y", 1.0)


def di_lengan(p):
    sg = 1 if p.x >= 0 else -1
    for i in range(3):
        a_ = Vector((sg * LENGAN[i][0], LENGAN[i][1]))
        ab = Vector((sg * LENGAN[i + 1][0], LENGAN[i + 1][1])) - a_
        q = Vector((p.x, p.z))
        u_ = max(0.0, min(1.0, (q - a_).dot(ab) / ab.dot(ab)))
        if (q - (a_ + ab * u_)).length <= LENGAN_R[i] + 0.012 and abs(p.x) > 0.21:
            return True
    return False


tanda = badan.data.attributes.new("lengan", "FLOAT", "POINT")
tanda.data.foreach_set("value", [1.0 if di_lengan(v.co) else 0.0 for v in badan.data.vertices])
atr = nt.nodes.new("ShaderNodeAttribute")
atr.attribute_name = "lengan"
mix0 = nt.nodes.new("ShaderNodeMix")
mix0.data_type = "RGBA"
nt.links.new(atr.outputs["Fac"], mix0.inputs["Factor"])
nt.links.new(c_samping_badan, mix0.inputs["A"])
nt.links.new(c_samping_lengan, mix0.inputs["B"])
c_samping = mix0.outputs["Result"]
ny_ = nor_.outputs["Y"]
nx_ = nor_.outputs["X"]
EPS = 1e-5      # 0,03 (skrip lain) membuat permukaan miring mencampur tiga foto sama rata: tampak "tembus"/bertumpuk
w_d = mat_node("ADD", mat_node("POWER", mat_node("MAXIMUM", ny_, 0.0), TAJAM), EPS)
w_b = mat_node("ADD", mat_node("POWER", mat_node("MAXIMUM", mat_node("MULTIPLY", ny_, -1.0), 0.0), TAJAM), EPS)
w_s = mat_node("ADD", mat_node("POWER", mat_node("ABSOLUTE", nx_), TAJAM), EPS)
# kepala: foto samping hanya dipakai di sisi yang benar-benar menghadap samping, supaya tidak muncul "wajah kedua"
kepala_ = mat_node("GREATER_THAN", pos_.outputs["Z"], 1.53)
miring = mat_node("GREATER_THAN", mat_node("ABSOLUTE", ny_), 0.70)
w_s = mat_node("MULTIPLY", w_s, mat_node("SUBTRACT", 1.0, mat_node("MULTIPLY", kepala_, miring)))
w_d = mat_node("ADD", w_d, mat_node("MULTIPLY", kepala_, mat_node("GREATER_THAN", ny_, 0.70)))
w_b = mat_node("ADD", w_b, mat_node("MULTIPLY", kepala_, mat_node("LESS_THAN", ny_, -0.70)))
f1 = mat_node("DIVIDE", w_b, mat_node("ADD", w_d, w_b))
mix1 = nt.nodes.new("ShaderNodeMix")
mix1.data_type = "RGBA"
nt.links.new(f1, mix1.inputs["Factor"])
nt.links.new(c_depan, mix1.inputs["A"])
nt.links.new(c_belakang, mix1.inputs["B"])
f2 = mat_node("DIVIDE", w_s, mat_node("ADD", mat_node("ADD", w_d, w_b), w_s))
mix2 = nt.nodes.new("ShaderNodeMix")
mix2.data_type = "RGBA"
nt.links.new(f2, mix2.inputs["Factor"])
nt.links.new(mix1.outputs["Result"], mix2.inputs["A"])
nt.links.new(c_samping, mix2.inputs["B"])
nt.links.new(mix2.outputs["Result"], prin.inputs["Base Color"])
tujuan = nt.nodes.new("ShaderNodeTexImage")
tujuan.image = atlas
nt.nodes.active = tujuan
tujuan.select = True
badan.data.materials.clear()
badan.data.materials.append(mp)

scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 1
aktifkan(badan)
bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"}, margin=10, margin_type="EXTEND")
atlas.pack()
print("BAKE selesai")

mf = bpy.data.materials.new("Seragam")
mf.use_nodes = True
b2 = mf.node_tree.nodes["Principled BSDF"]
t2 = mf.node_tree.nodes.new("ShaderNodeTexImage")
t2.image = atlas
mf.node_tree.links.new(t2.outputs["Color"], b2.inputs["Base Color"])
b2.inputs["Roughness"].default_value = 0.9
badan.data.materials.clear()
badan.data.materials.append(mf)

# ================================================================== 3. warna tim (puncak peci, terlihat dari atas)
badan.data.materials.append(TIM)
puncak = max(v.co.z for v in badan.data.vertices)
# iris mesh mendatar dulu supaya tepi warna tim rata, bukan bergerigi mengikuti segitiga
batas = puncak - 0.028
bm = bmesh.new()
bm.from_mesh(badan.data)
bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, batas), plane_no=(0, 0, 1))
bmesh.ops.triangulate(bm, faces=bm.faces)
bm.to_mesh(badan.data)
bm.free()
halus(badan)
n_tim = 0
for p in badan.data.polygons:
    c = p.center
    if c.z > batas:
        p.material_index = 1
        n_tim += 1
print("TIM muka:", n_tim, "puncak %.3f" % puncak)

# ================================================================== 4. rangka dan animasi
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
tulang("Panggul", (0, 0, 0.92), (0, 0, 1.06), "Akar")
tulang("Perut", (0, 0, 1.06), (0, 0, 1.28), "Panggul")
tulang("Dada", (0, 0, 1.28), (0, 0, 1.52), "Perut")
tulang("Kepala", (0, 0.0, 1.52), (0, 0.0, 1.82), "Dada")
KAKI = [(0.095, 0.92), (0.125, 0.52), (0.17, 0.17)]
for sfx, sg in (("K", 1), ("N", -1)):
    P = [(sg * x, 0.0 + y_, z) for (x, z), y_ in zip(LENGAN, LENGAN_Y)]
    tulang("LenganAtas_" + sfx, P[0], P[1], "Dada")
    tulang("LenganBawah_" + sfx, P[1], P[2], "LenganAtas_" + sfx)
    tulang("Tangan_" + sfx, P[2], P[3], "LenganBawah_" + sfx)
    tulang("Paha_" + sfx, (sg * KAKI[0][0], 0, KAKI[0][1]), (sg * KAKI[1][0], 0.01, KAKI[1][1]), "Panggul")
    tulang("Betis_" + sfx, (sg * KAKI[1][0], 0.01, KAKI[1][1]), (sg * KAKI[2][0], 0, KAKI[2][1]), "Paha_" + sfx)
    tulang("Kaki_" + sfx, (sg * KAKI[2][0], 0, KAKI[2][1]), (sg * 0.19, 0.13, 0.03), "Betis_" + sfx)
bpy.ops.object.mode_set(mode="OBJECT")

aktifkan(badan)
arm.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.parent_set(type="ARMATURE_AUTO")
def grup_kosong():
    terpakai = {x.group for v in badan.data.vertices for x in v.groups}
    return [g.name for g in badan.vertex_groups if g.index not in terpakai]


kosong = grup_kosong()
print("BOBOT otomatis: grup", len(badan.vertex_groups), "kosong:", kosong)

# cadangan: bobot berdasarkan jarak ke ruas tulang (selalu berhasil); jari-jari pengaruh menurut jenis tulang
if kosong or len(badan.vertex_groups) < 15:
    PENGARUH = {"Akar": 0.0, "Panggul": 0.22, "Perut": 0.22, "Dada": 0.24, "Kepala": 0.16}
    for g in list(badan.vertex_groups):
        badan.vertex_groups.remove(g)
    ruas = {}
    for b_ in arm_d.bones:
        ruas[b_.name] = (Vector(b_.head_local), Vector(b_.tail_local))
        badan.vertex_groups.new(name=b_.name)
    MAKS = 4
    for v in badan.data.vertices:
        p = v.co
        kandidat = []
        for nama, (h, t) in ruas.items():
            r = PENGARUH.get(nama, 0.11)
            if r <= 0:
                continue
            ab = t - h
            u = max(0.0, min(1.0, (p - h).dot(ab) / max(ab.dot(ab), 1e-9)))
            dist = (p - (h + ab * u)).length
            w = max(0.0, 1.0 - dist / r) ** 2
            if nama.startswith(("LenganAtas", "LenganBawah", "Tangan")):
                # lengan hanya memengaruhi titik di luar sisi badan, supaya rompi tidak tertarik saat lengan diangkat
                w *= max(0.0, min(1.0, (abs(p.x) - 0.18) / 0.17))
            kandidat.append((w, dist, nama))
        kandidat.sort(reverse=True)
        pilih = [k for k in kandidat if k[0] > 1e-4][:MAKS]
        if not pilih:                                 # di luar semua pengaruh: tulang terdekat
            pilih = [(1.0, 0, min(kandidat, key=lambda k: k[1])[2] if kandidat else "Dada")]
        tot = sum(k[0] for k in pilih)
        for w, _, nama in pilih:
            badan.vertex_groups[nama].add([v.index], w / tot, "REPLACE")
    print("BOBOT jarak: grup kosong:", grup_kosong())

# tas, kantong, dan jaket di samping pinggang tidak boleh ikut lengan: buang bobot lengan dari titik yang jauh dari sumbu lengan
def jarak_lengan(p):
    sg = 1 if p.x >= 0 else -1
    terbaik = 9.0
    for i in range(3):
        a_ = Vector((sg * LENGAN[i][0], LENGAN[i][1]))
        ab = Vector((sg * LENGAN[i + 1][0], LENGAN[i + 1][1])) - a_
        q = Vector((p.x, p.z))
        u_ = max(0.0, min(1.0, (q - a_).dot(ab) / ab.dot(ab)))
        terbaik = min(terbaik, (q - (a_ + ab * u_)).length - LENGAN_R[i])
    return terbaik


LENGAN_GRUP = {g.index for g in badan.vertex_groups if g.name.startswith(("LenganAtas", "LenganBawah", "Tangan"))}
n_lepas = 0
for v in badan.data.vertices:
    if v.co.z > 1.25 or (jarak_lengan(v.co) <= 0.02 and abs(v.co.x) > 0.29):
        continue
    buang = [x.group for x in v.groups if x.group in LENGAN_GRUP]
    if not buang:
        continue
    for gi in buang:
        badan.vertex_groups[gi].remove([v.index])
    tot = sum(x.weight for x in v.groups)
    if tot < 1e-4:
        badan.vertex_groups["Perut" if v.co.z > 1.06 else "Panggul"].add([v.index], 1.0, "REPLACE")
    else:
        for gi, w_ in [(x.group, x.weight) for x in v.groups]:
            badan.vertex_groups[gi].add([v.index], w_ / tot, "REPLACE")
    n_lepas += 1
print("BOBOT lengan dilepas dari titik:", n_lepas)

# tas (kanan) dan kantong (kiri) benda kaku: seluruhnya ikut Panggul, kalau tidak robek ditarik paha dan lengan saat berjalan
n_tas = 0
for v in badan.data.vertices:
    p = v.co
    tas = p.x > 0.17 and 0.74 < p.z < 1.16 and jarak_lengan(p) > 0.008
    kantong = p.x < -0.17 and 0.82 < p.z < 1.10 and jarak_lengan(p) > 0.008
    if not (tas or kantong):
        continue
    for gi in [x.group for x in v.groups]:
        badan.vertex_groups[gi].remove([v.index])
    badan.vertex_groups["Panggul"].add([v.index], 1.0, "REPLACE")
    n_tas += 1
print("BOBOT tas dan kantong:", n_tas)

for o in list(bpy.data.objects):
    if o.type != "MESH" or o == badan:
        continue
    n = o.name
    t = "Dada"      # potongan warna tim ada di bahu
    vg = o.vertex_groups.new(name=t)
    vg.add([v.index for v in o.data.vertices], 1.0, "REPLACE")
    md = o.modifiers.new("Rangka", "ARMATURE")
    md.object = arm
    o.parent = arm

FPS = 24
scene.render.fps = FPS
aktifkan(arm)
bpy.ops.object.mode_set(mode="POSE")
PB = arm.pose.bones
for pb in PB:
    pb.rotation_mode = "QUATERNION"
LOK = {pb.name: arm_d.bones[pb.name].matrix_local.to_3x3() for pb in PB}


def putar(nama, sumbu, derajat):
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


X, ZA = (1, 0, 0), (0, 0, 1)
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
    pose = {"Panggul": [("geser", (0, 0, 0.035 * abs(sin(ph)) - 0.02)), (ZA, 5 * sin(ph))],
            "Perut": [(X, -5), (ZA, -6 * sin(ph))], "Kepala": [(X, 3), (ZA, 4 * sin(ph))]}
    for sfx, off in (("K", 0.0), ("N", pi)):
        p2 = ph + off
        pose["Paha_" + sfx] = [(X, 24 * sin(p2))]      # jaket selutut: ayunan lebih kecil dari Warga (34)
        pose["Betis_" + sfx] = [(X, -max(0.0, 60 * cos(p2)) - 4)]
        pose["Kaki_" + sfx] = [(X, 12 * sin(p2 + 0.8) + max(0.0, 10 * cos(p2)))]
    pose["LenganAtas_K"] = [(X, 16 * sin(ph + pi))]
    pose["LenganAtas_N"] = [(X, 16 * sin(ph))]
    kunci(fr, pose)

aksi_baru("Serang")
# sikap menembak yang aman bagi model satu badan: badan memutar dan menyentak, lengan hanya menekuk sedikit
# (mengangkat lengan tinggi melar kulit di ketiak karena hull tidak punya rongga ketiak)
for fr, (putar_b, sentak, bungkuk, tekuk) in {1: (0, 0, 0, 0), 5: (-12, 0, 4, 14), 8: (-14, 6, 2, 18), 11: (-12, 0, 4, 14),
                                              14: (-14, 6, 2, 18), 17: (-12, 0, 4, 14), 22: (0, 0, 0, 0)}.items():
    kunci(fr, {"Perut": [(ZA, putar_b), (X, bungkuk)], "Dada": [(ZA, putar_b * 0.5), (X, -sentak)],
               "Kepala": [(ZA, -putar_b * 0.8), (X, -bungkuk)],
               "LenganAtas_K": [(X, tekuk * 0.6)], "LenganAtas_N": [(X, tekuk * 0.5)],
               "LenganBawah_K": [(X, tekuk)], "LenganBawah_N": [(X, tekuk * 0.9)],
               "Paha_K": [(X, 10 if putar_b else 0)], "Paha_N": [(X, -12 if putar_b else 0)],
               "Panggul": [("geser", (0, -0.01 * sentak / 6.0, 0))]})

aksi_baru("Mati")
# Roboh ke depan = putar -90 derajat pada kaki: dada (+Y) jadi bawah, ransel jadi atas. Dua perbaikan (25 Des 2026, ditemukan
# serentak oleh beberapa karakter dan diukur di FBX): (1) MATI_TURUN mengangkat badan kira-kira setebal dada supaya tidak
# tenggelam; (2) lengan diayun ke BELAKANG (negatif): pada badan telungkup ayunan maju berarti ke bawah dan tangan menembus
# lantai. Ukur dengan titik terendah mesh pada bingkai 26 (harus ~0, bukan -0,3 sampai -0,7 seperti klip lama).
MATI_TURUN = 0.16
for fr, (sudut, turun, lutut) in {1: (0, 0, 0), 6: (-8, -0.02, 25), 14: (-60, MATI_TURUN * 0.25, 40), 22: (-90, MATI_TURUN, 8),
                                  26: (-90, MATI_TURUN, 0)}.items():
    kunci(fr, {"Akar": [(X, sudut), ("geser", (0, 0, turun))], "Paha_K": [(X, lutut)], "Paha_N": [(X, lutut * 0.6)],
               "Betis_K": [(X, -lutut * 1.4)], "LenganAtas_K": [(X, -30 if fr > 5 else 0)],
               "LenganAtas_N": [(X, -40 if fr > 5 else 0)], "Kepala": [(X, 20 if fr > 8 else 0)]})

bpy.ops.object.mode_set(mode="OBJECT")
ad = arm.animation_data
ad.action = None
for nama, a in aksi.items():
    a.use_fake_user = True
    tr = ad.nla_tracks.new()
    tr.name = nama
    tr.strips.new(nama, int(a.frame_range[0]), a)
scene.frame_set(1)

# ================================================================== 5. ekspor dan pratinjau
if GLB:
    os.makedirs(os.path.dirname(GLB), exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.gltf(filepath=GLB, export_format="GLB", use_selection=True, export_apply=False,
                              export_animations=True, export_animation_mode="NLA_TRACKS", export_force_sampling=True,
                              export_yup=True, export_materials="EXPORT")
    print("GLB_SELESAI", GLB)

if FBX:
    # Unity: eksportir FBX Blender memetakan sumbu "depan" Blender (+Y) ke depan FBX, dan Unity memasang depan FBX
    # ke -Z. Model ini menghadap +Y (konvensi glTF/Godot), jadi tanpa perbaikan ia MENGHADAP -Z di Unity; mengubah
    # axis_forward tidak membantu (Unity membaca sumbu depan yang dideklarasikan berkas, hasilnya tetap sama).
    # Perbaikan yang diuji (24 Des 2026): putar objek akar (rangka; mesh adalah anaknya) 180 derajat pada sumbu Z
    # sebelum ekspor, sehingga di Unity model menghadap +Z pada rotasi identitas. Sesudah ekspor putaran dikembalikan.
    from mathutils import Matrix
    if GABUNG:
        bpy.ops.object.select_all(action="DESELECT")
        for o in scene.objects:
            if o.type == "MESH":
                o.select_set(True)
        bpy.context.view_layer.objects.active = badan
        bpy.ops.object.join()
    akar_objek = [o for o in scene.objects if o.parent is None and o.type in {"ARMATURE", "MESH"}]
    for o in akar_objek:
        o.matrix_world = Matrix.Rotation(math.pi, 4, "Z") @ o.matrix_world
    bpy.context.view_layer.update()
    os.makedirs(os.path.dirname(FBX), exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=FBX, use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False,
                             bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
                             axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL",
                             path_mode="COPY", embed_textures=True, mesh_smooth_type="FACE")
    for o in akar_objek:
        o.matrix_world = Matrix.Rotation(-math.pi, 4, "Z") @ o.matrix_world
    print("FBX_SELESAI", FBX)

AWALAN = ARGV[ARGV.index("--awalan") + 1] if "--awalan" in ARGV else "pilot-roziq"
ANIM = ARGV[ARGV.index("--anim") + 1] if "--anim" in ARGV else None   # "Nama:bingkai", hanya untuk pratinjau
if ANIM:
    nm, fr_ = ANIM.split(":")
    ad.use_nla = False
    ad.action = aksi[nm]
    scene.frame_set(int(fr_))
    bpy.context.view_layer.update()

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
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    scene.world = w
    for nama, tipe, lok, rot, energi in [("Matahari", "SUN", (3, -4, 6), (50, 0, 35), 4.0), ("Isi", "SUN", (-4, 3, 3), (65, 0, -140), 1.0)]:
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
        scene.render.filepath = os.path.join(OUT, f"{AWALAN}-{nama}.png")
        bpy.ops.render.render(write_still=True)
    print("RENDER_SELESAI", OUT)
