"""RESTORY v2 - perpustakaan SHADER prosedural (tanpa tekstur gambar).
Blender 3.6 / 4.x / 5.x, Cycles & EEVEE. Semua material dibuat dari node: noise, goresan, noda, retak cat,
serat kayu, grid cutting mat, jalur PCB, scanline CRT, dst. Panggil build_all() -> mengisi rs_core.M."""
import bpy
from rs_core import M, hx

OBJ = None


# ------------------------------------------------------------------ pembungkus node
class G:
    def __init__(s, key):
        s.m = bpy.data.materials.new(key)
        s.m.use_nodes = True
        s.nt = s.m.node_tree
        s.n, s.l = s.nt.nodes, s.nt.links
        s.p = s.n["Principled BSDF"]
        s.co = s.n.new("ShaderNodeTexCoord").outputs["Object"]
        M[key] = s.m

    def node(s, t, **kw):
        n = s.n.new(t)
        for k, v in kw.items():
            setattr(n, k, v)
        return n

    def _set(s, n, idx, v):
        if isinstance(v, (int, float)):
            n.inputs[idx].default_value = v
        elif isinstance(v, (tuple, list)):
            try:
                n.inputs[idx].default_value = (*v[:3], 1.0)
            except (TypeError, ValueError):
                n.inputs[idx].default_value = tuple(v[:3])
        elif v is not None:
            s.l.new(v, n.inputs[idx])

    def math(s, op, a, b=None, c=None, clamp=False):
        n = s.node("ShaderNodeMath", operation=op, use_clamp=clamp)
        for i, v in enumerate((a, b, c)):
            if v is not None:
                s._set(n, i, v)
        return n.outputs[0]

    def lerp(s, a, b, f):
        return s.math('MULTIPLY_ADD', f, b - a, a)

    def noise(s, scale, detail=5.0, rough=0.55, vec=None, stretch=None, distort=0.0):
        v = vec or s.co
        if stretch:
            mp = s.node("ShaderNodeMapping")
            mp.inputs["Scale"].default_value = stretch
            s.l.new(v, mp.inputs["Vector"])
            v = mp.outputs[0]
        n = s.node("ShaderNodeTexNoise")
        n.inputs["Scale"].default_value = scale
        n.inputs["Detail"].default_value = detail
        n.inputs["Roughness"].default_value = rough
        if "Distortion" in n.inputs:
            n.inputs["Distortion"].default_value = distort
        s.l.new(v, n.inputs["Vector"])
        return n.outputs["Fac"]

    def ramp(s, src, a, b, ca=None, cb=None):
        r = s.node("ShaderNodeValToRGB")
        a = max(0.0, min(0.98, a))
        b = max(a + 0.01, min(1.0, b))
        r.color_ramp.elements[0].position = a
        r.color_ramp.elements[1].position = b
        if ca:
            r.color_ramp.elements[0].color = (*ca[:3], 1)
        if cb:
            r.color_ramp.elements[1].color = (*cb[:3], 1)
        s.l.new(src, r.inputs[0])
        return r.outputs[0]

    def mix(s, fac, a, b):
        try:
            n = s.node("ShaderNodeMix", data_type='RGBA')
            fi, ai, bi, out = 0, 6, 7, 2
        except Exception:
            n = s.node("ShaderNodeMixRGB")
            fi, ai, bi, out = 0, 1, 2, 0
        for idx, v in ((fi, fac), (ai, a), (bi, b)):
            s._set(n, idx, v)
        return n.outputs[out]

    def xyz(s, vec=None):
        n = s.node("ShaderNodeSeparateXYZ")
        s.l.new(vec or s.co, n.inputs[0])
        return n.outputs["X"], n.outputs["Y"], n.outputs["Z"]

    def band(s, coord, pitch, width, soft=0.35):
        """Garis berulang tiap 'pitch' sepanjang koordinat -> mask 0..1 (anti-alias halus)."""
        d = s.math('PINGPONG', coord, pitch / 2)
        n = s.node("ShaderNodeMapRange")
        n.inputs[0].default_value = 0
        s.l.new(d, n.inputs[0])
        n.inputs[1].default_value = width
        n.inputs[2].default_value = width * (1 + soft * 4)
        n.inputs[3].default_value = 1.0
        n.inputs[4].default_value = 0.0
        return n.outputs[0]

    def bump(s, h, strength=0.2, dist=0.01):
        b = s.node("ShaderNodeBump")
        b.inputs["Strength"].default_value = strength
        b.inputs["Distance"].default_value = dist
        s.l.new(h, b.inputs["Height"])
        s.set_in("Normal", b.outputs["Normal"])

    def set_in(s, names, v):
        for nm in names.split("|"):
            if nm in s.p.inputs:
                sk = s.p.inputs[nm]
                if isinstance(v, (int, float, tuple, list)):
                    sk.default_value = v if not isinstance(v, (tuple, list)) else (*v[:3], 1.0)
                else:
                    s.l.new(v, sk)
                return True
        return False


def _fin(g, color=None, rough=None, metal=None):
    if color is not None:
        g.set_in("Base Color", color)
    if rough is not None:
        g.set_in("Roughness", rough)
    if metal is not None:
        g.set_in("Metallic", metal)
    return g


# ------------------------------------------------------------------ material umum (PBR + noda + goresan)
def pbr(key, hexcol, rough=0.5, metal=0.0, var=0.10, bump=0.12, bscale=90.0, scratch=0.0, rvar=0.15,
        emit=None, estr=0.0, spec=0.5, coat=0.0, aniso=0.0, aniso_stretch=None):
    """Material standar: variasi warna lembut, mikro-bump, variasi roughness, goresan opsional."""
    g = G(key)
    base = hx(hexcol)
    dark = tuple(c * 0.72 for c in base)
    lite = tuple(min(1.0, c * 1.18 + 0.01) for c in base)
    mott = g.ramp(g.noise(6.0, 5, 0.6), 0.30, 0.75)
    col = g.mix(g.math('MULTIPLY', mott, var * 2.2), base, dark)
    col = g.mix(g.math('MULTIPLY', g.ramp(g.noise(22.0, 4, 0.5), 0.55, 0.85), var), col, lite)
    mic = g.noise(bscale, 3.0, 0.5)
    r = g.lerp(max(0.02, rough - rvar), min(1.0, rough + rvar), mic)
    height = g.math('MULTIPLY', mic, 1.0)
    if scratch > 0:
        sa = g.ramp(g.noise(1.0, 2, 0.5, stretch=(1, 90, 90)), 0.62, 0.70)
        sb = g.ramp(g.noise(1.0, 2, 0.5, stretch=(90, 1, 60)), 0.64, 0.72)
        sc = g.math('MAXIMUM', sa, sb)
        sc = g.math('MULTIPLY', sc, scratch)
        r = g.math('ADD', r, g.math('MULTIPLY', sc, 0.35), clamp=True)
        col = g.mix(g.math('MULTIPLY', sc, 0.6), col, lite)
        height = g.math('ADD', height, g.math('MULTIPLY', sc, -0.6))
    g.set_in("Base Color", col)
    g.set_in("Roughness", r)
    g.set_in("Metallic", metal)
    g.set_in("Specular IOR Level|Specular", spec)
    if coat:
        g.set_in("Coat Weight|Clearcoat", coat)
        g.set_in("Coat Roughness|Clearcoat Roughness", 0.12)
    if aniso:
        g.set_in("Anisotropic", aniso)
    if bump:
        g.bump(height, bump, 0.003)
    if emit:
        g.set_in("Emission Color|Emission", hx(emit))
        g.set_in("Emission Strength", estr or 1.0)
    return g


def brushed(key, hexcol, rough=0.32, metal=1.0, streak=0.5):
    """Logam sikat: goresan memanjang searah sumbu X lokal + anisotropi."""
    g = pbr(key, hexcol, rough, metal, var=0.06, bump=0.0, scratch=0.5, aniso=0.5)
    fine = g.noise(1.0, 3, 0.7, stretch=(2, 420, 420))
    g.bump(fine, streak * 0.25, 0.0015)
    g.set_in("Roughness", g.lerp(rough - 0.1, rough + 0.12, g.noise(1.0, 2, 0.5, stretch=(2, 300, 300))))
    return g


def painted(key, hexcol, under="#9aa0a6", rough=0.45, chips=0.5, grime=0.5):
    """Cat dengan serpihan terkelupas (logam kelihatan) + kotoran di cekungan."""
    g = G(key)
    base, und = hx(hexcol), hx(under)
    chip = g.ramp(g.noise(18.0, 8, 0.62, distort=1.0), 0.70 - 0.12 * chips, 0.725 - 0.12 * chips)
    mott = g.ramp(g.noise(5.0, 5, 0.6), 0.3, 0.8)
    paint = g.mix(g.math('MULTIPLY', mott, 0.22), base, tuple(c * 0.7 for c in base))
    dirt = g.ramp(g.noise(30.0, 6, 0.6), 0.6, 0.85)
    paint = g.mix(g.math('MULTIPLY', dirt, 0.25 * grime), paint, (0.08, 0.06, 0.04))
    col = g.mix(chip, paint, und)
    g.set_in("Base Color", col)
    g.set_in("Metallic", chip)
    g.set_in("Roughness", g.lerp(rough, 0.55, chip))
    g.set_in("Coat Weight|Clearcoat", 0.35)
    g.bump(g.math('SUBTRACT', g.noise(80.0, 3), chip), 0.15, 0.003)
    return g


def wood(key, light="#c28a52", dark="#6b3f1d", rough=0.5, scale=7.0, stain=0.25):
    """Kayu: serat bergelombang (wave rings) + pori memanjang + noda."""
    g = G(key)
    w = g.node("ShaderNodeTexWave", wave_type='RINGS', rings_direction='X', wave_profile='SIN')
    w.inputs["Scale"].default_value = scale
    w.inputs["Distortion"].default_value = 5.0
    w.inputs["Detail"].default_value = 3.0
    w.inputs["Detail Scale"].default_value = 1.5
    w.inputs["Detail Roughness"].default_value = 0.6
    g.l.new(g.co, w.inputs["Vector"])
    rings = g.ramp(w.outputs["Fac"], 0.25, 0.75)
    pores = g.ramp(g.noise(1.0, 4, 0.6, stretch=(6, 260, 260)), 0.40, 0.70)
    col = g.mix(rings, hx(light), hx(dark))
    col = g.mix(g.math('MULTIPLY', pores, 0.35), col, tuple(c * 0.55 for c in hx(dark)))
    col = g.mix(g.math('MULTIPLY', g.ramp(g.noise(3.0, 5, 0.6), 0.45, 0.8), stain), col, tuple(c * 0.6 for c in hx(dark)))
    g.set_in("Base Color", col)
    g.set_in("Roughness", g.lerp(rough + 0.12, rough - 0.12, pores))
    g.set_in("Specular IOR Level|Specular", 0.35)
    g.bump(g.math('ADD', g.math('MULTIPLY', pores, 0.7), g.math('MULTIPLY', rings, 0.3)), 0.25, 0.002)
    return g


def cutting_mat(key="mat_grid", base="#2c6e8f", line="#bfe9f5", minor=0.02, major=0.10):
    """Cutting mat: grid minor/mayor + garis tengah + noda goresan pisau + sedikit mengkilap karet."""
    g = G(key)
    x, y, _ = g.xyz()
    lm = g.math('MAXIMUM', g.band(x, minor, 0.00045), g.band(y, minor, 0.00045))
    lM = g.math('MAXIMUM', g.band(x, major, 0.0009), g.band(y, major, 0.0009))
    col = g.mix(g.math('MULTIPLY', g.ramp(g.noise(7.0, 5, 0.6), 0.3, 0.8), 0.25), hx(base), tuple(c * 0.75 for c in hx(base)))
    cuts = g.ramp(g.noise(1.0, 2, 0.5, stretch=(160, 3, 40)), 0.66, 0.70)
    cuts2 = g.ramp(g.noise(1.0, 2, 0.5, stretch=(4, 140, 30)), 0.67, 0.71)
    cut = g.math('MAXIMUM', cuts, cuts2)
    col = g.mix(g.math('MULTIPLY', lm, 0.55), col, hx(line))
    col = g.mix(g.math('MULTIPLY', lM, 0.9), col, hx(line))
    col = g.mix(g.math('MULTIPLY', cut, 0.35), col, tuple(c * 1.35 for c in hx(base)))
    g.set_in("Base Color", col)
    g.set_in("Roughness", g.lerp(0.55, 0.72, g.noise(120.0, 2)))
    g.set_in("Specular IOR Level|Specular", 0.45)
    g.bump(g.math('SUBTRACT', g.noise(200.0, 2), g.math('MULTIPLY', cut, 0.8)), 0.12, 0.002)
    return g


def pcb(key="pcb_green", mask="#0f5a2e"):
    """PCB: solder-mask hijau + jalur tembaga/emas (Voronoi edge) + pad bulat + silkscreen putih samar."""
    g = G(key)
    vor = g.node("ShaderNodeTexVoronoi", feature='DISTANCE_TO_EDGE')
    vor.inputs["Scale"].default_value = 140.0
    g.l.new(g.co, vor.inputs["Vector"])
    trace = g.math('SUBTRACT', 1.0, g.ramp(vor.outputs["Distance"], 0.03, 0.06))
    pad = g.node("ShaderNodeTexVoronoi", feature='F1')
    pad.inputs["Scale"].default_value = 260.0
    g.l.new(g.co, pad.inputs["Vector"])
    padm = g.math('SUBTRACT', 1.0, g.ramp(pad.outputs["Distance"], 0.10, 0.16))
    cu = g.math('MAXIMUM', g.math('MULTIPLY', trace, 0.65), padm)
    col = g.mix(g.math('MULTIPLY', g.ramp(g.noise(9.0, 4), 0.4, 0.8), 0.25), hx(mask), tuple(c * 0.6 for c in hx(mask)))
    col = g.mix(cu, col, hx("#c9a24b"))
    g.set_in("Base Color", col)
    g.set_in("Metallic", g.math('MULTIPLY', cu, 0.9))
    g.set_in("Roughness", g.lerp(0.38, 0.28, cu))
    g.bump(g.math('MULTIPLY', cu, 0.5), 0.25, 0.0008)
    return g


def crt_screen(key="crt_screen", color="#4c8bd6"):
    """Layar CRT menyala: scanline horizontal, vignette, glow lembut."""
    g = G(key)
    x, _, z = g.xyz()
    scan = g.band(z, 0.0035, 0.0007, 0.6)
    vx = g.math('MULTIPLY', x, x)
    vz = g.math('MULTIPLY', z, z)
    vig = g.math('SQRT', g.math('ADD', g.math('MULTIPLY', vx, 38.0), g.math('MULTIPLY', vz, 70.0)))
    vig = g.math('SUBTRACT', 1.15, vig, clamp=True)
    k = g.math('MULTIPLY', g.math('SUBTRACT', 1.0, g.math('MULTIPLY', scan, 0.35)), vig)
    col = g.mix(1.0, (0, 0, 0), hx(color))
    g.set_in("Base Color", (0.01, 0.015, 0.03))
    g.set_in("Roughness", 0.15)
    g.set_in("Emission Color|Emission", g.mix(g.math('SUBTRACT', 1.0, k, clamp=True), col, tuple(c * 0.55 for c in hx(color))))
    g.set_in("Emission Strength", 1.6)
    return g


def lcd(key="lcd_green", on="#9bbc0f", off="#0f380f", pitch=0.0007):
    """LCD gaya GameBoy: pixel grid halus, pantulan kaca."""
    g = G(key)
    x, y, _ = g.xyz()
    grid = g.math('MAXIMUM', g.band(x, pitch, pitch * 0.09), g.band(y, pitch, pitch * 0.09))
    col = g.mix(g.math('MULTIPLY', grid, 0.45), hx(on), hx(off))
    col = g.mix(g.math('MULTIPLY', g.ramp(g.noise(30.0, 3), 0.4, 0.9), 0.12), col, tuple(c * 0.8 for c in hx(on)))
    g.set_in("Base Color", col)
    g.set_in("Roughness", 0.18)
    g.set_in("Emission Color|Emission", g.mix(0.0, col, col))
    g.set_in("Emission Strength", 0.35)
    return g


def lined_paper(key="paper_lined", paper="#e8e0c8", line="#6aa0c8", pitch=0.008, margin=-0.1):
    g = G(key)
    x, y, _ = g.xyz()
    ln = g.band(y, pitch, 0.00035)
    mg = g.band(g.math('SUBTRACT', x, margin), 10.0, 0.0006)
    col = g.mix(g.math('MULTIPLY', g.ramp(g.noise(8.0, 5), 0.35, 0.8), 0.15), hx(paper), tuple(c * 0.82 for c in hx(paper)))
    col = g.mix(g.math('MULTIPLY', ln, 0.6), col, hx(line))
    col = g.mix(g.math('MULTIPLY', mg, 0.7), col, hx("#c85a5a"))
    g.set_in("Base Color", col)
    g.set_in("Roughness", 0.9)
    g.bump(g.noise(300.0, 3), 0.1, 0.0005)
    return g


def cardboard(key="cardboard", base="#b98a52"):
    g = G(key)
    fl = g.band(g.xyz()[0], 0.006, 0.0014, 0.8)
    col = g.mix(g.math('MULTIPLY', g.ramp(g.noise(10.0, 6), 0.3, 0.8), 0.35), hx(base), tuple(c * 0.68 for c in hx(base)))
    col = g.mix(g.math('MULTIPLY', fl, 0.18), col, tuple(c * 0.75 for c in hx(base)))
    g.set_in("Base Color", col)
    g.set_in("Roughness", 0.92)
    g.bump(g.math('ADD', g.noise(150.0, 4), g.math('MULTIPLY', fl, 0.5)), 0.35, 0.002)
    return g


def glass(key, hexcol="#ffffff", rough=0.03, ior=1.45, alpha=1.0):
    g = G(key)
    g.set_in("Base Color", hx(hexcol))
    g.set_in("Roughness", rough)
    g.set_in("Transmission Weight|Transmission", alpha)
    g.set_in("IOR", ior)
    g.set_in("Specular IOR Level|Specular", 0.8)
    g.bump(g.noise(300.0, 2), 0.02, 0.001)
    try:
        g.m.blend_method = 'BLEND'
        g.m.surface_render_method = 'BLENDED'
    except Exception:
        pass
    return g


def translucent_plastic(key, hexcol, rough=0.12):
    """Plastik tembus pandang berwarna (casing GameBoy Color / jelly)."""
    g = pbr(key, hexcol, rough, 0.0, var=0.05, bump=0.05, scratch=0.6, coat=0.6)
    g.set_in("Transmission Weight|Transmission", 0.55)
    g.set_in("IOR", 1.5)
    return g


def neon(key, hexcol, strength=6.0):
    g = G(key)
    g.set_in("Base Color", hx(hexcol))
    g.set_in("Emission Color|Emission", hx(hexcol))
    g.set_in("Emission Strength", strength)
    return g


def foliage(key, a="#2f7d3a", b="#8fd16b"):
    g = G(key)
    vein = g.band(g.xyz()[0], 0.01, 0.0012)
    col = g.mix(g.ramp(g.noise(8.0, 4), 0.3, 0.8), hx(a), hx(b))
    col = g.mix(g.math('MULTIPLY', vein, 0.3), col, tuple(c * 1.25 for c in hx(b)))
    g.set_in("Base Color", col)
    g.set_in("Roughness", 0.55)
    g.set_in("Subsurface Weight|Subsurface", 0.1)
    g.bump(vein, 0.15, 0.001)
    return g


def terracotta(key="terracotta"):
    g = pbr(key, "#b4552e", 0.85, 0.0, var=0.25, bump=0.3, bscale=60, rvar=0.1)
    return g


def fabric(key, hexcol, weave=0.0016):
    g = G(key)
    x, y, _ = g.xyz()
    wv = g.math('MAXIMUM', g.band(x, weave, weave * 0.3), g.band(y, weave, weave * 0.3))
    col = g.mix(g.math('MULTIPLY', wv, 0.25), hx(hexcol), tuple(c * 0.7 for c in hx(hexcol)))
    g.set_in("Base Color", col)
    g.set_in("Roughness", 0.95)
    g.bump(wv, 0.4, 0.0008)
    return g


def blind_slat(key="blind_slat", color="#b3382c"):
    """Lamela tirai: cat merah + sedikit debu + bekas lipatan memanjang."""
    g = painted(key, color, "#8c8c8c", 0.5, chips=0.12, grime=0.8)
    g.bump(g.noise(1.0, 2, 0.5, stretch=(1, 240, 3)), 0.25, 0.002)
    return g


# ------------------------------------------------------------------ katalog material
def build_all():
    # plastik
    pbr("abs_beige", "#d8cdb0", 0.52, 0, var=0.12, bump=0.10, scratch=0.5, coat=0.1)      # beige tua
    pbr("beige", "#d8cdb0", 0.52, 0, var=0.12, bump=0.10, scratch=0.5)
    pbr("cream", "#e4dcc4", 0.5, 0, var=0.08, bump=0.08, scratch=0.4)
    pbr("white", "#e9e9e6", 0.45, 0, var=0.05, bump=0.06, scratch=0.3)
    pbr("black", "#0c0c0e", 0.38, 0, var=0.05, bump=0.08, scratch=0.5)
    pbr("plastic", "#26272b", 0.42, 0, var=0.06, bump=0.1, scratch=0.5)
    pbr("plastic_dark", "#1a1b1e", 0.45, 0, var=0.06, bump=0.1, scratch=0.5)
    pbr("dark", "#222428", 0.5, 0, var=0.08, bump=0.1, scratch=0.4)
    pbr("grey", "#7a7d82", 0.5, 0, var=0.1, bump=0.1, scratch=0.5)
    pbr("grey_bin", "#8a8d92", 0.55, 0, var=0.1, bump=0.15, scratch=0.5)
    pbr("key_blue", "#5d83b5", 0.42, 0, var=0.08, bump=0.1, scratch=0.5)
    pbr("key_orange", "#d9732a", 0.42, 0, var=0.08, bump=0.1, scratch=0.5)
    pbr("key_grey", "#b8b4a6", 0.45, 0, var=0.08, bump=0.1, scratch=0.5)
    pbr("handle_red", "#d03a2c", 0.38, 0, var=0.06, bump=0.08, scratch=0.5, coat=0.4)
    pbr("handle_yellow", "#e5b928", 0.4, 0, var=0.06, bump=0.08, scratch=0.5, coat=0.3)
    pbr("yellow", "#e3b52b", 0.45, 0, var=0.08, bump=0.08, scratch=0.4)
    pbr("orange", "#e8791e", 0.42, 0, var=0.06, bump=0.08, scratch=0.4)
    pbr("red", "#c9302c", 0.45, 0, var=0.06, bump=0.08, scratch=0.4)
    pbr("tool_red", "#c9302c", 0.45, 0, var=0.06, bump=0.08, scratch=0.4)
    pbr("tool_green", "#2d9a5a", 0.45, 0, var=0.06, bump=0.08)
    pbr("tool_blue", "#2f62b8", 0.45, 0, var=0.06, bump=0.08)
    pbr("tool_yellow", "#e5b928", 0.45, 0, var=0.06, bump=0.08)
    pbr("green_box", "#5d8a6a", 0.5, 0, var=0.12, bump=0.12, scratch=0.5)
    pbr("label_blue", "#1f55b0", 0.45, 0, var=0.05, bump=0.04)
    pbr("tan", "#d9c8a0", 0.85, 0, var=0.15, bump=0.2)
    pbr("pad", "#2c3036", 0.92, 0, var=0.05, bump=0.2, bscale=300)
    translucent_plastic("jelly_purple", "#6a3fc0")
    translucent_plastic("jelly_teal", "#2aa9a0")
    translucent_plastic("smoke", "#222428", 0.05)
    # karet
    pbr("rubber", "#141416", 0.88, 0, var=0.05, bump=0.3, bscale=220)
    pbr("rubber_grey", "#4a4d52", 0.9, 0, var=0.08, bump=0.3, bscale=200)
    pbr("bristle_black", "#1b1b1d", 0.8, 0, var=0.1, bump=0.0)
    pbr("rubber_dome", "#c9c3b0", 0.7, 0, var=0.08, bump=0.1)
    # logam
    brushed("steel", "#b4b9bf", 0.30)
    brushed("alu", "#a8adb3", 0.35, streak=0.8)
    brushed("steel_dark", "#5d6167", 0.38)
    pbr("chrome", "#dfe3e8", 0.10, 1.0, var=0.03, bump=0.02, scratch=0.5, rvar=0.05)
    pbr("black_oxide", "#17181a", 0.45, 0.9, var=0.05, bump=0.05, scratch=0.7)
    pbr("tip", "#8d9096", 0.3, 0.95, var=0.06, bump=0.03, scratch=0.6)
    pbr("screw", "#c2c6cb", 0.25, 1.0, var=0.05, bump=0.02, scratch=0.6)
    pbr("screw_dark", "#25272a", 0.5, 0.8, var=0.03, bump=0.0)
    pbr("gold", "#d6aa45", 0.22, 1.0, var=0.08, bump=0.02)
    pbr("brass", "#b89037", 0.3, 1.0, var=0.1, bump=0.03, scratch=0.5)
    pbr("copper", "#b86a3c", 0.3, 1.0, var=0.12, bump=0.03, scratch=0.4)
    pbr("solder", "#d5d6d8", 0.2, 1.0, var=0.12, bump=0.1, bscale=40)
    painted("tool_box", "#c53a2a", "#9aa0a6", 0.42, 0.55)
    painted("green_paint", "#3d7a54", "#9aa0a6", 0.45, 0.4)
    painted("grey_enamel", "#7d8288", "#aeb2b7", 0.45, 0.3)
    painted("red_dark", "#8f2a25", "#9aa0a6", 0.5, 0.3)
    blind_slat("blind_slat", "#b3382c")
    # kayu
    wood("wood", "#c28a52", "#6b3f1d", 0.5, 7)
    wood("wood_light", "#d9a76a", "#9a6a38", 0.5, 8)
    wood("wood_dark", "#7a4a26", "#3d2210", 0.5, 6)
    wood("wood_dip", "#2f5fb0", "#18376e", 0.45, 9, stain=0.1)
    # permukaan kerja
    cutting_mat("mat_grid")
    pcb("pcb")
    pcb("pcb_blue", "#14407a")
    pbr("pcb_flat", "#0f5a2e", 0.4, 0, var=0.12, bump=0.1)
    lined_paper("paper")
    lined_paper("paper_lined")
    pbr("newsprint", "#d8d3c0", 0.92, 0, var=0.15, bump=0.12, bscale=200)
    pbr("ink", "#1a1a1c", 0.7, 0)
    cardboard("cardboard")
    pbr("wall", "#8a6b4e", 0.9, 0, var=0.2, bump=0.25, bscale=40)
    pbr("plaster", "#b9a58a", 0.92, 0, var=0.22, bump=0.3, bscale=30)
    # layar & cahaya
    crt_screen("screen_blue")
    crt_screen("crt_screen")
    lcd("lcd_green")
    lcd("lcd_grey", "#b8c4b0", "#4a5a48", 0.0008)
    neon("screen_green", "#7cf29a", 3.0)
    neon("led", "#3ddc84", 4.0)
    neon("led_red", "#ff3b30", 4.0)
    neon("led_amber", "#ffae3a", 4.0)
    neon("bulb", "#ffe2a8", 12.0)
    neon("lantern", "#ffb25a", 5.0)
    neon("clock_digit", "#ff5a2a", 5.0)
    neon("hot_tip", "#ff6a1a", 5.0)
    # kaca
    glass("glass", "#e8f2f4", 0.03)
    glass("glass_amber", "#c47a22", 0.05, alpha=0.85)
    glass("glass_green", "#3f8f5a", 0.05, alpha=0.85)
    glass("glass_clear", "#ffffff", 0.02, alpha=1.0)
    # organik / kain
    foliage("leaf")
    terracotta("terracotta")
    fabric("cloth_red", "#a93a30")
    fabric("cloth_beige", "#c9b790")
    pbr("darumared", "#c42d2a", 0.4, 0, var=0.05, bump=0.05, coat=0.5)
    pbr("pin_green", "#4aa36a", 0.5)
    pbr("label_white", "#f2f2ee", 0.6)
    pbr("label_red", "#d42f2a", 0.55)
    return M
