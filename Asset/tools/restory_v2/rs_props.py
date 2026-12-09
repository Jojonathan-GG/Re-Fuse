"""RESTORY v2 - PROPS ruangan detail (CRT PC, keyboard, lampu, boombox, jam, tanaman, kaleng, toples tip, dll).
Satuan meter. Tiap builder: fn(loc, rot) -> grup; origin di dasar (z=0 = permukaan tempat benda berdiri)."""
from rs_core import *
from rs_core import M
import random
from mathutils import Vector


def crt_pc(loc=(0, 0, 0), rot=(0, 0, 0)):
    """Tower PC retro + monitor CRT beige (layar menyala, scanline) dengan detail slot, tombol, ventilasi."""
    g = begin("Retro_PC", loc, rot)
    box("Tower", (0, 0, 0.07), (0.44, 0.44, 0.14), "beige", bevel=0.007)
    box("Tower_Bevel", (0, -0.2205, 0.07), (0.425, 0.003, 0.125), "cream", bevel=0.002)
    for i, (x, w) in enumerate(((-0.07, 0.17), (0.12, 0.10))):
        box(f"Bay{i}", (x, -0.2235, 0.095), (w, 0.004, 0.030), "plastic_dark", bevel=0.001)
        box(f"Bay_Lip{i}", (x, -0.2245, 0.095), (w - 0.012, 0.002, 0.004), "black", bevel=0)
    box("Floppy_Slot", (0.12, -0.2258, 0.095), (0.070, 0.002, 0.003), "black", bevel=0)
    box("Floppy_Eject", (0.158, -0.2262, 0.082), (0.012, 0.002, 0.005), "grey", bevel=0.0006)
    cyl("Power_Button", (-0.15, -0.2245, 0.045), 0.013, 0.006, "grey", rot=(R(90), 0, 0), bevel=0.001)
    cyl("Power_LED", (-0.12, -0.2240, 0.045), 0.003, 0.003, "led", rot=(R(90), 0, 0), verts=12)
    for i in range(8):
        box(f"Vent{i}", (0.07 + i * 0.012, -0.2248, 0.04), (0.005, 0.002, 0.030), "dark", bevel=0)
    box("Foot_Neck", (0, 0, 0.152), (0.18, 0.18, 0.024), "beige", bevel=0.003)
    box("CRT_Front", (0, -0.02, 0.33), (0.40, 0.14, 0.34), "beige", bevel=0.012)
    box("CRT_Back", (0, 0.11, 0.31), (0.30, 0.20, 0.28), "beige", bevel=0.01)
    box("CRT_Taper", (0, 0.06, 0.32), (0.34, 0.10, 0.31), "beige", bevel=0.01)
    for i in range(10):
        box(f"CRT_Vent{i}", (-0.10 + i * 0.022, 0.12, 0.445), (0.008, 0.10, 0.002), "dark", bevel=0)
    box("CRT_Bezel", (0, -0.0905, 0.33), (0.325, 0.004, 0.265), "plastic_dark", bevel=0.003)
    box("CRT_Screen", (0, -0.0930, 0.33), (0.29, 0.002, 0.23), "screen_blue", bevel=0.0)
    box("Screen_Hills", (0, -0.0944, 0.268), (0.29, 0.001, 0.056), "pin_green", bevel=0)
    cone("Screen_Mountain", (0, -0.0955, 0.335), 0.07, 0.012, 0.07, "label_white", rot=(R(90), 0, 0), verts=4)
    box("Monitor_Knobs", (0.12, -0.0925, 0.185), (0.06, 0.003, 0.012), "plastic_dark", bevel=0.002)
    for i in range(3):
        cyl(f"Monitor_Knob{i}", (0.10 + i * 0.02, -0.0945, 0.185), 0.0045, 0.004, "grey", rot=(R(90), 0, 0), verts=14)
    text("Monitor_Brand", (-0.12, -0.0925, 0.185), "RESTORY", 0.011, "grey", rot=(R(90), 0, 0), align='LEFT')
    end()
    return g


def keyboard(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Keyboard", loc, rot)
    box("KB_Base", (0, 0, 0.011), (0.46, 0.17, 0.022), "beige", bevel=0.005)
    box("KB_Plate", (0, 0, 0.0205), (0.44, 0.15, 0.002), "dark", bevel=0)
    rows = (15, 14, 14, 13, 12)
    for r, n in enumerate(rows):
        for c in range(n):
            col = "key_grey" if (c + r) % 5 else "key_blue"
            if r == 4 and 3 <= c <= 8:
                continue
            box(f"Key{r}_{c}", (-0.205 + c * 0.0285 + r * 0.004, 0.058 - r * 0.0285, 0.0255), (0.0245, 0.0245, 0.009), col, bevel=0.002, seg=2)
    box("Spacebar", (0, -0.058 - 0.0, 0.0255), (0.17, 0.0245, 0.009), "key_grey", bevel=0.002, seg=2)
    cable("KB_Cable", [(0, 0.085, 0.012), (0, 0.15, 0.004), (0.08, 0.22, 0.003), (0.2, 0.28, 0.003)], 0.0025, "rubber_grey")
    end()
    return g


def mouse_set(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Mouse_Set", loc, rot)
    box("Pad", (0, 0, 0.003), (0.22, 0.18, 0.006), "pad", bevel=0.002)
    sphere("Mouse", (0, 0, 0.016), 0.030, "cream", scale=(0.8, 1.25, 0.55))
    box("Mouse_Btn_Gap", (0, -0.012, 0.0285), (0.0015, 0.032, 0.001), "dark", bevel=0)
    cyl("Mouse_Wheel", (0, -0.010, 0.0305), 0.004, 0.006, "plastic", rot=(0, R(90), 0), verts=14)
    cable("Mouse_Cable", [(0, 0.035, 0.012), (0, 0.08, 0.006), (0.03, 0.14, 0.004), (0.10, 0.20, 0.003)], 0.0018, "cream")
    end()
    return g


def desk_lamp(loc=(0, 0, 0), rot=(0, 0, 0), lit=True):
    g = begin("Desk_Lamp", loc, rot)
    cyl("Base", (0, 0, 0.01), 0.07, 0.02, "steel_dark", verts=40, bevel=0.002)
    cyl("Base_Top", (0, 0, 0.022), 0.04, 0.006, "black", verts=32)
    p = Vector((0, 0, 0.02))
    for L, th in ((0.36, R(18)), (0.34, R(-40))):
        d = Vector((sin(th), 0, cos(th)))
        c = p + d * (L / 2)
        for s in (-1, 1):                                     # lengan ganda + pegas
            cyl(f"Arm{s}", (c[0], s * 0.005, c[2]), 0.0045, L, "grey_enamel", rot=(0, th, 0), verts=12)
        p = p + d * L
        cyl("Joint", tuple(p), 0.011, 0.016, "steel_dark", rot=(R(90), 0, 0), verts=20)
    cone("Shade", tuple(p), 0.065, 0.022, 0.095, "green_paint", rot=(0, R(50), 0), verts=40)
    cone("Shade_Inner", tuple(p + Vector((-0.002, 0, -0.002))), 0.060, 0.018, 0.092, "cream", rot=(0, R(50), 0), verts=40)
    bulb = p + Vector((-0.03, 0, -0.025))
    sphere("Bulb", tuple(bulb), 0.022, "bulb" if lit else "glass_clear")
    end()
    return g


def boombox(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Boombox", loc, rot)
    box("Body", (0, 0, 0.065), (0.28, 0.10, 0.13), "cream", bevel=0.009)
    for s in (-1, 1):
        cyl(f"Speaker{s}", (s * 0.095, -0.052, 0.062), 0.040, 0.008, "plastic_dark", rot=(R(90), 0, 0), verts=40)
        cyl(f"Speaker_Cone{s}", (s * 0.095, -0.0575, 0.062), 0.017, 0.006, "steel_dark", rot=(R(90), 0, 0), verts=32)
        for k in range(3):
            torus(f"Speaker_Ring{s}{k}", (s * 0.095, -0.0562, 0.062), 0.021 + k * 0.007, 0.0008, "chrome", rot=(R(90), 0, 0), mseg=40, nseg=6)
    box("Cassette_Window", (0, -0.052, 0.088), (0.075, 0.004, 0.045), "smoke", bevel=0.001)
    box("Display", (0, -0.0525, 0.045), (0.05, 0.003, 0.014), "led_amber", bevel=0)
    box("Handle", (0, 0, 0.138), (0.20, 0.012, 0.010), "plastic_dark", bevel=0.003)
    for k in range(5):
        box(f"Btn{k}", (-0.03 + k * 0.016, -0.052, 0.022), (0.012, 0.005, 0.010), "grey", bevel=0.001)
    for k in range(3):
        cyl(f"Knob{k}", (-0.04 + k * 0.03, -0.052, 0.034), 0.007, 0.008, "dark", rot=(R(90), 0, 0), verts=20)
    cyl("Antenna", (0.12, 0.03, 0.20), 0.0025, 0.14, "chrome", rot=(R(8), R(10), 0), verts=8)
    end()
    return g


def digital_clock(loc=(0, 0, 0), rot=(0, 0, 0), t="15:06"):
    g = begin("Digital_Clock", loc, rot)
    box("Clock_Body", (0, 0, 0.0175), (0.085, 0.04, 0.035), "dark", bevel=0.004)
    box("Clock_Face", (0, -0.0201, 0.0185), (0.070, 0.002, 0.024), "black", bevel=0)
    text("Clock_Digits", (0, -0.0225, 0.0135), t, 0.016, "clock_digit", rot=(R(90), 0, 0), extrude=0.0004)
    for i in range(3):
        box(f"Clock_Btn{i}", (-0.02 + i * 0.02, 0.0, 0.0365), (0.012, 0.008, 0.002), "grey", bevel=0.0006)
    end()
    return g


def plant_pot(loc=(0, 0, 0), rot=(0, 0, 0), leaves=14, seed=4):
    rnd = random.Random(seed)
    g = begin("Plant", loc, rot)
    lathe("Pot", [(0, 0), (.030, 0), (.040, .01), (.050, .075), (.054, .080), (.054, .092), (.047, .092), (.047, .084), (0, .084)], "terracotta")
    cyl("Soil", (0, 0, 0.082), 0.046, 0.006, "rubber", verts=32)
    for i in range(leaves):
        a = 2 * pi * i / leaves + rnd.uniform(-0.2, 0.2)
        tilt = rnd.uniform(25, 60)
        ln = rnd.uniform(0.06, 0.11)
        begin(f"Leaf{i}", (0.01 * cos(a), 0.01 * sin(a), 0.086), (0, R(tilt), a))
        cyl("Stem", (0, 0, ln * 0.4), 0.0012, ln * 0.8, "pin_green", verts=6)
        sphere("Blade", (0, 0, ln * 0.85), ln * 0.45, "leaf", scale=(0.30, 0.06, 1.0), seg=12)
        end()
    end()
    return g


def soda_can(loc=(0, 0, 0), rot=(0, 0, 0), color="label_red", name="COLA"):
    """Kaleng minuman Jepang retro: badan alu, label gradasi, tutup + tab."""
    g = begin("Soda_Can", loc, rot)
    lathe("Can", [(0, 0), (.026, 0), (.0325, .004), (.033, .012), (.033, .108), (.0325, .116), (.027, .124), (.027, .127), (0, .127)], "chrome")
    cyl("Can_Label", (0, 0, 0.060), 0.0332, 0.090, color, verts=64)
    cyl("Can_Stripe", (0, 0, 0.060), 0.0334, 0.016, "label_white", verts=64)
    text("Can_Text", (0, -0.0336, 0.060), name, 0.0105, color, rot=(R(90), 0, 0), extrude=0.0002)
    cyl("Can_Lid", (0, 0, 0.1275), 0.0255, 0.001, "steel", verts=40)
    torus("Can_Rim", (0, 0, 0.1272), 0.0272, 0.0012, "steel", mseg=40, nseg=6)
    box("Can_Tab", (0, 0.002, 0.1292), (0.016, 0.009, 0.0008), "steel", bevel=0.0003)
    end()
    return g


def tip_jar(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Tip_Jar", loc, rot)
    lathe("Jar", [(0, 0), (.028, 0), (.034, .006), (.036, .02), (.036, .08), (.032, .088), (.026, .092), (0, .092)], "glass_clear")
    for i in range(14):
        a = i * 2.4
        cyl(f"Coin{i}", (0.012 * cos(a), 0.012 * sin(a), 0.006 + (i // 5) * 0.0032), 0.0085, 0.0016, "gold" if i % 3 else "steel", verts=20)
    cyl("Jar_Lid", (0, 0, 0.098), 0.029, 0.008, "steel_dark", verts=32)
    box("Jar_Slot", (0, 0, 0.1025), (0.026, 0.003, 0.001), "black", bevel=0)
    text("Jar_Tag", (0, -0.0365, 0.050), "TIP", 0.014, "label_red", rot=(R(90), 0, 0), extrude=0.0002)
    end()
    return g


def cash_register(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Cash_Register", loc, rot)
    box("Body", (0, 0, 0.065), (0.34, 0.24, 0.13), "green_box", bevel=0.008)
    box("Display_Box", (0, 0.02, 0.165), (0.17, 0.075, 0.065), "dark", bevel=0.006)
    box("Display_Glass", (0, -0.0175, 0.168), (0.14, 0.002, 0.04), "black", bevel=0)
    text("Price", (0, -0.0195, 0.158), "¥ 13 250", 0.024, "screen_green")
    box("Drawer_Slot", (0, -0.121, 0.035), (0.30, 0.004, 0.045), "dark", bevel=0)
    for i in range(5):
        for j in range(3):
            box(f"Key{i}{j}", (-0.08 + i * 0.04, -0.056 - j * 0.032, 0.133), (0.028, 0.022, 0.007), "cream", bevel=0.002, seg=2)
    cyl("Lock", (0.12, -0.122, 0.085), 0.011, 0.006, "steel", rot=(R(90), 0, 0), verts=20)
    box("Receipt_Roll", (0.10, 0.04, 0.138), (0.04, 0.03, 0.003), "white", bevel=0)
    end()
    return g


def drawer_unit(loc=(0, 0, 0), rot=(0, 0, 0), dim=(0.55, 0.34, 0.48), rows=3, cols=2):
    g = begin("Drawers", loc, rot)
    w, d, h = dim
    box("Carcass", (0, 0, h / 2), (w, d, h), "wood_light", bevel=0.004)
    for r in range(rows):
        for c in range(cols):
            x = (c - (cols - 1) / 2) * (w / cols)
            z = (r + 0.5) * (h / rows)
            box(f"Drawer{r}{c}", (x, -d / 2 - 0.002, z), (w / cols - 0.012, 0.012, h / rows - 0.012), "wood", bevel=0.003)
            box(f"Handle{r}{c}", (x, -d / 2 - 0.012, z), (0.05, 0.008, 0.008), "steel", bevel=0.002)
            box(f"Label{r}{c}", (x, -d / 2 - 0.0085, z + 0.025), (0.04, 0.001, 0.016), "paper", bevel=0)
    end()
    return g


def pin_board(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Pin_Board", loc, rot)
    box("Frame", (0, 0, 0), (0.48, 0.02, 0.38), "wood_dark", bevel=0.004)
    box("Cork", (0, -0.0105, 0), (0.45, 0.004, 0.35), "cardboard", bevel=0)
    for i, (x, z, c, a) in enumerate(((-0.12, 0.08, "paper", 4), (0.06, 0.09, "yellow", -6), (0.14, -0.06, "label_white", 8), (-0.08, -0.07, "paper", -3))):
        box(f"Note{i}", (x, -0.0135, z), (0.09, 0.001, 0.11), c, rot=(0, R(a), 0), bevel=0)
        cyl(f"Pin{i}", (x, -0.0150, z + 0.045), 0.004, 0.003, ("led_red", "tool_blue", "led")[i % 3], rot=(R(90), 0, 0), verts=12)
    end()
    return g


def red_shelf(loc=(0, 0, 0), rot=(0, 0, 0)):
    H, W, D = 1.08, 0.75, 0.36
    g = begin("Red_Shelf", loc, rot)
    for sx in (-1, 1):
        box(f"Side{sx}", (sx * (W / 2 - 0.01), 0, H / 2), (0.02, D, H), "tool_box", bevel=0.003)
    box("Back", (0, D / 2 - 0.005, H / 2), (W, 0.01, H), "red_dark", bevel=0)
    for z in (0.01, 0.37, 0.73, H - 0.01):
        box(f"Board{z:.2f}", (0, 0, z), (W, D, 0.02), "tool_box", bevel=0.003)
    box("Top_Bin", (0, 0, H + 0.05), (0.36, 0.22, 0.10), "grey_bin", bevel=0.008)
    end()
    return g


def daruma(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Daruma", loc, rot)
    sphere("Body", (0, 0, 0.037), 0.036, "darumared", scale=(1, 0.9, 1.05))
    sphere("Face", (0, -0.028, 0.042), 0.021, "cream", scale=(1, 0.35, 0.9))
    for s in (-1, 1):
        sphere(f"Eye{s}", (s * 0.008, -0.0345, 0.046), 0.0035, "black", scale=(1, 0.4, 1), seg=12)
        box(f"Brow{s}", (s * 0.010, -0.034, 0.054), (0.012, 0.002, 0.002), "ink", rot=(0, R(-s * 12), 0), bevel=0)
    end()
    return g


def paper_lantern(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Paper_Lantern", loc, rot)
    box("Core", (0, 0, 0.08), (0.11, 0.11, 0.14), "lantern", bevel=0)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(f"Post{sx}{sy}", (sx * 0.058, sy * 0.058, 0.08), (0.012, 0.012, 0.16), "wood_dark", bevel=0.001)
    box("Base", (0, 0, 0.006), (0.14, 0.14, 0.012), "wood_dark", bevel=0.001)
    box("Top", (0, 0, 0.162), (0.14, 0.14, 0.012), "wood_dark", bevel=0.001)
    cone("Roof", (0, 0, 0.19), 0.1, 0.015, 0.045, "wood_dark", rot=(0, 0, R(45)), verts=4)
    end()
    return g


def notebook(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Notebook", loc, rot)
    box("Cover", (0, 0, 0.002), (0.31, 0.21, 0.004), "wood_dark", bevel=0.001)
    box("Page_L", (-0.075, 0, 0.0085), (0.145, 0.2, 0.008), "paper_lined", rot=(0, R(2), 0), bevel=0)
    box("Page_R", (0.075, 0, 0.0085), (0.145, 0.2, 0.008), "paper_lined", rot=(0, R(-2), 0), bevel=0)
    cyl("Pencil", (0.02, -0.04, 0.0145), 0.0035, 0.17, "yellow", rot=(0, R(90), R(18)), verts=6)
    end()
    return g


def joystick(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Joystick", loc, rot)
    box("Base", (0, 0, 0.02), (0.15, 0.17, 0.04), "black", bevel=0.008)
    cyl("Stick", (0, 0, 0.085), 0.008, 0.09, "dark", verts=16)
    sphere("Ball", (0, 0, 0.14), 0.022, "tool_red")
    cyl("Button", (0.05, -0.05, 0.043), 0.01, 0.006, "tool_red", verts=16)
    cyl("Button2", (0.03, -0.065, 0.043), 0.01, 0.006, "tool_blue", verts=16)
    end()
    return g


def scrap_box(loc=(0, 0, 0), rot=(0, 0, 0), seed=9):
    rnd = random.Random(seed)
    g = begin("Scrap_Box", loc, rot)
    box("Bottom", (0, 0, 0.005), (0.34, 0.26, 0.01), "cardboard", bevel=0)
    for (x, y, dx, dy) in ((0, -0.125, 0.34, 0.01), (0, 0.125, 0.34, 0.01), (-0.165, 0, 0.01, 0.26), (0.165, 0, 0.01, 0.26)):
        box(f"Wall{x}{y}", (x, y, 0.065), (dx, dy, 0.13), "cardboard", bevel=0)
    cols = ["pcb", "gold", "steel", "dark", "copper", "tool_red"]
    for i in range(14):
        box(f"Scrap{i}", (rnd.uniform(-0.12, 0.12), rnd.uniform(-0.09, 0.09), 0.02 + rnd.uniform(0, 0.06)),
            (rnd.uniform(0.02, 0.07), rnd.uniform(0.02, 0.05), 0.0016), rnd.choice(cols),
            rot=(R(rnd.uniform(-25, 25)), R(rnd.uniform(-25, 25)), R(rnd.uniform(0, 180))), bevel=0)
    for i in range(5):
        cyl(f"Cap{i}", (rnd.uniform(-0.1, 0.1), rnd.uniform(-0.08, 0.08), 0.07), 0.008, 0.02, "tool_blue",
            rot=(R(rnd.uniform(-40, 40)), 0, 0), verts=14)
    end()
    return g


def brush_cup(loc=(0, 0, 0), rot=(0, 0, 0), seed=2):
    rnd = random.Random(seed)
    g = begin("Brush_Cup", loc, rot)
    lathe("Mug", [(0, 0), (.040, 0), (.042, .004), (.042, .088), (.040, .09), (.037, .09), (.037, .006), (0, .006)], "yellow")
    box("Mug_Handle", (0.05, 0, 0.045), (0.02, 0.012, 0.05), "yellow", bevel=0.004)
    for i in range(7):
        cyl(f"Pen{i}", (rnd.uniform(-0.015, 0.015), rnd.uniform(-0.015, 0.015), 0.13), 0.004, 0.2,
            rnd.choice(["wood_light", "steel", "tool_red", "tool_blue"]),
            rot=(R(rnd.uniform(-14, 14)), R(rnd.uniform(-14, 14)), 0), verts=8)
    end()
    return g


def blind_roll_box(loc=(0, 0, 0), width=1.74):
    g = begin("Blind_Box", loc)
    box("Box", (0, 0, 0), (width, 0.09, 0.06), "red_dark", bevel=0.004)
    for i in range(8):
        box(f"Slat{i}", (0, -0.012, -0.04 - i * 0.03), (width, 0.012, 0.016), "blind_slat", rot=(R(20), 0, 0), bevel=0.0015)
    end()
    return g


PROPS = (crt_pc, keyboard, mouse_set, desk_lamp, boombox, digital_clock, plant_pot, soda_can, tip_jar, cash_register,
         drawer_unit, pin_board, red_shelf, daruma, paper_lantern, notebook, joystick, scrap_box, brush_cup)
