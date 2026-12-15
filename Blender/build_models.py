"""
Wieza Czarodzieja - generator modeli lowpoly.

Uruchomienie (z katalogu projektu):
  blender --background --python Blender/build_models.py -- Assets/Models

Kazdy model jest budowany proceduralnie (bmesh), eksportowany do osobnego FBX,
a na koncu wszystko trafia do Blender/Models.blend + podglad PNG.
Konwencja: Blender Z = gora, przod modelu = -Y (w Unity to +Z).
"""
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, Matrix, Euler, noise

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT_DIR = os.path.abspath(argv[0] if argv else "Assets/Models")
BLEND_DIR = os.path.dirname(os.path.abspath(__file__))
os.makedirs(OUT_DIR, exist_ok=True)

# --------------------------------------------------------------------------- materials
PALETTE = {
    # name: (hex, metallic, roughness, emission_strength)
    "Stone": ("8C909C", 0, 0.9, 0),
    "StoneDark": ("5E6273", 0, 0.9, 0),
    "StoneFloor": ("75706B", 0, 0.9, 0),
    "Roof": ("3D3A8C", 0, 0.7, 0),
    "Wood": ("8A5A32", 0, 0.8, 0),
    "WoodDark": ("4E301C", 0, 0.85, 0),
    "Metal": ("9C9EAA", 1, 0.35, 0),
    "Gold": ("E8B53E", 1, 0.3, 0),
    "Grass": ("5FA03C", 0, 0.95, 0),
    "GrassDark": ("467F30", 0, 0.95, 0),
    "Dirt": ("8E6B44", 0, 0.95, 0),
    "Sand": ("D9C48C", 0, 0.95, 0),
    "Rock": ("7E7B77", 0, 0.9, 0),
    "Snow": ("EEF3F8", 0, 0.6, 0),
    "Leaves": ("2E6B35", 0, 0.9, 0),
    "LeavesLight": ("74B040", 0, 0.9, 0),
    "GoblinSkin": ("72BF3A", 0, 0.7, 0),
    "GoblinSkinDark": ("3F7322", 0, 0.7, 0),
    "BruteSkin": ("B5603C", 0, 0.7, 0),
    "BruteSkinDark": ("6E3020", 0, 0.7, 0),
    "Cloth": ("6E4C2E", 0, 0.95, 0),
    "ClothRed": ("A3262E", 0, 0.9, 0),
    "Leather": ("4F3220", 0, 0.8, 0),
    "Mouth": ("2A0F0F", 0, 0.9, 0),
    "Teeth": ("F2EAD0", 0, 0.5, 0),
    "Bone": ("E6DCC0", 0, 0.6, 0),
    "Eye": ("FFD84A", 0, 0.3, 4.0),
    "Cork": ("B38B5B", 0, 0.9, 0),
    "Glass": ("CFEFF5", 0, 0.1, 0),
    "PotionRed": ("FF2238", 0, 0.2, 2.5),
    "PotionBlue": ("2A8CFF", 0, 0.2, 2.5),
    "CrystalGlow": ("FF7A1A", 0, 0.1, 5.0),
    "RuneGlow": ("38E0FF", 0, 0.2, 3.5),
    "WindowGlow": ("FFB648", 0, 0.5, 3.0),
    "Wax": ("EFE6CF", 0, 0.6, 0),
    "Tent": ("C49A63", 0, 0.95, 0),
    "Banner": ("8C1F2E", 0, 0.9, 0),
    "Ember": ("FF5A14", 0, 0.5, 3.0),
    "GrassBlade": ("8DBF4A", 0, 0.95, 0),
    "FlowerYellow": ("F5D33F", 0, 0.8, 0),
    "FlowerWhite": ("F2EFE6", 0, 0.8, 0),
    "FlowerPink": ("E26BA6", 0, 0.8, 0),
    "FlowerPurple": ("9B6BE8", 0, 0.8, 0),
    "Berry": ("C7243A", 0, 0.5, 0),
    "CaveDark": ("0C0B10", 0, 0.95, 0),
    "RoofRed": ("9A4630", 0, 0.8, 0),
    "Plaster": ("E6D9BE", 0, 0.9, 0),
}
MAT = {}


def srgb_to_lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def make_materials():
    MAT.clear()
    for name, (hx, metal, rough, emit) in PALETTE.items():
        rgb = [srgb_to_lin(int(hx[i:i + 2], 16) / 255.0) for i in (0, 2, 4)]
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        try:
            m.use_nodes = True
        except Exception:
            pass
        m.diffuse_color = (*rgb, 1.0)
        m.metallic = metal
        m.roughness = rough
        nt = m.node_tree
        bsdf = nt.nodes.get("Principled BSDF") if nt else None
        if bsdf:
            bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
            bsdf.inputs["Metallic"].default_value = metal
            bsdf.inputs["Roughness"].default_value = rough
            if emit > 0:
                key = "Emission Color" if "Emission Color" in bsdf.inputs else "Emission"
                bsdf.inputs[key].default_value = (*rgb, 1.0)
                bsdf.inputs["Emission Strength"].default_value = emit
        MAT[name] = m


# --------------------------------------------------------------------------- mesh builder
def T(loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    return Matrix.LocRotScale(Vector(loc), Euler([math.radians(a) for a in rot]), Vector(scale))


class MB:
    """Collects primitives into one bmesh, each with its own material."""

    def __init__(self, seed=0):
        self.bm = bmesh.new()
        self.mats = []
        self.rng = random.Random(seed)

    def _mi(self, name):
        if name not in self.mats:
            self.mats.append(name)
        return self.mats.index(name)

    def _tag(self, verts, mat, jitter=0.0):
        mi = self._mi(mat)
        faces = set()
        for v in verts:
            faces.update(v.link_faces)
        for f in faces:
            f.material_index = mi
            f.smooth = False
        if jitter:
            r = self.rng
            for v in verts:
                v.co += Vector((r.uniform(-jitter, jitter), r.uniform(-jitter, jitter), r.uniform(-jitter, jitter)))
        return verts

    def cube(self, mat, loc, size=(1, 1, 1), rot=(0, 0, 0), jitter=0.0):
        r = bmesh.ops.create_cube(self.bm, size=1.0, matrix=T(loc, rot, size))
        return self._tag(r["verts"], mat, jitter)

    def cone(self, mat, loc, r1, r2, depth, seg=8, rot=(0, 0, 0), scale=(1, 1, 1), jitter=0.0):
        r = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg,
                                  radius1=r1, radius2=r2, depth=depth, matrix=T(loc, rot, scale))
        return self._tag(r["verts"], mat, jitter)

    def ico(self, mat, loc, radius, sub=1, rot=(0, 0, 0), scale=(1, 1, 1), jitter=0.0):
        r = bmesh.ops.create_icosphere(self.bm, subdivisions=sub, radius=radius, matrix=T(loc, rot, scale))
        return self._tag(r["verts"], mat, jitter)

    def sphere(self, mat, loc, radius, u=10, v=6, rot=(0, 0, 0), scale=(1, 1, 1)):
        r = bmesh.ops.create_uvsphere(self.bm, u_segments=u, v_segments=v, radius=radius, matrix=T(loc, rot, scale))
        return self._tag(r["verts"], mat)

    def pyramid(self, mat, loc, sx, sy, h):
        """Ostroslup o prostokatnej podstawie (2sx x 2sy) - dach donzonu."""
        x, y, z = loc
        bm = self.bm
        vs = [bm.verts.new((x - sx, y - sy, z)), bm.verts.new((x + sx, y - sy, z)),
              bm.verts.new((x + sx, y + sy, z)), bm.verts.new((x - sx, y + sy, z))]
        top = bm.verts.new((x, y, z + h))
        bm.faces.new(vs[::-1])
        for i in range(4):
            bm.faces.new((vs[i], vs[(i + 1) % 4], top))
        return self._tag(vs + [top], mat)

    def gable(self, mat, loc, sx, sy, h):
        """Dach dwuspadowy z kalenica wzdluz X."""
        x, y, z = loc
        bm = self.bm
        a = bm.verts.new((x - sx, y - sy, z))
        b_ = bm.verts.new((x + sx, y - sy, z))
        c = bm.verts.new((x + sx, y + sy, z))
        d = bm.verts.new((x - sx, y + sy, z))
        r0 = bm.verts.new((x - sx, y, z + h))
        r1 = bm.verts.new((x + sx, y, z + h))
        bm.faces.new((d, c, b_, a))
        bm.faces.new((a, b_, r1, r0))
        bm.faces.new((c, d, r0, r1))
        bm.faces.new((b_, c, r1))
        bm.faces.new((d, a, r0))
        return self._tag([a, b_, c, d, r0, r1], mat)

    def build(self, name, parent=None, loc=(0, 0, 0), collection=None):
        bmesh.ops.remove_doubles(self.bm, verts=list(self.bm.verts), dist=1e-5)
        me = bpy.data.meshes.new(name)
        self.bm.to_mesh(me)
        self.bm.free()
        for m in self.mats:
            me.materials.append(MAT[m])
        for p in me.polygons:
            p.use_smooth = False
        o = bpy.data.objects.new(name, me)
        (collection or bpy.context.scene.collection).objects.link(o)
        o.location = loc
        if parent:
            o.parent = parent
        return o


def empty(name, loc=(0, 0, 0), parent=None, collection=None):
    e = bpy.data.objects.new(name, None)
    e.empty_display_size = 0.2
    (collection or bpy.context.scene.collection).objects.link(e)
    e.location = loc
    if parent:
        e.parent = parent
    return e


def ring(n, radius, phase=0.0):
    for i in range(n):
        a = phase + 2 * math.pi * i / n
        yield i, a, math.cos(a) * radius, math.sin(a) * radius


# --------------------------------------------------------------------------- models
def build_tower(col):
    b = MB(1)
    # plinth + shaft
    b.cone("StoneDark", (0, 0, 0.5), 4.7, 4.4, 1.0, seg=16)
    b.cone("Stone", (0, 0, 4.6), 3.6, 3.2, 7.2, seg=16)
    b.cone("StoneDark", (0, 0, 3.4), 3.62, 3.6, 0.3, seg=16)
    b.cone("StoneDark", (0, 0, 6.0), 3.48, 3.46, 0.3, seg=16)
    # buttresses
    for i, a, x, y in ring(6, 3.6, math.radians(30)):
        b.cone("StoneDark", (x, y, 2.4), 0.9, 0.35, 3.6, seg=4, rot=(0, 0, math.degrees(a) + 45))
    # corbel + floor + parapet
    b.cone("StoneDark", (0, 0, 8.5), 3.25, 3.95, 0.6, seg=16)
    b.cone("StoneFloor", (0, 0, 8.9), 3.95, 3.95, 0.2, seg=16)
    n = 20
    w = 2 * math.pi * 3.72 / n + 0.03
    for i, a, x, y in ring(n, 3.72):
        b.cube("Stone", (x, y, 9.28), (0.36, w, 0.56), rot=(0, 0, math.degrees(a)), jitter=0.01)
        back = y > 0.8
        if back and i % 2 == 0:
            b.cube("Stone", (x, y, 9.86), (0.36, w * 0.8, 0.6), rot=(0, 0, math.degrees(a)), jitter=0.01)
    # rune circle on the floor
    for i, a, x, y in ring(28, 1.15):
        b.cube("RuneGlow", (x, y, 9.01), (0.09, 0.2, 0.02), rot=(0, 0, math.degrees(a)))
    for i, a, x, y in ring(6, 0.75, 0.3):
        b.cube("RuneGlow", (x, y, 9.01), (0.22, 0.05, 0.02), rot=(0, 0, math.degrees(a) + 30))
        b.cube("RuneGlow", (x, y, 9.01), (0.05, 0.16, 0.02), rot=(0, 0, math.degrees(a) + 30))
    # back turret with roof + banner
    tx, ty = 0.0, 3.55
    b.cone("StoneDark", (tx, ty, 0.6), 1.65, 1.6, 1.2, seg=12)
    b.cone("Stone", (tx, ty, 6.4), 1.35, 1.25, 10.8, seg=12)
    b.cone("StoneDark", (tx, ty, 11.9), 1.25, 1.55, 0.4, seg=12)
    b.cone("Roof", (tx, ty, 13.6), 1.75, 0.0, 3.2, seg=12)
    b.cone("Gold", (tx, ty, 15.35), 0.08, 0.0, 0.5, seg=6)
    b.cone("WoodDark", (tx, ty, 16.0), 0.03, 0.03, 1.6, seg=6)
    b.cube("Banner", (tx + 0.42, ty, 16.45), (0.8, 0.03, 0.5))
    b.cube("WoodDark", (tx, ty - 1.32, 10.0), (0.95, 0.12, 2.0))       # turret door
    b.cube("Metal", (tx, ty - 1.39, 10.4), (0.97, 0.03, 0.08))
    b.cube("Metal", (tx, ty - 1.39, 9.6), (0.97, 0.03, 0.08))
    for z in (5.0, 8.0, 11.0):                                            # turret windows
        b.cube("WindowGlow", (tx + 1.2, ty + 0.4, z), (0.15, 0.3, 0.6), rot=(0, 0, 20))
        b.cube("WindowGlow", (tx - 1.2, ty + 0.4, z), (0.15, 0.3, 0.6), rot=(0, 0, -20))
    # windows on shaft
    for z, phase in ((4.8, 0.4), (7.0, 1.2)):
        for i, a, x, y in ring(4, 3.36, phase):
            b.cube("WindowGlow", (x, y, z), (0.2, 0.42, 0.75), rot=(0, 0, math.degrees(a)))
            b.cube("StoneDark", (x * 1.02, y * 1.02, z + 0.45), (0.24, 0.6, 0.12), rot=(0, 0, math.degrees(a)))
    # front gate (front = -Y)
    b.cube("StoneDark", (0, -4.55, 1.5), (2.3, 0.4, 3.0))
    b.cube("Wood", (0, -4.78, 1.35), (1.7, 0.12, 2.7))
    for z in (0.6, 1.4, 2.2):
        b.cube("Metal", (0, -4.86, z), (1.75, 0.04, 0.1))
    b.sphere("Gold", (0.55, -4.88, 1.3), 0.07, u=8, v=4)
    return b.build("Tower", collection=col)


def build_island(col):
    rng = random.Random(7)
    size, cells = 180.0, 72
    step = size / cells
    half = size / 2
    paths = [math.radians(a) for a in (-50, 0, 50)]

    def smooth(t):
        t = min(1.0, max(0.0, t))
        return t * t * (3 - 2 * t)

    def height(x, y):
        r = math.hypot(x, y)
        n1 = noise.noise(Vector((x * 0.045, y * 0.045, 0.3)))
        n2 = noise.noise(Vector((x * 0.13, y * 0.13, 5.1)))
        h = 0.0
        if r > 44:
            t = min(1.0, (r - 44) / 20)
            t = t * t * (3 - 2 * t)
            h += t * (5.5 + 5 * n1 + 1.5 * n2)
        if r > 74:
            t = min(1.0, (r - 74) / 9)
            t = t * t * (3 - 2 * t)
            h = h * (1 - t) - 5.0 * t
        # wawoz do jaskini goblinow na koncu kazdej sciezki (wylot jaskini na r=50)
        if 36 < r < 70:
            ang = math.atan2(x, -y)
            for p in paths:
                lat = r * abs((ang - p + math.pi) % (2 * math.pi) - math.pi)
                if lat < 11.0:
                    w = (1 - smooth((lat - 4.5) / 6.0)) * (1 - smooth((r - 62.0) / 5.0))
                    h = h * (1 - w)
        return h

    bm = bmesh.new()
    grid = []
    for j in range(cells + 1):
        row = []
        for i in range(cells + 1):
            x = -half + i * step
            y = -half + j * step
            if 0 < i < cells and 0 < j < cells:
                x += rng.uniform(-0.35, 0.35) * step
                y += rng.uniform(-0.35, 0.35) * step
            row.append(bm.verts.new((x, y, height(x, y))))
        grid.append(row)
    mats = ["Grass", "GrassDark", "Dirt", "Sand", "Rock"]
    for j in range(cells):
        for i in range(cells):
            f = bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
            f.normal_update()
            c = f.calc_center_median()
            r = math.hypot(c.x, c.y)
            ang = math.atan2(c.x, -c.y)
            nrm = f.normal
            pn = noise.noise(Vector((c.x * 0.2, c.y * 0.2, 2.0)))
            m = "Grass" if noise.noise(Vector((c.x * 0.08, c.y * 0.08, 9.0))) > -0.1 else "GrassDark"
            on_path = any(r * abs((ang - p + math.pi) % (2 * math.pi) - math.pi) < 1.9 + 0.8 * pn for p in paths)
            if r < 7.5 + pn or (on_path and 6 < r < 58):
                m = "Dirt"
            if r > 66 and c.z < 0.4:
                m = "Sand"
            if nrm.z < 0.72 or (r > 74 and c.z < -1.2):
                m = "Rock"
            f.material_index = mats.index(m)
            f.smooth = False
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    me = bpy.data.meshes.new("Island")
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(MAT[m])
    o = bpy.data.objects.new("Island", me)
    col.objects.link(o)
    return o


def build_goblin(col, brute=False):
    skin = "BruteSkin" if brute else "GoblinSkin"
    dark = "BruteSkinDark" if brute else "GoblinSkinDark"
    root = empty("GoblinBrute" if brute else "Goblin", collection=col)

    b = MB(3)  # body
    b.ico(skin, (0, 0, 0.1), 1.0, sub=2, rot=(10, 0, 0), scale=(0.32, 0.27, 0.36), jitter=0.0)
    b.cone("Leather", (0, 0, -0.03), 0.31, 0.3, 0.06, seg=10)
    b.cone("Cloth", (0, 0, -0.14), 0.27, 0.31, 0.18, seg=8, jitter=0.01)
    if brute:
        b.ico("Metal", (0, -0.12, 0.16), 0.22, sub=1, scale=(1.1, 0.5, 1.0))
        b.cube("Leather", (0, 0, 0.12), (0.06, 0.62, 0.06), rot=(0, 35, 90))
    b.build("Body", parent=root, loc=(0, 0, 0.55), collection=col)

    b = MB(4)  # head
    b.ico(skin, (0, -0.03, 0.12), 0.24, sub=2, scale=(1.05, 0.95, 0.9))
    for s in (-1, 1):
        b.cone(skin, (0.27 * s, 0.03, 0.17), 0.075, 0.0, 0.34, seg=5, rot=(0, 70 * s, -15 * s))
        b.cone(dark, (0.25 * s, 0.01, 0.17), 0.04, 0.0, 0.22, seg=5, rot=(0, 70 * s, -15 * s))
        b.ico("Eye", (0.09 * s, -0.215, 0.17), 0.045, sub=1)
        b.cube(dark, (0.09 * s, -0.235, 0.235), (0.11, 0.03, 0.03), rot=(0, -22 * s, 0))
        b.cone("Teeth", (0.05 * s, -0.235, 0.01), 0.018, 0.0, 0.05, seg=4)
    b.cone(skin, (0, -0.26, 0.1), 0.055, 0.012, 0.16, seg=6, rot=(80, 0, 0))
    b.cube("Mouth", (0, -0.225, -0.005), (0.16, 0.04, 0.035))
    if brute:
        b.sphere("Metal", (0, 0.0, 0.27), 0.26, u=10, v=6, scale=(1.02, 1.02, 0.62))
        for s in (-1, 1):
            b.cone("Bone", (0.24 * s, -0.02, 0.36), 0.06, 0.0, 0.28, seg=6, rot=(0, 35 * s, 0))
    b.build("Head", parent=root, loc=(0, 0, 0.95), collection=col)

    for side, s in (("ArmR", 1), ("ArmL", -1)):
        b = MB(5)
        b.cone(skin, (0, 0, -0.2), 0.075, 0.06, 0.42, seg=7)
        b.ico(skin, (0, -0.02, -0.44), 0.085, sub=1)
        if brute:
            b.ico("Metal", (0.03 * s, 0, 0.02), 0.13, sub=1, scale=(1, 1, 0.7))
        if s == 1:  # club in right hand, pointing up-forward
            cl = 1.25 if brute else 1.0
            b.cone("Wood", (0, -0.21 * cl, -0.44 + 0.21 * cl), 0.035 * cl, 0.095 * cl, 0.62 * cl, seg=7, rot=(45, 0, 0))
            tip = Vector((0, -0.4 * cl, -0.44 + 0.4 * cl))
            for k in range(5 if brute else 3):
                a = 2 * math.pi * k / (5 if brute else 3)
                d = Vector((math.cos(a), 0.4, math.sin(a)))
                b.cone("Metal" if brute else "Bone", tip + d * 0.07 * cl, 0.02 * cl, 0.0, 0.09 * cl, seg=4,
                       rot=(math.degrees(math.atan2(d.y, d.z)) + 45, 0, math.degrees(a)))
        b.build(side, parent=root, loc=(0.33 * s, 0, 0.82), collection=col)

    for side, s in (("LegR", 1), ("LegL", -1)):
        b = MB(6)
        b.cone(dark, (0, 0, -0.18), 0.085, 0.07, 0.34, seg=7)
        b.cube("Leather", (0, -0.05, -0.39), (0.13, 0.24, 0.08))
        b.build(side, parent=root, loc=(0.13 * s, 0, 0.42), collection=col)
    return root


def build_staff(col):
    root = empty("Staff", collection=col)
    b = MB(8)
    b.cone("Wood", (0, -0.15, 0), 0.016, 0.021, 0.8, seg=8, rot=(90, 0, 0))   # shaft from +0.25 to -0.55
    for y in (-0.02, 0.06):
        b.cone("Leather", (0, y, 0), 0.024, 0.024, 0.05, seg=8, rot=(90, 0, 0))
    b.ico("Gold", (0, 0.26, 0), 0.03, sub=1)
    b.cone("Gold", (0, -0.555, 0), 0.03, 0.022, 0.03, seg=8, rot=(90, 0, 0))
    for k in range(4):
        a = 2 * math.pi * k / 4 + math.pi / 4
        x, z = math.cos(a) * 0.04, math.sin(a) * 0.04
        b.cone("Gold", (x, -0.61, z), 0.008, 0.002, 0.1, seg=4,
               rot=(90 - 20 * math.sin(a), 20 * math.cos(a), 0))
    b.cone("CrystalGlow", (0, -0.61, 0), 0.0, 0.04, 0.07, seg=5, rot=(90, 0, 0))
    b.cone("CrystalGlow", (0, -0.68, 0), 0.04, 0.0, 0.07, seg=5, rot=(90, 0, 0))
    b.build("StaffMesh", parent=root, collection=col)
    empty("Tip", loc=(0, -0.68, 0), parent=root, collection=col)
    return root


def build_bow(col):
    """Luk refleksyjny. Uchwyt w (0,0,0), ramiona wzdluz Z, wygiete w strone lucznika (+Y = w Unity -Z).
    Cieciwa jest rysowana w Unity (LineRenderer) miedzy pustymi obiektami NockTop / NockBottom."""
    root = empty("Bow", collection=col)
    b = MB(9)
    # majdan (srodek) + skorzany owijacz
    b.cube("WoodDark", (0, 0.004, 0), (0.038, 0.05, 0.2))
    b.cone("Leather", (0, 0.012, 0), 0.026, 0.026, 0.13, seg=8)
    for z in (-0.068, 0.068):
        b.cone("Gold", (0, 0.012, z), 0.029, 0.029, 0.012, seg=8)
    b.cube("Gold", (0, -0.022, 0.085), (0.02, 0.012, 0.02))           # podporka strzaly
    tips = {}
    for side in (1, -1):
        n = 12
        pts = []
        for i in range(n + 1):
            t = i / n
            z = 0.1 + t * 0.52
            y = 0.17 * t ** 1.7                                          # wygiecie w strone lucznika
            if t > 0.82:                                                 # refleks: koncowka odgina sie do przodu
                y -= (t - 0.82) ** 2 * 1.6
            pts.append((y, z * side))
        for i in range(n):
            (y0, z0), (y1, z1) = pts[i], pts[i + 1]
            dy, dz = y1 - y0, z1 - z0
            seg_len = math.hypot(dy, dz)
            a = math.degrees(math.atan2(-dy, dz))
            w = 0.036 - 0.018 * (i / n)
            th = 0.024 - 0.01 * (i / n)
            mat = "Wood" if i % 4 != 3 else "WoodDark"
            b.cube(mat, (0, (y0 + y1) / 2, (z0 + z1) / 2), (w, th, seg_len * 1.08), rot=(a, 0, 0))
        ty, tz = pts[-1]
        b.ico("Gold", (0, ty, tz), 0.016, sub=1)
        tips[side] = (0, ty + 0.006, tz)
        # zlote okucia na ramionach
        my, mz = pts[3]
        b.cone("Gold", (0, my, mz), 0.024, 0.024, 0.012, seg=6)
    b.build("BowMesh", parent=root, collection=col)
    empty("NockTop", loc=tips[1], parent=root, collection=col)
    empty("NockBottom", loc=tips[-1], parent=root, collection=col)
    empty("Rest", loc=(0, -0.018, 0.1), parent=root, collection=col)
    return root


def build_arrow(col):
    """Strzala: tyl (nasadka) w (0,0,0), grot z przodu (-Y = w Unity +Z), dlugosc 0.78 m."""
    root = empty("Arrow", collection=col)
    b = MB(10)
    L = 0.78
    b.cone("Wood", (0, -L * 0.5 + 0.02, 0), 0.0075, 0.0075, L - 0.06, seg=6, rot=(90, 0, 0))
    b.cone("Metal", (0, -(L - 0.03), 0), 0.0, 0.019, 0.075, seg=4, rot=(-90, 0, 0))   # grot
    b.cone("Metal", (0, -(L - 0.075), 0), 0.009, 0.009, 0.02, seg=6, rot=(90, 0, 0))
    b.cone("WoodDark", (0, -0.012, 0), 0.009, 0.009, 0.024, seg=6, rot=(90, 0, 0))     # nasadka
    for k in range(3):
        a = 90 + k * 120
        mat = "ClothRed" if k == 0 else "Wax"
        x, z = math.cos(math.radians(a)) * 0.017, math.sin(math.radians(a)) * 0.017
        b.cube(mat, (x, -0.085, z), (0.002, 0.11, 0.026), rot=(0, -(a - 90), 0))
    b.build("ArrowMesh", parent=root, collection=col)
    empty("Head", loc=(0, -L, 0), parent=root, collection=col)
    return root


def build_quiver(col):
    root = empty("Quiver", collection=col)
    b = MB(11)
    b.cone("Leather", (0, 0, 0.28), 0.07, 0.085, 0.56, seg=10)
    b.cone("Gold", (0, 0, 0.555), 0.088, 0.088, 0.025, seg=10)
    b.cone("Gold", (0, 0, 0.02), 0.075, 0.075, 0.03, seg=10)
    b.cube("WoodDark", (0, 0.075, 0.3), (0.02, 0.02, 0.4))
    for i, (x, y, tilt) in enumerate([(-0.03, -0.02, 6), (0.025, 0.02, -5), (0.0, 0.035, 3), (0.035, -0.03, -8), (-0.035, 0.03, 9)]):
        top = 0.62 + 0.03 * (i % 2)
        b.cone("Wood", (x, y, top - 0.15), 0.006, 0.006, 0.3, seg=5, rot=(tilt, 0, 0))
        for k in range(3):
            a = k * 120 + i * 20
            fx, fy = math.cos(math.radians(a)) * 0.014, math.sin(math.radians(a)) * 0.014
            b.cube("ClothRed" if k == 0 else "Wax", (x + fx, y + fy, top - 0.03), (0.022, 0.002, 0.08), rot=(0, 0, a))
    b.build("QuiverMesh", parent=root, collection=col)
    return root


def build_potion(col, kind):
    b = MB(9)
    if kind == "Red":
        b.sphere("PotionRed", (0, 0, 0.065), 0.06, u=12, v=8, scale=(1, 1, 1.05))
        b.cone("Glass", (0, 0, 0.14), 0.02, 0.018, 0.05, seg=10)
        b.cone("Glass", (0, 0, 0.168), 0.026, 0.026, 0.01, seg=10)
        b.cone("Cork", (0, 0, 0.183), 0.017, 0.021, 0.025, seg=8)
        b.cube("Wax", (0, -0.058, 0.065), (0.05, 0.006, 0.035))
    else:
        b.cone("PotionBlue", (0, 0, 0.055), 0.062, 0.024, 0.11, seg=10)
        b.cone("Glass", (0, 0, 0.13), 0.02, 0.02, 0.05, seg=10)
        b.cone("Glass", (0, 0, 0.158), 0.026, 0.026, 0.01, seg=10)
        b.cone("Cork", (0, 0, 0.173), 0.017, 0.021, 0.025, seg=8)
    return b.build("Potion" + kind, collection=col)


def build_table(col):
    b = MB(10)
    b.cube("Wood", (0, 0, 0.85), (1.05, 0.5, 0.06))
    for x in (-0.46, 0.46):
        for y in (-0.19, 0.19):
            b.cube("WoodDark", (x, y, 0.41), (0.07, 0.07, 0.82))
    b.cube("WoodDark", (0, 0, 0.18), (0.95, 0.05, 0.05))
    # books + candle
    b.cube("ClothRed", (0.36, 0.08, 0.91), (0.2, 0.26, 0.06), rot=(0, 0, 8))
    b.cube("Roof", (0.37, 0.07, 0.965), (0.18, 0.24, 0.05), rot=(0, 0, -6))
    b.cone("Wax", (0.4, -0.12, 0.93), 0.025, 0.022, 0.1, seg=8)
    b.cone("WindowGlow", (0.4, -0.12, 1.0), 0.012, 0.0, 0.04, seg=6)
    b.ico("Bone", (-0.42, 0.13, 0.93), 0.06, sub=1, scale=(1, 1.1, 0.9))   # skull-ish
    return b.build("PotionTable", collection=col)


def build_torch(col):
    b = MB(11)
    b.cone("WoodDark", (0, 0, 0.55), 0.045, 0.035, 1.1, seg=6)
    b.cone("Metal", (0, 0, 1.12), 0.05, 0.13, 0.16, seg=8)
    b.cone("Metal", (0, 0, 0.95), 0.05, 0.05, 0.04, seg=8)
    b.ico("Ember", (0, 0, 1.18), 0.08, sub=1, jitter=0.015)
    return b.build("Torch", collection=col)


def build_pine(col, seed):
    b = MB(seed)
    b.cone("WoodDark", (0, 0, 0.8), 0.25, 0.17, 1.6, seg=6)
    for r, d, z in ((1.6, 2.2, 2.2), (1.25, 1.9, 3.3), (0.85, 1.6, 4.4)):
        b.cone("Leaves", (0, 0, z), r, 0.0, d, seg=7, rot=(0, 0, b.rng.uniform(0, 60)), jitter=0.12)
    return b.build("PineTree", collection=col)


def build_round_tree(col, seed):
    b = MB(seed)
    b.cone("Wood", (0, 0, 1.0), 0.22, 0.15, 2.0, seg=6)
    b.ico("LeavesLight", (0, 0, 2.9), 1.35, sub=1, jitter=0.18)
    b.ico("LeavesLight", (0.7, 0.3, 2.4), 0.8, sub=1, jitter=0.12)
    b.ico("Leaves", (-0.6, -0.4, 2.5), 0.75, sub=1, jitter=0.12)
    return b.build("RoundTree", collection=col)


def build_rock(col, name, seed):
    b = MB(seed)
    b.ico("Rock", (0, 0, 0.35), 1.0, sub=1, scale=(1.3, 1.0, 0.75), jitter=0.22)
    b.ico("Rock", (0.9, 0.4, 0.15), 0.45, sub=1, jitter=0.1)
    return b.build(name, collection=col)


def build_mountain(col, name, seed):
    rng = random.Random(seed)
    bm = bmesh.new()
    seg = 11
    rings = [(0.0, 1.0), (0.3, 0.74), (0.58, 0.46), (0.82, 0.2)]
    vs = []
    for k, (z, rad) in enumerate(rings):
        row = []
        for i in range(seg):
            a = 2 * math.pi * i / seg + k * 0.25
            rr = rad * rng.uniform(0.82, 1.15)
            row.append(bm.verts.new((math.cos(a) * rr, math.sin(a) * rr, z + rng.uniform(-0.04, 0.04) * (k > 0))))
        vs.append(row)
    top = bm.verts.new((rng.uniform(-0.05, 0.05), rng.uniform(-0.05, 0.05), 1.0))
    faces = []
    for k in range(len(rings) - 1):
        for i in range(seg):
            j = (i + 1) % seg
            faces.append(bm.faces.new((vs[k][i], vs[k][j], vs[k + 1][j], vs[k + 1][i])))
    for i in range(seg):
        faces.append(bm.faces.new((vs[-1][i], vs[-1][(i + 1) % seg], top)))
    bmesh.ops.triangulate(bm, faces=faces)
    for f in bm.faces:
        z = f.calc_center_median().z
        f.material_index = 1 if z > 0.62 + rng.uniform(-0.05, 0.05) else 0
        f.smooth = False
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(MAT["Rock"])
    me.materials.append(MAT["Snow"])
    o = bpy.data.objects.new(name, me)
    col.objects.link(o)
    return o


def build_tent(col):
    b = MB(12)
    b.cone("Tent", (0, 0, 1.1), 1.8, 0.0, 2.2, seg=4, rot=(0, 0, 45))
    b.cone("ClothRed", (0, 0, 1.75), 0.62, 0.0, 0.9, seg=4, rot=(0, 0, 45))
    b.cube("Mouth", (0, -0.75, 0.55), (0.8, 0.05, 1.0), rot=(-38, 0, 0))   # dark entrance
    b.cone("WoodDark", (0, 0, 2.35), 0.04, 0.03, 0.6, seg=5)
    b.cube("Bone", (0, -0.03, 2.62), (0.14, 0.12, 0.12))
    return b.build("Tent", collection=col)


def build_campfire(col):
    b = MB(13)
    for i, a, x, y in ring(5, 0.25):
        b.cone("WoodDark", (x, y, 0.12), 0.06, 0.05, 0.7, seg=6, rot=(70, 0, math.degrees(a) + 90))
    for i, a, x, y in ring(9, 0.6):
        b.ico("Rock", (x, y, 0.06), 0.13, sub=1, jitter=0.03)
    b.ico("Ember", (0, 0, 0.05), 0.2, sub=1, scale=(1, 1, 0.4))
    return b.build("Campfire", collection=col)


def blade(b, mat, base, h, w, tilt, yaw):
    """Trojkatne zdzblo (piramida 3-boczna) stojace podstawa na base."""
    rot = (tilt, 0, yaw)
    R = Euler([math.radians(a) for a in rot]).to_matrix()
    loc = Vector(base) + R @ Vector((0, 0, h / 2))
    b.cone(mat, tuple(loc), w, 0.0, h, seg=3, rot=rot)


def build_grass(col):
    b = MB(51)
    for i in range(11):
        a = b.rng.uniform(0, 360)
        r = b.rng.uniform(0, 0.16)
        base = (math.cos(math.radians(a)) * r, math.sin(math.radians(a)) * r, -0.03)
        blade(b, "GrassBlade" if i % 3 else "GrassDark", base, b.rng.uniform(0.22, 0.46), 0.032,
              b.rng.uniform(10, 32), a + 90)
    return b.build("GrassTuft", collection=col)


def build_flowers(col, name, colors, seed):
    b = MB(seed)
    for i in range(6):
        a = b.rng.uniform(0, 2 * math.pi)
        r = b.rng.uniform(0.04, 0.28)
        x, y = math.cos(a) * r, math.sin(a) * r
        h = b.rng.uniform(0.2, 0.36)
        tilt = b.rng.uniform(0, 14)
        blade(b, "Leaves", (x, y, -0.02), h, 0.012, tilt, math.degrees(a))
        R = Euler((math.radians(tilt), 0, a)).to_matrix()
        top = Vector((x, y, -0.02)) + R @ Vector((0, 0, h))
        c = colors[i % len(colors)]
        b.ico(c, tuple(top), 0.05, sub=1, scale=(1, 1, 0.55))
        b.ico("FlowerYellow" if c != "FlowerYellow" else "Wood", tuple(top + Vector((0, 0, 0.022))), 0.02, sub=1)
    for i in range(4):
        blade(b, "GrassBlade", (b.rng.uniform(-0.15, 0.15), b.rng.uniform(-0.15, 0.15), -0.02),
              b.rng.uniform(0.12, 0.22), 0.03, b.rng.uniform(20, 40), b.rng.uniform(0, 360))
    return b.build(name, collection=col)


def build_bush(col):
    b = MB(61)
    b.ico("LeavesLight", (0, 0, 0.42), 0.62, sub=1, scale=(1.25, 1.05, 0.82), jitter=0.07)
    b.ico("Leaves", (0.5, 0.25, 0.32), 0.45, sub=1, jitter=0.06)
    b.ico("Leaves", (-0.45, -0.3, 0.3), 0.42, sub=1, jitter=0.06)
    b.ico("LeavesLight", (-0.15, 0.45, 0.3), 0.38, sub=1, jitter=0.05)
    for i in range(7):
        a = b.rng.uniform(0, 2 * math.pi)
        b.ico("Berry", (math.cos(a) * 0.62, math.sin(a) * 0.55, b.rng.uniform(0.3, 0.75)), 0.05, sub=1)
    return b.build("Bush", collection=col)


# --------------------------------------------------------------------------- zamek
def build_castle_wall(col):
    """Odcinek muru 6 m wzdluz X. Zewnetrzna strona (blanki) = -Y, chodnik na z=6."""
    b = MB(81)
    L, T, H = 6.0, 2.4, 6.0
    b.cube("StoneDark", (0, 0, 0.45), (L, T + 0.5, 0.9))
    b.cube("Stone", (0, 0, H / 2), (L, T, H))
    b.cube("StoneDark", (0, 0, 2.6), (L, T + 0.08, 0.22))
    b.cube("StoneDark", (0, 0, H - 0.12), (L, T + 0.26, 0.26))
    b.cube("StoneFloor", (0, 0.1, H + 0.02), (L, T - 0.5, 0.06))
    # przedpiersie i blanki od zewnatrz
    b.cube("Stone", (0, -T / 2 + 0.22, H + 0.4), (L, 0.44, 0.8))
    n = 4
    for i in range(n):
        x = -L / 2 + (i + 0.5) * L / n
        b.cube("Stone", (x, -T / 2 + 0.22, H + 1.2), (0.92, 0.46, 0.8), jitter=0.02)
        b.cube("CaveDark", (x, -T / 2 - 0.02, 3.9), (0.16, 0.06, 1.0))        # strzelnice
    b.cube("Stone", (0, T / 2 - 0.15, H + 0.28), (L, 0.3, 0.56))              # murek od dziedzinca
    # wystajace ciosy - faktura kamienia
    for i in range(10):
        x = b.rng.uniform(-L / 2 + 0.4, L / 2 - 0.4)
        z = b.rng.uniform(1.0, H - 0.6)
        s = -1 if i % 2 == 0 else 1
        b.cube("StoneDark", (x, s * (T / 2 + 0.03), z),
               (b.rng.uniform(0.5, 1.1), 0.1, b.rng.uniform(0.26, 0.45)))
    return b.build("CastleWall", collection=col)


def build_castle_tower(col):
    """Okragla baszta narozna z niebieskim stozkowym dachem i choragwia."""
    b = MB(82)
    R, H = 2.6, 11.0
    b.cone("StoneDark", (0, 0, 0.5), R + 0.55, R + 0.3, 1.0, seg=14)
    b.cone("Stone", (0, 0, H / 2), R + 0.1, R - 0.15, H, seg=14)
    b.cone("StoneDark", (0, 0, 6.2), R + 0.02, R - 0.02, 0.3, seg=14)
    b.cone("StoneDark", (0, 0, H + 0.25), R - 0.15, R + 0.35, 0.5, seg=14)
    b.cone("Roof", (0, 0, H + 0.5 + 2.6), R + 0.75, 0.0, 5.2, seg=14)
    b.cone("Gold", (0, 0, H + 5.95), 0.09, 0.0, 0.6, seg=6)
    b.cone("WoodDark", (0, 0, H + 6.7), 0.035, 0.035, 1.6, seg=6)
    b.cube("Banner", (0.45, 0, H + 7.15), (0.85, 0.03, 0.5))
    for z, ph, mat, rr in ((3.4, 0.4, "CaveDark", R + 0.03), (8.6, 0.0, "WindowGlow", R - 0.09)):
        for i, a, x, y in ring(4, rr, ph):
            b.cube(mat, (x, y, z), (0.2, 0.3, 0.85), rot=(0, 0, math.degrees(a)))
    for i in range(10):
        a = b.rng.uniform(0, 2 * math.pi)
        z = b.rng.uniform(1.2, H - 1.0)
        rr = R + 0.1 - 0.25 * z / H
        b.cube("StoneDark", (math.cos(a) * rr, math.sin(a) * rr, z), (0.12, b.rng.uniform(0.5, 0.9), 0.3),
               rot=(0, 0, math.degrees(a)))
    return b.build("CastleTower", collection=col)


def build_keep(col):
    """Donzon: kwadratowa wieza mieszkalna z wiezyczkami w rogach. Front (brama) = -Y."""
    b = MB(83)
    W, D, H = 9.0, 8.0, 12.0
    hw, hd = W / 2, D / 2
    b.cube("StoneDark", (0, 0, 0.5), (W + 0.8, D + 0.8, 1.0))
    b.cube("Stone", (0, 0, H / 2), (W, D, H))
    for z in (4.6, 8.6):
        b.cube("StoneDark", (0, 0, z), (W + 0.12, D + 0.12, 0.25))
    b.cube("StoneDark", (0, 0, H + 0.2), (W + 0.7, D + 0.7, 0.4))
    b.cube("StoneFloor", (0, 0, H + 0.42), (W + 0.6, D + 0.6, 0.05))

    def merlons(a0, a1, fixed, along_x):
        n = max(2, int(abs(a1 - a0) / 1.5))
        for i in range(n):
            t = a0 + (i + 0.5) * (a1 - a0) / n
            if along_x:
                b.cube("Stone", (t, fixed, H + 0.9), (0.8, 0.4, 0.9), jitter=0.02)
            else:
                b.cube("Stone", (fixed, t, H + 0.9), (0.4, 0.8, 0.9), jitter=0.02)

    merlons(-hw + 1.2, hw - 1.2, -hd - 0.15, True)
    merlons(-hw + 1.2, hw - 1.2, hd + 0.15, True)
    merlons(-hd + 1.2, hd - 1.2, -hw - 0.15, False)
    merlons(-hd + 1.2, hd - 1.2, hw + 0.15, False)
    b.pyramid("Roof", (0, 0, H + 0.44), hw - 0.7, hd - 0.7, 4.6)
    b.cone("Gold", (0, 0, H + 5.3), 0.1, 0.0, 0.8, seg=6)
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * hw, sy * hd
            b.cone("Stone", (x, y, (H + 3.0) / 2), 1.3, 1.2, H + 3.0, seg=10)
            b.cone("StoneDark", (x, y, H + 3.1), 1.2, 1.45, 0.3, seg=10)
            b.cone("Roof", (x, y, H + 4.65), 1.7, 0.0, 2.9, seg=10)
            b.cone("Gold", (x, y, H + 6.3), 0.06, 0.0, 0.4, seg=6)
            b.cube("WindowGlow", (x + sx * 0.9, y + sy * 0.9, H - 1.0), (0.3, 0.3, 0.7), rot=(0, 0, 45))
    # brama
    b.cube("StoneDark", (0, -hd - 0.12, 2.0), (2.8, 0.3, 4.0))
    b.cube("Wood", (0, -hd - 0.24, 1.75), (2.1, 0.1, 3.5))
    for z in (0.8, 1.8, 2.8):
        b.cube("Metal", (0, -hd - 0.31, z), (2.15, 0.04, 0.1))
    b.sphere("Gold", (0.7, -hd - 0.34, 1.6), 0.08, u=8, v=4)
    # choragwie i okna od frontu
    for x in (-2.7, 2.7):
        b.cube("Banner", (x, -hd - 0.06, 7.3), (1.3, 0.06, 3.6))
        b.cube("Gold", (x, -hd - 0.1, 9.05), (1.5, 0.08, 0.14))
        b.ico("Gold", (x, -hd - 0.12, 7.6), 0.28, sub=1, scale=(1, 0.3, 1))
    for z in (6.2, 10.3):
        b.cube("WindowGlow", (0, -hd - 0.03, z), (0.55, 0.08, 1.1))
    for x in (-2.7, 2.7):
        b.cube("WindowGlow", (x, -hd - 0.03, 10.6), (0.5, 0.08, 0.9))
    for s in (-1, 1):
        for y in (-1.8, 1.8):
            for z in (6.2, 10.3):
                b.cube("WindowGlow", (s * (hw + 0.03), y, z), (0.08, 0.5, 1.0))
    return b.build("Keep", collection=col)


def build_house(col):
    """Chata na dziedzincu: kamienny parter, bielone pietro z belkami, czerwony dach. Front = -Y."""
    b = MB(84)
    W, D = 5.0, 3.6
    hw, hd = W / 2, D / 2
    b.cube("StoneDark", (0, 0, 0.3), (W + 0.2, D + 0.2, 0.6))
    b.cube("Stone", (0, 0, 1.35), (W, D, 1.5))
    b.cube("Plaster", (0, 0, 3.0), (W, D, 1.8))
    for s in (-1, 1):
        y = s * (hd + 0.04)
        for x in (-hw + 0.08, -hw / 3, hw / 3, hw - 0.08):
            b.cube("WoodDark", (x, y, 3.0), (0.16, 0.08, 1.8))
        b.cube("WoodDark", (0, y, 2.14), (W + 0.05, 0.1, 0.16))
        b.cube("WoodDark", (0, y, 3.86), (W + 0.05, 0.1, 0.16))
        b.cube("WoodDark", (-hw * 2 / 3 + 0.04, y, 3.0), (0.12, 0.07, 2.1), rot=(0, 38, 0))
        b.cube("WoodDark", (hw * 2 / 3 - 0.04, y, 3.0), (0.12, 0.07, 2.1), rot=(0, -38, 0))
    for s in (-1, 1):
        x = s * (hw + 0.04)
        for y in (-hd + 0.08, 0.0, hd - 0.08):
            b.cube("WoodDark", (x, y, 3.0), (0.08, 0.16, 1.8))
    b.gable("RoofRed", (0, 0, 3.92), hw + 0.4, hd + 0.5, 2.1)
    b.cube("Stone", (hw - 0.9, 0.6, 5.4), (0.6, 0.6, 2.2))                      # komin
    b.cube("StoneDark", (hw - 0.9, 0.6, 6.55), (0.72, 0.72, 0.15))
    b.cube("Wood", (-0.9, -hd - 0.06, 1.05), (0.95, 0.08, 1.9))                 # drzwi
    b.cube("WoodDark", (-0.9, -hd - 0.08, 2.05), (1.1, 0.1, 0.14))
    for x in (0.9, 1.9):
        b.cube("WindowGlow", (x, -hd - 0.05, 1.45), (0.5, 0.06, 0.6))
    for x in (-1.25, 1.25):
        b.cube("WindowGlow", (x, -hd - 0.1, 3.05), (0.55, 0.06, 0.65))
        b.cube("Wood", (x, -hd - 0.16, 2.7), (0.75, 0.2, 0.08))                 # skrzynka na kwiaty
        for k in range(3):
            b.ico("FlowerPink" if k % 2 else "FlowerYellow", (x - 0.22 + k * 0.22, -hd - 0.18, 2.8), 0.07, sub=1)
    return b.build("House", collection=col)


def build_crates(col):
    """Beczki i skrzynie - drobiazgi na dziedziniec i do obozu."""
    b = MB(85)
    for (x, y, s) in ((0.0, 0.0, 1.0), (0.85, 0.15, 0.9)):
        b.cone("Wood", (x, y, 0.45 * s), 0.36 * s, 0.36 * s, 0.9 * s, seg=10)
        b.cone("Wood", (x, y, 0.45 * s), 0.4 * s, 0.4 * s, 0.5 * s, seg=10)
        for z in (0.12, 0.78):
            b.cone("Metal", (x, y, z * s), 0.385 * s, 0.385 * s, 0.06, seg=10)
    for (x, y, z, s, yaw) in ((-0.9, 0.1, 0.0, 0.75, 8), (-0.85, 0.75, 0.0, 0.62, -15), (-0.9, 0.2, 0.75, 0.55, 30)):
        b.cube("Wood", (x, y, z + s / 2), (s, s, s), rot=(0, 0, yaw))
        b.cube("WoodDark", (x, y, z + s / 2), (s * 1.02, s * 0.18, s * 1.02), rot=(0, 0, yaw))
        b.cube("WoodDark", (x, y, z + s / 2), (s * 0.18, s * 1.02, s * 1.02), rot=(0, 0, yaw))
    return b.build("Crates", collection=col)


# --------------------------------------------------------------------------- jaskinia i oboz goblinow
def build_cave(col):
    """Wejscie do jaskini goblinow w skalnym zboczu.
    Wylot patrzy w -Y, (0,0,0) = srodek podlogi wylotu; gardziel ciemna, w glebi swieca oczy."""
    b = MB(86)
    hw, h, depth = 3.0, 5.4, 6.8
    # ciemna gardziel (cienkie plyty widoczne od srodka)
    b.cube("CaveDark", (-hw - 0.15, depth / 2, h / 2), (0.3, depth, h + 0.4))
    b.cube("CaveDark", (hw + 0.15, depth / 2, h / 2), (0.3, depth, h + 0.4))
    b.cube("CaveDark", (0, depth / 2, h + 0.15), (2 * hw + 0.6, depth, 0.3))
    b.cube("CaveDark", (0, depth, h / 2), (2 * hw + 0.6, 0.3, h + 0.4))
    b.cube("CaveDark", (0, (depth + 1.0) / 2, -0.02), (2 * hw + 0.4, depth - 1.0, 0.08))
    # skalny masyw wokol wylotu
    rocks = (
        ((-hw - 2.6, 1.0, 2.6), 3.0, (1.0, 1.25, 1.35)),
        ((hw + 2.6, 1.0, 2.6), 3.0, (1.0, 1.25, 1.35)),
        ((0.0, 1.6, h + 2.4), 3.2, (1.75, 1.2, 0.85)),
        ((0.0, 6.8, h + 3.4), 5.0, (1.8, 1.25, 0.95)),
        ((-hw - 5.4, 4.8, 3.6), 3.8, (1.1, 1.3, 1.2)),
        ((hw + 5.4, 4.8, 3.6), 3.8, (1.1, 1.3, 1.2)),
        ((-hw - 1.5, 9.5, 2.5), 3.6, (1.2, 1.2, 1.0)),
        ((hw + 1.5, 9.5, 2.5), 3.6, (1.2, 1.2, 1.0)),
    )
    for loc, r, sc in rocks:
        b.ico("Rock", loc, r, sub=1, scale=sc, jitter=r * 0.1)
    for i in range(8):
        s = -1 if i % 2 == 0 else 1
        r = b.rng.uniform(0.5, 1.3)
        b.ico("Rock", (s * b.rng.uniform(hw + 1.0 + r, hw + 7.0), b.rng.uniform(-3.4, -0.6), r * 0.25), r,
              sub=1, scale=(1.2, 1.0, 0.8), jitter=r * 0.15)
    # drewniana rama jak w kopalni + czaszki na belce
    for s in (-1, 1):
        b.cube("WoodDark", (s * (hw - 0.15), -0.6, (h - 0.3) / 2), (0.32, 0.32, h - 0.3), rot=(0, s * 3, 0))
    b.cube("WoodDark", (0, -0.6, h - 0.45), (2 * hw + 0.5, 0.38, 0.4))
    for x in (-1.3, 0.0, 1.3):
        b.ico("Bone", (x, -0.75, h - 0.05), 0.24, sub=1, scale=(1.0, 0.9, 1.05))
        for ex in (-0.08, 0.08):
            b.cube("CaveDark", (x + ex, -0.95, h - 0.02), (0.08, 0.05, 0.08))
    # zaostrzone pale przy wejsciu
    for s in (-1, 1):
        for k in range(3):
            x = s * (hw + 0.35 + k * 0.55)
            b.cone("Wood", (x, -1.6 - k * 0.2, 0.75), 0.1, 0.0, 1.8, seg=5, rot=(-35, 0, s * 10))
    # kosci na ziemi
    for i in range(7):
        x = b.rng.uniform(-hw - 2.0, hw + 2.0)
        y = b.rng.uniform(-3.6, -0.8)
        if i % 3 == 0:
            b.ico("Bone", (x, y, 0.1), 0.15, sub=1, scale=(1.0, 0.9, 0.85))
        else:
            b.cube("Bone", (x, y, 0.05), (0.55, 0.09, 0.09), rot=(0, 0, b.rng.uniform(0, 180)))
    # swiecace oczy w glebi
    for (x, z) in ((-1.5, 1.4), (1.2, 1.1), (0.3, 2.5), (-0.6, 0.9)):
        for ex in (-0.1, 0.1):
            b.sphere("Eye", (x + ex, depth - 0.25, z), 0.055, u=6, v=4)
    return b.build("Cave", collection=col)


def build_palisade(col):
    """Odcinek palisady 7 m wzdluz X z zaostrzonymi palami (front = -Y)."""
    b = MB(87)
    n, L = 10, 7.0
    for i in range(n):
        x = -L / 2 + (i + 0.5) * L / n
        hg = b.rng.uniform(2.1, 2.7)
        r = b.rng.uniform(0.16, 0.21)
        mat = "Wood" if i % 2 else "WoodDark"
        b.cone(mat, (x, 0, hg / 2), r, r * 0.92, hg, seg=6)
        b.cone("Wood", (x, 0, hg + 0.25), r * 0.92, 0.0, 0.5, seg=6)
    for z in (0.7, 1.7):
        b.cube("WoodDark", (0, 0.22, z), (L, 0.14, 0.16))
    for x in (-2.4, 2.4):
        b.cube("WoodDark", (x, 0.75, 0.75), (0.16, 0.16, 1.9), rot=(-35, 0, 0))    # podpory od srodka
    return b.build("Palisade", collection=col)


def build_war_banner(col):
    """Goblinski sztandar: tyczka, czerwona plachta z czaszka, czaszka na szczycie."""
    b = MB(88)
    b.cone("WoodDark", (0, 0, 2.3), 0.07, 0.05, 4.6, seg=6)
    b.cube("WoodDark", (0, 0, 4.15), (1.4, 0.09, 0.09))
    b.cube("ClothRed", (0, -0.03, 3.05), (1.15, 0.04, 2.1))
    for x in (-0.38, 0.0, 0.38):                                                    # postrzepiony dol
        b.cone("ClothRed", (x, -0.03, 1.88), 0.27, 0.0, 0.32, seg=3, rot=(180, 0, 0), scale=(1, 0.12, 1))
    b.ico("Bone", (0, -0.1, 3.25), 0.26, sub=1, scale=(1.0, 0.45, 1.05))
    for ex in (-0.09, 0.09):
        b.cube("CaveDark", (ex, -0.22, 3.3), (0.1, 0.04, 0.1))
    b.cube("Bone", (0, -0.12, 2.82), (0.7, 0.06, 0.1), rot=(0, 30, 0))
    b.cube("Bone", (0, -0.12, 2.82), (0.7, 0.06, 0.1), rot=(0, -30, 0))
    b.ico("Bone", (0, 0, 4.62), 0.22, sub=1, scale=(1.0, 1.1, 1.0))
    for ex in (-0.08, 0.08):
        b.cube("CaveDark", (ex, -0.2, 4.65), (0.08, 0.05, 0.08))
    for s in (-1, 1):
        b.cone("Bone", (s * 0.22, 0, 4.85), 0.06, 0.0, 0.35, seg=4, rot=(0, s * 40, 0))
    return b.build("WarBanner", collection=col)


def build_catapult(col):
    """Prymitywna goblinska katapulta. Strzela w strone -Y (ramie odciagniete do tylu)."""
    b = MB(89)
    for x in (-0.75, 0.75):
        b.cube("Wood", (x, 0.2, 0.75), (0.22, 3.6, 0.22))
    for y in (-1.4, 0.2, 1.8):
        b.cube("Wood", (0, y, 0.75), (1.7, 0.22, 0.22))
    for x in (-0.98, 0.98):
        for y in (-1.15, 1.45):
            b.cone("WoodDark", (x, y, 0.6), 0.6, 0.6, 0.16, seg=10, rot=(0, 90, 0))
            b.cone("Metal", (x * 1.07, y, 0.6), 0.13, 0.13, 0.08, seg=6, rot=(0, 90, 0))
    for x in (-0.75, 0.75):                                                          # stojaki z belka oporowa
        b.cube("Wood", (x, -0.75, 1.75), (0.2, 0.2, 2.1), rot=(-14, 0, 0))
        b.cube("Wood", (x, 0.15, 1.6), (0.18, 0.18, 1.9), rot=(32, 0, 0))
    b.cube("WoodDark", (0, -1.0, 2.75), (1.75, 0.26, 0.26))
    b.cube("Metal", (0, 0.2, 0.95), (1.8, 0.14, 0.14))                            # os ramienia
    b.cube("Wood", (0, 1.62, 1.39), (0.24, 3.0, 0.22), rot=(15, 0, 0))            # ramie odciagniete
    b.cone("WoodDark", (0, 3.05, 1.86), 0.42, 0.3, 0.3, seg=8)                    # lyzka
    b.ico("Rock", (0, 3.05, 2.1), 0.33, sub=1, jitter=0.04)
    b.cone("Leather", (0, 0.2, 0.95), 0.26, 0.26, 1.2, seg=8, rot=(0, 90, 0))     # skrecona lina
    for (x, y) in ((1.6, 1.2), (1.9, 1.7), (1.5, 1.9), (1.75, 1.45)):
        b.ico("Rock", (x, y, 0.25), 0.3, sub=1, jitter=0.05)
    b.ico("Rock", (1.72, 1.55, 0.6), 0.28, sub=1, jitter=0.05)
    return b.build("Catapult", collection=col)


# --------------------------------------------------------------------------- export
def export_collection(col, filename):
    bpy.ops.object.select_all(action="DESELECT")
    for o in col.all_objects:
        o.select_set(True)
    path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"EMPTY", "MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, mesh_smooth_type="FACE", use_mesh_modifiers=True,
        add_leaf_bones=False, bake_anim=False, path_mode="AUTO")
    return path


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials()
    scene = bpy.context.scene
    builders = [
        ("Tower", build_tower), ("Island", build_island),
        ("Goblin", lambda c: build_goblin(c, False)), ("GoblinBrute", lambda c: build_goblin(c, True)),
        ("Staff", build_staff), ("PotionRed", lambda c: build_potion(c, "Red")),
        ("PotionBlue", lambda c: build_potion(c, "Blue")), ("PotionTable", build_table),
        ("Torch", build_torch), ("PineTree", lambda c: build_pine(c, 21)),
        ("RoundTree", lambda c: build_round_tree(c, 22)), ("RockA", lambda c: build_rock(c, "RockA", 31)),
        ("RockB", lambda c: build_rock(c, "RockB", 32)), ("MountainA", lambda c: build_mountain(c, "MountainA", 41)),
        ("MountainB", lambda c: build_mountain(c, "MountainB", 42)), ("Tent", build_tent),
        ("Campfire", build_campfire), ("GrassTuft", build_grass),
        ("FlowersA", lambda c: build_flowers(c, "FlowersA", ["FlowerYellow", "FlowerWhite"], 71)),
        ("FlowersB", lambda c: build_flowers(c, "FlowersB", ["FlowerPink", "FlowerPurple", "FlowerWhite"], 72)),
        ("Bush", build_bush), ("Bow", build_bow), ("Arrow", build_arrow), ("Quiver", build_quiver),
        ("CastleWall", build_castle_wall), ("CastleTower", build_castle_tower), ("Keep", build_keep),
        ("House", build_house), ("Crates", build_crates), ("Cave", build_cave),
        ("Palisade", build_palisade), ("WarBanner", build_war_banner), ("Catapult", build_catapult),
    ]
    report = {}
    cols = {}
    for name, fn in builders:
        col = bpy.data.collections.new(name)
        scene.collection.children.link(col)
        fn(col)
        bpy.context.view_layer.update()
        cols[name] = col
        report[name] = export_collection(col, name + ".fbx")
        print("EXPORTED", name)

    # ---- showcase layout in the .blend (models stay at origin in FBX, we move only now)
    layout = {
        "Goblin": (-2.5, -9, 0), "GoblinBrute": (-4.5, -9, 0), "Staff": (-6.5, -8, 1.2),
        "PotionRed": (-7.2, -8, 0.9), "PotionBlue": (-7.5, -8, 0.9), "PotionTable": (-7.3, -8, 0),
        "Torch": (2.5, -6, 0), "PineTree": (8, -2, 0), "RoundTree": (-9, 1, 0), "RockA": (6, -8, 0),
        "RockB": (9, -7, 0), "Tent": (11, 3, 0), "Campfire": (7, -4, 0),
        "GrassTuft": (0.5, -7, 0), "FlowersA": (1.2, -7.5, 0), "FlowersB": (-0.4, -7.4, 0), "Bush": (4.5, -7, 0),
        "MountainA": (-30, 60, -2), "MountainB": (25, 70, -2),
        "Bow": (-3.6, -11.5, 1.6), "Arrow": (-3.2, -11.6, 1.2), "Quiver": (-2.6, -11.0, 0.0),
        "CastleWall": (-9.6, 4.0, 0), "CastleTower": (-16.5, 4.0, 0), "Keep": (0, 18, 0),
        "House": (10, 10, 0), "Crates": (6.5, 9, 0), "Cave": (-30, 30, 0),
        "Palisade": (16, -4, 0), "WarBanner": (13, -6, 0), "Catapult": (15, -8, 0),
    }
    scales = {"MountainA": (40, 40, 28), "MountainB": (35, 35, 22), "Staff": (2, 2, 2), "Bow": (1.6, 1.6, 1.6),
              "Arrow": (1.6, 1.6, 1.6), "Quiver": (1.6, 1.6, 1.6),
              "PotionRed": (2, 2, 2), "PotionBlue": (2, 2, 2)}
    for name, col in cols.items():
        roots = [o for o in col.objects if o.parent is None]
        for o in roots:
            if name in layout:
                o.location = Vector(layout[name])
            if name in scales:
                o.scale = scales[name]
    cols["PotionRed"].objects[0].location.z = 0.91
    cols["PotionBlue"].objects[0].location.z = 0.91
    cols["PotionRed"].objects[0].location.x = -7.5
    cols["PotionBlue"].objects[0].location.x = -7.2
    cols["Staff"].objects[0].location = Vector((-6.2, -8.4, 1.5))

    # preview render (workbench, flat material colors)
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    scene.collection.objects.link(sun)
    sun.rotation_euler = Euler((math.radians(50), 0, math.radians(30)))
    scene.render.engine = "BLENDER_WORKBENCH"
    sh = scene.display.shading
    sh.light = "STUDIO"
    sh.color_type = "MATERIAL"
    sh.show_shadows = True
    sh.show_cavity = True
    scene.render.resolution_x, scene.render.resolution_y = 1600, 900
    world = bpy.data.worlds.new("World")
    world.color = (0.45, 0.6, 0.85)
    scene.world = world

    def render(path, loc, target, lens=35):
        cam.location = Vector(loc)
        d = Vector(target) - cam.location
        cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
        cam_data.lens = lens
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)

    render(os.path.join(BLEND_DIR, "preview_scene.png"), (14, -30, 14), (0, 0, 5), 28)
    render(os.path.join(BLEND_DIR, "preview_props.png"), (-4.5, -13.5, 2.0), (-5, -8.5, 0.8), 40)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "Models.blend"))
    print("DONE", report)


main()
