# SDD ledger — plan: docs/superpowers/plans/2026-12-13-bench-workshop-audio-fixes.md

Spec: docs/superpowers/specs/2026-12-13-bench-workshop-audio-fixes-design.md
Execution: native (user said "LANGSUNG KERJAKAN")
Base: 211f194

Pre-flight: Task 5 consumes screw/part targets from Tasks 1–2; consistent after refactoring points to local space.
Ruling: user said no more MD docs in future — this is the last design doc for this batch.
Task 1: complete (commits 211f194..6f96a75, tests: Unity TestRunnerShim → 32/32 PASS).
Task 2: complete (commits 6f96a75..35967d8, tests: Unity TestRunnerShim → 33/33 PASS).
Task 3: complete (commits 35967d8..976d337, tests: Unity TestRunnerShim → 34/34 PASS).
Task 4: complete (commits 976d337..18add6e, tests: Unity TestRunnerShim → 35/35 PASS).
Task 5: complete (commits 18add6e..8f62da6, tests: Unity TestRunnerShim → 36/36 PASS).
Task 6: complete (commits 8f62da6..d8fbddc plus review fixes, tests: Unity TestRunnerShim → 37/37 PASS; BUILD_OK; AUTOTEST_OK; screenshots 01/02/03/04/05 inspected).
Final review (subagent): one Critical + four Important findings.
Final: fixed DevicePlacer click-stealing — added device-body raycast, non-trigger filter, and execution order 100/200; no direct runtime mouse test, verified by source reasoning + AUTOTEST_OK.
Final: fixed free-drop snap — drop position captured before ApplyAll and restored; tests: PlacementTests roundtrip + suite 37/37.
Final: fixed money locale to id-ID ("Rp 1.200.000") to match Hud.Rp.
Final: added runtime AudioManager setter cap test (37/37).
Final: minor (deferred): head/hit objects are children of ScrewInteraction, not screw, but hidden when bench closes and rebuilt on Enter.
Final: minor (deferred): ShowToolModels const leaves unreachable code warning; benign.
Final: minor (deferred): plan interface names differ (Init/End vs PlaceAt/Reset); behavior matches.
Final: minor (deferred): fallback clock/money strings remain if injection missed; injection is wired in GameDirector.Build.
Ruling: 24h clock/endless-day/shader/window-layer tasks 6–8 of the previous plan remain paused; user prioritized this bug batch.
Ruling: placement state is session-only (RepairJob plain fields, not JobDto) because RepairModel is rebuilt from fault on ContinueGame — costs persistence across restarts, avoids inconsistent restored parts.
