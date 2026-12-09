"""RESTORY v2 - REMAKE WORKSHOP: ruangan + meja kerja dari props/alat/perangkat detail + pencahayaan + kamera.
Pakai rs_core / rs_shaders / rs_props / rs_tools / rs_devices."""
import bpy
from rs_core import *
from rs_core import M
import rs_core as C
import rs_shaders as S
import rs_props as P
import rs_tools as T
import rs_devices as D

DZ = 0.75                      # tinggi permukaan meja

# ============================== SETTINGS ==============================
DEVICE_ON_MAT = "gameboy"      # "gameboy" | "cassette" | "flip" | "none"
WINDOW_VIEW = True             # bidang pemandangan senja neon di balik jendela (False = kosong)
TOOLS_ON_DESK = True
ADD_SIDE_ROOMS = True          # lantai + dinding kiri/kanan + kamera pan
SETUP_RENDER = True            # atur EEVEE/AgX/pencahayaan hangat
# ======================================================================


def light(name, kind, loc, energy, color=(1, 1, 1), rot=(0, 0, 0), size=None, spot=None):
    ld = bpy.data.lights.new(name, kind)
    ld.energy = energy
    ld.color = color
    if size is not None:
        if kind == 'AREA':
            ld.size = size
        else:
            ld.shadow_soft_size = size
    if kind == 'SPOT' and spot:
        ld.spot_size = R(spot)
        ld.spot_blend = 0.5
    o = bpy.data.objects.new(name, ld)
    o.location = loc
    o.rotation_euler = rot
    C.COLL.objects.link(o)
    o.parent = C.CUR
    return o


def camera(name, loc, target, lens=35):
    cd = bpy.data.cameras.new(name)
    cd.lens = lens
    o = bpy.data.objects.new(name, cd)
    o.location = loc
    C.COLL.objects.link(o)
    tg = bpy.data.objects.new(name + "_Target", None)
    tg.location = target
    C.COLL.objects.link(tg)
    c = o.constraints.new('TRACK_TO')
    c.target = tg
    c.track_axis = 'TRACK_NEGATIVE_Z'
    c.up_axis = 'UP_Y'
    return o


# ------------------------------------------------------------------ ruangan
def build_room():
    begin("Room")
    box("Floor", (0, 0.2, -0.02), (7.0, 3.2, 0.04), "wood_dark", bevel=0)
    box("Wall_Left", (-1.275, 0.64, 1.575), (0.75, 0.05, 1.65), "plaster", bevel=0)
    box("Wall_Right", (1.275, 0.64, 1.575), (0.75, 0.05, 1.65), "plaster", bevel=0)
    box("Wall_Top", (0, 0.64, 2.075), (1.8, 0.05, 0.65), "plaster", bevel=0)
    box("Wall_Below", (0, 0.64, 0.5 + 0.25), (1.8, 0.05, 0.5), "plaster", bevel=0)
    if ADD_SIDE_ROOMS:
        box("Wall_Back_Left", (-2.6, 0.64, 1.25), (2.2, 0.05, 2.5), "plaster", bevel=0)
        box("Wall_Back_Right", (2.6, 0.64, 1.25), (2.2, 0.05, 2.5), "plaster", bevel=0)
        box("Wall_Side_Left", (-3.7, -0.6, 1.25), (0.05, 2.6, 2.5), "plaster", bevel=0)
        box("Wall_Side_Right", (3.7, -0.6, 1.25), (0.05, 2.6, 2.5), "plaster", bevel=0)
        box("Wainscot_L", (-2.6, 0.6, 0.45), (2.2, 0.03, 0.9), "wood_dark", bevel=0.003)
        box("Wainscot_R", (2.6, 0.6, 0.45), (2.2, 0.03, 0.9), "wood_dark", bevel=0.003)
    end()


def build_window():
    begin("Window")
    box("Counter_Ledge", (0, 0.43, 1.0), (1.9, 0.26, 0.04), "wood_light", bevel=0.006)
    for sx in (-1, 1):
        box(f"Post{sx}", (sx * 0.92, 0.58, 1.385), (0.10, 0.10, 0.73), "wood_dark", bevel=0.004)
    box("Lintel", (0, 0.58, 1.71), (1.94, 0.10, 0.10), "wood_dark", bevel=0.004)
    box("Sill_Inner", (0, 0.60, 1.03), (1.74, 0.06, 0.02), "wood", bevel=0.002)
    for sx in (-1, 1):                                                       # rel/kisi jendela
        box(f"Mullion{sx}", (sx * 0.30, 0.60, 1.36), (0.018, 0.02, 0.66), "wood_dark", bevel=0.002)
    P.blind_roll_box((0, 0.545, 1.655), 1.74)
    for sx in (-1, 1):
        box(f"Blind_Guide{sx}", (sx * 0.875, 0.545, 1.35), (0.02, 0.03, 0.62), "steel_dark", bevel=0.002)
    if WINDOW_VIEW:
        begin("Window_View", (0, 1.7, 1.35))
        sky = S.G("sky_dusk")
        g = sky
        _, y, z = g.xyz()
        grad = g.math('MULTIPLY', g.math('ADD', z, 0.5), 1.0, clamp=True)
        g.set_in("Base Color", (0, 0, 0))
        g.set_in("Emission Color|Emission", g.mix(g.ramp(grad, 0.0, 1.0), hx("#ff9a5a"), hx("#3a2c7a")))
        g.set_in("Emission Strength", 1.2)
        box("View_Sky", (0, 0, 0), (4.0, 0.02, 1.6), "sky_dusk", bevel=0)
        S.neon("bokeh_pink", "#ff4fa3", 7.0)
        S.neon("bokeh_cyan", "#4fd8ff", 7.0)
        S.neon("bokeh_amber", "#ffc062", 7.0)
        import random
        rnd = random.Random(8)
        for i in range(34):
            sphere(f"Bokeh{i}", (rnd.uniform(-1.4, 1.4), -0.03, rnd.uniform(-0.55, 0.15)), rnd.uniform(0.018, 0.05),
                   ("bokeh_pink", "bokeh_cyan", "bokeh_amber")[i % 3], scale=(1, 0.2, 1), seg=12)
        for i in range(9):
            box(f"Building{i}", (-1.6 + i * 0.4, -0.02, -0.55 + rnd.uniform(0.1, 0.5)), (0.3, 0.02, rnd.uniform(0.5, 1.1)),
                "dark", bevel=0)
        end()
    end()


def build_desk():
    begin("Desk")
    box("Desk_Top", (0, 0, DZ - 0.03), (3.2, 1.1, 0.06), "wood", bevel=0.006)
    box("Desk_Edge_Front", (0, -0.55, DZ - 0.03), (3.2, 0.012, 0.062), "wood_dark", bevel=0.002)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box("Desk_Leg", (sx * 1.5, sy * 0.47, (DZ - 0.06) / 2), (0.07, 0.07, DZ - 0.06), "wood_dark", bevel=0.003)
    box("Desk_Rail_Back", (0, 0.47, 0.62), (3.0, 0.03, 0.10), "wood_dark", bevel=0.002)
    box("Desk_Rail_Front", (0, -0.47, 0.62), (3.0, 0.03, 0.10), "wood_dark", bevel=0.002)
    box("Desk_Lower_Shelf", (0, 0, 0.30), (3.0, 0.9, 0.025), "wood", bevel=0.003)
    end()


def build_mat():
    begin("Cutting_Mat", (0, -0.18, DZ))
    box("Mat", (0, 0, 0.004), (1.25, 0.62, 0.008), "mat_grid", bevel=0.002)
    text("Mat_Label", (-0.45, -0.27, 0.0085), "RESTORY WORK MAT", 0.024, "label_white", rot=(0, 0, 0), align='LEFT')
    end()


def build_tool_rack():
    begin("Tool_Rack", (0.0, 0.595, 1.00 + 0.0))
    box("Rail_Wood", (0, 0, 0), (1.05, 0.018, 0.05), "wood_dark", bevel=0.003)
    cols = ("handle_red", "handle_yellow", "tool_blue", "tool_green", "handle_red", "handle_yellow")
    for i in range(6):
        x = -0.40 + i * 0.16
        box(f"Hook{i}", (x, -0.015, -0.01), (0.004, 0.02, 0.02), "steel", bevel=0.001)
        T.screwdriver((x, -0.03, 0.0), (R(180), 0, 0), cols[i], ("PH0", "PH1", "PH2", "-2.0", "PH1", "T6")[i])
    end()


# ------------------------------------------------------------------ isi meja
def populate():
    # kiri
    P.drawer_unit((-1.25, 0.38, DZ), (0, 0, 0), (0.55, 0.34, 0.48), 3, 2)
    P.scrap_box((-1.42, -0.42, DZ), (0, 0, R(-10)))
    P.crt_pc((-1.15, -0.05, DZ), (0, 0, R(8)))
    P.keyboard((-1.02, -0.36, DZ), (0, 0, R(14)))
    P.mouse_set((-0.74, -0.36, DZ))
    P.pin_board((-1.28, 0.6, 1.55))
    P.soda_can((-0.55, -0.36, DZ), (0, 0, 0), "label_red", "COLA")
    # tengah
    P.cash_register((-0.62, 0.40, DZ))
    P.plant_pot((-0.30, 0.34, DZ))
    P.tip_jar((-0.12, 0.36, DZ))
    # mat + alat
    mz = DZ + 0.008
    if TOOLS_ON_DESK:
        T.screw_tray((-0.38, -0.20, mz), (0, 0, R(4)))
        T.screwdriver((-0.20, -0.36, mz + 0.0135), (0, R(90), R(8)), "handle_red", "PH1")
        T.tweezers((0.02, -0.40, mz + 0.002), (0, R(90), R(-14)))
        T.electric_screwdriver((0.18, -0.38, mz + 0.0135), (0, R(90), R(-6)))
        T.ipa_bottle((0.44, -0.30, mz))
        T.cotton_swabs((0.58, -0.30, mz), (0, 0, R(12)))
        T.multimeter((0.80, -0.22, DZ), (0, 0, R(14)))
        T.thick_brush((-0.10, -0.40, mz + 0.0105), (0, R(90), R(-20)))
        T.dense_brush((0.34, -0.45, mz + 0.0095), (0, R(90), R(10)))
        T.solder_stand((0.40, 0.24, DZ))
        T.soldering_iron((0.38, 0.235, DZ + 0.064), (0, R(90), R(-4)), hot=True)
        T.air_duster((0.66, 0.30, DZ))
        T.tool_box((1.00, -0.08, DZ), (0, 0, R(-8)))
    P.brush_cup((0.20, 0.30, DZ))
    # perangkat di mat
    if DEVICE_ON_MAT == "gameboy":
        D.gameboy_console((0.0, -0.20, mz), (0, 0, R(18)))
    elif DEVICE_ON_MAT == "cassette":
        D.cassette_player((0.0, -0.20, mz), (0, 0, R(12)))
    elif DEVICE_ON_MAT == "flip":
        D.flip_phone((0.0, -0.17, mz), (0, 0, R(100)))
    # kanan
    P.desk_lamp((0.82, 0.12, DZ))
    P.notebook((0.88, -0.38, DZ), (0, 0, R(-20)))
    P.joystick((1.42, -0.32, DZ), (0, 0, R(-8)))
    P.red_shelf((1.35, 0.38, DZ))
    P.boombox((1.47, 0.38, DZ + 0.37))
    P.daruma((1.17, 0.36, DZ + 0.37))
    P.paper_lantern((1.35, 0.38, DZ + 0.01 + 0.36 * 0))
    P.digital_clock((1.38, 0.34, DZ + 1.09))
    P.soda_can((1.60, 0.40, DZ + 0.01), (0, 0, 0), "label_blue", "SODA")


# ------------------------------------------------------------------ cahaya & render
def build_lighting():
    begin("Lighting")
    light("Lamp_Key", 'SPOT', (0.62, 0.03, DZ + 0.52), 420, (1.0, 0.72, 0.42), (R(-20), R(-28), 0), 0.07, 78)
    light("Window_Glow", 'AREA', (0, 0.9, 1.35), 260, (0.62, 0.52, 1.0), (R(90), 0, R(180)), 1.6)
    light("Window_Warm", 'AREA', (0.5, 0.8, 1.6), 90, (1.0, 0.7, 0.45), (R(90), 0, R(180)), 0.8)
    light("Lantern_Light", 'POINT', (1.35, 0.38, DZ + 0.12), 18, (1.0, 0.6, 0.28), size=0.05)
    light("Fill_Front", 'AREA', (0, -2.4, 1.9), 150, (1.0, 0.86, 0.72), (R(60), 0, 0), 3.0)
    light("Monitor_Glow", 'POINT', (-1.15, -0.3, DZ + 0.33), 6, (0.4, 0.62, 1.0), size=0.1)
    end()


def build_cameras():
    camera("Cam_Front", (0, -2.0, 1.45), (0, 0.5, 1.0), 32)
    camera("Cam_Bench", (0, -0.30, 1.55), (0, -0.20, DZ), 38)
    if ADD_SIDE_ROOMS:
        camera("Cam_Left", (-1.0, -2.0, 1.45), (-2.4, 0.6, 1.1), 32)
        camera("Cam_Right", (1.0, -2.0, 1.45), (2.4, 0.6, 1.1), 32)


def setup_render():
    sc = bpy.context.scene
    for eng in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            continue
    for vt in ('AgX', 'Filmic'):
        try:
            sc.view_settings.view_transform = vt
            break
        except TypeError:
            continue
    try:
        sc.view_settings.look = 'AgX - Medium High Contrast' if sc.view_settings.view_transform == 'AgX' else 'Medium High Contrast'
    except Exception:
        pass
    for k, v in (("use_gtao", True), ("gtao_distance", 0.4), ("use_bloom", True), ("bloom_intensity", 0.12),
                 ("use_ssr", True), ("use_soft_shadows", True), ("use_raytracing", True), ("taa_render_samples", 64)):
        try:
            setattr(sc.eevee, k, v)
        except Exception:
            pass
    w = bpy.data.worlds.get("RestoryWorld") or bpy.data.worlds.new("RestoryWorld")
    w.use_nodes = True
    bg = w.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.05, 0.04, 0.08, 1)
        bg.inputs[1].default_value = 0.35
    sc.world = w


def main(clear=True):
    if clear:
        clear_scene()
    reset_state()
    S.build_all()
    use_collection("Workshop")
    build_room()
    build_window()
    build_desk()
    build_mat()
    build_tool_rack()
    populate()
    build_lighting()
    build_cameras()
    if SETUP_RENDER:
        setup_render()


def clear_scene():
    if bpy.context.object and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()
    for blk in (bpy.data.meshes, bpy.data.materials, bpy.data.lights, bpy.data.cameras, bpy.data.curves,
                bpy.data.collections):
        for b in list(blk):
            if b.users == 0:
                blk.remove(b)
    M.clear()
