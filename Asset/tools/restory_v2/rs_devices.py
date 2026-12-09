"""RESTORY v2 - 3 perangkat baru, multi-part & bisa dibongkar (tiap bagian = grup 'Part_*', baut = 'Screw_*').
Custom properties (ikut glTF extras): rs_type, rs_id, rs_requires (id yang harus lepas dulu), rs_tool, rs_action.
 1. gameboy_console  - handheld ala GameBoy (4 baut luar + 2 baut dalam bay baterai, 2 baterai AA)
 2. cassette_player  - walkman (5 baut mikro, motor, gigi, belt karet, kaset)
 3. flip_phone       - keitai 2005 (4 baut mikro, engsel, antena, tali HP)
Z = atas perangkat saat tergeletak (sisi layar/depan), origin di tengah footprint, dasar z=0."""
from rs_core import *
from rs_core import M
import rs_shaders as S

FOLD_DEG = 38          # flip phone: sudut tekuk layar (0 = rata terbuka, 180 = tertutup)
PHONE_COLOR = "#e0266f"


def dev_mats():
    if "gb_grey" in M:
        return
    S.pbr("gb_grey", "#c8c6c0", 0.5, 0, var=0.10, bump=0.10, scratch=0.5, coat=0.15)
    S.pbr("gb_bezel", "#4c4e5e", 0.35, 0, var=0.06, bump=0.05, scratch=0.5, coat=0.4)
    S.pbr("gb_blue", "#2c3a9a", 0.4, 0, var=0.05, bump=0.05)
    S.pbr("btn_magenta", "#a1204f", 0.4, 0, var=0.06, bump=0.06, scratch=0.5, coat=0.3)
    S.pbr("walk_silver", "#b9bec6", 0.28, 0.9, var=0.07, bump=0.04, scratch=0.7, aniso=0.4)
    S.pbr("walk_blue", "#2a5fa8", 0.35, 0.3, var=0.06, bump=0.04, scratch=0.6, coat=0.3)
    S.pbr("tape_body", "#2b2b2f", 0.4, 0, var=0.05, bump=0.05)
    S.pbr("tape_label", "#e8e1c9", 0.8, 0, var=0.1, bump=0.08)
    S.pbr("belt", "#2a2018", 0.6, 0, var=0.05, bump=0.1)
    S.pbr("phone_body", PHONE_COLOR, 0.25, 0.25, var=0.05, bump=0.03, scratch=0.6, coat=0.7)
    S.pbr("phone_trim", "#e9e9ea", 0.2, 1.0, var=0.04, bump=0.02, scratch=0.5)
    S.pbr("battery_aa", "#2a2a2d", 0.4, 0.3, var=0.04, bump=0.03)
    S.pbr("battery_top", "#c9a62e", 0.3, 1.0, var=0.06, bump=0.02)
    S.pbr("battery_li", "#6d737b", 0.35, 0.6, var=0.05, bump=0.03)
    S.pbr("ribbon", "#c97a2a", 0.45, 0, var=0.08, bump=0.03)


def part(name, **p):
    g = begin("Part_" + name)
    prop(g, rs_type="part", rs_id=name, **p)
    return g


def dscrew(i, loc, axis, req_of, tool="screwdriver", r=0.0018, h=0.0014, shaft=0.004):
    return screw(f"Screw_{i:02d}", loc, r=r, h=h, axis=axis, shaft=shaft, rs_id=f"Screw_{i:02d}", rs_blocks=req_of,
                 rs_tool=tool, rs_action="unscrew")


def aa_battery(name, loc, rot=(0, 0, 0)):
    g = begin(name, loc, rot)
    cyl("Cell", (0, 0, 0), 0.0072, 0.047, "battery_aa", verts=32)
    cyl("Cell_Band", (0, 0, 0.0), 0.0074, 0.030, "battery_top", verts=32)
    cyl("Cell_Plus", (0, 0, 0.0245), 0.0026, 0.0025, "chrome", verts=20)
    cyl("Cell_Minus", (0, 0, -0.0238), 0.0050, 0.0012, "chrome", verts=20)
    text("Cell_Text", (0, -0.0075, 0.005), "AA", 0.0045, "battery_top", rot=(R(90), 0, 0), extrude=0.0001)
    end()
    return g


# =====================================================================================  GAMEBOY
def gameboy_console(loc=(0, 0, 0), rot=(0, 0, 0)):
    dev_mats()
    W, L, T = 0.090, 0.148, 0.032
    g = begin("Device_Gameboy", loc, rot, 0.05)
    prop(g, rs_type="device", rs_id="gameboy", rs_name="RS-Boy Handheld")
    # ---------------- belakang
    part("Casing_Back", rs_requires="Screw_01,Screw_02,Screw_03,Screw_04", rs_tool="hand", rs_action="pull")
    for sx in (-1, 1):
        box(f"CB_Wall_X{sx}", (sx * (W / 2 - 0.0025), 0, 0.0085), (0.005, L, 0.017), "gb_grey", bevel=0.002)
    for sy in (-1, 1):
        box(f"CB_Wall_Y{sy}", (0, sy * (L / 2 - 0.0025), 0.0085), (W - 0.01, 0.005, 0.017), "gb_grey", bevel=0.002)
    bx, by, bw, bl = 0.0, -0.036, 0.038, 0.060                    # bay baterai
    box("CB_Floor_Top", (0, (L / 2 + by + bl / 2) / 2, 0.001), (W - 0.01, L / 2 - by - bl / 2, 0.002), "gb_grey", bevel=0.0006)
    box("CB_Floor_Bot", (0, (-L / 2 + by - bl / 2) / 2, 0.001), (W - 0.01, by - bl / 2 + L / 2, 0.002), "gb_grey", bevel=0.0006)
    for sx in (-1, 1):
        box(f"CB_Floor_Side{sx}", (sx * (W / 2 + bw / 2) / 2 * 1.0 - sx * 0.0, by, 0.001),
            (W / 2 - bw / 2 - 0.005, bl, 0.002), "gb_grey", bevel=0.0006)
    for sx in (-1, 1):
        box(f"CB_Pocket_X{sx}", (sx * (bw / 2 + 0.001), by, 0.0078), (0.002, bl + 0.004, 0.0156), "gb_grey", bevel=0.0004)
    for sy in (-1, 1):
        box(f"CB_Pocket_Y{sy}", (0, by + sy * (bl / 2 + 0.001), 0.0078), (bw + 0.004, 0.002, 0.0156), "gb_grey", bevel=0.0004)
    box("CB_Pocket_Ceiling", (0, by, 0.0166), (bw + 0.004, bl + 0.004, 0.002), "gb_grey", bevel=0.0004)
    for sx in (-1, 1):                                            # kontak baterai
        box(f"CB_Spring{sx}", (sx * 0.0, by + sx * (bl / 2 - 0.002), 0.008), (0.012, 0.0015, 0.006), "chrome", bevel=0)
    for k in range(4):
        box(f"CB_Boss{k}", ((-1) ** k * 0.0385, (-1) ** (k // 2) * 0.063, 0.0145), (0.006, 0.006, 0.005), "gb_grey", bevel=0.0008)
    end()
    # ---------------- tutup baterai
    part("Battery_Cover", rs_requires="", rs_tool="hand", rs_action="unclip")
    box("BC_Plate", (bx, by, -0.0006), (bw - 0.002, bl - 0.002, 0.0016), "gb_grey", bevel=0.0007)
    for i in range(5):
        box(f"BC_Rib{i}", (bx, by - 0.02 + i * 0.01, -0.0016), (bw - 0.012, 0.0014, 0.0006), "gb_grey", bevel=0)
    box("BC_Clip", (bx, by + bl / 2 - 0.0035, -0.0016), (0.012, 0.004, 0.0012), "gb_grey", bevel=0.0004)
    end()
    # ---------------- baterai
    for i, sx in enumerate((-1, 1)):
        part(f"Battery_AA_{i + 1}", rs_requires="Battery_Cover", rs_tool="hand", rs_action="pull")
        aa_battery(f"Battery_AA_{i + 1}_Cell", (sx * 0.0083, by, 0.0085), (R(90), 0, 0))
        end()
    # ---------------- PCB
    part("PCB_Main", rs_requires="Casing_Back,Screw_05,Screw_06", rs_tool="screwdriver", rs_action="lift")
    box("PCB_Board", (0, 0.004, 0.0186), (0.078, 0.118, 0.0016), "pcb", bevel=0.0003)
    for k, (x, y, w, l) in enumerate(((0.0, 0.03, 0.016, 0.016), (-0.02, 0.0, 0.010, 0.010), (0.02, -0.01, 0.009, 0.014),
                                      (0.0, -0.025, 0.012, 0.006))):
        box(f"PCB_Chip{k}", (x, y, 0.0204), (w, l, 0.0016), "black", bevel=0.0004)
    for k in range(7):
        cyl(f"PCB_Cap{k}", (-0.03 + k * 0.01, -0.04 + (k % 2) * 0.012, 0.0201), 0.0024, 0.0016, "tool_blue", verts=12)
    cyl("PCB_Crystal", (0.026, 0.045, 0.0203), 0.0018, 0.0022, "chrome", rot=(0, R(90), 0), verts=12)
    for k in range(10):
        box(f"PCB_Pin{k}", (-0.022 + k * 0.0024, -0.056, 0.0196), (0.001, 0.004, 0.0006), "gold", bevel=0)
    box("PCB_CartSlot", (0, 0.060, 0.0200), (0.060, 0.007, 0.0032), "black", bevel=0.0004)
    for k in range(4):
        cyl(f"PCB_Hole{k}", ((-1) ** k * 0.0385, (-1) ** (k // 2) * 0.063, 0.0195), 0.0022, 0.002, "gold", verts=12)
    end()
    # ---------------- karet tombol
    part("Rubber_Dome", rs_requires="PCB_Main", rs_tool="hand", rs_action="pull")
    box("RD_Sheet", (0, -0.0125, 0.0215), (0.070, 0.052, 0.0006), "rubber_dome", bevel=0)
    for (x, y) in ((-0.0275, -0.032), (0.0285, -0.030), (0.012, -0.0388), (-0.011, -0.0535), (0.004, -0.0535)):
        cyl(f"RD_Dome_{x:.3f}_{y:.3f}", (x, y, 0.0222), 0.0045, 0.0016, "rubber_dome", verts=16)
    end()
    # ---------------- LCD
    part("LCD_Module", rs_requires="PCB_Main", rs_tool="hand", rs_action="lift")
    box("LCD_Glass", (0, 0.037, 0.0222), (0.066, 0.058, 0.0022), "glass_clear", bevel=0.0004)
    box("LCD_Panel", (0, 0.037, 0.0235), (0.058, 0.050, 0.0006), "lcd_green", bevel=0)
    box("LCD_Ribbon", (0, 0.0, 0.0206), (0.016, 0.040, 0.0004), "ribbon", bevel=0)
    end()
    # ---------------- depan
    part("Casing_Front", rs_requires="Casing_Back", rs_tool="hand", rs_action="pull")
    box("CF_Shell", (0, 0, 0.0275), (W, L, 0.009), "gb_grey", bevel=0.0025)
    box("CF_Bezel", (0, 0.0345, 0.0324), (0.076, 0.060, 0.0012), "gb_bezel", bevel=0.001)
    box("CF_Window", (0, 0.037, 0.0331), (0.056, 0.047, 0.0006), "smoke", bevel=0)
    for i, c in enumerate(("#c9302c", "#2c56b0")):
        text(f"CF_Logo{i}", (-0.020 + i * 0.020, -0.0035, 0.0332), ("RS-", "BOY")[i], 0.0085, "gb_blue" if i else "btn_magenta",
             rot=(0, 0, 0), extrude=0.0002)
    text("CF_Dot", (0, 0.0645, 0.0332), "DOT MATRIX WITH STEREO SOUND", 0.0021, "label_white", rot=(0, 0, 0), extrude=0.0001)
    box("CF_LED", (-0.034, 0.047, 0.0331), (0.0032, 0.0032, 0.0008), "led_red", bevel=0)
    # D-pad
    for i, (dx, dy) in enumerate(((0.0152, 0.0044), (0.0044, 0.0152))):
        box(f"CF_DpadBase{i}", (-0.0275, -0.032, 0.0328), (dx * 2 + 0.0, dy * 2 + 0.0, 0.0006), "dark", bevel=0)
    # tombol
    for k, (nm, x, y) in enumerate((("A", 0.0285, -0.0300), ("B", 0.0120, -0.0388))):
        cyl(f"CF_Btn{nm}_Well", (x, y, 0.0329), 0.0070, 0.0006, "gb_bezel", verts=24)
    for k, (nm, x) in enumerate((("SELECT", -0.011), ("START", 0.004))):
        box(f"CF_Pill{k}_Well", (x, -0.0535, 0.0329), (0.0125, 0.0035, 0.0006), "dark", rot=(0, 0, R(-25)), bevel=0.0012)
    for k in range(6):                                              # speaker grill
        box(f"CF_Grill{k}", (0.027 + k * 0.0028, -0.062, 0.0329), (0.0012, 0.017, 0.0007), "dark",
            rot=(0, 0, R(-30)), bevel=0)
    for k, (x, z) in enumerate(((-W / 2 + 0.0004, 0.0275), (W / 2 - 0.0004, 0.0275))):
        box(f"CF_SideSeam{k}", (x, 0, z), (0.0005, L * 0.9, 0.0008), "dark", bevel=0)
    end()
    # ---------------- tombol lepas
    part("DPad", rs_requires="Casing_Front", rs_tool="hand", rs_action="pull")
    box("DPad_H", (-0.0275, -0.032, 0.0348), (0.0152 * 2, 0.0058, 0.0030), "plastic_dark", bevel=0.0008)
    box("DPad_V", (-0.0275, -0.032, 0.0348), (0.0058, 0.0152 * 2, 0.0030), "plastic_dark", bevel=0.0008)
    cyl("DPad_Dimple", (-0.0275, -0.032, 0.0364), 0.0022, 0.0004, "plastic", verts=16)
    end()
    for nm, x, y in (("A", 0.0285, -0.0300), ("B", 0.0120, -0.0388)):
        part(f"Button_{nm}", rs_requires="Casing_Front", rs_tool="hand", rs_action="pull")
        cyl(f"Btn{nm}", (x, y, 0.0348), 0.0062, 0.0030, "btn_magenta", verts=28, bevel=0.0006)
        text(f"Btn{nm}_Letter", (x, y - 0.0085, 0.0328), nm, 0.0040, "gb_blue", rot=(0, 0, 0), extrude=0.0001)
        end()
    for k, (nm, x) in enumerate((("SELECT", -0.011), ("START", 0.004))):
        part(f"Button_{nm.title()}", rs_requires="Casing_Front", rs_tool="hand", rs_action="pull")
        box(f"Pill{k}", (x, -0.0535, 0.0343), (0.0115, 0.0030, 0.0022), "gb_bezel", rot=(0, 0, R(-25)), bevel=0.0012)
        text(f"Pill{k}_Label", (x - 0.001, -0.0592, 0.0330), nm, 0.0022, "gb_blue", rot=(0, 0, R(-25)), extrude=0.0001)
        end()
    # ---------------- baut (kepala menghadap -Z di punggung)
    for i, (x, y) in enumerate(((-0.0385, 0.063), (0.0385, 0.063), (-0.0385, -0.063), (0.0385, -0.063)), 1):
        dscrew(i, (x, y, 0.0), '-Z', "Casing_Back")
    for i, (x, y) in enumerate(((-0.026, 0.0), (0.026, 0.0)), 5):             # di bawah penutup/bay
        dscrew(i, (x, y, 0.0172), 'Z', "PCB_Main", r=0.0016, h=0.0012, shaft=0.0035)
    end()
    return g


# =====================================================================================  WALKMAN
def cassette_player(loc=(0, 0, 0), rot=(0, 0, 0)):
    dev_mats()
    W, L, T = 0.112, 0.078, 0.030
    g = begin("Device_Cassette_Player", loc, rot, 0.05)
    prop(g, rs_type="device", rs_id="cassette", rs_name="RS-Walk Cassette Player")
    part("Casing_Bottom", rs_requires="Screw_01,Screw_02,Screw_03,Screw_04,Screw_05", rs_tool="hand", rs_action="pull")
    box("CBt_Floor", (0, 0, 0.0014), (W, L, 0.0028), "walk_silver", bevel=0.002)
    for sx in (-1, 1):
        box(f"CBt_WallX{sx}", (sx * (W / 2 - 0.0012), 0, 0.0085), (0.0024, L, 0.015), "walk_silver", bevel=0.001)
    for sy in (-1, 1):
        box(f"CBt_WallY{sy}", (0, sy * (L / 2 - 0.0012), 0.0085), (W - 0.0048, 0.0024, 0.015), "walk_silver", bevel=0.001)
    for k in range(5):
        box(f"CBt_Boss{k}", ((-0.045, 0.045, -0.045, 0.045, 0.0)[k], (-0.028, -0.028, 0.028, 0.028, 0.0)[k], 0.006),
            (0.006, 0.006, 0.006), "walk_silver", bevel=0.001)
    end()
    part("Battery_Cover", rs_requires="", rs_tool="hand", rs_action="slide")
    box("BCv_Plate", (0.030, -0.001, -0.0004), (0.036, 0.060, 0.0014), "walk_silver", bevel=0.0007)
    for i in range(6):
        box(f"BCv_Grip{i}", (0.030, -0.018 + i * 0.0045, -0.0014), (0.026, 0.0012, 0.0006), "walk_silver", bevel=0)
    end()
    for i, sx in enumerate((-1, 1)):
        part(f"Battery_AA_{i + 1}", rs_requires="Battery_Cover", rs_tool="hand", rs_action="pull")
        aa_battery(f"Cell{i + 1}", (0.030 + sx * 0.0085, 0.0, 0.0078), (R(90), 0, 0))
        end()
    part("PCB_Audio", rs_requires="Casing_Bottom", rs_tool="screwdriver", rs_action="lift")
    box("PCBa", (-0.020, 0.000, 0.0062), (0.060, 0.062, 0.0015), "pcb", bevel=0.0003)
    for k in range(5):
        box(f"PCBa_Chip{k}", (-0.04 + k * 0.011, 0.015 - (k % 2) * 0.026, 0.0076), (0.008, 0.006, 0.0014), "black", bevel=0.0003)
    for k in range(6):
        cyl(f"PCBa_Cap{k}", (-0.045 + k * 0.01, -0.025 + (k % 3) * 0.02, 0.0078), 0.0022, 0.0018, "tool_blue", verts=12)
    cyl("Pot_Volume", (-0.050, 0.034, 0.0095), 0.004, 0.005, "steel_dark", verts=16)
    end()
    part("Motor", rs_requires="PCB_Audio", rs_tool="screwdriver", rs_action="unscrew")
    cyl("Motor_Can", (0.012, 0.016, 0.0095), 0.0085, 0.0165, "chrome", rot=(0, 0, 0), verts=24)
    cyl("Motor_Pulley", (0.012, 0.016, 0.0185), 0.0028, 0.003, "brass", verts=16)
    box("Motor_Terminal", (0.012, 0.0245, 0.0095), (0.003, 0.0015, 0.004), "gold", bevel=0)
    end()
    part("Flywheel", rs_requires="PCB_Audio", rs_tool="hand", rs_action="pull")
    cyl("Fw_Disc", (-0.020, 0.026, 0.0165), 0.0075, 0.0020, "chrome", verts=32)
    cyl("Fw_Capstan", (-0.020, 0.026, 0.0195), 0.0014, 0.007, "steel", verts=12)
    end()
    part("Drive_Belt", rs_requires="Casing_Top", rs_tool="hand", rs_action="pull")
    torus("Belt_Loop", (-0.004, 0.021, 0.0172), 0.0165, 0.0007, "belt", mseg=48, nseg=6)
    end()
    part("Gear_Train", rs_requires="PCB_Audio", rs_tool="hand", rs_action="pull")
    for k, (x, y, r, n) in enumerate(((0.035, 0.015, 0.008, 14), (0.047, 0.026, 0.005, 10), (0.030, 0.030, 0.0045, 9))):
        fluted(f"Gear{k}", (x, y, 0.0140 + k * 0.0016), r, r * 0.82, n, 0.0020, "brass")
        cyl(f"Gear{k}_Axle", (x, y, 0.0125 + k * 0.0016), 0.0012, 0.006, "steel", verts=10)
    end()
    part("Casing_Top", rs_requires="Casing_Bottom", rs_tool="hand", rs_action="pull")
    box("CT_Shell", (0, 0, 0.0252), (W, L, 0.0096), "walk_silver", bevel=0.0025)
    box("CT_Stripe", (0, -0.030, 0.0301), (W - 0.004, 0.012, 0.0006), "walk_blue", bevel=0)
    text("CT_Logo", (-0.038, -0.030, 0.0306), "RS-WALK", 0.0078, "white", rot=(0, 0, 0), align='LEFT', extrude=0.0002)
    text("CT_Sub", (0.044, -0.030, 0.0306), "STEREO CASSETTE", 0.0032, "white", rot=(0, 0, 0), align='RIGHT', extrude=0.0001)
    box("CT_Window_Frame", (0, 0.008, 0.0301), (0.084, 0.044, 0.0008), "black", bevel=0.001)
    box("CT_Window", (0, 0.008, 0.0306), (0.080, 0.040, 0.0006), "smoke", bevel=0)
    box("CT_Hinge", (0, 0.037, 0.0295), (0.100, 0.003, 0.003), "walk_silver", bevel=0.0008)
    end()
    part("Cassette_Tape", rs_requires="Casing_Top", rs_tool="hand", rs_action="pull")
    box("Tape_Shell", (0, 0.008, 0.0215), (0.0715, 0.0455, 0.0050), "tape_body", bevel=0.0012)
    box("Tape_Label", (0, 0.017, 0.0242), (0.052, 0.020, 0.0003), "tape_label", bevel=0)
    text("Tape_Text", (0, 0.017, 0.0246), "MIX '03", 0.0055, "ink", rot=(0, 0, 0), extrude=0.0001)
    box("Tape_Window", (0, 0.001, 0.0242), (0.034, 0.011, 0.0003), "smoke", bevel=0)
    for sx in (-1, 1):
        cyl(f"Tape_Reel{sx}", (sx * 0.0150, 0.001, 0.0220), 0.0050, 0.0040, "white", verts=24)
        cyl(f"Tape_Reel_Hub{sx}", (sx * 0.0150, 0.001, 0.0222), 0.0028, 0.0044, "gb_grey", verts=16)
        cyl(f"Tape_Spool{sx}", (sx * 0.0150, 0.001, 0.0222), 0.0043, 0.0030, "belt", verts=24)
    end()
    # tombol sisi atas
    for i, (nm, col) in enumerate((("Play", "walk_blue"), ("Stop", "gb_grey"), ("FF", "gb_grey"), ("Rew", "gb_grey"),
                                   ("Pause", "gb_grey"))):
        part(f"Button_{nm}", rs_requires="Casing_Top", rs_tool="hand", rs_action="pull")
        box(f"Btn_{nm}", (-0.030 + i * 0.015, L / 2 - 0.0006, 0.0200), (0.011, 0.0038, 0.0052), col, bevel=0.0007)
        end()
    box("Jack_Headphone", (-0.050, L / 2 + 0.0008, 0.0125), (0.0074, 0.0032, 0.0074), "black", bevel=0.001)
    box("Hold_Switch", (0.048, L / 2 + 0.0004, 0.0125), (0.012, 0.0022, 0.0042), "walk_blue", bevel=0.001)
    for i, (x, y) in enumerate(((-0.045, -0.028), (0.045, -0.028), (-0.045, 0.028), (0.045, 0.028), (0.0, 0.0)), 1):
        dscrew(i, (x, y, 0.0), '-Z', "Casing_Bottom", r=0.0015, h=0.0011, shaft=0.004)
    # klip sabuk
    part("Belt_Clip", rs_requires="Casing_Bottom", rs_tool="hand", rs_action="pull")
    box("Clip_Plate", (0, -0.0, -0.0010), (0.020, 0.060, 0.0012), "steel_dark", bevel=0.0006)
    end()
    end()
    return g


# =====================================================================================  FLIP PHONE
def flip_phone(loc=(0, 0, 0), rot=(0, 0, 0), fold=None):
    dev_mats()
    fold = FOLD_DEG if fold is None else fold
    W, HL, T = 0.048, 0.052, 0.0095                    # tiap separuh: lebar, panjang, tebal
    g = begin("Device_Flip_Phone", loc, rot, 0.05)
    prop(g, rs_type="device", rs_id="flip_phone", rs_name="RS-Keitai Flip Phone")
    # ================= separuh BAWAH (keypad) : y -HL..0
    part("Case_Bottom_Back", rs_requires="Battery_Cover,Screw_01,Screw_02,Screw_03,Screw_04", rs_tool="hand", rs_action="pull")
    box("CBB_Shell", (0, -HL / 2, 0.0035), (W, HL, 0.0070), "phone_body", bevel=0.0022)
    box("CBB_Bay", (0, -HL / 2 - 0.004, -0.0002), (0.038, 0.040, 0.0004), "dark", bevel=0)
    end()
    part("Battery_Cover", rs_requires="", rs_tool="hand", rs_action="slide")
    box("BCv_Plate", (0, -HL / 2 - 0.004, -0.0010), (0.040, 0.042, 0.0010), "phone_body", bevel=0.0008)
    text("BCv_Logo", (0, -HL / 2 - 0.004, -0.0016), "RS", 0.007, "phone_trim", rot=(pi, 0, 0), extrude=0.0002)
    end()
    part("Battery_Li", rs_requires="Battery_Cover", rs_tool="hand", rs_action="pull")
    box("Li_Cell", (0, -HL / 2 - 0.004, 0.0012), (0.034, 0.036, 0.0028), "battery_li", bevel=0.0006)
    text("Li_Text", (0, -HL / 2 - 0.004, 0.0027), "Li-ion 3.7V 800mAh", 0.0032, "white", rot=(0, 0, 0), extrude=0.0001)
    for i in range(3):
        box(f"Li_Contact{i}", (-0.008 + i * 0.008, -HL / 2 + 0.0155, 0.0012), (0.004, 0.0018, 0.0006), "gold", bevel=0)
    end()
    part("Keypad_PCB", rs_requires="Case_Bottom_Back,Screw_01,Screw_02,Screw_03,Screw_04", rs_tool="hand", rs_action="lift")
    box("KP_Board", (0, -HL / 2, 0.0062), (0.042, 0.046, 0.0012), "pcb_flat", bevel=0.0003)
    for k in range(3):
        box(f"KP_Chip{k}", (-0.010 + k * 0.010, -HL / 2 + 0.010 - k * 0.003, 0.0072), (0.007, 0.006, 0.0010), "black", bevel=0.0003)
    for r in range(4):
        for c in range(3):
            cyl(f"KP_Pad{r}{c}", (-0.011 + c * 0.011, -0.0215 - r * 0.0070, 0.0069), 0.0022, 0.0004, "gold", verts=14)
    end()
    part("Keypad_Rubber", rs_requires="Keypad_Case_Top", rs_tool="hand", rs_action="pull")
    for r in range(4):
        for c in range(3):
            box(f"Key{r}{c}", (-0.011 + c * 0.0115, -0.0215 - r * 0.0070, 0.0088), (0.0100, 0.0058, 0.0020), "rubber_dome", bevel=0.0012)
            text(f"Key{r}{c}_Num", (-0.011 + c * 0.0115, -0.0215 - r * 0.0070, 0.0099),
                 ("1", "2", "3", "4", "5", "6", "7", "8", "9", "*", "0", "#")[r * 3 + c], 0.0036, "ink", rot=(0, 0, 0), extrude=0.0001)
    cyl("NavRing", (0, -0.0070, 0.0090), 0.0072, 0.0020, "phone_trim", verts=32, bevel=0.0004)
    cyl("NavOK", (0, -0.0070, 0.0103), 0.0028, 0.0014, "phone_body", verts=24)
    for sx in (-1, 1):
        box(f"SoftKey{sx}", (sx * 0.0135, -0.0070, 0.0090), (0.0095, 0.0050, 0.0018), "rubber_dome", bevel=0.001)
        box(f"CallKey{sx}", (sx * 0.0165, -0.0140, 0.0090), (0.0105, 0.0055, 0.0018), "led" if sx < 0 else "led_red", bevel=0.001)
    end()
    part("Keypad_Case_Top", rs_requires="Keypad_PCB", rs_tool="hand", rs_action="pull")
    box("KCT_Shell", (0, -HL / 2, 0.0087), (W, HL, 0.0028), "phone_body", bevel=0.0018)
    box("KCT_Mic", (0, -HL + 0.003, 0.0102), (0.010, 0.0012, 0.0004), "dark", bevel=0)
    end()
    for i, (x, y) in enumerate(((-0.019, -0.006), (0.019, -0.006), (-0.019, -0.046), (0.019, -0.046)), 1):
        dscrew(i, (x, y, 0.0072 - 0.0004), 'Z', "Keypad_Case_Top", r=0.0012, h=0.0009, shaft=0.0030)
    # ================= engsel
    part("Hinge", rs_requires="Top_Front,Top_Back", rs_tool="screwdriver", rs_action="unscrew")
    cyl("Hinge_Barrel", (0, 0, 0.0075), 0.0050, 0.026, "phone_trim", rot=(0, R(90), 0), verts=24)
    for sx in (-1, 1):
        cyl(f"Hinge_Cap{sx}", (sx * 0.0135, 0, 0.0075), 0.0045, 0.0022, "steel_dark", rot=(0, R(90), 0), verts=20)
    end()
    # ================= separuh ATAS (layar): berputar pada engsel
    top = begin("Phone_Top", (0, 0, 0.0075), (R(fold), 0, 0))
    part("Top_Back", rs_requires="Hinge,Top_Front", rs_tool="hand", rs_action="pull")
    box("TB_Shell", (0, HL / 2, 0.0045), (W, HL, 0.0070), "phone_body", bevel=0.0022)
    # catatan: lokal Phone_Top; sisi dalam (layar) menghadap +Z lokal, luar (belakang) -Z
    box("TB_SubWindow", (0, HL * 0.72, -0.0002), (0.030, 0.012, 0.0006), "smoke", bevel=0.0006)
    cyl("TB_Camera_Ring", (0.0, HL * 0.40, -0.0006), 0.0050, 0.0010, "phone_trim", verts=24)
    cyl("TB_Camera_Lens", (0.0, HL * 0.40, -0.0014), 0.0034, 0.0010, "glass_clear", verts=24)
    text("TB_Logo", (0, HL * 0.24, -0.0006), "RS", 0.0060, "phone_trim", rot=(pi, 0, 0), extrude=0.0002)
    end()
    part("Sub_LCD", rs_requires="Top_Back", rs_tool="hand", rs_action="lift")
    box("Sub_Panel", (0, HL * 0.72, 0.0008), (0.026, 0.009, 0.0006), "lcd_grey", bevel=0)
    text("Sub_Clock", (0, HL * 0.72, 0.0014), "12:34", 0.0055, "ink", rot=(pi, 0, 0), extrude=0.0001)
    end()
    part("Main_LCD", rs_requires="Top_Front", rs_tool="hand", rs_action="lift")
    box("LCD_Module", (0, HL / 2 + 0.0030, 0.0063), (0.040, 0.034, 0.0022), "black", bevel=0.0004)
    box("LCD_Panel", (0, HL / 2 + 0.0030, 0.0075), (0.036, 0.030, 0.0004), "crt_screen", bevel=0)
    box("LCD_Flex", (0, 0.004, 0.0058), (0.010, 0.008, 0.0004), "ribbon", bevel=0)
    end()
    part("Top_Front", rs_requires="Hinge", rs_tool="hand", rs_action="pull")
    box("TF_Shell", (0, HL / 2, 0.0088), (W, HL, 0.0026), "phone_body", bevel=0.0018)
    box("TF_Glass", (0, HL / 2 + 0.0030, 0.0103), (0.040, 0.034, 0.0004), "glass_clear", bevel=0)
    box("TF_Speaker", (0, HL - 0.0045, 0.0102), (0.012, 0.0014, 0.0004), "dark", bevel=0)
    end()
    end()                                                                  # Phone_Top
    # ================= antena & tali
    part("Antenna", rs_requires="Top_Back", rs_tool="hand", rs_action="pull")
    top2 = begin("Antenna_Top", (W / 2 - 0.005, 0.0, 0.0075), (R(fold), 0, 0))
    cyl("Ant_Rod", (0, HL + 0.007, 0.0045), 0.0020, 0.016, "phone_body", rot=(R(90), 0, 0), verts=12)
    sphere("Ant_Tip", (0, HL + 0.016, 0.0045), 0.0024, "phone_trim", seg=12)
    end()
    end()
    part("Phone_Strap", rs_requires="", rs_tool="hand", rs_action="pull")
    cable("Strap_Cord", [(-W / 2 + 0.003, -HL + 0.004, 0.0008), (-W / 2 - 0.008, -HL - 0.002, -0.001),
                          (-W / 2 - 0.016, -HL - 0.014, -0.003), (-W / 2 - 0.012, -HL - 0.026, -0.0035)], 0.0006, "ribbon")
    sphere("Strap_Bead", (-W / 2 - 0.012, -HL - 0.030, -0.0035), 0.0045, "glass_clear", seg=16)
    sphere("Strap_Charm", (-W / 2 - 0.012, -HL - 0.038, -0.0035), 0.0060, "btn_magenta", scale=(1, 1, 0.8), seg=16)
    end()
    end()
    return g


DEVICES = (gameboy_console, cassette_player, flip_phone)
