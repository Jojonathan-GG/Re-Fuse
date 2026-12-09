"""
RESTORY v2 - JALANKAN INI di Blender (Scripting > Open run_all.py > Run Script / Alt+P).
Semua file rs_*.py harus berada di folder yang sama dengan run_all.py.

MODE:
  "WORKSHOP" -> ruangan workshop lengkap (remake) + pencahayaan + kamera
  "TOOLS"    -> 13 alat detail berjajar
  "DEVICES"  -> gameboy / walkman / flip phone berjajar (multi-part)
  "PROPS"    -> semua props ruangan berjajar (CRT PC, keyboard, lampu, boombox, dst.)
  "ALL"      -> TOOLS + DEVICES + PROPS di 3 baris, tanpa ruangan (untuk ekspor aset)
"""
import bpy
import os
import sys
import importlib
import traceback

MODE = "ALL"
EXPORT_GLB = True                 # True = tiap alat/perangkat/prop diekspor .glb (dengan custom properties) ke ./export/
SPACING = 0.45
# ---------------------------------------------------------------------------------------------


def _here():
    try:
        return os.path.dirname(os.path.abspath(__file__))
    except NameError:
        for area in bpy.context.screen.areas:
            if area.type == 'TEXT_EDITOR' and area.spaces.active.text and area.spaces.active.text.filepath:
                return os.path.dirname(bpy.path.abspath(area.spaces.active.text.filepath))
        return os.getcwd()


HERE = _here()
if HERE not in sys.path:
    sys.path.insert(0, HERE)
for m in ("rs_core", "rs_shaders", "rs_props", "rs_tools", "rs_devices", "rs_workshop"):
    if m in sys.modules:
        importlib.reload(sys.modules[m])
import rs_core as C
import rs_shaders as S
import rs_props as P
import rs_tools as T
import rs_devices as D
import rs_workshop as W


def export_group(g, folder):
    os.makedirs(folder, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in [g] + list(g.children_recursive):
        o.select_set(True)
    bpy.context.view_layer.objects.active = g
    try:
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, g.name + ".fbx"), use_selection=True,
                                 object_types={'EMPTY', 'MESH'}, use_mesh_modifiers=True, bake_anim=False,
                                 axis_forward='-Z', axis_up='Y', global_scale=1.0, apply_unit_scale=True)
    except Exception:
        traceback.print_exc()


def row(builders, y, collection, loc0=0.0):
    C.use_collection(collection)
    out = []
    for i, fn in enumerate(builders):
        try:
            C.reset_state()
            out.append(fn((loc0 + i * SPACING, y, 0.0), (0, 0, 0)))
        except Exception:
            print("!! GAGAL:", fn.__name__)
            traceback.print_exc()
    return out


def main():
    if MODE == "WORKSHOP":
        W.main()
        groups = []
    else:
        W.clear_scene()
        C.reset_state()
        S.build_all()
        groups = []
        if MODE in ("TOOLS", "ALL"):
            groups += row(T.TOOLS, 0.0, "Tools")
        if MODE in ("DEVICES", "ALL"):
            groups += row(D.DEVICES, -0.4 if MODE == "ALL" else 0.0, "Devices", 0.0)
        if MODE in ("PROPS", "ALL"):
            groups += row(P.PROPS, -1.4 if MODE == "ALL" else 0.0, "Props", 0.0)
    if EXPORT_GLB and groups:
        folder = os.path.join(HERE, "export")
        for g in groups:
            export_group(g, folder)
    print("RESTORY v2 selesai. MODE =", MODE)


main()

