using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Restory
{
    /// <summary>
    /// Scripted end-to-end run used by the build verification:
    /// Re-Fuse.exe -autotest
    /// Captures screenshots and writes Logs/autotest.log.
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        public GameDirector director;

        private bool failed;
        private string logPath;
        private string shotDir;

        public void Begin()
        {
            // ScreenCapture resolves relative paths against Application.dataPath in players,
            // so keep screenshots next to the executable by using an absolute path.
            shotDir = Path.Combine(Directory.GetCurrentDirectory(), "Screenshots");
            Directory.CreateDirectory(shotDir);
            Directory.CreateDirectory("Logs");
            logPath = Path.Combine("Logs", "autotest.log");
            File.WriteAllText(logPath, "AUTOTEST_BEGIN " + DateTime.Now.ToString("s") + "\n");
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(1.8f);
            yield return Shot("01_title");
            Check(director.Phase == Phase.Title && director.Title.Visible, "TITLE");

            director.StartNewGame();
            yield return WaitPhase(Phase.Shop, 25f);
            Check(director.Phase == Phase.Shop, "SHOP_ENTER");
            yield return Shot("02_shop");

            director.OpenShutter();
            yield return WaitUntil(() => director.Phase == Phase.Dialog && director.Dialogue.Visible, 12f);
            Check(director.Dialogue.Visible, "LAURA_DIALOGUE");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("03_dialogue");

            director.Dialogue.SkipToEnd();
            yield return WaitUntil(() => director.Phase == Phase.Bench && director.Bench.Model != null, 15f);
            Check(director.Phase == Phase.Bench, "BENCH_ENTER");
            yield return new WaitForSecondsRealtime(1.1f);
            yield return Shot("04_bench");

            var laptop = director.Bench.Model;
            var laptopDev = director.Bench.Device;
            Check(laptop != null && laptopDev != null, "LAPTOP_MODEL");
            var toolsAtStart = director.Bench.BenchHud.DebugVisibleTools();
            Check(toolsAtStart.Count == 3 && toolsAtStart.Contains("hand") &&
                  toolsAtStart.Contains("screwdriver") && toolsAtStart.Contains("brush"),
                "TOOLS_HIDE_UNOWNED " + string.Join(",", toolsAtStart));

            if (laptop != null && laptopDev != null)
            {
                for (int i = 0; i < laptop.ScrewTotal; i++)
                    Check(director.Bench.Screws != null && director.Bench.Screws.DebugRemove(i),
                        "LAPTOP_SCREW_REMOVE_" + i);
                laptopDev.ApplyAll();
                Vector3 coverScreen = director.Rig.Cam.WorldToScreenPoint(laptopDev.CoverPoint);
                string pickedCover = director.Bench.Parts != null
                    ? director.Bench.Parts.DebugPickAt(new Vector2(coverScreen.x, coverScreen.y))
                    : null;
                Check(pickedCover == "cover", "LAPTOP_COVER_PICK " + pickedCover);
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("cover"), "LAPTOP_COVER_REMOVE");
                laptopDev.ApplyAll();
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("05_inside");
                Check(laptop.CoverOpen, "LAPTOP_COVER_OPEN");
                var laptopCover = laptopDev.FindBinding("cover");
                Check(laptopCover != null && laptopCover.hasLoose, "LAPTOP_COVER_LOOSE_ON_MAT");
                bool laptopScrewBinding = false;
                foreach (var b in laptopDev.PartBindings)
                    if (b.id != null && b.id.StartsWith("comp_Screw_", StringComparison.Ordinal))
                        laptopScrewBinding = true;
                Check(!laptopScrewBinding, "LAPTOP_NO_SCREW_PART_BINDINGS");
                Check(AllComponentScrewsAttached(laptopDev), "LAPTOP_COMPONENT_SCREWS_ATTACHED");
                for (int i = 0; i < laptop.ScrewTotal; i++)
                    Check(Vector3.Distance(laptopDev.ScrewPoint(i), laptopDev.TrayPoint) < 0.07f,
                        "LAPTOP_SCREW_IN_TRAY_" + i);
                Check(laptopDev.PartBindings.Count >= 16, "LAPTOP_ALL_PARTS " + laptopDev.PartBindings.Count);
                Check(laptopDev.FindBinding("comp_Speaker_L") != null, "LAPTOP_SPEAKER_BOUND");
                Check(laptopDev.FindBinding("comp_Motherboard") != null, "LAPTOP_MOTHERBOARD_BOUND");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("comp_Speaker_L"),
                    "LAPTOP_SPEAKER_REMOVE");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("comp_Speaker_L"),
                    "LAPTOP_SPEAKER_INSTALL");
                Check(director.Bench.Parts != null && !director.Bench.Parts.DebugRemove("comp_Motherboard"),
                    "LAPTOP_MOTHERBOARD_BLOCKED_UNTIL_UPPER_REMOVED");

                // Tear the laptop all the way down: any layer-1 part may start,
                // but the motherboard only unlocks once every part above it is out.
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("battery"), "LAPTOP_BATTERY_REMOVE");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("ram0"), "LAPTOP_RAM0_REMOVE");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("ram1"), "LAPTOP_RAM1_REMOVE");
                foreach (var b in new List<PartBinding>(laptopDev.PartBindings))
                {
                    if (b.id == "cover" || b.id == "battery" || b.id == "ram0" || b.id == "ram1" ||
                        b.id == "comp_Motherboard" || PartDragResolver.IsLaptopTopPart(b.id)) continue;
                    Check(director.Bench.Parts.DebugRemove(b.id), "LAPTOP_PART_REMOVE_" + b.id);
                }
                laptopDev.transform.rotation = Quaternion.identity;
                laptopDev.ApplyAll();
                foreach (var b in new List<PartBinding>(laptopDev.PartBindings))
                {
                    if (!PartDragResolver.IsLaptopTopPart(b.id)) continue;
                    Check(director.Bench.Parts.DebugRemove(b.id), "LAPTOP_TOP_REMOVE_" + b.id);
                }
                laptopDev.transform.rotation = Quaternion.Euler(180f, 0f, 0f);
                laptopDev.ApplyAll();
                Check(director.Bench.Parts.DebugRemove("comp_Motherboard"), "LAPTOP_MOTHERBOARD_REMOVE");
                Check(director.Bench.Parts.DebugInstall("comp_Motherboard"), "LAPTOP_MOTHERBOARD_INSTALL");

                foreach (var b in new List<PartBinding>(laptopDev.PartBindings))
                {
                    if (b.id == "cover" || b.id == "battery" || b.id == "ram0" || b.id == "ram1" ||
                        b.id == "comp_Motherboard" || PartDragResolver.IsLaptopTopPart(b.id)) continue;
                    Check(director.Bench.Parts.DebugInstall(b.id), "LAPTOP_PART_INSTALL_" + b.id);
                }
                Check(director.Bench.Parts.DebugInstall("battery"), "LAPTOP_BATTERY_INSTALL");
                Check(director.Bench.Parts.DebugInstall("ram0"), "LAPTOP_RAM0_INSTALL");
                Check(director.Bench.Parts.DebugInstall("ram1"), "LAPTOP_RAM1_INSTALL");
                laptopDev.transform.rotation = Quaternion.identity;
                laptopDev.ApplyAll();
                foreach (var b in new List<PartBinding>(laptopDev.PartBindings))
                {
                    if (!PartDragResolver.IsLaptopTopPart(b.id)) continue;
                    Check(director.Bench.Parts.DebugInstall(b.id), "LAPTOP_TOP_INSTALL_" + b.id);
                }
                laptopDev.transform.rotation = Quaternion.Euler(180f, 0f, 0f);
                laptopDev.ApplyAll();
                yield return new WaitForSecondsRealtime(0.2f);

                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("cover"), "LAPTOP_COVER_INSTALL");
                for (int i = 0; i < laptop.ScrewTotal; i++)
                    Check(director.Bench.Screws != null && director.Bench.Screws.DebugInstall(i),
                        "LAPTOP_SCREW_INSTALL_" + i);
                laptopDev.ApplyAll();

                string why;
                bool ok = laptop.PowerTest(out why);
                Check(ok, "LAPTOP_POWER " + why);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("06_success");

                if (ok) director.BenchPowerSuccess();
            }

            yield return WaitPhase(Phase.Shop, 15f);
            yield return new WaitForSecondsRealtime(1.0f);
            Check(director.State.UnpaidJob != null, "PAYMENT_PENDING");

            int beforePayment = director.State.Money;
            director.CollectRegister();
            Check(director.State.UnpaidJob == null, "PAYMENT_COLLECTED_NULL");
            Check(director.State.Money == beforePayment + 400000, "PAYMENT_AMOUNT " + director.State.Money);
            Check(director.State.TutorialDone, "TUTORIAL_DONE");
            yield return Shot("07_paid");

            // --- Multi-job queue: a second walk-in device can be taken today ---
            director.QueueRandomForTest();
            Check(director.State.QueuedJobs.Count == 1, "QUEUE_ADDED");
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("14_queue");

            int jobsBeforeQueue = director.State.JobsCompleted;
            director.StartQueuedJobForTest();
            yield return WaitUntil(() => director.Phase == Phase.Bench && director.Bench.Model != null, 15f);
            Check(director.Phase == Phase.Bench, "QUEUE_BENCH");
            if (director.Bench.Model != null && director.Bench.Device != null)
            {
                SolveRandomForTest(director.Bench.Model, director.Bench.Device);
                director.BenchPowerSuccess();
            }
            yield return WaitPhase(Phase.Shop, 15f);
            director.CollectRegister();
            Check(director.State.QueuedJobs.Count == 0, "QUEUE_EMPTY");
            Check(director.State.JobsCompleted == jobsBeforeQueue + 1, "QUEUE_JOB_DONE");

            director.OpenBrowser();
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Shot("08_browser");
            Check(director.Browser.Visible, "BROWSER_OPEN");

            director.State.Purchase(Content.FindItem("license_pc"));
            director.State.Purchase(Content.FindItem("paste"));
            Check(director.State.Purchase(Content.FindItem("air_duster")), "AIR_DUSTER_PURCHASE");
            Check(!director.State.OwnsTool("tool_air_duster"), "AIR_DUSTER_WAITS_FOR_PARCEL");
            Check(director.State.HasLicense("pc"), "PC_LICENSE");
            director.CloseBrowser();
            yield return WaitPhase(Phase.Shop, 8f);

            director.EndDay();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("11_summary");
            Check(SaveSystem.HasSave(), "SAVE_EXISTS");

            director.Overlay.ClearModals();
            director.NextDay();
            yield return WaitPhase(Phase.Shop, 25f);
            Check(director.State.Day == 2, "DAY2");
            yield return Shot("12_day2");

            Check(director.Room.Parcel != null && director.Room.Parcel.IsVisible, "PARCEL_VISIBLE");
            director.CollectParcel();
            Check(director.State.Count("paste") >= 2, "DELIVERY_PASTE");
            Check(director.State.OwnsTool("tool_air_duster"), "DELIVERY_AIR_DUSTER");
            Check(ToolRules.CanSelect("duster", director.State), "AIR_DUSTER_SELECTABLE");
            Check(ToolRules.CanSelect("hand", director.State) && !ToolRules.CanSelect("electric", director.State),
                "TOOL_RULES");

            director.OpenShutter();
            yield return WaitUntil(() => director.Phase == Phase.Dialog && director.Dialogue.Visible, 12f);
            Check(director.Dialogue.Visible, "PAKWIRA_DIALOGUE");
            director.Dialogue.SkipToEnd();
            yield return WaitUntil(() => director.Phase == Phase.Bench && director.Bench.Model != null, 15f);
            Check(director.Phase == Phase.Bench, "PC_BENCH_ENTER");
            yield return new WaitForSecondsRealtime(1.0f);

            var pc = director.Bench.Model;
            var pcDev = director.Bench.Device;
            Check(pc != null && pcDev != null, "PC_MODEL");
            var toolsAfterDuster = director.Bench.BenchHud.DebugVisibleTools();
            Check(toolsAfterDuster.Count == 3 && toolsAfterDuster.Contains("hand") &&
                  toolsAfterDuster.Contains("screwdriver") && toolsAfterDuster.Contains("duster") &&
                  !toolsAfterDuster.Contains("brush") && !toolsAfterDuster.Contains("electric"),
                "TOOLS_DUSTER_REPLACES_BRUSH " + string.Join(",", toolsAfterDuster));

            if (pc != null && pcDev != null)
            {
                for (int i = 0; i < pc.ScrewTotal; i++)
                    Check(director.Bench.Screws != null && director.Bench.Screws.DebugRemove(i),
                        "PC_SCREW_REMOVE_" + i);
                pcDev.ApplyAll();
                Vector3 pcCoverScreen = director.Rig.Cam.WorldToScreenPoint(pcDev.CoverPoint);
                string pickedPcCover = director.Bench.Parts != null
                    ? director.Bench.Parts.DebugPickAt(new Vector2(pcCoverScreen.x, pcCoverScreen.y))
                    : null;
                Check(pickedPcCover == "cover", "PC_COVER_PICK " + pickedPcCover);
                Check(director.Bench.Parts != null && !director.Bench.Parts.DebugRemove("comp_GPU"),
                    "PC_PARTS_BLOCKED_UNTIL_COVER_OPEN");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("cover"), "PC_COVER_REMOVE");
                pcDev.ApplyAll();
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("09_pc_open");
                var pcCover = pcDev.FindBinding("cover");
                Check(pcCover != null && pcCover.hasLoose, "PC_COVER_LOOSE_ON_MAT");
                Bounds pcCoverBounds = RendererBounds(pcCover.transform);
                Check(pcCoverBounds.max.x <= pcDev.BodyBounds.min.x + 0.005f,
                    "PC_COVER_BESIDE_DEVICE " + pcCoverBounds + " bodyMinX=" + pcDev.BodyBounds.min.x);
                bool pcScrewBinding = false;
                foreach (var b in pcDev.PartBindings)
                    if (b.id != null && b.id.StartsWith("comp_Screw_", StringComparison.Ordinal))
                        pcScrewBinding = true;
                Check(!pcScrewBinding, "PC_NO_SCREW_PART_BINDINGS");
                Check(AllComponentScrewsAttached(pcDev), "PC_COMPONENT_SCREWS_ATTACHED");
                for (int i = 0; i < pc.ScrewTotal; i++)
                    Check(Vector3.Distance(pcDev.ScrewPoint(i), pcDev.TrayPoint) < 0.07f,
                        "PC_SCREW_IN_TRAY_" + i);
                Check(pcDev.PartBindings.Count >= 12, "PC_ALL_PARTS " + pcDev.PartBindings.Count);
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("comp_GPU"),
                    "PC_GPU_REMOVE");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("comp_GPU"),
                    "PC_GPU_INSTALL");
                bool hasCpu = pcDev.FindBinding("comp_CPU") != null;
                if (hasCpu)
                    Check(director.Bench.Parts != null && !director.Bench.Parts.DebugRemove("comp_CPU"),
                        "PC_CPU_BLOCKED_UNTIL_UPPER_REMOVED");
                Check(director.Bench.Parts != null && !director.Bench.Parts.DebugRemove("comp_Motherboard"),
                    "PC_MB_BLOCKED_UNTIL_UPPER_REMOVED");

                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("ram0"), "PC_RAM_REMOVE_0");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("ram1"), "PC_RAM_REMOVE_1");
                foreach (var b in new List<PartBinding>(pcDev.PartBindings))
                {
                    if (b.id == "cover" || b.id == "ram0" || b.id == "ram1" ||
                        b.id == "comp_CPU" || b.id == "comp_Motherboard") continue;
                    Check(director.Bench.Parts.DebugRemove(b.id), "PC_PART_REMOVE_" + b.id);
                }
                if (hasCpu)
                    Check(director.Bench.Parts.DebugRemove("comp_CPU"), "PC_CPU_REMOVE");
                Check(director.Bench.Parts.DebugRemove("comp_Motherboard"), "PC_MB_REMOVE");
                Check(director.Bench.Parts.DebugInstall("comp_Motherboard"), "PC_MB_INSTALL");
                if (hasCpu)
                    Check(director.Bench.Parts.DebugInstall("comp_CPU"), "PC_CPU_INSTALL");
                foreach (var b in new List<PartBinding>(pcDev.PartBindings))
                {
                    if (b.id == "cover" || b.id == "ram0" || b.id == "ram1" ||
                        b.id == "comp_CPU" || b.id == "comp_Motherboard") continue;
                    Check(director.Bench.Parts.DebugInstall(b.id), "PC_PART_INSTALL_" + b.id);
                }
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("ram0"), "PC_RAM_0");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("ram1"), "PC_RAM_1");

                pc.Spray(6f);
                pc.Brush(6f);
                pcDev.ApplyDust(pc.Dirt);
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("cover"), "PC_COVER_INSTALL");
                for (int i = 0; i < pc.ScrewTotal; i++)
                    Check(director.Bench.Screws != null && director.Bench.Screws.DebugInstall(i),
                        "PC_SCREW_INSTALL_" + i);
                pcDev.ApplyAll();
                yield return new WaitForSecondsRealtime(0.35f);
                Check(Vector3.Distance(pcDev.ScrewPoint(0), pcDev.ScrewHome(0)) < 0.01f &&
                      pcDev.ScrewPoint(0).y < pcDev.CoverPoint.y + 0.05f,
                    "PC_PANEL_SCREW_SEATED " + pcDev.ScrewPoint(0) + " cover=" + pcDev.CoverPoint);

                string why;
                bool ok = pc.PowerTest(out why);
                Check(ok, "PC_POWER " + why);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("10_pc_success");

                if (ok) director.BenchPowerSuccess();
            }

            yield return WaitPhase(Phase.Shop, 15f);
            director.CollectRegister();
            Check(director.State.PakWiraDone, "PAKWIRA_DONE");
            Check(director.State.EndlessUnlocked, "ENDLESS_UNLOCKED");

            // --- Service variety: laptop RAM replacement job ---
            Check(director.State.EnqueueJob(new RepairJob
            {
                device = "laptop",
                fault = "ram_dead",
                customerId = "autotest_ram",
                reward = 150000,
                tip = 0
            }), "RAM_JOB_ENQUEUE");
            director.StartQueuedJobForTest();
            yield return WaitUntil(() => director.Phase == Phase.Bench && director.Bench.Model != null, 15f);
            Check(director.Phase == Phase.Bench && director.Bench.Model != null &&
                  director.Bench.Model.NeedsRamService && director.Bench.Model.RamRemovalRequired,
                "RAM_JOB_BENCH");
            if (director.Bench.Model != null && director.Bench.Device != null)
            {
                var rm = director.Bench.Model;
                var rd = director.Bench.Device;
                for (int i = 0; i < rm.ScrewTotal; i++)
                    Check(director.Bench.Screws != null && director.Bench.Screws.DebugRemove(i),
                        "RAM_SCREW_REMOVE_" + i);
                rd.ApplyAll();
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("cover"), "RAM_COVER_REMOVE");
                rd.ApplyAll();
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("battery"),
                    "RAM_OPTIONAL_BATTERY_REMOVE");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("battery"),
                    "RAM_OPTIONAL_BATTERY_INSTALL");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("comp_Speaker_R"),
                    "RAM_OPTIONAL_SPEAKER_REMOVE");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("comp_Speaker_R"),
                    "RAM_OPTIONAL_SPEAKER_INSTALL");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("ram0"), "RAM_REMOVE_0");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("ram1"), "RAM_REMOVE_1");
                rd.ApplyAll();
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Shot("16_ram_removed");
                Check(rm.RamRemoved == 2, "RAM_BOTH_REMOVED");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("ram0"), "RAM_INSTALL_0");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("ram1"), "RAM_INSTALL_1");
                Check(rm.RamReseated, "RAM_BOTH_INSTALLED");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("cover"), "RAM_COVER_INSTALL");
                for (int i = 0; i < rm.ScrewTotal; i++)
                    Check(director.Bench.Screws != null && director.Bench.Screws.DebugInstall(i),
                        "RAM_SCREW_INSTALL_" + i);
                rd.ApplyAll();
                string ramWhy;
                bool ramOk = rm.PowerTest(out ramWhy);
                Check(ramOk, "RAM_POWER " + ramWhy);
                if (ramOk) director.BenchPowerSuccess();
            }
            yield return WaitPhase(Phase.Shop, 15f);
            director.CollectRegister();
            Check(director.State.JobsCompleted >= 3, "RAM_JOB_DONE " + director.State.JobsCompleted);

            director.ForceEndlessCustomer();
            yield return WaitUntil(() => director.Dialogue.Visible, 6f);
            Check(director.Dialogue.Visible, "ENDLESS_DIALOGUE");
            director.Dialogue.SkipToEnd();
            director.Dialogue.Choose(0);
            yield return WaitUntil(() => director.Phase == Phase.Bench && director.Bench.Model != null, 15f);
            Check(director.Phase == Phase.Bench, "ENDLESS_BENCH");
            yield return new WaitForSecondsRealtime(1.0f);
            yield return Shot("13_endless");

            SolveRandomForTest(director.Bench.Model, director.Bench.Device);
            director.BenchPowerSuccess();
            yield return WaitPhase(Phase.Shop, 15f);
            director.CollectRegister();
            Check(director.State.JobsCompleted >= 3, "ENDLESS_COMPLETED " + director.State.JobsCompleted);

            if (AudioManager.I != null)
            {
                AudioManager.I.StopAllLoops();
                Check(AudioManager.I.ActiveLoopCount == 0, "AUDIO_LOOPS_CLEAR");
            }

            SaveSystem.Save(director.State, director.Clock.Minute);
            int minute;
            var loaded = SaveSystem.Load(out minute);
            Check(loaded != null, "SAVE_LOAD_NULL");
            if (loaded != null)
            {
                Check(loaded.Money == director.State.Money, "SAVE_LOAD_MONEY");
                Check(loaded.Day == director.State.Day, "SAVE_LOAD_DAY");
                Check(loaded.HasLicense("pc"), "SAVE_LOAD_LICENSE");
            }

            // --- 24-hour clock wraps to the next day ---
            int dayBeforeClose = director.State.Day;
            director.Clock.SetMinute(GameClock.MaxMinute - 1);
            director.Clock.Running = true;
            yield return WaitUntil(() => director.State.Day == dayBeforeClose + 1, 6f);
            Check(director.State.Day == dayBeforeClose + 1, "DAY_WRAP");
            yield return Shot("15_next_day");

            if (failed)
            {
                Log("AUTOTEST_FAIL");
                yield return new WaitForSecondsRealtime(0.2f);
                Application.Quit(1);
                yield break;
            }

            Log("AUTOTEST_OK");
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit(0);
        }

        private void SolveRandomForTest(RepairModel m, RepairDevice dev)
        {
            if (m == null || dev == null) return;
            Log("SOLVE_JOB " + m.Device + " " + m.Fault);

            for (int i = 0; i < m.ScrewTotal; i++)
                if (director.Bench.Screws != null) director.Bench.Screws.DebugRemove(i);
                else m.RemoveOneScrew();
            if (director.Bench.Parts != null) director.Bench.Parts.DebugRemove("cover");
            else m.OpenCover();
            dev.ApplyAll();

            if (m.Device == "pc")
            {
                m.Spray(8f);
                m.Brush(8f);
                if (director.Bench.Parts != null)
                {
                    director.Bench.Parts.DebugInstall("ram0");
                    director.Bench.Parts.DebugInstall("ram1");
                }
                else
                {
                    m.ReseatRam();
                    m.ReseatRam();
                }
            }
            else
            {
                if (m.NeedsCleaning)
                {
                    m.Spray(8f);
                    m.Brush(8f);
                }
                if (m.NeedsBatteryReplacement)
                {
                    if (director.Bench.Parts != null)
                    {
                        director.Bench.Parts.DebugRemove("battery");
                        director.Bench.Parts.DebugInstall("battery");
                    }
                    else
                    {
                        m.RemoveBattery();
                        m.InstallBattery();
                    }
                }
                if (m.NeedsRamService)
                {
                    if (m.RamRemovalRequired)
                    {
                        if (director.Bench.Parts != null)
                        {
                            director.Bench.Parts.DebugRemove("ram0");
                            director.Bench.Parts.DebugRemove("ram1");
                            director.Bench.Parts.DebugInstall("ram0");
                            director.Bench.Parts.DebugInstall("ram1");
                        }
                        else
                        {
                            m.RemoveRam(0);
                            m.RemoveRam(1);
                            m.InstallRam(0);
                            m.InstallRam(1);
                        }
                    }
                    else
                    {
                        m.ReseatRam();
                        m.ReseatRam();
                    }
                }
            }

            if (director.Bench.Parts != null) director.Bench.Parts.DebugInstall("cover");
            else m.CloseCover();
            for (int i = 0; i < m.ScrewTotal; i++)
                if (director.Bench.Screws != null) director.Bench.Screws.DebugInstall(i);
                else m.InstallScrew();
            dev.ApplyAll();

            string why;
            bool ok = m.PowerTest(out why);
            Log("ENDLESS_REPAIR " + (ok ? "OK" : "FAIL " + why));
        }

        private static bool AllComponentScrewsAttached(RepairDevice dev)
        {
            var all = dev.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                if (t == null || !t.name.StartsWith("Screw_", StringComparison.Ordinal)) continue;
                if (Array.IndexOf(dev.Screws, t) >= 0) continue;
                bool attached = false;
                for (int j = 0; j < dev.PartBindings.Count; j++)
                {
                    var b = dev.PartBindings[j];
                    if (b != null && b.transform != null && t.IsChildOf(b.transform))
                    {
                        attached = true;
                        break;
                    }
                }
                if (!attached) return false;
            }
            return true;
        }

        private static Bounds RendererBounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private IEnumerator WaitPhase(Phase phase, float timeout)
        {
            float t = 0f;
            while (director.Phase != phase && t < timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private IEnumerator WaitUntil(Func<bool> condition, float timeout)
        {
            float t = 0f;
            while (!condition() && t < timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private IEnumerator Shot(string name)
        {
            string path = Path.Combine(shotDir, name + ".png");
            ScreenCapture.CaptureScreenshot(path, 1);
            yield return null;
            yield return null;
            yield return new WaitForSecondsRealtime(0.25f);
            Log("SHOT " + path);
        }

        private void Check(bool condition, string label)
        {
            if (condition)
            {
                Log("CHECKPOINT " + label + " OK");
                return;
            }

            failed = true;
            Log("CHECKPOINT " + label + " FAILED");
            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "FAIL_" + Sanitize(label) + ".png"), 1);
        }

        private static string Sanitize(string label)
        {
            var chars = label.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (!char.IsLetterOrDigit(chars[i])) chars[i] = '_';
            return new string(chars);
        }

        private void Log(string line)
        {
            Debug.Log("[AutoTest] " + line);
            try { File.AppendAllText(logPath, line + "\n"); }
            catch { }
        }
    }
}
