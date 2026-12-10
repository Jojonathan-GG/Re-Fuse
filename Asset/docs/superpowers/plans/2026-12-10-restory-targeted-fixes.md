# Restory Targeted Fixes Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Perbaiki alat/workshop/pembayaran, antrian terus-menerus, baut manual, drag komponen, mat biru, dan kamera toko yang tidak kaku tanpa menulis ulang seluruh game.

**Architecture:** Perubahan dibatasi pada `Scripts/UI/BenchUI.cs`, `Scripts/World/{BenchToolView,RoomView,RepairDevice,CameraRig}.cs`, `Scripts/Core/{GameDirector,GameState,SaveSystem}.cs`, plus kelas kecil baru untuk drag/hover. Logika lama `RepairModel` tetap menjadi sumber kebenaran; interaksi baru hanya memanggil metode model yang sudah ada.

**Tech Stack:** Unity 6000.0.67f1, C#, Built-in RP, UGUI lama, Input Manager lama, FBX v2 hanya di bench.

**Spec:** `docs/superpowers/specs/2026-12-10-restory-drag-fixes-design.md`

## Global Constraints
- Unity 6000.0.67f1 LTS, Windows x64 build, Built-in Render Pipeline.
- Jangan memodifikasi `.blend` asli; aset v2 FBX sudah terimport di `Assets/Resources/ModelsV2`.
- Aset workshop memakai `Models/WorkPlace` (aset lama); v2 hanya untuk baki/ alat bench.
- UI dan teks tetap Bahasa Indonesia; Rupiah.
- Build harus `BUILD_OK`; `Restory.exe -autotest` harus berakhir `AUTOTEST_OK`.
- Save key tetap `restory_save_v1`.

## Review Focus
- Baut terpasang otomatis lagi → Task 5 test `manual_install_requires_one_drag_per_screw`.
- `LeaveBench(false)` memotong bench saat autotest → Task 3 test `payment_pending_after_power_success`.
- Alat miring/terbalik → Task 1 test `tool_pose_is_upright_and_duster_flipped`.
- Mat putih, bukan biru → Task 7 test `mat_palette_is_blue`.
- Antrean hilang setelah save/load → Task 4 test `queue_survives_save_roundtrip`.

---

### Task 1: Perbaiki pose alat 3D

**Files:**
- Modify: `Restory/Assets/Scripts/World/BenchToolView.cs`
- Test: `Restory/Assets/Tests/Editor/ToolPoseTests.cs`

**Interfaces:**
- Produces: `public static class ToolPose { public static Vector3 RotationFor(string tool); }` dengan tilt < 20°, duster yaw = screwdriver yaw + 180°.

- [ ] **Step 1: Tulis test gagal** `tool_pose_is_upright_and_duster_flipped`: asserted `Mathf.Abs(RotationFor("screwdriver").x) < 20f`, `Mathf.Abs(RotationFor("duster").x) < 20f`, dan selisih yaw duster vs screwdriver ≈ 180°.
- [ ] **Step 2: Jalankan** `dotnet build C:\Users\jonat\AppData\Local\Temp\opencode\restorycheck\check.csproj` lalu test runner; expected FAIL (class belum ada).
- [ ] **Step 3: Implementasi** buat `ToolPose`, pakai di `BenchToolView.Update` menggantikan `Quaternion.Euler(tilt, yaw + spin, 0f)`; spin hanya saat `Input.GetMouseButton(0)`.
- [ ] **Step 4: Jalankan ulang test; expected PASS.**
- [ ] **Step 5: Commit** `fix(bench): upright tool poses and flipped duster`.

### Task 2: Kembalikan workshop ke aset lama

**Files:**
- Modify: `Restory/Assets/Scripts/World/RoomView.cs`

**Interfaces:**
- Consumes: `BuildWindowFrame`, `AddHaze`, `AddDustMotes` (tetap dipanggil).
- Produces: tidak ada `Prop_*` / `WindowPlant` v2 di scene toko.

- [ ] **Step 1: Hapus pemanggilan** `AddShopProps()` dan `AddWindowPlant(...)` dari `BuildWindow`, hapus method `AddShopProps`/`AddProp`/`AddWindowPlant` bila tidak dipakai.
- [ ] **Step 2: Verifikasi** build + screenshot `02_shop.png` tidak menampilkan tanaman/soda/toolbox v2; bingkai jendela tetap ada.
- [ ] **Step 3: Commit** `fix(shop): restore original workshop assets`.

### Task 3: Perbaiki early-exit pembayaran

**Files:**
- Modify: `Restory/Assets/Scripts/Core/GameDirector.cs`
- Test: `Restory/Assets/Scripts/Test/AutoTest.cs` (checkpoint sudah ada)

**Interfaces:**
- Produces: `BenchPowerSuccess()` selalu menghasilkan `State.UnpaidJob != null` sebelum `LeaveBench(true)`.

- [ ] **Step 1: Jalankan autotest saat ini** dari `Restory/Build`; expected FAIL di `PAYMENT_PENDING`.
- [ ] **Step 2: Instrumentasi sementara** `LeaveBench`: `Debug.Log("[LeaveBench] completed=" + completed + " stack=" + UnityEngine.StackTraceUtility.ExtractStackTrace());`; rebuild + jalankan autotest; baca `Player.log` untuk melihat caller.
- [ ] **Step 3: Perbaiki sesuai caller yang ditemukan** (jika Escape palsu: abaikan Escape selama 0,5 s setelah transisi masuk bench / saat `AutoTest` aktif; jika caller lain: perbaiki di sumbernya). Hapus instrumentation.
- [ ] **Step 4: Jalankan autotest; expected** `CHECKPOINT PAYMENT_PENDING OK` dan `PAYMENT_AMOUNT 1600000`.
- [ ] **Step 5: Commit** `fix(flow): keep bench job until payment`.

### Task 4: Antrian terus-menerus sampai tutup

**Files:**
- Modify: `Restory/Assets/Scripts/Core/GameDirector.cs`, `Restory/Assets/Scripts/Core/GameState.cs`, `Restory/Assets/Scripts/Core/SaveSystem.cs`
- Test: `Restory/Assets/Tests/Editor/QueueTests.cs`

**Interfaces:**
- Consumes: `GameState.EnqueueJob`, `TakeQueuedJob`, `MaxQueue = 3`.
- Produces: `StartEndlessTimer()` memakai 12–22 dtk; `nextJobTimer` 6–10 dtk; queue tersimpan di `JobDto.queued`.

- [ ] **Step 1: Tulis test gagal** `queue_survives_save_roundtrip`: enqueue 2 job, `SaveSystem.Save`, `Load`, asserted `QueuedJobs.Count == 2` dan device sama.
- [ ] **Step 2: Jalankan test; expected FAIL** bila field belum dibaca/ditulis.
- [ ] **Step 3: Implementasi**Interval + pastikan `TickQueueArrivals` tidak dihentikan `nightReached`; perbaiki `SaveSystem.FromDto` bila perlu.
- [ ] **Step 4: Jalankan test; expected PASS.**
- [ ] **Step 5: Commit** `feat(queue): continuous arrivals and saved queue`.

### Task 5: Baut manual tanpa marker UI

**Files:**
- Create: `Restory/Assets/Scripts/World/ScrewInteraction.cs`
- Modify: `Restory/Assets/Scripts/UI/BenchUI.cs`, `Restory/Assets/Scripts/World/RepairDevice.cs`
- Test: `Restory/Assets/Tests/Editor/ScrewManualTests.cs`

**Interfaces:**
- Produces: `public static class ScrewPlacements { public static Vector3 TraySlot(int index, Vector3 trayPoint); }`; `ScrewInteraction` dengan `Highlight(int index, bool on)` dan `TryInstallFromTray(Vector3 worldPoint, out int index)`.

- [ ] **Step 1: Tulis test gagal** `manual_install_requires_one_drag_per_screw`: `ScrewPlacements.TraySlot(0, origin) != TraySlot(1, origin)` dan resolver hanya menerima posisi dekat slot; asserted satu drag mengembalikan satu index.
- [ ] **Step 2: Jalankan test; expected FAIL.**
- [ ] **Step 3: Implementasi** `ScrewInteraction`: raycast screw colliders, property block emisif saat hover dengan tangan/obeng; tahan kiri = putar+angkat+terbang ke tray (pakai `PlayScrewRemoval`); drag dari tray ke lubang = `m.InstallScrew()` satu per satu + `PlayScrewInstall(1)`.
- [ ] **Step 4: Hapus** semua marker baut dan marker “Pasang baut” dari `BenchUI.BuildSpecs`; ganti progress bar besar dengan bar kecil di bawah kursor.
- [ ] **Step 5: Jalankan test; expected PASS.**
- [ ] **Step 6: Commit** `feat(bench): manual screws with hover highlight, no screw UI`.

### Task 6: Drag komponen ke soket

**Files:**
- Create: `Restory/Assets/Scripts/World/PartDragController.cs`, `Restory/Assets/Scripts/World/DragSocket.cs`
- Modify: `Restory/Assets/Scripts/UI/BenchUI.cs`, `Restory/Assets/Scripts/World/RepairDevice.cs`
- Test: `Restory/Assets/Tests/Editor/PartDragTests.cs`

**Interfaces:**
- Consumes: `RepairModel.InstallBattery/ReseatRam/CloseCover`.
- Produces: `DragSocket { public string partId; public Transform Target; }`; `PartDragController.Drag(partId, Vector3 from, Vector3 to)` mengembalikan bool sukses.

- [ ] **Step 1: Tulis test gagal** `drop_on_matching_socket_installs_part`: `Drag("battery", a, socket.position)` true; `Drag("battery", a, unrelated)` false.
- [ ] **Step 2: Jalankan test; expected FAIL.**
- [ ] **Step 3: Implementasi** controller dengan raycast ke plane mat, clamp ke batas mat, highlight socket saat hover, panggil model method saat release di socket.
- [ ] **Step 4: Jalankan test; expected PASS.**
- [ ] **Step 5: Commit** `feat(bench): drag parts onto sockets`.

### Task 7: Mat biru grid

**Files:**
- Modify: `Restory/Assets/Scripts/World/RoomView.cs`
- Create: `Restory/Assets/Scripts/World/MatPalette.cs`
- Test: `Restory/Assets/Tests/Editor/MatPaletteTests.cs`

**Interfaces:**
- Produces: `public static class MatPalette { public static readonly Color Blue; public static Texture2D GridTexture(); }`

- [ ] **Step 1: Tulis test gagal** `mat_palette_is_blue`: `Blue.b > Blue.r * 2f`, `Blue.b > Blue.g`, tekstur 64×64 tidak null.
- [ ] **Step 2: Jalankan test; expected FAIL.**
- [ ] **Step 3: Implementasi** di `RoomView` setelah `MaterialFixer.Apply(room, "WorkPlace")`: temukan `Mat`, ganti material dengan `MaterialUtil.Textured(MatPalette.GridTexture(), MatPalette.Blue)`.
- [ ] **Step 4: Jalankan test; expected PASS**; verifikasi screenshot bench mat biru.
- [ ] **Step 5: Commit** `fix(bench): blue grid cutting mat`.

### Task 8: Kamera toko responsif

**Files:**
- Modify: `Restory/Assets/Scripts/World/CameraRig.cs`
- Create: `Restory/Assets/Scripts/World/CameraPan.cs`
- Test: `Restory/Assets/Tests/Editor/CameraPanTests.cs`

**Interfaces:**
- Produces: `public static class CameraPan { public const float MaxYawDeg = 6f; public static Vector3 OffsetFor(float nx, float ny); }`

- [ ] **Step 1: Tulis test gagal** `camera_pan_is_bounded`: untuk nx=ny=1, `OffsetFor.magnitude < 0.2f`; nx=-1 Memberi x negatif.
- [ ] **Step 2: Jalankan test; expected FAIL.**
- [ ] **Step 3: Implementasi** `CameraRig.Update` mode Shop: SmoothDamp offset posisi (m.x*0.08, m.y*0.03) dan yaw ±6°, pitch ±1.2°, ditambah idle sway Perlin 0.004 m; matikan saat dialog/bench.
- [ ] **Step 4: Jalankan test; expected PASS**; verifikasi transisi Shop↔Bench 10× kembali ke posisi awal.
- [ ] **Step 5: Commit** `feat(camera): smooth mouse pan and idle sway`.

### Task 9: Verifikasi penuh dan push

**Files:**
- Modify: `Restory/Assets/Scripts/Test/AutoTest.cs`, `README.md`
- Test: `Restory/Build/Logs/autotest.log`

**Interfaces:**
- Consumes: semua task di atas.

- [ ] **Step 1: Update AutoTest** tambah drag screw/komponen manual; hapus `laptopDev.ApplyAll()` untuk install baut; gunakan hook drag baru.
- [ ] **Step 2: Jalankan** `Unity.exe -executeMethod Restory.EditorTools.BuildGame.BuildWindows`; expected `BUILD_OK`.
- [ ] **Step 3: Jalankan** `Restory.exe -autotest` dari folder Build; expected `AUTOTEST_OK`.
- [ ] **Step 4: Periksa screenshot** `02_shop`, `04_bench`, `05_inside`, `06_success`, `14_queue`, `15_next_day`.
- [ ] **Step 5: Update README** kontrol drag/hover dan antrian; commit + `git push origin main`.
