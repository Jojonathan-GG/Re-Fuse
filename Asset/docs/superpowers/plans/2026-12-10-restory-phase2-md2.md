# Restory Phase 2 (MD2) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Jadikan Restory loop reparasi tanpa akhir dengan jam 24 jam, BG kota siang/sore/malam, pose kamera sinematik, pilihan harga, dan kedatangan pelanggan berkurva.

**Architecture:** `GameClock` menjadi sumber waktu 0..1439 menit dan memicu `NewDay`; `GameDirector` memakai kurva `ArrivalSchedule` alih-alih timer tetap dan menghapus ringkasan penghenti. `RoomView` mengganti material jendela ke shader Built-in `Restory/CityBackdrop` yang digerakkan `DayNightBackdrop`; `CameraRig` mendapat pose Bergerak; `DialogueUI` tetap typewriter dengan pilihan yang mengubah reward.

**Tech Stack:** Unity 6000.0.67f1, C#, Built-in RP (CG shader), UGUI lama, Input Manager lama.

**Spec:** `docs/superpowers/specs/2026-12-10-restory-phase2-md2-design.md`

## Global Constraints
- Unity 6000.0.67f1 LTS, Windows x64, **Built-in Render Pipeline**.
- Semua teks UI Bahasa Indonesia, Rupiah.
- Save key `restory_save_v1`; save lama harus tetap terbaca.
- Aset tersedia: `Resources/UI/bg_morning.png`, `bg_afternoon.png`, Laura sprites.
- Jangan modifikasi `.blend` asli; jangan pindah ke URP.
- `BUILD_OK`, EditMode hijau, `AUTOTEST_OK` wajib.

## Review Focus
- Jam lewat 23:59 tidak mereset ke 10:00 dan tidak berhenti → Task 1 `clock_wraps_midnight_and_fires_new_day_once`.
- Malam 00–06 tetap sepi tetapi pekerjaan aktif boleh selesai → Task 3 `day_flow_rules_block_night_arrivals`.
- Harga pilihan Laura tidak boleh mengubah reward default Rp 400.000 secara diam-diam → Task 7 `pricing_rules_map_choices_to_rewards`.
- BG jam 12/18/00 harus berbeda dan halus → Task 4 `day_night_curve_is_monotonic_between_key_hours`.
- Save lama dengan minute 600..1200 tidak rusak saat dibuka clock 24 jam → Task 1 `save_migrates_old_minute_range`.

---

### Task 1: Clock 24 jam dan migrasi save

**Files:**
- Modify: `Restory/Assets/Scripts/Core/GameClock.cs`
- Modify: `Restory/Assets/Scripts/Core/SaveSystem.cs`
- Test: `Restory/Assets/Tests/Editor/Clock24Tests.cs`

**Interfaces:**
- Produces: `public float Hour { get; }`, `public event Action NewDay`, `Minute` 0..1439, `MinutesPerRealSecond = 1f`.

- [ ] **Step 1: Tulis test gagal** `clock_wraps_midnight_and_fires_new_day_once`: `SetMinute(1439)`, `Running=true`, `Tick(1f)` → `Minute == 0`, event `NewDay` dipanggil 1×, `Hour == 0f`. Tambah `hour_reflects_minute` (`SetMinute(720)` → `Hour == 12f`).
- [ ] **Step 2: Jalankan** `Unity -executeMethod Restory.EditorTools.TestRunnerShim.Run`; expected FAIL (member belum ada).
- [ ] **Step 3: Implementasi** `GameClock`: `Minute` clamp 0..1439, `Hour = Minute/60f`, `NewDay` fired sekali saat wrap; `SaveSystem` clamp minute 0..1439.
- [ ] **Step 4: Tulis test `save_migrates_old_minute_range`**: `Save(state, 1200)` → `Load` mengembalikan 1200 bukan 600. Jalankan; expected PASS.
- [ ] **Step 5: Commit** `feat(clock): 24-hour day and save migration`.

### Task 2: Kurva kedatangan pelanggan

**Files:**
- Create: `Restory/Assets/Scripts/Core/ArrivalSchedule.cs`
- Test: `Restory/Assets/Tests/Editor/ArrivalScheduleTests.cs`

**Interfaces:**
- Produces: `public static float RateAtHour(float hour)` (λ per jam game), `public static bool ShouldSpawn(float rate, float dt, Random rng)`.

- [ ] **Step 1: Tulis test gagal** `arrival_rate_bands`: jam 3 → 0, jam 10 → 0.8, jam 13 → 0.5, jam 16 → 0.9, jam 19 → 0.4, jam 23 → 0.15. `ShouldSpawn(0f, 1f, rng)` selalu false.
- [ ] **Step 2: Jalankan shim; expected FAIL.**
- [ ] **Step 3: Implementasi** kurva piecewise linear antar titik di spec dengan `Mathf.Lerp`; `ShouldSpawn` memakai `rng.NextDouble() < rate * dt / 60f`.
- [ ] **Step 4: Jalankan shim; expected PASS.**
- [ ] **Step 5: Commit** `feat(jobs): arrival rate schedule`.

### Task 3: Alur hari tanpa akhir

**Files:**
- Modify: `Restory/Assets/Scripts/Core/GameDirector.cs`
- Create: `Restory/Assets/Scripts/Core/DayFlowRules.cs`
- Test: `Restory/Assets/Tests/Editor/DayFlowRulesTests.cs`

**Interfaces:**
- Consumes: `GameClock.NewDay`, `ArrivalSchedule.RateAtHour`.
- Produces: `ShouldAutoOpen(hour)`, `ShouldAutoClose(hour)`, `CanArrive(hour)`.

- [ ] **Step 1: Tulis test gagal** `day_flow_rules_block_night_arrivals`: `CanArrive(3f)==false`, `CanArrive(10f)==true`, `ShouldAutoOpen(6f)==true`, `ShouldAutoClose(21f)==true`.
- [ ] **Step 2: Jalankan shim; expected FAIL.**
- [ ] **Step 3: Implementasi** helper; di `GameDirector`: langganan `NewDay` → `OnNewDay()` naikkan hari, simpan, toast ringkasan, reset timer; hapus `EndDayInternal`/`AutoAdvanceRoutine` dari alur normal; shutter auto buka/tutup; ganti `endlessTimer`/`nextJobTimer` dengan `ArrivalSchedule`, safety net 45 dtk hanya saat `CanArrive`.
- [ ] **Step 4: Jalankan shim; expected PASS.**
- [ ] **Step 5: Commit** `feat(flow): endless day and scheduled arrivals`.

### Task 4: Shader CityBackdrop + kurva siang/malam

**Files:**
- Create: `Restory/Assets/Resources/Shaders/CityBackdrop.shader`
- Create: `Restory/Assets/Scripts/World/DayNightBackdrop.cs`
- Create: `Restory/Assets/Scripts/World/DayNightCurve.cs`
- Test: `Restory/Assets/Tests/Editor/DayNightCurveTests.cs`

**Interfaces:**
- Produces: `DayNightCurve.DayToDusk(hour)`, `Night(hour)`, `Brightness(hour)`; `DayNightBackdrop.Apply(float hour24, Renderer backdrop, Light sun, AmbientMode mode)`.

- [ ] **Step 1: Tulis test gagal** `day_night_curve_is_monotonic_between_key_hours`: `DayToDusk(12)==0`, `DayToDusk(18)==1`, `Night(12)==0`, `Night(0)==1`, `Brightness(12) > Brightness(0)`; nilai 6..7 tidak meloncat > 0.3.
- [ ] **Step 2: Jalankan shim; expected FAIL.**
- [ ] **Step 3: Implementasi** shader Built-in CG dengan `_MorningTex`, `_AfternoonTex`, `_DayToDusk`, `_Night`, `_Brightness`, `_NightTint`; helper kurva `SmoothStep` antar keyframe spec; `DayNightBackdrop.Apply` menulis MaterialPropertyBlock dan mengubah warna/intensitas lampu serta ambient.
- [ ] **Step 4: Jalankan shim; expected PASS.**
- [ ] **Step 5: Commit** `feat(visual): city backdrop day/night shader`.

### Task 5: Lapisan jendela 2D

**Files:**
- Modify: `Restory/Assets/Scripts/World/RoomView.cs`
- Test: `Restory/Assets/Tests/Editor/WindowLayersTests.cs` (source-level: memastikan `CityBackdrop` dipakai dan siluet dibuat).

**Interfaces:**
- Consumes: `DayNightBackdrop.Apply`, `GameClock.Hour`.
- Produces: `RoomView.SetCustomerPortrait(Sprite sprite, bool visible)`, `RoomView.TickBackdrop(float hour24, float dt)`.

- [ ] **Step 1: Tulis test gagal** `window_uses_city_backdrop_and_pedestrians`: source `RoomView.cs` mengandung `CityBackdrop` dan `Pedestrian`.
- [ ] **Step 2: Jalankan shim; expected FAIL.**
- [ ] **Step 3: Implementasi** ganti material WindowBG ke shader baru, hapus Blur lama; tambah 2 lapis siluet `SpriteRenderer` yang recycle, jumlah mengikuti `Night(hour)`; `SetCustomerPortrait` menampilkan potret Laura/siluet di belakang bingkai; `TickBackdrop` memanggil `DayNightBackdrop.Apply`.
- [ ] **Step 4: Jalankan shim; expected PASS**; verifikasi screenshot jam buka.
- [ ] **Step 5: Commit** `feat(window): 2D city layers and pedestrians`.

### Task 6: Pose kamera sinematik

**Files:**
- Modify: `Restory/Assets/Scripts/World/CameraRig.cs`
- Create: `Restory/Assets/Scripts/World/CameraPose.cs`
- Modify: `Restory/Assets/Scripts/Core/GameDirector.cs`
- Test: `Restory/Assets/Tests/Editor/CameraPoseTests.cs`

**Interfaces:**
- Produces: `CameraPose.Intro/Shop/Dialogue/Bench/Computer` (`Pose {pos,rot,fov}`), `IEnumerator GoTo(Pose,float)`.

- [ ] **Step 1: Tulis test gagal** `camera_poses_have_distinct_fov`: FOV Intro=28, Shop=42, Dialogue=34, Bench=40, Computer=30; posisi Intro berbeda dari Shop.
- [ ] **Step 2: Jalankan shim; expected FAIL.**
- [ ] **Step 3: Implementasi** `CameraPose` + `GoTo` dengan `SmoothDamp`/`Slerp`, input world dikunci saat transisi; `GameDirector` memanggil pose Dialog saat mulai dialog dan Computer saat `OpenBrowser`, Intro di hari baru.
- [ ] **Step 4: Jalankan shim; expected PASS**; cek transisi 10× kembali ke pose awal.
- [ ] **Step 5: Commit** `feat(camera): cinematic poses`.

### Task 7: Pilihan harga dan typewriter

**Files:**
- Modify: `Restory/Assets/Scripts/UI/DialogueUI.cs`
- Create: `Restory/Assets/Scripts/Core/PricingRules.cs`
- Modify: `Restory/Assets/Scripts/Core/GameDirector.cs`
- Test: `Restory/Assets/Tests/Editor/PricingRulesTests.cs`

**Interfaces:**
- Produces: `PricingRules.RewardFor(string choice, int baseReward)` → gratis 50000, normal 400000, naik 500000; `ReputationDelta(choice)`.

- [ ] **Step 1: Tulis test gagal** `pricing_rules_map_choices_to_rewards`: asserted ketiga nilai dan reputasi +2/0/−1.
- [ ] **Step 2: Jalankan shim; expected FAIL.**
- [ ] **Step 3: Implementasi** helper; typewriter 40 karakter/detik; Laura `Dialogue.Show` diberi 3 pilihan yang memanggil `PricingRules` sebelum `AcceptScripted`; `RoomView.SetCustomerPortrait` dipanggil saat dialog.
- [ ] **Step 4: Jalankan shim; expected PASS.**
- [ ] **Step 5: Commit** `feat(dialogue): pricing choices and window portrait`.

### Task 8: Autotest, README, verifikasi akhir

**Files:**
- Modify: `Restory/Assets/Scripts/Test/AutoTest.cs`, `Restory/README.md`

**Interfaces:**
- Consumes: semua task di atas.

- [ ] **Step 1: Update AutoTest** hapus ekspektasi `11_summary`/auto-next-day; tambah checkpoint `DAY_WRAP` (clock lewat midnight), `BG_NIGHT` (grade malam), `PRICE_NORMAL`/`PRICE_UP`; jaga Laura & Pak Wira tetap lolos.
- [ ] **Step 2: Build** `Unity -executeMethod Restory.EditorTools.BuildGame.BuildWindows`; expected `BUILD_OK`.
- [ ] **Step 3: Autotest** `Restory.exe -autotest`; expected `AUTOTEST_OK`.
- [ ] **Step 4: Periksa screenshot** `02_shop`, `03_dialogue`, `06_success`, `12_day2`, `16_night`.
- [ ] **Step 5: Update README** (jam 24 jam, tanpa ringkasan, pilihan harga, kurva kedatangan), commit, push `main`.
