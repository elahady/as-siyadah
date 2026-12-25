"""Medis (Field Medic) dari lembar acuan pemilik (docs/referensi-karakter/referensi-medis.jpeg), dibentuk dan diberi
tekstur LANGSUNG dari gambar itu, dengan metode baku yang sama seperti prajurit.py (docs/METODE-MODEL-KARAKTER.md).
Siapkan data sekali dengan `py -3.11 seni/blender/siapkan_acuan_medis.py`, lalu:

  blender -b --factory-startup -P seni/blender/medis.py -- --fbx <jalur absolut>/Models/Medis/medis.fbx --render <jalur absolut>/docs/grafis

Bedanya dengan prajurit.py: membaca acuan/medis/, titik sendi diukur dari gambar depan/samping Medis, dan potongan
warna tim ada di puncak helm dan tutup tas punggung (atas dan punggung); simbol medis putih di acuan tidak disentuh.
Menghadap +Y. Kanan Medis = +X (akhiran _K). Tinggi 1,80 m, kaki di z=0. Opsi pratinjau: --awalan, --anim Nama:bingkai.
"""
import bpy, bmesh, math, sys, os, json
import numpy as np
from mathutils import Vector, Quaternion

ARGV = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = ARGV[ARGV.index("--render") + 1] if "--render" in ARGV else None
GLB = ARGV[ARGV.index("--glb") + 1] if "--glb" in ARGV else None
FBX = ARGV[ARGV.index("--fbx") + 1] if "--fbx" in ARGV else None   # untuk Unity
SEGIEMPAT = int(ARGV[ARGV.index("--segiempat") + 1]) if "--segiempat" in ARGV else 6800   # sasaran jumlah segiempat badan (6800 = model penuh, ~13,6 ribu segitiga)
GABUNG = "--gabung" in ARGV   # FBX: gabung semua mesh jadi satu SkinnedMeshRenderer (2 submesh: Seragam dan WARNA_TIM)
SKRIP = next((sys.argv[i + 1] for i, a in enumerate(sys.argv) if a in ("-P", "--python")), None)
HERE = os.path.dirname(os.path.abspath(SKRIP)) if SKRIP else os.getcwd()
ACUAN = os.path.join(HERE, "acuan", "medis")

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
LENGAN = [(0.205, 1.38), (0.345, 1.13), (0.425, 0.98), (0.445, 0.80)]
LENGAN_R = [0.085, 0.072, 0.060, 0.052]
LENGAN_Y = [-0.04, -0.025, 0.035, 0.08]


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
badan3 &= ~(zona & (np.abs(XX) > 0.235))[:, None, :]
lengan3 = (zona & Fm & Bm)[:, None, :] & (np.abs(ys[None, :, None] - yc_t[:, None, :]) <= r_t[:, None, :])
occ = badan3 | lengan3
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
me = bpy.data.meshes.new("MedisMesh")
me.from_pydata(pos, [], faces)
me.update()
badan = baru("Medis", me)
bm = bmesh.new()
bm.from_mesh(me)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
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
atlas = bpy.data.images.new("MedisAtlas", ATLAS, ATLAS, alpha=False)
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
c_samping = proyeksi("samping", sd, "Y", 1.0)
ny_ = nor_.outputs["Y"]
nx_ = nor_.outputs["X"]
EPS = 0.03
w_d = mat_node("ADD", mat_node("POWER", mat_node("MAXIMUM", ny_, 0.0), 8.0), EPS)
w_b = mat_node("ADD", mat_node("POWER", mat_node("MAXIMUM", mat_node("MULTIPLY", ny_, -1.0), 0.0), 8.0), EPS)
w_s = mat_node("ADD", mat_node("POWER", mat_node("ABSOLUTE", nx_), 8.0), EPS)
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

# ================================================================== 3. warna tim (potongan kecil, terlihat dari atas)


def tinggi_di(x0, x1, y0, y1):
    """z tertinggi voxel pada jendela (meter)."""
    ix = (xs >= x0) & (xs <= x1)
    iy = (ys >= y0) & (ys <= y1)
    sub = occ[np.ix_(ix, iy)].any(axis=(0, 1))
    return float(zs[np.where(sub)[0].max()] + VOX / 2) if sub.any() else None


def depan_di(z, x0, x1):
    iz = int(z / VOX)
    ix = (xs >= x0) & (xs <= x1)
    sub = occ[ix, :, iz].any(axis=0)
    return float(ys[np.where(sub)[0].max()] + VOX / 2)


def belakang_di(z, x0, x1):
    iz = int(z / VOX)
    ix = (xs >= x0) & (xs <= x1)
    sub = occ[ix, :, iz].any(axis=0)
    return float(ys[np.where(sub)[0].min()] - VOX / 2)


z_helm = tinggi_di(-0.05, 0.05, -0.12, 0.20)
y_helm = (depan_di(z_helm - 0.06, -0.05, 0.05) + belakang_di(z_helm - 0.06, -0.05, 0.05)) / 2
print("TITIK z_helm=%.3f y_helm=%.3f" % (z_helm, y_helm))


def lapis(nama, profil, lebar, nx, luar, batas, jarak=0.003):
    """Potongan WARNA_TIM berupa kulit tipis yang menempel di permukaan badan. `profil` = garis (y, z) di bidang samping,
    sedikit di luar permukaan; dari situ dibuat jaring selebar `lebar` (arah X), lalu setiap titik dipindah ke titik
    permukaan badan terdekat (Shrinkwrap NEAREST_SURFACEPOINT, jarak `jarak`). Titik yang harus pindah lebih dari `batas`
    meter (jatuh di luar tepi bentuk) dibuang beserta mukanya. Hasilnya mengikuti lengkung helm dan tas, tepinya rapi,
    tanpa kotak datar yang melayang. Material WARNA_TIM, tanpa tekstur. `luar` = arah luar (y, z) untuk menghadapkan normal."""
    pts = [profil[0]]
    for q in profil[1:]:                      # pecah ruas jadi <= 0,01 m
        p0 = pts[-1]
        n = max(1, int(math.hypot(q[0] - p0[0], q[1] - p0[1]) / 0.01))
        for k in range(1, n + 1):
            pts.append((p0[0] + (q[0] - p0[0]) * k / n, p0[1] + (q[1] - p0[1]) * k / n))
    bm = bmesh.new()
    xs_ = [-lebar / 2 + lebar * i / nx for i in range(nx + 1)]
    baris = [[bm.verts.new((x_, y_, z_)) for x_ in xs_] for (y_, z_) in pts]
    for r in range(len(baris) - 1):
        for c in range(nx):
            bm.faces.new((baris[r][c], baris[r][c + 1], baris[r + 1][c + 1], baris[r + 1][c]))
    bm.faces.ensure_lookup_table()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    nrm = sum((f.normal for f in bm.faces), Vector()).normalized()
    if nrm.y * luar[0] + nrm.z * luar[1] < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    me_ = bpy.data.meshes.new(nama)
    bm.to_mesh(me_)
    bm.free()
    o = baru(nama, me_)
    o.data.materials.append(TIM)
    asal = [v.co.copy() for v in o.data.vertices]
    aktifkan(o)
    sw = o.modifiers.new("Tempel", "SHRINKWRAP")
    sw.target = badan
    sw.wrap_method = "NEAREST_SURFACEPOINT"
    sw.offset = jarak
    terapkan(o)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.verts.ensure_lookup_table()
    buang = [v for v in bm.verts if (v.co - asal[v.index]).length > batas]
    bmesh.ops.delete(bm, geom=buang, context="VERTS")
    bm.to_mesh(o.data)
    bm.free()
    print("LAPIS %s: titik %d (dibuang %d)" % (nama, len(o.data.vertices), len(buang)))
    halus(o)
    return o


# acuan: garis biru memanjang di puncak helm (lebar ~0,11 m) dan tutup tas biru yang menutup bagian atas dan punggung tas.
# Simbol medis putih tidak disentuh.
R_H, ZC_H = 0.20, z_helm - 0.17
busur = [(y_helm + R_H * math.sin(math.radians(t)), ZC_H + R_H * math.cos(math.radians(t))) for t in range(-90, 81, 10)]
lapis("HelmPuncakTim", busur, 0.11, 6, (0, 1), 0.07)
# tas: profil dari punggung tas (z 1,31 ke atas) lalu menyusuri atas tas ke depan, 3 cm di luar permukaan
prof = []
for z_ in (1.31, 1.35, 1.40, 1.44):
    prof.append((belakang_di(z_, -0.10, 0.10) - 0.03, z_))
for y_ in (-0.33, -0.30, -0.27, -0.24, -0.21, -0.19):
    zt = tinggi_di(-0.10, 0.10, y_ - 0.005, y_ + 0.005)
    prof.append((y_, zt + 0.03))
print("PROFIL tas:", [(round(a_, 3), round(b_, 3)) for a_, b_ in prof])
lapis("RanselTutupTim", prof, 0.25, 10, (-1, 1), 0.07)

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
tulang("Panggul", (0, 0, 0.90), (0, 0, 1.05), "Akar")
tulang("Perut", (0, 0, 1.05), (0, 0, 1.26), "Panggul")
tulang("Dada", (0, 0, 1.26), (0, 0, 1.50), "Perut")
tulang("Kepala", (0, 0.0, 1.50), (0, 0.0, 1.82), "Dada")
KAKI = [(0.105, 0.90), (0.13, 0.50), (0.165, 0.21)]
for sfx, sg in (("K", 1), ("N", -1)):
    P = [(sg * x, 0.0 + y_, z) for (x, z), y_ in zip(LENGAN, LENGAN_Y)]
    tulang("LenganAtas_" + sfx, P[0], P[1], "Dada")
    tulang("LenganBawah_" + sfx, P[1], P[2], "LenganAtas_" + sfx)
    tulang("Tangan_" + sfx, P[2], P[3], "LenganBawah_" + sfx)
    tulang("Paha_" + sfx, (sg * KAKI[0][0], 0, KAKI[0][1]), (sg * KAKI[1][0], 0.01, KAKI[1][1]), "Panggul")
    tulang("Betis_" + sfx, (sg * KAKI[1][0], 0.01, KAKI[1][1]), (sg * KAKI[2][0], 0, KAKI[2][1]), "Paha_" + sfx)
    tulang("Kaki_" + sfx, (sg * KAKI[2][0], 0, KAKI[2][1]), (sg * 0.17, 0.18, 0.03), "Betis_" + sfx)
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
                # lengan hanya memengaruhi titik di luar sisi badan, supaya pakaian tidak tertarik saat lengan diangkat
                w *= max(0.0, min(1.0, (abs(p.x) - 0.20) / 0.17))
            kandidat.append((w, dist, nama))
        kandidat.sort(reverse=True)
        pilih = [k for k in kandidat if k[0] > 1e-4][:MAKS]
        if not pilih:                                 # di luar semua pengaruh: tulang terdekat
            pilih = [(1.0, 0, min(kandidat, key=lambda k: k[1])[2] if kandidat else "Dada")]
        tot = sum(k[0] for k in pilih)
        for w, _, nama in pilih:
            badan.vertex_groups[nama].add([v.index], w / tot, "REPLACE")
    print("BOBOT jarak: grup kosong:", grup_kosong())

# potongan warna tim (kulit tipis di atas badan) memakai bobot titik badan terdekat, supaya ikut melentur bersama badan
# (bobot satu tulang membuatnya melayang saat kepala/badan membungkuk di Serang dan Mati)
from mathutils.kdtree import KDTree
kd = KDTree(len(badan.data.vertices))
for v in badan.data.vertices:
    kd.insert(v.co, v.index)
kd.balance()
for o in list(bpy.data.objects):
    if o.type != "MESH" or o == badan:
        continue
    for g in badan.vertex_groups:
        o.vertex_groups.new(name=g.name)
    for v in o.data.vertices:
        _, i, _ = kd.find(v.co)
        for ge in badan.data.vertices[i].groups:
            o.vertex_groups[ge.group].add([v.index], ge.weight, "REPLACE")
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
        pose["Paha_" + sfx] = [(X, 34 * sin(p2))]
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

AWALAN = ARGV[ARGV.index("--awalan") + 1] if "--awalan" in ARGV else "pilot-medis"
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
