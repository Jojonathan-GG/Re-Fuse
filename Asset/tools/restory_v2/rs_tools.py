"""RESTORY v2 - ALAT detail tinggi. Origin di dasar alat, ujung kerja ke +Z. Tiap builder: fn(loc, rot, **opt) -> grup."""
from rs_core import *
from rs_core import M


def _sd_tip(p, z, r=0.0035, h=0.012, kind="PH"):
    """Mata obeng: batang hitam-oksida + ujung magnet berkilap + alur Phillips."""
    cone(p + "_Tip_Cone", (0, 0, z + h * 0.15), r, r * 0.52, h * 0.7, "tip", verts=24)
    for i, a in enumerate((0, 90)):
        box(p + f"_Flute{i}", (0, 0, z + h * 0.5), (r * 2.0, r * 0.45, h), "tip", rot=(0, 0, R(a)), bevel=0)
    cyl(p + "_Tip_Ring", (0, 0, z - h * 0.15), r * 1.02, 0.0015, "black_oxide", verts=24)


def screwdriver(loc=(0, 0, 0), rot=(0, 0, 0), color="handle_red", label="PH1"):
    g = begin("Screwdriver", loc, rot)
    lathe("SD_Core", [(0, 0), (.011, 0), (.0135, .006), (.0145, .03), (.0145, .095), (.012, .108), (.0098, .113),
                      (0, .113)], color)
    fluted("SD_Flutes", (0, 0, 0.058), .0162, .0140, 8, 0.074, "rubber")           # grip beralur karet
    torus("SD_Collar_Lo", (0, 0, .018), .0148, .0013, "chrome")
    torus("SD_Collar_Hi", (0, 0, .098), .0148, .0013, "chrome")
    cyl("SD_Cap", (0, 0, 0.0007), 0.0108, 0.0014, "steel_dark", verts=24)
    text("SD_Label", (0, -0.0148, 0.052), label, 0.0055, "label_white", rot=(R(90), 0, 0))
    lathe("SD_Bolster", [(0, .113), (.0102, .113), (.0102, .119), (.0072, .125), (0, .125)], "steel_dark")
    box("SD_Hex", (0, 0, 0.122), (0.0112, 0.0112, 0.004), "steel_dark", rot=(0, 0, R(45)), bevel=0.0004)
    cyl("SD_Shaft", (0, 0, 0.1825), 0.0035, 0.1125, "chrome", verts=24)
    cyl("SD_Shaft_Oxide", (0, 0, 0.226), 0.0036, 0.015, "black_oxide", verts=24)
    _sd_tip("SD", 0.236)
    end()
    return g


def electric_screwdriver(loc=(0, 0, 0), rot=(0, 0, 0), led_on=False):
    g = begin("Electric_Screwdriver", loc, rot)
    lathe("ES_Body", [(0, 0), (.011, 0), (.0125, .003), (.0125, .140), (.0115, .152), (.0095, .160), (.0095, .166),
                      (0, .166)], "alu")
    cyl("ES_Rear_Band", (0, 0, 0.022), 0.0129, 0.020, "orange", verts=36)
    fluted("ES_Grip", (0, 0, 0.083), 0.0138, 0.0124, 18, 0.058, "rubber")
    torus("ES_Seam_Lo", (0, 0, 0.0525), 0.0128, 0.0008, "black")
    torus("ES_Seam_Hi", (0, 0, 0.1135), 0.0128, 0.0008, "black")
    cyl("ES_LED_Ring", (0, 0, 0.1485), 0.0129, 0.003, "led" if led_on else "plastic", verts=36)
    box("ES_Button", (0, -0.0128, 0.118), (0.007, 0.003, 0.017), "plastic", bevel=0.001)
    box("ES_Switch", (0, -0.0128, 0.134), (0.007, 0.003, 0.007), "orange", bevel=0.001)
    box("ES_USB_C", (0, 0, -0.0002), (0.009, 0.0035, 0.0008), "black", bevel=0.0004)
    cyl("ES_Torque_Dial", (0, 0, 0.158), 0.0132, 0.005, "steel_dark", verts=36)
    for i in range(18):                                      # ticks torsi
        a = 2 * pi * i / 18
        box(f"ES_Tick{i}", (0.0133 * cos(a), 0.0133 * sin(a), 0.158), (0.0012, 0.0005, 0.0035), "chrome",
            rot=(0, 0, a), bevel=0)
    lathe("ES_Chuck", [(0, .166), (.0085, .166), (.0085, .172), (.0068, .176), (.0068, .182), (0, .182)], "steel_dark")
    cyl("ES_Bit_Shank", (0, 0, 0.196), 0.0032, 0.028, "chrome", verts=6)
    _sd_tip("ES", 0.209, 0.0030, 0.010)
    text("ES_Label", (0, -0.0132, 0.072), "RS-E4", 0.0046, "white", rot=(R(90), 0, 0))
    end()
    return g


def soldering_iron(loc=(0, 0, 0), rot=(0, 0, 0), hot=False):
    g = begin("Soldering_Iron", loc, rot)
    lathe("SI_Handle", [(0, 0), (.0075, 0), (.0095, .004), (.0105, .04), (.0105, .11), (.0095, .125), (.0078, .135),
                        (0, .135)], "plastic")
    for i in range(5):
        torus(f"SI_Grip{i}", (0, 0, 0.05 + i * 0.012), 0.0106, 0.0018, "orange")
    cyl("SI_Guard", (0, 0, 0.137), 0.0098, 0.004, "steel_dark", verts=32)
    lathe("SI_Barrel", [(0, .139), (.0065, .139), (.0065, .176), (.0055, .179), (0, .179)], "chrome")
    cyl("SI_Heater_Band", (0, 0, 0.166), 0.0069, 0.008, "copper", verts=28)
    cone("SI_Tip_Base", (0, 0, 0.1895), 0.0045, 0.0036, 0.0105, "copper", verts=24)
    cone("SI_Tip", (0, 0, 0.2200), 0.0036, 0.0007, 0.0510, "hot_tip" if hot else "tip", verts=24)
    cone("SI_Strain", (0, 0, -0.011), 0.0075, 0.0042, 0.022, "rubber", verts=20)
    cable("SI_Cable", [(0, 0, -0.02), (0, 0, -0.07), (0.03, 0, -0.11), (0.08, 0.02, -0.12), (0.14, 0.03, -0.12)],
          0.0028, "rubber")
    end()
    return g


def solder_stand(loc=(0, 0, 0), rot=(0, 0, 0)):
    """Dudukan solder: dasar berat, pegas koil, spons basah + tin kawat solder."""
    g = begin("Solder_Stand", loc, rot)
    box("SS_Base", (0, 0, 0.012), (0.10, 0.075, 0.024), "steel_dark", bevel=0.004)
    box("SS_Rubber_Feet", (0, 0, 0.0015), (0.096, 0.071, 0.003), "rubber", bevel=0)
    box("SS_Sponge_Tray", (0.022, 0, 0.026), (0.045, 0.055, 0.008), "steel", bevel=0.002)
    box("SS_Sponge", (0.022, 0, 0.033), (0.040, 0.050, 0.010), "yellow", bevel=0.003)
    cyl("SS_Post", (-0.033, 0, 0.045), 0.004, 0.042, "steel", verts=12)
    for i in range(14):                                        # koil pegas
        a = 2 * pi * i / 4.0
        torus(f"SS_Coil{i}", (-0.033, 0, 0.026 + i * 0.0028), 0.011, 0.0011, "steel", mseg=24, nseg=6)
    for sx in (-1, 1):
        box(f"SS_Cradle_Arm{sx}", (-0.033, sx * 0.011, 0.066), (0.012, 0.0016, 0.020), "steel", bevel=0.0004)
    # kawat solder (spool)
    begin("Solder_Spool", (-0.018, -0.04, 0.0), rot=(0, 0, 0))
    cyl("Spool_Core", (0, 0, 0.012), 0.014, 0.022, "solder", verts=32)
    for z in (0.001, 0.0235):
        cyl(f"Spool_Flange{z}", (0, 0, z), 0.021, 0.0016, "plastic", verts=32)
    end()
    end()
    return g


def air_duster(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Air_Duster", loc, rot)
    lathe("Duster_Can", [(0, 0), (.026, 0), (.031, .003), (.033, .010), (.033, .185), (.031, .198), (.024, .206),
                         (.0145, .210), (.0145, .214), (0, .214)], "chrome")
    cyl("Duster_Label", (0, 0, 0.105), 0.0334, 0.140, "label_blue", verts=64)
    cyl("Duster_Band_White", (0, 0, 0.170), 0.0336, 0.018, "label_white", verts=64)
    cyl("Duster_Band_Red", (0, 0, 0.038), 0.0336, 0.010, "label_red", verts=64)
    cyl("Duster_Band_Red2", (0, 0, 0.060), 0.0336, 0.004, "label_red", verts=64)
    text("Duster_Title", (0, -0.0337, 0.120), "AIR DUSTER", 0.0075, "label_white", rot=(R(90), 0, 0), extrude=0.0002)
    text("Duster_Sub", (0, -0.0337, 0.104), "Compressed gas", 0.0036, "label_white", rot=(R(90), 0, 0), extrude=0.0002)
    text("Duster_Warn", (0, -0.0337, 0.088), "Keep away from heat", 0.0026, "label_white", rot=(R(90), 0, 0),
         extrude=0.0002)
    lathe("Duster_Valve_Cup", [(0, .214), (.0165, .214), (.0165, .222), (.011, .224), (.011, .230), (0, .230)], "steel")
    lathe("Duster_Actuator", [(0, .230), (.012, .230), (.012, .246), (.009, .250), (0, .250)], "plastic")
    box("Duster_Nozzle", (0, -0.0125, 0.243), (0.010, 0.018, 0.009), "plastic", bevel=0.001)
    cyl("Duster_Straw", (0, -0.0705, 0.243), 0.0016, 0.115, "red", rot=(R(90), 0, 0), verts=12)
    cyl("Duster_Straw_Tip", (0, -0.1285, 0.243), 0.0019, 0.004, "red", rot=(R(90), 0, 0), verts=12)
    box("Duster_Safety_Tab", (0, 0.014, 0.236), (0.008, 0.012, 0.004), "red", bevel=0.0006)
    end()
    return g


def thick_brush(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Thick_Brush", loc, rot)
    lathe("TB_Handle", [(0, 0), (.006, 0), (.0085, .010), (.0105, .050), (.0105, .120), (.008, .150), (.0065, .165),
                        (.0065, .172), (0, .172)], "wood")
    cyl("TB_Handle_Dip", (0, 0, 0.012), 0.0088, 0.022, "wood_dip", verts=32)
    lathe("TB_Ferrule_Round", [(0, .172), (.0075, .172), (.0075, .182), (.0095, .190), (0, .190)], "steel")
    box("TB_Ferrule_Flat", (0, 0, 0.2005), (0.036, 0.011, 0.021), "steel", bevel=0.002)
    for i, z in enumerate((0.194, 0.207)):
        box(f"TB_Band{i}", (0, 0, z), (0.0368, 0.0118, 0.0028), "steel_dark", bevel=0.0006)
    box("TB_Core", (0, 0, 0.213), (0.033, 0.0095, 0.006), "tan", bevel=0)
    bristles("TB_Bristles", grid_pts(34, 9, 0.00105), 0.211, 0.046, 0.00058, "tan", lean=0.35, jitter=0.0012, hj=0.004)
    end()
    return g


def dense_brush(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Dense_Brush", loc, rot)
    lathe("DB_Handle", [(0, 0), (.007, 0), (.009, .010), (.0095, .060), (.0095, .110), (.0075, .125), (.0065, .130),
                        (0, .130)], "plastic")
    for i in range(4):
        torus(f"DB_Grip{i}", (0, 0, 0.040 + i * 0.016), 0.0097, 0.0017, "rubber")
    lathe("DB_Ferrule", [(0, .130), (.0098, .130), (.0098, .158), (.0090, .160), (0, .160)], "steel")
    torus("DB_Crimp", (0, 0, 0.1465), 0.0100, 0.0012, "steel_dark")
    cyl("DB_Core", (0, 0, 0.1595), 0.0086, 0.003, "bristle_black", verts=24)
    bristles("DB_Bristles", round_pts(0.0085, 0.00105), 0.158, 0.026, 0.00052, "bristle_black", jitter=0.0003, hj=0.0012)
    end()
    return g


# ------------------------------------------------------------------ alat BARU
def multimeter(loc=(0, 0, 0), rot=(0, 0, 0)):
    """Multimeter digital kuning + holster karet, LCD, dial berlabel, 2 probe merah/hitam berkabel."""
    g = begin("Multimeter", loc, rot)
    box("MM_Holster", (0, 0, 0.019), (0.092, 0.172, 0.038), "rubber_grey", bevel=0.008)
    box("MM_Body", (0, 0, 0.022), (0.082, 0.160, 0.038), "yellow", bevel=0.006)
    box("MM_LCD_Frame", (0, 0.050, 0.0415), (0.066, 0.036, 0.003), "black", bevel=0.001)
    box("MM_LCD", (0, 0.050, 0.0432), (0.058, 0.028, 0.0006), "lcd_grey", bevel=0)
    text("MM_Reading", (0.026, 0.050, 0.0438), "12.34", 0.012, "ink", rot=(0, 0, 0), align='RIGHT', extrude=0.0002)
    text("MM_Unit", (-0.024, 0.043, 0.0438), "V", 0.006, "ink", rot=(0, 0, 0), align='CENTER', extrude=0.0002)
    cyl("MM_Dial", (0, 0.000, 0.0435), 0.024, 0.008, "black", verts=48)
    cyl("MM_Dial_Knurl", (0, 0.000, 0.0475), 0.0225, 0.002, "plastic", verts=48)
    box("MM_Dial_Pointer", (0, 0.012, 0.0492), (0.003, 0.016, 0.002), "white", bevel=0)
    for i, (lab, a) in enumerate((("V~", 150), ("V-", 100), ("Ω", 50), ("A", -10), ("OFF", 200), ("hFE", -60))):
        r = 0.033
        text(f"MM_Lab{i}", (r * cos(R(a)), r * sin(R(a)), 0.0415), lab, 0.0048, "ink", rot=(0, 0, 0), extrude=0.0001)
    for i, (x, col) in enumerate(((-0.022, "black"), (0.0, "red"), (0.022, "plastic"))):
        cyl(f"MM_Jack{i}", (x, -0.058, 0.0416), 0.0055, 0.003, col, verts=20)
        cyl(f"MM_Jack_Hole{i}", (x, -0.058, 0.0432), 0.0025, 0.003, "black", verts=12)
    for i, x in enumerate((-0.03, -0.01, 0.01, 0.03)):
        box(f"MM_Btn{i}", (x, -0.028, 0.0416), (0.014, 0.008, 0.003), "grey", bevel=0.001)
    # probe (merah & hitam)
    for nm, col, dx, sgn in (("Red", "red", 0.0, 1), ("Black", "black", 0.03, -1)):
        pts = [(dx - 0.022 * (1 if nm == "Red" else -1), -0.058, 0.043), (-0.06 * sgn, -0.12, 0.03),
               (-0.10 * sgn, -0.20, 0.012), (-0.12 * sgn, -0.26, 0.010)]
        cable(f"MM_Lead_{nm}", pts, 0.0017, col)
        begin(f"MM_Probe_{nm}", (-0.12 * sgn, -0.265, 0.011), (R(90), 0, R(-6 * sgn)))
        cyl("Probe_Handle", (0, 0, 0.03), 0.0065, 0.07, col, verts=20)
        cyl("Probe_Guard", (0, 0, 0.068), 0.0085, 0.004, "plastic", verts=20)
        cone("Probe_Tip", (0, 0, 0.098), 0.0022, 0.0004, 0.052, "chrome", verts=12)
        end()
    end()
    return g


def tweezers(loc=(0, 0, 0), rot=(0, 0, 0)):
    g = begin("Tweezers_ESD", loc, rot)
    for s in (-1, 1):
        box(f"TW_Arm{s}", (s * 0.0038, 0, 0.060), (0.0016, 0.007, 0.12), "steel", rot=(0, R(-s * 1.5), 0), bevel=0.0003)
        box(f"TW_Tip{s}", (s * 0.0006, 0, 0.123), (0.0012, 0.0016, 0.012), "black_oxide", rot=(0, R(s * 2), 0),
            bevel=0)
    box("TW_Hinge", (0, 0, 0.001), (0.0105, 0.007, 0.004), "steel", bevel=0.001)
    end()
    return g


def ipa_bottle(loc=(0, 0, 0), rot=(0, 0, 0)):
    """Botol IPA 99% bertutup pompa + label."""
    g = begin("IPA_Bottle", loc, rot)
    lathe("IPA_Body", [(0, 0), (.020, 0), (.0235, .004), (.0245, .02), (.0245, .075), (.021, .092), (.010, .100),
                       (.010, .108), (0, .108)], "glass_clear")
    cyl("IPA_Liquid", (0, 0, 0.042), 0.0225, 0.078, "glass_clear", verts=40)
    cyl("IPA_Label", (0, 0, 0.050), 0.0248, 0.040, "label_white", verts=48)
    text("IPA_Title", (0, -0.0250, 0.057), "IPA 99%", 0.0075, "label_red", rot=(R(90), 0, 0), extrude=0.0002)
    text("IPA_Sub", (0, -0.0250, 0.044), "Isopropyl Alcohol", 0.0032, "ink", rot=(R(90), 0, 0), extrude=0.0002)
    cyl("IPA_Pump_Collar", (0, 0, 0.113), 0.011, 0.012, "plastic", verts=32)
    cyl("IPA_Pump_Stem", (0, 0, 0.124), 0.0045, 0.012, "white", verts=20)
    box("IPA_Pump_Head", (0, -0.008, 0.133), (0.011, 0.026, 0.008), "white", bevel=0.002)
    end()
    return g


def cotton_swabs(loc=(0, 0, 0), rot=(0, 0, 0), n=5):
    g = begin("Cotton_Swabs", loc, rot)
    box("CS_Box", (0, 0, 0.0075), (0.040, 0.030, 0.015), "label_white", bevel=0.001)
    text("CS_Label", (0, -0.0152, 0.0078), "SWABS", 0.0042, "label_red", rot=(R(90), 0, 0), extrude=0.0001)
    for i in range(n):
        x = (i - (n - 1) / 2) * 0.008
        a = (i - 2) * 6
        begin(f"Swab{i}", (x, 0.07 + 0.012 * (i % 2), 0.004), (0, 0, R(a + 90)))
        cyl("Stick", (0, 0, 0.0), 0.0009, 0.075, "white", rot=(0, R(90), 0), verts=8)
        for s in (-1, 1):
            sphere("Cotton", (s * 0.0385, 0, 0), 0.0025, "white", scale=(1.6, 1, 1), seg=12)
        end()
    end()
    return g


def screw_tray(loc=(0, 0, 0), rot=(0, 0, 0), screws=6):
    """Nampan baut magnetik: pelat baja + bibir + magnet + beberapa baut & sekrup kecil."""
    g = begin("Screw_Tray", loc, rot)
    box("ST_Plate", (0, 0, 0.003), (0.13, 0.09, 0.006), "steel", bevel=0.002)
    for sx in (-1, 1):
        box(f"ST_Lip_X{sx}", (sx * 0.0635, 0, 0.0085), (0.003, 0.09, 0.011), "steel", bevel=0.0008)
    for sy in (-1, 1):
        box(f"ST_Lip_Y{sy}", (0, sy * 0.0435, 0.0085), (0.13, 0.003, 0.011), "steel", bevel=0.0008)
    box("ST_Rubber_Mat", (0, 0, 0.0065), (0.118, 0.078, 0.001), "rubber", bevel=0)
    for i, (x, y) in enumerate(((-0.04, 0.02), (0.0, -0.01), (0.04, 0.022))):
        cyl(f"ST_Magnet{i}", (x, y, 0.0072), 0.008, 0.001, "chrome", verts=24)
    for i in range(screws):
        x = -0.045 + (i % 3) * 0.02 + 0.004 * (i // 3)
        y = -0.015 + (i // 3) * 0.03
        screw(f"Tray_Screw{i}", (x, y, 0.0078), r=0.0018, h=0.0014, axis='Z', shaft=0.004)
    end()
    return g


def tool_box(loc=(0, 0, 0), rot=(0, 0, 0)):
    """Kotak perkakas logam merah (tutup terbuka sedikit) dengan nampan dalam & alat kecil."""
    g = begin("Tool_Box", loc, rot)
    box("TBX_Body", (0, 0, 0.045), (0.34, 0.16, 0.09), "tool_box", bevel=0.005)
    box("TBX_Inner", (0, 0, 0.0905), (0.32, 0.14, 0.002), "dark", bevel=0)
    for sx in (-1, 1):
        box(f"TBX_Tray_Side{sx}", (sx * 0.15, 0, 0.098), (0.01, 0.12, 0.016), "steel", bevel=0.001)
    begin("TBX_Lid", (0, 0.08, 0.09), (R(-62), 0, 0))
    box("Lid_Panel", (0, -0.08, 0.004), (0.34, 0.16, 0.008), "tool_box", bevel=0.004)
    box("Lid_Rim", (0, -0.08, -0.002), (0.335, 0.155, 0.004), "steel_dark", bevel=0.001)
    end()
    box("TBX_Handle", (0, 0, 0.098), (0.18, 0.012, 0.01), "steel", bevel=0.003)
    for sx in (-1, 1):
        box(f"TBX_Latch{sx}", (sx * 0.12, -0.082, 0.07), (0.03, 0.004, 0.02), "chrome", bevel=0.001)
    for i, x in enumerate((-0.09, -0.06, -0.03)):
        cyl(f"TBX_Bit{i}", (x, 0.0, 0.103), 0.003, 0.03, "steel", rot=(0, R(90), 0), verts=6)
    text("TBX_Logo", (0, -0.0805, 0.04), "RESTORY TOOLS", 0.012, "label_white", rot=(R(90), 0, 0), extrude=0.0003)
    end()
    return g


TOOLS = (screwdriver, electric_screwdriver, soldering_iron, air_duster, thick_brush, dense_brush, multimeter,
         tweezers, ipa_bottle, cotton_swabs, screw_tray, solder_stand, tool_box)
