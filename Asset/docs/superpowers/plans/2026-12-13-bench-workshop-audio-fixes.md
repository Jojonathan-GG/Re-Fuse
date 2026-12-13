# Restory Bench/Workshop/Audio Fixes Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Perbaiki baut, sembunyikan alat 3D, timpa jam/kasir palsu, hapus tirai ganda, turunkan audio, dan beri drag/rotate/free-drop pada perangkat & komponen.

**Architecture:** `RepairDevice` menyimpan titik lokal dan kepala baut mengikuti screw; `DevicePlacer`/`PartDragController` menangani drag-putar dan override posisi di `RepairJob`; `RoomView` menimpa node FBX; `AudioManager` membatasi volume.

**Tech Stack:** Unity 6000.0.67f1, C#, Built-in RP, UGUI lama.

**Spec:** `docs/superpowers/specs/2026-12-13-bench-workshop-audio-fixes-design.md`

## Global Constraints
- Unity 6000.0.67f1, Windows, Built-in RP, teks Indonesia, Rupiah.
- Save key `restory_save_v1`; `BUILD_OK`, tes hijau, `AUTOTEST_OK`.
- Jangan modifikasi `.blend`; posisi hanya untuk sesi (Exit/Enter bench).

## Review Focus
- Baut harus mudah dilihat/diklik → Task 1 test `screw_head_geometry_is_clickable`.
- Tool 3D tidak boleh tampil → Task 2 test `bench_tool_view_starts_hidden`.
- Jam/kasir harus nilai game, bukan 08:52/¥13.250 → Task 3 test `room_overlays_fake_text_nodes`.
- Audio tidak boleh melebihi batas → Task 4 test `audio_volumes_are_capped`.
- Device/komponen bebas digeser, posisi bertahan → Task 5 test `placement_roundtrip`.

---

### Task 1: Kepala baut dan klik lebih mudah

**Files:** `RepairDevice.cs`, `ScrewInteraction.cs`, `Assets/Tests/Editor/ScrewHeadTests.cs`
**Interfaces:** Produces `ScrewHeadRadius = 0.03f`, hold time 0.6/0.3 dtk.

- [ ] Step 1: test gagal `screw_head_geometry_is_clickable` — konstanta radius 0,03 dan hold 0,6/0,3.
- [ ] Step 2: jalankan `Unity -executeMethod Restory.EditorTools.TestRunnerShim.Run`; expected FAIL.
- [ ] Step 3: tambah child head (silinder/disc) + collider radius 0,03 pada tiap screw; perbesar hit sphere; ubah hold time; jangan snap baut ke tray saat lepas.
- [ ] Step 4: jalankan shim; expected PASS.
- [ ] Step 5: commit `fix(bench): visible screw heads and easier unscrew`.

### Task 2: Sembunyikan model alat 3D

**Files:** `BenchToolView.cs`, test `ToolHiddenTests.cs`
**Interfaces:** `BenchToolView` tidak mengaktifkan model; tombol tetap di `BenchUI`.

- [ ] Step 1: test source-level `bench_tool_view_starts_hidden`: `BenchToolView.cs` mengandung `gameObject.SetActive(false)` untuk holder.
- [ ] Step 2: shim; expected FAIL.
- [ ] Step 3: nonaktifkan pembuatan/penampilan model tool; biarkan logika tombol Utuh.
- [ ] Step 4: shim; expected PASS.
- [ ] Step 5: commit `fix(bench): hide 3D tool models`.

### Task 3: Jam & kasir asli, tirai ganda

**Files:** `RoomView.cs`, `GameDirector.cs`, test `WorkplaceOverlayTests.cs`
**Interfaces:** `RoomView.State`, `RoomView.Clock`, `UpdateWorkplaceNumbers()`.

- [ ] Step 1: test source-level `room_overlays_fake_text_nodes`: ada `Digital_Clock`, `Price`, `Shutter_Blind`, `TimeText`, `Rp`.
- [ ] Step 2: shim; expected FAIL.
- [ ] Step 3: matikan renderer `Time`/`Price`/`Shutter_Blind`, tambah TextMesh jam & uang, update di `TickBackdrop`, inject State/Clock dari director.
- [ ] Step 4: shim; expected PASS.
- [ ] Step 5: commit `fix(shop): real clock and money, remove double shutter`.

### Task 4: Audio tidak pecah

**Files:** `AudioManager.cs`, `OverlayUI.cs`, test `AudioCapTests.cs`
**Interfaces:** `MaxSfxVolume = 0.45f`, `MaxMusicVolume = 0.32f`, cooldown 0.06.

- [ ] Step 1: test gagal `audio_volumes_are_capped`: konstanta dan `Sfx` multiplier 0.6.
- [ ] Step 2: shim; expected FAIL.
- [ ] Step 3: turunkan volume, coeff, cooldown per path, clamp setter slider.
- [ ] Step 4: shim; expected PASS.
- [ ] Step 5: commit `fix(audio): master volume cap and sfx cooldown`.

### Task 5: Drag/rotate/free-drop perangkat & komponen

**Files:** `RepairJob.cs`, `RepairDevice.cs`, `DevicePlacer.cs` (baru), `PartDragController.cs`, `ScrewInteraction.cs`, `BenchView.cs`, test `PlacementTests.cs`
**Interfaces:** `RepairJob.DevicePos/DeviceRot/HasPlacement` + `PartPlacement`; `DevicePlacer.PlaceAt/Reset`; `PartDragController.DragRotate`.

- [ ] Step 1: test gagal `placement_roundtrip`: `JobPlacement.Store/Apply` posisi & rotasi.
- [ ] Step 2: shim; expected FAIL.
- [ ] Step 3: simpan titik RepairDevice lokal; DevicePlacer drag/rotate clamp mat; override posisi komponen; tween jatuh-goyang; pulihkan saat Enter.
- [ ] Step 4: shim; expected PASS.
- [ ] Step 5: commit `feat(bench): free device/component placement and rotation`.

### Task 6: Verifikasi

- [ ] Step 1: update AutoTest untuk baut/komponen bebas & overlay; expected `AUTOTEST_OK`.
- [ ] Step 2: `BUILD_OK`.
- [ ] Step 3: periksa screenshot jam, kasir, tirai, baut.
- [ ] Step 4: update README, commit, push `main`.
