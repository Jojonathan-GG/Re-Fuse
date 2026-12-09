# Restory Overhaul — Plan (approved approach 1)

Goal: keep the cozy shop/bench game, fix the reported quality issues, and use the
new Blender v2 assets.

## 1. Asset import
- [ ] Copy v2 GLB export into `Restory/Assets/Resources/ModelsV2`.
- [ ] Verify scale/orientation in Unity; add import setup.
- [ ] Use: Screw_Tray, Screwdriver, Electric_Screwdriver, Air_Duster, Thick_Brush,
      Tool_Box, Plant, Soda_Can, Notebook, Tip_Jar, Scrap_Box.

## 2. Bench feel
- [ ] Screw removal: spin + rise + fly to tray, stack in tray; reinstall animates back.
- [ ] Screw tray visual + progress.
- [ ] Selected 3D tool follows the pointer over the bench; animates while working.
- [ ] Fix laptop flicker (cover z-fighting offset + shadow bias/stability).
- [ ] Dust puff / success sparkle particles.

## 3. Job queue and day flow
- [ ] Allow multiple jobs per day (from Day 1 after Laura; Day 2 after Pak Wira).
- [ ] Queue up to 3 jobs; small chance a customer arrives while repairing.
- [ ] Detect repair completion/payment and offer the next queued job immediately.
- [ ] Clock advances during bench work; day ends automatically at 20:00.
- [ ] Summary auto-advances to the next day (skip) with countdown/cancel.
- [ ] HUD queue badge + toasts; save/load the queue.

## 4. Room depth and look
- [ ] Move BG far behind the window, enlarge, add window recess/frame/sill.
- [ ] Blurred distant BG + parallax layer + foreground props for depth.
- [ ] Warm grade, vignette, light shafts, dust motes.
- [ ] Tune shop lighting so the street no longer looks pasted on.

## 5. Verification
- [ ] Update EditMode tests for queue/day logic.
- [ ] Update AutoTest for multi-job day and auto-next-day.
- [ ] Rebuild, run autotest, inspect screenshots 01–13.
- [ ] Update README, commit.
