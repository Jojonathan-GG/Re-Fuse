# RESTORY v2 — aset tambahan + remake workshop + shader

Jalankan di Blender 3.6 / 4.x / 5.x: **Scripting → Open `run_all.py` → Run Script (Alt+P)**.
Semua file `rs_*.py` harus satu folder dengan `run_all.py`. Ubah `MODE` di baris atas `run_all.py`:

| MODE | Hasil |
|---|---|
| `WORKSHOP` | ruangan workshop remake lengkap + lampu + kamera (Cam_Front, Cam_Bench, Cam_Left, Cam_Right) |
| `TOOLS` | 13 alat detail (6 lama yang di-upgrade + multimeter, tweezers, botol IPA, cotton swab, nampan baut, dudukan solder, kotak perkakas) |
| `DEVICES` | GameBoy-style, Walkman kaset, Flip phone (multi-part, bisa dibongkar) |
| `PROPS` | CRT PC, keyboard, mouse, lampu, boombox, jam digital, tanaman, kaleng, toples tip, kasir, laci, papan pin, rak, dll |
| `ALL` | TOOLS + DEVICES + PROPS tanpa ruangan (untuk ekspor aset) |

`EXPORT_GLB = True` → tiap aset diekspor ke `export/*.glb` beserta custom properties (extras).
Pengaturan workshop (perangkat di mat, pemandangan jendela, dll) ada di bagian SETTINGS `rs_workshop.py`.

## File
- `rs_core.py` helper geometri (box, lathe, fluted/knurl, cable, bristles, screw Phillips, text)
- `rs_shaders.py` **perpustakaan shader prosedural** ~90 material (lihat di bawah)
- `rs_tools.py`, `rs_devices.py`, `rs_props.py`, `rs_workshop.py`, `run_all.py`
- `Unity/RestoryDirtMask.shader` shader URP dirt/rust mask (GDD bagian D)

## Shader Blender (semua prosedural, tanpa tekstur gambar)
- **Plastik ABS**: variasi warna, mikro-bump, goresan silang, clearcoat.
- **Logam sikat**: goresan searah + anisotropi; krom, black oxide, kuningan, tembaga, solder.
- **Cat terkelupas** (kotak perkakas, rak, lampu): serpihan cat memperlihatkan logam + kotoran.
- **Kayu**: serat bergelombang + pori memanjang + noda.
- **Cutting mat**: grid minor 2 cm / mayor 10 cm, goresan pisau.
- **PCB**: solder-mask hijau/biru, jalur & pad tembaga/emas.
- **CRT**: scanline + vignette + glow. **LCD** GameBoy: pixel grid.
- **Kertas bergaris, kardus bergelombang, kain anyaman, daun, terakota, kaca/ambar/hijau, plastik jelly tembus pandang, neon/LED**.

## Custom properties untuk game (Unity/Godot)
Perangkat: `rs_type="device"`, `rs_id`. Bagian: grup `Part_*` dengan `rs_requires` (id yang harus lepas dulu),
`rs_tool` (hand/screwdriver/…), `rs_action` (pull/unclip/lift/unscrew/slide). Baut: grup `Screw_NN` dengan
`rs_blocks` (bagian yang ditahan), `rs_tool`, `rs_action`. Ini langsung cocok dengan `RepairablePart` / `ScrewController` di GDD.

## Unity shader
Material baru → Shader `Restory/DirtMaskLit`. Isi `_BaseMap`, `_DirtMap`, `_MaskTex` (RenderTexture putih = kotor;
kuas menggambar hitam lewat `RaycastHit.textureCoord`). Centang `Rust Mode` untuk karat. `_TopDust` = debu menumpuk di atas.
