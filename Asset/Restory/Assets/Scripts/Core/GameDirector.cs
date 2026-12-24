using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Restory
{
    public enum Phase { Title, Shop, Bench, Browser, Dialog, DayEnd }

    public class GameDirector : MonoBehaviour
    {
        public GameState State;
        public GameClock Clock;
        public RoomView Room;
        public CameraRig Rig;
        public Hud Hud;
        public OverlayUI Overlay;
        public DialogueUI Dialogue;
        public BrowserUI Browser;
        public BenchView Bench;
        public BenchUI BenchHud;
        public TitleUI Title;

        public Phase Phase = Phase.Title;

        public bool AutoAdvanceDays = true;

        private readonly System.Random rng = new System.Random(2004);
        private bool paused;
        private bool wasRunningBeforePause;
        private bool lauraScheduled;
        private bool pakWiraScheduled;
        private bool pakWiraWarned;
        private bool benchSuccessHandled;
        private bool nightReached;
        private bool arrivalPending;
        private bool pendingDayEnd;
        private bool autoAdvanceActive;
        private float endlessTimer = -1f;
        private float queueTimer = -1f;
        private float nextJobTimer = -1f;
        private float dryTimer;
        private float benchInputLock;

        public void Build()
        {
            State = new GameState();
            Clock = new GameClock();

            var audioGo = new GameObject("AudioManager");
            audioGo.transform.SetParent(transform, false);
            audioGo.AddComponent<AudioManager>();

            var rigGo = new GameObject("CameraRig");
            rigGo.transform.SetParent(transform, false);
            Rig = rigGo.AddComponent<CameraRig>();
            Rig.Build();

            var roomGo = new GameObject("RoomView");
            roomGo.transform.SetParent(transform, false);
            Room = roomGo.AddComponent<RoomView>();
            Room.Cam = Rig.Cam;
            Room.State = State;
            Room.Clock = Clock;
            Room.Build(OnWorldClick);
            Room.onHover = OnHover;

            var gradeGo = new GameObject("ScreenGrade");
            gradeGo.transform.SetParent(transform, false);
            gradeGo.AddComponent<ScreenGrade>().Build();

            var overlayGo = new GameObject("OverlayUI");
            overlayGo.transform.SetParent(transform, false);
            Overlay = overlayGo.AddComponent<OverlayUI>();
            Overlay.Build();

            var hudGo = new GameObject("Hud");
            hudGo.transform.SetParent(transform, false);
            Hud = hudGo.AddComponent<Hud>();
            Hud.Build(State, OnCloseShopClick);

            var dlgGo = new GameObject("DialogueUI");
            dlgGo.transform.SetParent(transform, false);
            Dialogue = dlgGo.AddComponent<DialogueUI>();

            var browserGo = new GameObject("BrowserUI");
            browserGo.transform.SetParent(transform, false);
            Browser = browserGo.AddComponent<BrowserUI>();

            var benchGo = new GameObject("BenchView");
            benchGo.transform.SetParent(transform, false);
            Bench = benchGo.AddComponent<BenchView>();

            var benchUiGo = new GameObject("BenchUI");
            benchUiGo.transform.SetParent(transform, false);
            BenchHud = benchUiGo.AddComponent<BenchUI>();
            BenchHud.Build(this, Bench);
            Bench.BenchHud = BenchHud;

            var titleGo = new GameObject("TitleUI");
            titleGo.transform.SetParent(transform, false);
            Title = titleGo.AddComponent<TitleUI>();

            Clock.MinuteChanged += OnMinuteChanged;
            Clock.NightReached += OnNight;
            Clock.DayEnded += OnDayEnded;
            Clock.NewDay += OnNewDay;
            State.Changed += OnStateChanged;

            EnterTitle();
        }

        private void OnMinuteChanged(int minute)
        {
            if (Hud != null) Hud.Refresh(State, Clock);
        }

        private void OnStateChanged()
        {
            if (Hud != null) Hud.Refresh(State, Clock);
        }

        // ---------------- Title / new game ----------------

        public void EnterTitle()
        {
            Phase = Phase.Title;
            Time.timeScale = 1f;
            paused = false;
            if (Clock != null) Clock.Running = false;
            if (Hud != null) Hud.SetVisible(false);
            if (BenchHud != null) BenchHud.Hide();
            if (Bench != null) Bench.Exit();
            if (Browser != null) Browser.Close();
            if (Overlay != null) Overlay.ClearModals();
            if (Room != null)
            {
                Room.Interactive = false;
                Room.SetTooltip(null);
            }
            if (Rig != null) Rig.ShopInstant();
            if (AudioManager.I != null) AudioManager.I.Music("Music/theme_menu_calm_loop");
            if (Title != null) Title.Show(SaveSystem.HasSave(), StartNewGame, ContinueGame);
        }

        public void StartNewGame()
        {
            if (Title != null) Title.Hide();
            SaveSystem.Delete();
            State.ResetNewGame();
            Clock.Reset();
            ResetDayFlags();

            Room.ShowParcel(false);
            Room.SetShutter(true, true);
            Room.SetNight(false);
            Room.Interactive = false;
            Rig.ShopInstant();

            Hud.SetVisible(true);
            Hud.ShowCloseShop(false);
            Hud.Refresh(State, Clock);

            if (AudioManager.I != null) AudioManager.I.Music("Music/theme_main_loop");
            StartCoroutine(IntroRoutine());
        }

        private IEnumerator IntroRoutine()
        {
            Overlay.Fade(true, 0f);
            yield return null;
            Phase = Phase.DayEnd;
            yield return Overlay.DayCard(1, GameClock.Weekday(1) + ", 10:00");
            Overlay.Fade(false, 0.6f);
            yield return new WaitForSecondsRealtime(0.2f);
            Phase = Phase.Shop;
            Room.Interactive = true;
            Hud.ShowCloseShop(true);
            Hud.SetTask("Buka tirai toko");
            Hud.Toast("Selamat datang di Re:Fuse.");
        }

        public void ContinueGame()
        {
            int minute;
            var loaded = SaveSystem.Load(out minute);
            if (loaded == null)
            {
                StartNewGame();
                return;
            }

            if (Title != null) Title.Hide();
            State.CopyFrom(loaded);
            Clock.Reset();
            Clock.SetMinute(minute);
            ResetDayFlags();
            nightReached = minute >= GameClock.NightMinute;
            State.EndlessUnlocked = State.EndlessUnlocked || State.Day >= 3;

            Room.ShowParcel(State.Pending.Count > 0);
            Room.SetShutter(!State.ShutterOpen, true);
            Room.SetNight(minute >= GameClock.NightMinute);
            Room.Interactive = false;
            Rig.ShopInstant();

            Hud.SetVisible(true);
            Hud.ShowCloseShop(false);
            Hud.Refresh(State, Clock);

            if (AudioManager.I != null)
                AudioManager.I.Music(minute >= GameClock.NightMinute ? "Music/theme_night_loop" : "Music/theme_main_loop");

            StartCoroutine(ContinueRoutine());
        }

        private IEnumerator ContinueRoutine()
        {
            Overlay.Fade(true, 0f);
            yield return null;
            Phase = Phase.DayEnd;
            yield return Overlay.DayCard(State.Day, GameClock.Weekday(State.Day) + ", " + Clock.TimeText());
            Overlay.Fade(false, 0.5f);
            yield return new WaitForSecondsRealtime(0.15f);

            Phase = Phase.Shop;
            Room.Interactive = true;
            Clock.Running = State.ShutterOpen || nightReached;
            Hud.ShowCloseShop(true);
            Hud.SetTask(State.ActiveJob != null ? TaskForJob() : (State.QueuedJobs.Count > 0 ? NextTask() : (State.ShutterOpen ? "Tunggu pelanggan..." : "Buka tirai toko")));

            if (State.ActiveJob != null) Hud.Toast("Pekerjaan tersimpan — klik meja kerja.");
            else if (State.Day == 1 && !State.TutorialDone && State.ShutterOpen) ScheduleLaura();
            else MaybeSchedulePakWira();

            StartEndlessTimer();
        }

        // ---------------- World interaction ----------------

        private void OnWorldClick(string id)
        {
            if (Phase != Phase.Shop) return;
            switch (id)
            {
                case "desk":
                    if (State.ActiveJob != null) StartCoroutine(BeginBench(State.ActiveJob));
                    else if (State.UnpaidJob != null) Hud.Toast("Ambil bayaran di kasir dulu.");
                    else if (State.QueuedJobs.Count > 0)
                    {
                        var queued = State.TakeQueuedJob();
                        State.StartJob(queued);
                        Hud.SetTask(TaskForJob());
                        Hud.Toast("Mengerjakan antrean berikutnya.");
                        StartCoroutine(BeginBench(queued));
                    }
                    else Hud.Toast("Belum ada pekerjaan. Tunggu pelanggan atau buka komputer.");
                    break;
                case "pc":
                    OpenBrowser();
                    break;
                case "shutter":
                    OpenShutter();
                    break;
                case "register":
                    CollectRegister();
                    break;
                case "parcel":
                    CollectParcel();
                    break;
            }
        }

        private void OnHover(string text)
        {
            if (Phase != Phase.Shop) return;
            Hud.SetTooltip(text);
        }

        public void OpenShutter()
        {
            if (Phase != Phase.Shop) return;
            if (nightReached)
            {
                Hud.Toast("Sudah malam. Tutup toko untuk mengakhiri hari.");
                return;
            }
            if (State.ShutterOpen)
            {
                Hud.Toast("Tirai sudah terbuka.");
                return;
            }

            State.ShutterOpen = true;
            Room.SetShutter(false);
            Clock.Running = true;
            Hud.SetTask(NextTask());
            if (AudioManager.I != null) AudioManager.I.Sfx("SFX/shop/blind_latch", 0.7f);

            if (State.Day == 1 && !State.TutorialDone) ScheduleLaura();
            else
            {
                MaybeSchedulePakWira();
                StartEndlessTimer();
            }
        }

        public void CollectRegister()
        {
            if (Phase != Phase.Shop) return;
            if (State.UnpaidJob == null)
            {
                Hud.Toast("Kasir kosong.");
                if (AudioManager.I != null) AudioManager.I.Sfx("SFX/cash_register/key_press", 0.5f);
                return;
            }

            var job = State.UnpaidJob;
            int amount = job.Payment;

            if (AudioManager.I != null)
            {
                AudioManager.I.Sfx("SFX/cash_register/drawer_open", 0.9f);
                AudioManager.I.Sfx("SFX/cash_register/coins", 0.8f);
                AudioManager.I.Sfx("SFX/cash_register/cha_ching", 0.9f);
                AudioManager.I.Sfx("SFX/ui/money_gain", 0.9f);
            }

            State.CollectPayment();

            if (job.customerId == "laura") State.TutorialDone = true;
            if (job.customerId == "pakwira") State.PakWiraDone = true;
            State.EndlessUnlocked = true;

            Vector2 sp = Rig.Cam.WorldToScreenPoint(Room.RegisterPoint);
            Hud.FloatMoney("+" + Hud.Rp(amount), sp);
            Hud.Toast("Menerima " + Hud.Rp(amount) + ".");
            Hud.SetTask(NextTask());

            if (State.QueuedJobs.Count > 0)
            {
                Hud.Toast(State.QueuedJobs.Count + " perangkat menunggu di antrean. Klik meja kerja.");
                queueTimer = -1f;
            }
            else
            {
                dryTimer = 0f;
                StartEndlessTimer();
            }
        }

        public void CollectParcel()
        {
            if (Phase != Phase.Shop) return;
            if (Room.Parcel == null || !Room.Parcel.IsVisible)
            {
                Hud.Toast("Tidak ada kiriman.");
                return;
            }

            var names = new List<string>();
            foreach (var p in State.Pending)
            {
                var item = Content.FindItem(p.itemId);
                names.Add(item != null ? item.name : p.itemId);
            }

            State.DeliverPending();
            Room.ShowParcel(false);

            if (AudioManager.I != null)
            {
                AudioManager.I.Sfx("SFX/shop/tape_play", 0.7f);
                AudioManager.I.Sfx("SFX/shop/tape_stop", 0.6f);
            }

            if (names.Count > 0) Hud.Toast("Kiriman tiba: " + string.Join(", ", names) + ".");
            else Hud.Toast("Kotak kiriman kosong.");

            Hud.SetTask(NextTask());
            MaybeSchedulePakWira();
        }

        // ---------------- Customers ----------------

        private void ScheduleLaura()
        {
            if (lauraScheduled || !State.ShutterOpen) return;
            lauraScheduled = true;
            arrivalPending = true;
            StartCoroutine(LauraArrival());
        }

        private IEnumerator LauraArrival()
        {
            yield return new WaitForSecondsRealtime(2f);
            float waited = 0f;
            while (Phase != Phase.Shop && waited < 25f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (Phase != Phase.Shop || !State.ShutterOpen)
            {
                lauraScheduled = false;
                arrivalPending = false;
                yield break;
            }
            arrivalPending = false;
            if (AudioManager.I != null) AudioManager.I.Sfx("SFX/shop/door_bell", 0.9f);
            ShowLaura();
        }

        private void ShowLaura()
        {
            beginDialogue("Laura");
            Dialogue.Show(
                "Laura",
                SpriteUtil.LauraExpressions(),
                Content.Laura.lines,
                () =>
                {
                    EndDialogue();
                    AcceptScripted(Content.Laura, Content.LauraJob());
                },
                null,
                SpriteUtil.LauraFull());
        }

        private void MaybeSchedulePakWira()
        {
            if (State.Day < 2 || State.PakWiraDone || pakWiraScheduled) return;
            if (State.ActiveJob != null || Phase != Phase.Shop || !State.ShutterOpen) return;

            if (!State.HasLicense("pc"))
            {
                if (!pakWiraWarned)
                {
                    pakWiraWarned = true;
                    Hud.Toast("Lisensi PC belum dimiliki — Pak Wira akan kembali besok.");
                }
                return;
            }

            pakWiraScheduled = true;
            arrivalPending = true;
            StartCoroutine(PakWiraArrival());
        }

        private IEnumerator PakWiraArrival()
        {
            yield return new WaitForSecondsRealtime(2f);
            float waited = 0f;
            while (Phase != Phase.Shop && waited < 25f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (Phase != Phase.Shop || !State.ShutterOpen)
            {
                pakWiraScheduled = false;
                arrivalPending = false;
                yield break;
            }
            arrivalPending = false;
            if (AudioManager.I != null) AudioManager.I.Sfx("SFX/shop/door_bell", 0.9f);
            ShowPakWira();
        }

        private void ShowPakWira()
        {
            beginDialogue("Pak Wira");
            Dialogue.Show(
                "Pak Wira",
                new[] { SpriteUtil.Silhouette() },
                Content.PakWira.lines,
                () =>
                {
                    EndDialogue();
                    AcceptScripted(Content.PakWira, Content.PakWiraJob());
                },
                null,
                null);
        }

        /// <summary>Test/debug hook: force the next random customer arrival.</summary>
        public void ForceEndlessCustomer()
        {
            if (Phase != Phase.Shop || State.ActiveJob != null) return;
            SpawnEndlessCustomer();
        }

        /// <summary>Test/debug hook: add one random walk-in device to the queue.</summary>
        public void QueueRandomForTest()
        {
            var def = RandomCustomer.Next(rng, State.HasLicense("pc"), State.Day);
            State.EnqueueJob(RandomCustomer.MakeJob(def, State));
        }

        /// <summary>Test/debug hook: start the active or the first queued job.</summary>
        public void StartQueuedJobForTest()
        {
            if (Phase != Phase.Shop) return;
            var job = State.ActiveJob;
            if (job == null) job = State.TakeQueuedJob();
            if (job == null) return;
            State.StartJob(job);
            StartCoroutine(BeginBench(job));
        }

        private void SpawnEndlessCustomer()
        {
            if (Phase != Phase.Shop || State.ActiveJob != null || !State.ShutterOpen) return;
            endlessTimer = -1f;
            var def = RandomCustomer.Next(rng, State.HasLicense("pc"), State.Day);
            beginDialogue(def.name);
            Dialogue.Show(
                def.name,
                new[] { SpriteUtil.Silhouette() },
                def.lines,
                () => EndDialogue(),
                new (string, Action)[]
                {
                    ("Terima", () =>
                    {
                        EndDialogue();
                        AcceptScripted(def, RandomCustomer.MakeJob(def, State));
                    }),
                    ("Tolak", () =>
                    {
                        EndDialogue();
                        Hud.Toast("Pelanggan pergi. Mungkin lain kali.");
                        StartEndlessTimer();
                    })
                },
                null);
        }

        private void beginDialogue(string speaker)
        {
            Phase = Phase.Dialog;
            Clock.Running = false;
            Room.Interactive = false;
            Room.SetTooltip(null);
            Hud.ShowCloseShop(false);
        }

        private void EndDialogue()
        {
            Phase = Phase.Shop;
            Room.Interactive = true;
            Hud.ShowCloseShop(true);
            ResumeShopClock();
            if (pendingDayEnd) StartCoroutine(EndDayAfterDelay());
        }

        private void AcceptScripted(CustomerDef def, RepairJob job)
        {
            State.StartJob(job);
            Hud.SetTask(TaskForJob());
            Hud.Toast("Pekerjaan diterima. Menuju meja kerja...");
            StartCoroutine(BeginBench(job));
        }

        // ---------------- Bench ----------------

        private IEnumerator BeginBench(RepairJob job)
        {
            Phase = Phase.Bench;
            Clock.Running = true;
            paused = false;
            Room.Interactive = false;
            Room.SetTooltip(null);
            Room.SetWorldLabelsVisible(false);
            Hud.ShowCloseShop(false);
            Hud.SetVisible(false);
            Bench.Enter(job);
            benchSuccessHandled = false;
            queueTimer = -1f;
            benchInputLock = 0.4f;

            if (Bench.Model == null || Bench.Device == null)
            {
                Phase = Phase.Shop;
                Room.Interactive = true;
                Hud.SetVisible(true);
                Hud.ShowCloseShop(true);
                ResumeShopClock();
                Hud.Toast("Perangkat gagal dimuat.");
                yield break;
            }

            BenchHud.Show();
            yield return Rig.ToBench(Bench.DeviceCenter, job.device == "pc");
        }

        public void BenchPowerSuccess()
        {
            if (Phase != Phase.Bench || benchSuccessHandled) return;
            benchSuccessHandled = true;

            var job = State.ActiveJob;
            if (job != null)
            {
                State.FinishJob(job);
                if (job.customerId == "laura") State.TutorialDone = true;
                if (job.customerId == "pakwira")
                {
                    // He has been served; do not schedule him again this day even
                    // if the player waits before collecting the payment.
                    State.PakWiraDone = true;
                    pakWiraScheduled = true;
                }
            }

            Hud.Toast("Perangkat menyala! Ambil bayaran di kasir.");
            Hud.SetTask("Klik kasir untuk menerima pembayaran.");
            StartCoroutine(CompleteBenchRoutine());
        }

        private IEnumerator CompleteBenchRoutine()
        {
            yield return new WaitForSecondsRealtime(1.3f);
            LeaveBench(true);
        }

        public void LeaveBench(bool completed)
        {
            if (Phase != Phase.Bench) return;
            BenchHud.Hide();
            Bench.Exit();

            Phase = Phase.Shop;
            Room.Interactive = true;
            Room.SetWorldLabelsVisible(true);
            Hud.SetVisible(true);
            Hud.ShowCloseShop(true);
            Hud.SetTooltip(null);
            Hud.Refresh(State, Clock);
            ResumeShopClock();
            StartCoroutine(Rig.ToShop(0.6f));

            if (completed)
            {
                if (AudioManager.I != null) AudioManager.I.Sfx("SFX/shop/counter_knock", 0.7f);
                if (State.QueuedJobs.Count > 0)
                    Hud.Toast(State.QueuedJobs.Count + " perangkat menunggu. Klik meja kerja setelah dibayar.");
            }
            else
            {
                Hud.SetTask(TaskForJob());
                Hud.Toast("Pekerjaan ditunda — klik meja untuk lanjut.");
            }

            if (pendingDayEnd) StartCoroutine(EndDayAfterDelay());
        }

        private IEnumerator EndDayAfterDelay()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            if (pendingDayEnd) EndDayInternal(true);
        }

        // ---------------- Browser ----------------

        public void OpenBrowser()
        {
            if (Phase != Phase.Shop) return;
            Phase = Phase.Browser;
            Clock.Running = false;
            Room.Interactive = false;
            Room.SetTooltip(null);
            Hud.ShowCloseShop(false);
            Browser.Open(this);
        }

        public void CloseBrowser()
        {
            if (Phase != Phase.Browser) return;
            Browser.Close();
            Phase = Phase.Shop;
            Room.Interactive = true;
            Hud.ShowCloseShop(true);
            ResumeShopClock();
            Hud.SetTask(NextTask());
            MaybeSchedulePakWira();
            StartEndlessTimer();
            if (pendingDayEnd) StartCoroutine(EndDayAfterDelay());
        }

        // ---------------- Time / end of day ----------------

        private void OnNight()
        {
            nightReached = true;
            Room.SetNight(true);
            if (AudioManager.I != null) AudioManager.I.Music("Music/theme_night_loop");
            Hud.Toast("Malam tiba. Toko buka sampai pukul 21:00.");
        }

        /// <summary>Legacy 20:00 signal — no longer stops the endless day.</summary>
        private void OnDayEnded()
        {
        }

        private void OnNewDay()
        {
            State.AdvanceDay();
            ResetDayFlags();
            SaveSystem.Save(State, Clock.Minute);
            Room.SetNight(false);
            Hud.Toast("Hari " + State.Day + " dimulai. " + State.JobsCompleted + " servis selesai sejauh ini.");
            Hud.Refresh(State, Clock);
        }

        private void ApplyAutoShutter()
        {
            float hour = Clock.Hour;
            if (DayFlowRules.ShouldAutoClose(hour) && State.ShutterOpen)
            {
                State.ShutterOpen = false;
                Room.SetShutter(true);
                Hud.Toast("Pukul 21:00 — tirai ditutup. Pekerjaan yang berjalan tetap boleh diselesaikan.");
            }
            else if (DayFlowRules.ShouldAutoOpen(hour) && !State.ShutterOpen &&
                     (State.Day > 1 || State.TutorialDone))
            {
                State.ShutterOpen = true;
                Room.SetShutter(false);
                Clock.Running = true;
                Hud.Toast("Pukul 06:00 — toko dibuka.");
                Hud.SetTask(NextTask());
            }
        }

        public void OnCloseShopClick()
        {
            if (Phase != Phase.Shop) return;
            if (State.ActiveJob != null)
            {
                Hud.Toast("Selesaikan servis yang sedang dikerjakan dulu.");
                return;
            }
            State.ShutterOpen = false;
            Room.SetShutter(true);
            Hud.Toast("Toko ditutup. Buka lagi tirai saat pelanggan datang.");
            SaveSystem.Save(State, Clock.Minute);
        }

        /// <summary>Ends the day now (manual button).</summary>
        public void EndDay()
        {
            RequestEndDay(false);
        }

        private void RequestEndDay(bool auto)
        {
            if (Phase == Phase.DayEnd) return;
            if (Phase == Phase.Bench || State.ActiveJob != null)
            {
                pendingDayEnd = true;
                Hud.Toast("Pukul 20:00 — selesaikan servis dulu, lalu hari ditutup.");
                return;
            }
            if (Phase == Phase.Dialog || Phase == Phase.Browser)
            {
                pendingDayEnd = true;
                return;
            }
            EndDayInternal(auto);
        }

        private void EndDayInternal(bool auto)
        {
            if (Phase == Phase.DayEnd) return;
            pendingDayEnd = false;
            Phase = Phase.DayEnd;
            paused = false;
            Clock.Running = false;
            if (AudioManager.I != null)
            {
                AudioManager.I.StopAllLoops();
                AudioManager.I.Sfx("SFX/shop/clock_alarm_beep", 0.7f);
                AudioManager.I.Sfx("Music/jingle_day_end", 0.9f);
            }
            Room.Interactive = false;
            Hud.ShowCloseShop(false);

            SaveSystem.Save(State, Clock.Minute);
            Overlay.DaySummary(State, NextDay);

            if (auto && AutoAdvanceDays)
                StartCoroutine(AutoAdvanceRoutine());
        }

        private IEnumerator AutoAdvanceRoutine()
        {
            autoAdvanceActive = true;
            yield return new WaitForSecondsRealtime(6f);
            if (!autoAdvanceActive) yield break;
            autoAdvanceActive = false;
            NextDay();
        }

        public void NextDay()
        {
            autoAdvanceActive = false;
            State.AdvanceDay();
            Clock.Reset();
            ResetDayFlags();
            if (State.Day >= 2) State.EndlessUnlocked = true;
            SaveSystem.Save(State, Clock.Minute);

            Room.SetNight(false);
            Room.SetShutter(true, true);
            Room.ShowParcel(State.Pending.Count > 0);
            Room.Interactive = false;

            Hud.SetVisible(true);
            Hud.ShowCloseShop(false);
            Hud.Refresh(State, Clock);

            if (AudioManager.I != null) AudioManager.I.Music("Music/theme_main_loop");
            StartCoroutine(NextDayRoutine());
        }

        private IEnumerator NextDayRoutine()
        {
            Overlay.Fade(true, 0.35f);
            yield return new WaitForSecondsRealtime(0.45f);
            Phase = Phase.DayEnd;
            yield return Overlay.DayCard(State.Day, GameClock.Weekday(State.Day) + ", 10:00");
            Overlay.Fade(false, 0.5f);
            yield return new WaitForSecondsRealtime(0.15f);

            Phase = Phase.Shop;
            Room.Interactive = true;
            Hud.ShowCloseShop(true);
            Hud.SetTask("Buka tirai toko");

            if (State.QueuedJobs.Count > 0)
                Hud.Toast(State.QueuedJobs.Count + " perangkat masih menunggu di antrean.");
            if (State.Pending.Count > 0)
                Hud.Toast("Ada kiriman di meja. Klik untuk membuka.");
            if (State.UnpaidJob != null)
                Hud.Toast("Masih ada pembayaran menunggu di kasir.");
        }

        // ---------------- Pause / save ----------------

        private void ShowPause()
        {
            if (paused) return;
            paused = true;
            wasRunningBeforePause = Clock.Running;
            Clock.Running = false;
            Overlay.Pause(Resume, SaveAndQuit);
        }

        private void Resume()
        {
            paused = false;
            if (Overlay != null) Overlay.ClearModals();
            Clock.Running = wasRunningBeforePause;
        }

        public void SaveAndQuit()
        {
            SaveSystem.Save(State, Clock.Minute);
#if UNITY_EDITOR
            paused = false;
            if (Overlay != null) Overlay.ClearModals();
            EnterTitle();
#else
            Application.Quit();
#endif
        }

        // ---------------- Update ----------------

        private void Update()
        {
            if (Clock != null)
            {
                float dt = Time.deltaTime;
                if (Phase == Phase.Bench) dt *= 0.55f;
                Clock.Tick(dt);
            }
            if (Room != null) Room.TickBackdrop(Clock != null ? Clock.Hour : 10f, Time.deltaTime);

            if (Phase == Phase.Shop)
            {
                if (paused)
                {
                    if (Input.GetKeyDown(KeyCode.Escape)) Resume();
                }
                else if (Input.GetKeyDown(KeyCode.Escape) && !Overlay.HasModal)
                {
                    ShowPause();
                }

                if (!paused && !Overlay.HasModal)
                {
                    ApplyAutoShutter();
                    TickQueueArrivals(Time.deltaTime);

                    // Scripted customers take priority; they are retried if an
                    // earlier arrival was interrupted by the browser or a menu.
                    if (State.ShutterOpen && State.Day == 1 && !State.TutorialDone && !lauraScheduled)
                        ScheduleLaura();
                    MaybeSchedulePakWira();

                    if (State.ShutterOpen && State.ActiveJob == null && !arrivalPending &&
                        DayFlowRules.CanArrive(Clock.Hour))
                    {
                        bool haveWork = State.UnpaidJob != null || State.QueuedJobs.Count > 0;
                        dryTimer = haveWork ? 0f : dryTimer + Time.deltaTime;
                        float rate = ArrivalSchedule.RateAtHour(Clock.Hour);
                        if ((!haveWork && dryTimer >= 45f) ||
                            ArrivalSchedule.ShouldSpawn(rate, Time.deltaTime, rng))
                            SpawnEndlessCustomer();
                    }
                    else
                    {
                        dryTimer = 0f;
                    }
                }
            }
            else if (Phase == Phase.Bench)
            {
                TickQueueArrivals(Time.deltaTime);
                if (benchInputLock > 0f) benchInputLock -= Time.deltaTime;
                if (Input.GetKeyDown(KeyCode.Escape) &&
                    BenchInputGuard.CanLeave(benchInputLock, benchSuccessHandled))
                    LeaveBench(false);
            }
            else if (Phase == Phase.Browser)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CloseBrowser();
            }
        }

        /// <summary>
        /// While a device is on the bench there is a small chance another
        /// customer walks in and leaves their device in the queue.
        /// </summary>
        private void TickQueueArrivals(float dt)
        {
            if (!State.ShutterOpen) return;
            if (State.ActiveJob == null) return;
            if (State.QueuedJobs.Count >= GameState.MaxQueue) return;
            if (!DayFlowRules.CanArrive(Clock.Hour)) return;

            float rate = ArrivalSchedule.RateAtHour(Clock.Hour) * 0.35f;
            if (ArrivalSchedule.ShouldSpawn(rate, dt, rng)) TryQueueWalkIn();
        }

        private void TryQueueWalkIn()
        {
            if (State.QueuedJobs.Count >= GameState.MaxQueue) return;
            if (State.Day == 1 && !State.TutorialDone) return;
            if (State.Day == 2 && State.HasLicense("pc") && !State.PakWiraDone) return;

            var def = RandomCustomer.Next(rng, State.HasLicense("pc"), State.Day);
            var job = RandomCustomer.MakeJob(def, State);
            if (!State.EnqueueJob(job)) return;

            if (AudioManager.I != null) AudioManager.I.Sfx("SFX/shop/door_bell", 0.8f);
            string msg = def.name + " menitipkan " + (job.device == "pc" ? "PC" : "laptop") +
                         ". Antrean " + State.QueuedJobs.Count + "/" + GameState.MaxQueue + ".";
            if (Phase == Phase.Bench && BenchHud != null) BenchHud.Notify(msg);
            else Hud.Toast(msg);
        }

        // ---------------- Helpers ----------------

        private void ResumeShopClock()
        {
            if (Clock == null) return;
            Clock.Running = State != null && (State.ShutterOpen || nightReached) && !paused;
        }

        private void ResetDayFlags()
        {
            lauraScheduled = State.TutorialDone;
            pakWiraScheduled = State.PakWiraDone;
            pakWiraWarned = false;
            benchSuccessHandled = false;
            nightReached = false;
            arrivalPending = false;
            pendingDayEnd = false;
            autoAdvanceActive = false;
            endlessTimer = -1f;
            queueTimer = -1f;
            nextJobTimer = -1f;
            dryTimer = 0f;
        }

        /// <summary>Compatibility hook — arrivals now come from ArrivalSchedule.</summary>
        private void StartEndlessTimer()
        {
        }

        private string TaskForJob()
        {
            var j = State.ActiveJob;
            if (j == null) return NextTask();
            return (j.device == "pc" ? "Servis PC" : "Servis Laptop") + " (" +
                   RepairModel.FaultLabel(j.device, j.fault) + ") — klik meja kerja";
        }

        private string NextTask()
        {
            if (State.ActiveJob != null) return TaskForJob();
            if (State.UnpaidJob != null) return "Klik kasir untuk menerima pembayaran";
            if (State.QueuedJobs.Count > 0)
                return State.QueuedJobs.Count + " perangkat antre — klik meja kerja";
            if (nightReached) return "Tutup toko untuk mengakhiri hari";
            if (State.Day == 1 && !State.TutorialDone) return "Tunggu pelanggan pertama...";
            if (State.Day == 1 && !State.HasLicense("pc")) return "Beli Lisensi PC di komputer (klik CRT)";
            if (!State.ShutterOpen) return "Buka tirai toko";
            return "Tunggu pelanggan, belanja, atau tutup toko";
        }
    }
}
