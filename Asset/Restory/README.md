# Re:Fuse

A cozy electronics repair shop game set in a small Indonesian town in 2004.
Repair laptops and PCs, talk to customers, buy parts and licenses, and keep the
shop open from 10:00 to 20:00.

This repository contains a playable Unity 6 vertical slice (Days 1–2 plus an
endless randomized job loop) built from the original game guide and the provided
Blender/audio/illustration assets.

The Unity project folder and code namespace keep the original `Restory` name for
compatibility; the game title, window name and executable are **Re:Fuse**.

## Requirements

- **Unity 6** `6000.0.67f1` with **Windows Build Support (Mono)**.
- Unity must be signed in with an active Personal/Pro license (Unity Hub) before
  opening or building the project.
- Developed and tested on Windows.

## Open and play in the editor

1. Open Unity Hub → **Add** → select the `Restory` folder in this repository.
2. Open the project with Unity `6000.0.67f1`.
3. Open `Assets/Scenes/Main.unity` (created/refreshed by the setup menu if missing).
4. Press **Play**.

The scene contains a single `Bootstrap` object. The whole game (room, camera,
lights, UI, audio) is created at runtime by `GameDirector`.

If the scene is missing or you want to re-apply project settings, use the menu
**Re:Fuse → Setup Project**. This creates the scene, sets the 1600×900 windowed
player, Linear color space, legacy Input Manager, sprite imports and FBX import
settings.

## Build

Menu: **Re:Fuse → Build Windows**, or from a terminal:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.0.67f1\Editor\Unity.exe" `
  -batchmode -nographics `
  -projectPath "E:\blender\Asset-20261207T031345Z-1-001\Asset\Restory" `
  -executeMethod Restory.EditorTools.BuildGame.BuildWindows `
  -quit -logFile "E:\blender\Asset-20261207T031345Z-1-001\Asset\Restory\Logs\build.log"
```

The build is written to `Restory/Build/Re-Fuse.exe`. The log ends with
`BUILD_OK` on success.

## Controls

| Action | Control |
| --- | --- |
| Move camera / pan in shop | Mouse position (smooth ±2.5° yaw, ±0.6° pitch + subtle idle sway) |
| Interact with desk, CRT, register, shutter, parcel | Left click |
| Open / close the shop shutter | Click the shutter |
| Open the computer shop | Click the CRT |
| Start / continue | Click title buttons |
| Advance dialogue | Left click / **Space** / **Enter** |
| Pause menu | **Esc** in the shop |
| Leave the repair bench | **Esc** (or the X on the checklist card) |
| Hint at the repair bench | **Space** |
| Select a tool | Click a tool in the bottom tray (**Tangan**, **Obeng**, **Obeng Listrik**, **Duster**, **Sikat**). Unowned upgrades are hidden from the tray; once delivered, **Obeng Listrik** replaces **Obeng** and **Duster** replaces **Sikat** |
| Work on dust / paste / power test | Hold left mouse on the circular marker |
| Remove a screw | Select **Obeng** or **Obeng Listrik** (screws cannot be turned with **Tangan**), then hold the **Lepas baut** marker or hover a bright screw head and hold left mouse (~0,35 dtk). Casing screws are only selectable from the open side facing the camera. Removed screws fly into the screw tray |
| Install a screw | Select **Obeng** or **Obeng Listrik**, then hold the **Pasang baut** marker (one screw per hold), or hover the next screw in the tray and hold left mouse |
| Remove / install any component | Select **Tangan**, then drag the highlighted component (battery, RAM, cover, speaker, motherboard, GPU, etc.) away from its socket. Drag it back near its home socket — within the reduced magnet range — and release to install it. This works even when the current service does not require removing that component. Component screws travel with their component instead of floating in place |
| Store loose parts on the desk | Drop a loose part anywhere on the desk — on the mat or off to its side. Placement is rejected if it overlaps the device, screw tray, or another loose item, or goes past the desk edge. Magnet assist is disabled while over the mat |
| Teardown order | Remove outer/top-layer parts first in any order; the motherboard only unlocks after every part above it is removed. Reinstall in reverse (motherboard first, upper parts last) |
| Choose the exposed side | Laptop **Keyboard**, **Display_Lid**, **Trackpad**, and hinges are only selectable when the top side faces the camera; internal/bottom parts (cover, battery, RAM, motherboard, etc.) are only selectable from the bottom side. Rotate the device to switch sides. PC parts require the open side to face the camera |
| Rotate the device | Hold **R** + right-drag (full 360° XYZ; Shift adds roll). Device stays on the mat |
| Collect payment | Click the cash register |
| Close the shop for the day | **Tutup Toko** (top-right), or wait until 20:00 |

## Game loop

- **Day 1:** open the shutter, meet Laura, replace her laptop battery, test it,
  then collect Rp 400.000 at the register.
- Buy the **Lisensi Servis PC** at the CRT computer. The license activates
  immediately; physical parts arrive in a parcel the next morning.
- **Day 2:** collect the parcel, open the shop, serve Pak Wira's dusty PC
  (clean the dust, reseat both RAM sticks, reassemble), and collect payment.
- After Day 1, laptop walk-ins vary their service type: **Ganti Baterai** (battery
  replacement), **Ganti RAM** (pull out both old RAM modules with **Tangan**, then
  install the replacements — the magnet snaps them home near the sockets), or
  **Bersihkan Debu** (clean dust with **Sikat** or the store-bought **Air Duster**).
  Day 1 laptops remain the battery-only tutorial service.
- After Day 2, random customers keep arriving every 12–22 seconds while the shop
  is open. Walk-ins can also leave a device in the queue (up to 3) while you work
  at the bench; the queue badge appears at the top right. The clock keeps running
  during bench work, and at 20:00 the day ends automatically and advances to the
  next morning. If a device is still on the bench at 20:00, the day closes as soon
  as that service is finished.

### Economy (Rupiah)

| Item | Price |
| --- | --- |
| Start money | Rp 1.200.000 |
| PC service license | Rp 450.000 |
| Laptop battery | Rp 90.000 |
| RAM 512 MB | Rp 120.000 |
| Thermal paste | Rp 35.000 |
| Duster refill | Rp 25.000 |
| Air Duster (tool, upgrade from Sikat) | Rp 200.000 |
| Electric screwdriver | Rp 250.000 |
| Laura job | Rp 350.000 + Rp 50.000 tip |
| Pak Wira job | Rp 600.000 + Rp 80.000 tip |
| Hint | −Rp 20.000 |

Consumables: the air duster has 100 units of charge; it must be bought at the
computer store (Alat & Lisensi tab) and arrives in the next morning's parcel —
until then **Duster** is locked and you can clean with **Sikat**. A battery is
consumed when installing a spare into a `battery_dead` laptop; thermal paste is
optional and adds a Rp 20.000 tip when used on a PC.

## Automated verification

EditMode tests:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.0.67f1\Editor\Unity.exe" `
  -batchmode -nographics -projectPath "<repo>\Restory" `
  -executeMethod Restory.EditorTools.TestRunnerShim.Run `
  -quit -logFile "<repo>\Restory\Logs\testshim.log"
```

Expected result in `Logs/testshim.log`: `TEST_SHIM 60/60`.

End-to-end smoke test (captures `Screenshots/*.png` and `Logs/autotest.log`):

```powershell
cd "<repo>"
Restory\Build\Re-Fuse.exe -autotest -screen-width 1600 -screen-height 900 -screen-fullscreen 0
```

Expected last line: `AUTOTEST_OK`. Checkpoints cover title, shop, Laura dialogue,
laptop repair (including loose cover beside the device, screws parked in the
tray, full layer-ordered teardown, side-flip selection, and motherboard last),
payment, a queued second job, browser/license/air-duster purchase, day summary,
parcel delivery, Pak Wira PC repair (including cover picking beside the device,
internals blocked while the panel is closed, layer-ordered teardown with CPU and
motherboard last, and seated panel screws), the RAM service job, endless job,
save/load round-trip, and automatic next day.

## Project layout

```
Restory/
  Assets/
    Editor/BuildGame.cs          # scene + player settings + Windows build
    Resources/Models/*.fbx       # 14 exported Blender models (+ material colors)
    Resources/UI/*.png           # Laura portraits, full body, backgrounds
    Resources/Audio/Music|SFX    # original music and sound effects
    Resources/Shaders/           # double-sided unlit shader
    Scripts/Core/                # state, clock, save, director, audio
    Scripts/Data/Content.cs      # shop items, dialogue, scripted customers
    Scripts/UI/                  # title, HUD, dialogue, browser, bench UI
    Scripts/World/               # room, camera, interactables, bench device
    Scripts/Test/AutoTest.cs     # scripted end-to-end run
    Tests/Editor/                # EditMode logic tests
  ProjectSettings/
docs/superpowers/               # design spec and implementation plan
tools/                          # Blender export, portrait crop, asset copy scripts
Blender/                        # original .blend files (not modified)
```

## Known grayboxes / scope notes

- **Pak Wira's portrait** is a generated gray silhouette (no matching expression
  sheet was provided).
- **Flip-phone license**, marketplace refurbishing, soldering and painting are
  visible as locked/“Segera hadir” items or omitted, matching the vertical-slice
  scope.
- Shop world: digital clock and cash-register display show the real in-game time
  and money; the static double shutter from the Blender template is hidden.
- Audio is master-capped: SFX ≤ 0,45, music ≤ 0,32, with a short per-clip
  cooldown to prevent crackling from stacked sounds.
- The game clock runs 24 hours and rolls past midnight into the next day; there
  is no forced summary screen. Customers arrive on an hourly curve (none 00–06).
- Missing assets are grayboxed; all game text is Indonesian.

## Credits

Art, Blender models, music and SFX are the original assets supplied with this
project. The game was assembled into a Unity project for this build; the original
`.blend` files are kept untouched under `Blender/`.
