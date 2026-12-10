using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Restory
{
    /// <summary>
    /// Scripted end-to-end run used by the build verification:
    /// Restory.exe -autotest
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
            yield return new WaitForSecondsRealtime(1.0f);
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

            if (laptop != null && laptopDev != null)
            {
                for (int i = 0; i < laptop.ScrewTotal; i++)
                    Check(director.Bench.Screws != null && director.Bench.Screws.DebugRemove(i),
                        "LAPTOP_SCREW_REMOVE_" + i);
                laptopDev.ApplyAll();
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("cover"), "LAPTOP_COVER_REMOVE");
                laptopDev.ApplyAll();
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("05_inside");
                Check(laptop.CoverOpen, "LAPTOP_COVER_OPEN");

                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("battery"), "LAPTOP_BATTERY_REMOVE");
                laptopDev.ApplyAll();
                yield return new WaitForSecondsRealtime(0.2f);

                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("battery"), "LAPTOP_BATTERY_INSTALL");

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

            if (pc != null && pcDev != null)
            {
                for (int i = 0; i < pc.ScrewTotal; i++)
                    Check(director.Bench.Screws != null && director.Bench.Screws.DebugRemove(i),
                        "PC_SCREW_REMOVE_" + i);
                pcDev.ApplyAll();
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugRemove("cover"), "PC_COVER_REMOVE");
                pcDev.ApplyAll();
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("09_pc_open");

                pc.Spray(6f);
                pc.Brush(6f);
                pcDev.ApplyDust(pc.Dirt);
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("ram0"), "PC_RAM_0");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("ram1"), "PC_RAM_1");
                Check(director.Bench.Parts != null && director.Bench.Parts.DebugInstall("cover"), "PC_COVER_INSTALL");
                for (int i = 0; i < pc.ScrewTotal; i++)
                    Check(director.Bench.Screws != null && director.Bench.Screws.DebugInstall(i),
                        "PC_SCREW_INSTALL_" + i);
                pcDev.ApplyAll();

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

            if (failed)
            {
                Log("AUTOTEST_FAIL");
                yield return new WaitForSecondsRealtime(0.2f);
                Application.Quit(1);
                yield break;
            }

            // --- End of day 20:00 auto-advances to the next morning ---
            int dayBeforeClose = director.State.Day;
            director.Clock.SetMinute(GameClock.CloseMinute - 1);
            director.Clock.Running = true;
            yield return WaitUntil(() => director.State.Day == dayBeforeClose + 1, 16f);
            Check(director.State.Day == dayBeforeClose + 1, "AUTO_NEXT_DAY");
            yield return Shot("15_next_day");

            Log("AUTOTEST_OK");
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit(0);
        }

        private void SolveRandomForTest(RepairModel m, RepairDevice dev)
        {
            if (m == null || dev == null) return;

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
