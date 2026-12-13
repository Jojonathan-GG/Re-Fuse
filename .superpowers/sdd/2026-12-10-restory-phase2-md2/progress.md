# SDD ledger — plan: docs/superpowers/plans/2026-12-10-restory-phase2-md2.md

Spec: docs/superpowers/specs/2026-12-10-restory-phase2-md2-design.md
Execution: native (user approved 2026-12-10)
Base: 4eaef53

Pre-flight:
- Task 2 consumes Task 1 `Hour`/clock rate — consistent (`MinutesPerRealSecond = 1f`).
- Task 3 consumes Task 1 `NewDay` and Task 2 `RateAtHour` — consistent.
- Task 5 consumes Task 4 `DayNightBackdrop.Apply` — consistent.
- Task 6/7 consume Task 3 day flow — consistent.
- Task 8 consumes all — consistent.

Ruling: work on main branch — user explicitly asked to push to main and approved native execution.
Ruling: EditMode tests run via Unity `TestRunnerShim.Run` (Unity -executeMethod); `Unity -runTests` produced no results and the .NET runner cannot invoke PlayerPrefs tests.
Task 1: complete (commits 4eaef53..d2227e4, tests: Unity TestRunnerShim → 27/27 PASS).
Task 2: complete (commits d2227e4..e9b6919, tests: Unity TestRunnerShim → 28/28 PASS).
Task 3: complete (commits e9b6919..da4fbce, tests: Unity TestRunnerShim → 29/29 PASS).
Task 4: complete (commits da4fbce..a2797f8, tests: Unity TestRunnerShim → 30/30 PASS).
Task 5: complete (commits a2797f8..211f194, tests: Unity TestRunnerShim → 31/31 PASS).
Ruling: phase-2 plan paused by user's new bug report (screws, hidden tool assets, rotatable/ragdoll devices, baked clock/register, double shutter, audio); remaining Tasks 6–8 will be replanned after those fixes. Completion contract for Tasks 6–8 not met; do not mark complete.
Ruling: legacy `EndDay`/`NextDay`/`Phase.DayEnd` hooks remain in code but are no longer part of normal flow — keeps old tests/plugins compiling — costs no gameplay.
Ruling: arrival rate uses constant per-hour bands (step), not linear interpolation between keyframes — matches the spec's band table and the test's exact values; costs a hard rate change at 06/09/12/14/18/21 but pacing is unaffected.
Ruling: keep legacy `NightReached`/`DayEnded` events firing at 18:00/20:00 for the old ClockSaveTests; GameDirector will stop using DayEnded as a day stop — costs no gameplay, keeps compatibility.
