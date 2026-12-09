"""RESTORY v2 - core: helper geometri + state koleksi/grup. Dipakai semua modul rs_*.py"""
import bpy
import bmesh
import math
from math import radians as R, pi, sin, cos

M = {}            # material (diisi rs_shaders.build_all)
COLL = None       # collection aktif
CUR = None        # grup (Empty) aktif -> induk objek baru


# ------------------------------------------------------------------ util
def hx(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(((v + 0.055) / 1.055) ** 2.4 if v > 0.04045 else v / 12.92 for v in c)


def use_collection(name):
    global COLL
    COLL = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if COLL.name not in bpy.context.scene.collection.children:
        bpy.context.scene.collection.children.link(COLL)
    return COLL


def begin(name, loc=(0, 0, 0), rot=(0, 0, 0), size=0.02):
    """Mulai grup (Empty). Objek berikutnya jadi anak grup (koordinat lokal)."""
    global CUR
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = 'PLAIN_AXES'
    e.empty_display_size = size
    e.location = loc
    e.rotation_euler = rot
    COLL.objects.link(e)
    e.parent = CUR
    CUR = e
    return e


def end():
    global CUR
    CUR = CUR.parent if CUR else None


def reset_state():
    global CUR
    CUR = None


def prop(o, **kw):
    """Custom property (ikut ter-ekspor ke glTF extras -> bisa dibaca Unity/Godot)."""
    for k, v in kw.items():
        o[k] = v
    return o


def _mat(m):
    if m is None:
        return None
    return M[m] if isinstance(m, str) else m


def _fin(o, name, m, smooth=False):
    o.name = name
    mm = _mat(m)
    if mm is not None:
        o.data.materials.append(mm)
    for c in list(o.users_collection):
        c.objects.unlink(o)
    COLL.objects.link(o)
    o.parent = CUR
    if smooth and o.type == 'MESH':
        for p in o.data.polygons:
            p.use_smooth = True
    return o


def _active():
    return bpy.context.active_object


# ------------------------------------------------------------------ primitif
def box(name, loc, dim, m, rot=(0, 0, 0), bevel=0.0008, seg=3):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = _active()
    o.scale = dim
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel:
        b = o.modifiers.new("Bevel", 'BEVEL')
        b.width = min(bevel, min(dim) / 3)
        b.segments = seg
        b.limit_method = 'ANGLE'
    _fin(o, name, m)
    if bevel:
        bpy.ops.object.shade_smooth()
        o.modifiers.new("Normals", 'EDGE_SPLIT').split_angle = R(35)
    return o


def cyl(name, loc, r, h, m, rot=(0, 0, 0), verts=32, bevel=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=h, location=loc, rotation=rot)
    o = _active()
    bpy.ops.object.shade_smooth()
    if bevel:
        b = o.modifiers.new("Bevel", 'BEVEL')
        b.width = min(bevel, r / 2, h / 3)
        b.segments = 2
    return _fin(o, name, m)


def cone(name, loc, r1, r2, h, m, rot=(0, 0, 0), verts=32):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=h, location=loc, rotation=rot)
    o = _active()
    bpy.ops.object.shade_smooth()
    return _fin(o, name, m)


def sphere(name, loc, r, m, scale=(1, 1, 1), seg=24):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=max(8, seg // 2), radius=r, location=loc)
    o = _active()
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bpy.ops.object.shade_smooth()
    return _fin(o, name, m)


def torus(name, loc, major, minor, m, rot=(0, 0, 0), mseg=32, nseg=12):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, major_segments=mseg,
                                     minor_segments=nseg, location=loc, rotation=rot)
    o = _active()
    bpy.ops.object.shade_smooth()
    return _fin(o, name, m)


def text(name, loc, s, size, m, rot=(R(90), 0, 0), align='CENTER', extrude=0.0003, font=None):
    bpy.ops.object.text_add(location=loc, rotation=rot)
    o = _active()
    o.data.body = s
    o.data.size = size
    o.data.align_x = align
    o.data.extrude = extrude
    if font is not None:
        o.data.font = font
    return _fin(o, name, m)


def _to_obj(name, bm, loc, rot, m, smooth=True, split=40):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    o.location = loc
    o.rotation_euler = rot
    COLL.objects.link(o)
    _fin(o, name, m, smooth)
    if split:
        o.modifiers.new("EdgeSplit", 'EDGE_SPLIT').split_angle = R(split)
    return o


def lathe(name, prof, m, loc=(0, 0, 0), rot=(0, 0, 0), segs=48, split=40):
    """Bentuk putar dari profil [(radius, z), ...] (awal & akhir r=0 menutup)."""
    bm = bmesh.new()
    vs = [bm.verts.new((r, 0, z)) for r, z in prof]
    es = [bm.edges.new((vs[i], vs[i + 1])) for i in range(len(vs) - 1)]
    bmesh.ops.spin(bm, geom=vs + es, cent=(0, 0, 0), axis=(0, 0, 1), dvec=(0, 0, 0), angle=2 * pi, steps=segs,
                   use_merge=True)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _to_obj(name, bm, loc, rot, m, True, split)


def fluted(name, loc, r_out, r_in, n, h, m, rot=(0, 0, 0), cap=True, twist=0.0):
    """Silinder beralur (knurl/grip): penampang bintang n alur, tinggi h (pusat di loc)."""
    bm = bmesh.new()
    pts = []
    for i in range(n * 2):
        a = pi * i / n
        r = r_out if i % 2 == 0 else r_in
        pts.append((r * cos(a), r * sin(a)))
    lo = [bm.verts.new((x, y, -h / 2)) for x, y in pts]
    hi = [bm.verts.new((x * cos(twist) - y * sin(twist), x * sin(twist) + y * cos(twist), h / 2)) for x, y in pts]
    k = len(pts)
    for i in range(k):
        bm.faces.new((lo[i], lo[(i + 1) % k], hi[(i + 1) % k], hi[i]))
    if cap:
        bm.faces.new(lo[::-1])
        bm.faces.new(hi)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _to_obj(name, bm, loc, rot, m, False, 30)


def cable(name, pts, r, m, res=8):
    """Kabel lentur (kurva bevel) lewat titik pts [(x,y,z),...]."""
    cu = bpy.data.curves.new(name, 'CURVE')
    cu.dimensions = '3D'
    cu.bevel_depth = r
    cu.bevel_resolution = 3
    cu.resolution_u = res
    cu.use_fill_caps = True
    sp = cu.splines.new('BEZIER')
    sp.bezier_points.add(len(pts) - 1)
    for bp, p in zip(sp.bezier_points, pts):
        bp.co = p
        bp.handle_left_type = 'AUTO'
        bp.handle_right_type = 'AUTO'
    o = bpy.data.objects.new(name, cu)
    COLL.objects.link(o)
    return _fin(o, name, m)


def bristles(name, pts, base_z, h, r, m, lean=0.0, jitter=0.0015, hj=0.003, seed=3):
    """Banyak bulu sikat dalam satu mesh (kerucut 5 sisi), sedikit acak."""
    import random
    rnd = random.Random(seed)
    bm = bmesh.new()
    for (x, y) in pts:
        hh = h + rnd.uniform(-hj, hj)
        vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=5, radius1=r, radius2=r * 0.5, depth=hh)["verts"]
        bmesh.ops.translate(bm, vec=(x, y, base_z + hh / 2), verts=vs)
        dx = x * lean + rnd.uniform(-jitter, jitter)
        dy = y * lean + rnd.uniform(-jitter, jitter)
        for v in vs:
            if v.co.z > base_z + hh / 2:
                v.co.x += dx
                v.co.y += dy
    return _to_obj(name, bm, (0, 0, 0), (0, 0, 0), m, True, 0)


def ring_of(prefix, n, radius, z, make, start=0.0):
    """Panggil make(i, x, y, angle) n kali di sekeliling lingkaran (untuk baut, lubang, dll)."""
    out = []
    for i in range(n):
        a = start + 2 * pi * i / n
        out.append(make(i, radius * cos(a), radius * sin(a), a))
    return out


def grid_pts(nx, ny, pitch, jitter=0.0):
    import random
    rnd = random.Random(11)
    return [((i - (nx - 1) / 2) * pitch + rnd.uniform(-jitter, jitter),
             (j - (ny - 1) / 2) * pitch + rnd.uniform(-jitter, jitter)) for i in range(nx) for j in range(ny)]


def round_pts(radius, pitch):
    pts = [(0.0, 0.0)]
    r = pitch
    while r <= radius:
        n = max(6, int(2 * pi * r / pitch))
        pts += [(r * cos(2 * pi * k / n), r * sin(2 * pi * k / n)) for k in range(n)]
        r += pitch
    return pts


# ------------------------------------------------------------------ baut Phillips realistis
def screw(name, loc, r=0.0018, h=0.0014, m="screw", axis='Z', shaft=0.004, **props):
    """Baut kepala cembung + slot Phillips (+) dan ulir. axis: arah kepala 'Z','-Z','X','-X','Y','-Y'."""
    rot = {'Z': (0, 0, 0), '-Z': (pi, 0, 0), 'X': (0, pi / 2, 0), '-X': (0, -pi / 2, 0),
           'Y': (-pi / 2, 0, 0), '-Y': (pi / 2, 0, 0)}[axis]
    g = begin(name, loc, rot, 0.004)
    lathe(name + "_Head", [(0, h * 1.02), (r * 0.45, h), (r * 0.85, h * 0.7), (r, h * 0.25), (r, 0), (r * 0.9, -h * 0.1),
                           (0, -h * 0.1)], m, segs=24)
    for i, a in enumerate((0, 90)):
        box(name + f"_Slot{i}", (0, 0, h * 0.78), (r * 1.25, r * 0.22, h * 0.5), "screw_dark", rot=(0, 0, R(a)),
            bevel=0)
    cyl(name + "_Shaft", (0, 0, -shaft / 2 - h * 0.1), r * 0.62, shaft, m, verts=12)
    for k in range(3):
        torus(name + f"_Thread{k}", (0, 0, -shaft * (0.25 + 0.25 * k)), r * 0.62, r * 0.1, m, mseg=12, nseg=4)
    end()
    prop(g, rs_type="screw", **props)
    return g
