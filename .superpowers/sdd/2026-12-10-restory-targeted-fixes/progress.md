# SDD ledger — plan: docs/superpowers/plans/2026-12-10-restory-targeted-fixes.md

Spec: docs/superpowers/specs/2026-12-10-restory-drag-fixes-design.md
Execution: native (user approved 2026-12-10)

Pre-flight: Task 5 consumes BenchUI specs from Task 1/2; Task 6 consumes RepairModel methods unchanged; Task 9 consumes all. No interface conflicts found.
Ruling: work on main branch — user explicitly asked to push to main and approved inline execution.
Ruling: EditMode tests run via `Restory.EditorTools.TestRunnerShim.Run` (Unity -executeMethod) instead of `dotnet run`; `Unity -runTests` produced no results and the .NET runner cannot invoke PlayerPrefs tests — costs one small Editor helper, gains a real 15/15 suite.
Task 1: complete (commits c2875b8..9908091, tests: Unity TestRunnerShim → 15/15 PASS).
Task 2: complete (commits 9908091..d900a03, tests: Unity TestRunnerShim → 16/16 PASS).
Task 3: complete (commits d900a03..45cac04, tests: Unity TestRunnerShim → 17/17 PASS; autotest PAYMENT_PENDING OK, AUTOTEST_OK observed).
Task 4: complete (commits 45cac04..3c49394, tests: Unity TestRunnerShim → 19/19 PASS).
Task 5: complete (commits 3c49394..1c2bf37, tests: Unity TestRunnerShim → 20/20 PASS).
Task 6: complete (commits 1c2bf37..63fd0b3, tests: Unity TestRunnerShim → 21/21 PASS).
Task 7: complete (commits 63fd0b3..e8292a9, tests: Unity TestRunnerShim → 22/22 PASS).
Task 8: complete (commits e8292a9..1baa943, tests: Unity TestRunnerShim → 23/23 PASS).
Task 9: complete (commits 1baa943..ebbbf70, tests: Unity TestRunnerShim → 23/23 PASS; BUILD_OK; autotest AUTOTEST_OK; screenshots inspected).
Pre-flight: no shared-interface conflicts beyond those ruled above.

Final review (subagent, general): one Critical + three Important findings.
Final: fixed critical out-of-order screw install/removal — ordered CanRemove/CanInstall guards in ScrewPlacements + ScrewInteraction; tests: ScrewManualTests RED→GREEN, suite 24/24.
Final: fixed autotest coverage — AutoTest now drives screw/part debug drag hooks; AUTOTEST_OK with per-screw checkpoints.
Final: fixed stale hints — BenchUI.NextHint/taskLine now describe hover-hold and drag-to-socket.
Final: fixed dual controller input — BenchInputGuard claim/release arbitrates screw vs part drag; test RED→GREEN.
Final: minor (deferred): dead helpers (RamSpec, CameraRig.SetPan, DragSocket) and plan-interface naming differences left as-is; no behavior impact.
Final: minor (deferred): sharedMaterial.EnableKeyword("_EMISSION") mutates imported materials; harmless with default black emission, revisit if materials become shared.
Final: minor (deferred): checklist X still calls LeaveBench(false) directly; payment is set synchronously so no data loss.
Final review clean after fixes; workspace retained as record.
Ruling: payment early-exit was not reproducible after the readable-texture rebuild; added a 0.4 s bench input lock + completion guard so a stray Escape cannot abandon a finished job — costs 0.4 s of ignored Escape on bench entry.
