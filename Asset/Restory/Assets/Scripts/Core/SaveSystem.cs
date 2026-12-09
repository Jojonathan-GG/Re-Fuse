using System;
using System.Collections.Generic;
using UnityEngine;

namespace Restory
{
    [Serializable]
    public class JobDto
    {
        public string device;
        public string fault;
        public string customerId;
        public int reward;
        public int tip;
        public bool hintUsed;
        public bool fixedDevice;
        public bool paid;
        public bool suppliedBattery;
        public bool pasteApplied;

        public static JobDto From(RepairJob j)
        {
            if (j == null) return null;
            return new JobDto
            {
                device = j.device,
                fault = j.fault,
                customerId = j.customerId,
                reward = j.reward,
                tip = j.tip,
                hintUsed = j.hintUsed,
                fixedDevice = j.fixedDevice,
                paid = j.paid,
                suppliedBattery = j.suppliedBattery,
                pasteApplied = j.pasteApplied
            };
        }

        public RepairJob ToJob()
        {
            return new RepairJob
            {
                device = device,
                fault = fault,
                customerId = customerId,
                reward = reward,
                tip = tip,
                hintUsed = hintUsed,
                fixedDevice = fixedDevice,
                paid = paid,
                suppliedBattery = suppliedBattery,
                pasteApplied = pasteApplied
            };
        }
    }

    [Serializable]
    public class SaveDto
    {
        public int money;
        public int day;
        public int reputation;
        public int dusterCharge;
        public int jobsCompleted;
        public int todayIncome;
        public int todayExpense;
        public int minute;

        public bool tutorialDone;
        public bool pakWiraDone;
        public bool endlessUnlocked;
        public bool shutterOpen;

        public List<string> licenses = new List<string>();
        public List<string> invKeys = new List<string>();
        public List<int> invValues = new List<int>();
        public List<string> pendingKeys = new List<string>();
        public List<int> pendingValues = new List<int>();

        public bool hasActive;
        public JobDto active;
        public bool hasUnpaid;
        public JobDto unpaid;
        public List<JobDto> queued = new List<JobDto>();
    }

    public static class SaveSystem
    {
        private const string Key = "restory_save_v1";

        public static bool HasSave()
        {
            return PlayerPrefs.HasKey(Key) && !string.IsNullOrEmpty(PlayerPrefs.GetString(Key, ""));
        }

        public static void Save(GameState s, int minute)
        {
            var dto = new SaveDto
            {
                money = s.Money,
                day = s.Day,
                reputation = s.Reputation,
                dusterCharge = s.DusterCharge,
                jobsCompleted = s.JobsCompleted,
                todayIncome = s.TodayIncome,
                todayExpense = s.TodayExpense,
                minute = minute,
                tutorialDone = s.TutorialDone,
                pakWiraDone = s.PakWiraDone,
                endlessUnlocked = s.EndlessUnlocked,
                shutterOpen = s.ShutterOpen,
                hasActive = s.ActiveJob != null,
                active = JobDto.From(s.ActiveJob),
                hasUnpaid = s.UnpaidJob != null,
                unpaid = JobDto.From(s.UnpaidJob)
            };

            foreach (var lic in s.Licenses) dto.licenses.Add(lic);
            foreach (var kv in s.Inventory)
            {
                dto.invKeys.Add(kv.Key);
                dto.invValues.Add(kv.Value);
            }
            foreach (var p in s.Pending)
            {
                dto.pendingKeys.Add(p.itemId);
                dto.pendingValues.Add(p.amount);
            }
            foreach (var q in s.QueuedJobs)
                dto.queued.Add(JobDto.From(q));

            string json = JsonUtility.ToJson(dto);
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
        }

        public static GameState Load(out int minute)
        {
            minute = GameClock.OpenMinute;
            if (!HasSave()) return null;

            string json = PlayerPrefs.GetString(Key, "");
            SaveDto dto;
            try { dto = JsonUtility.FromJson<SaveDto>(json); }
            catch { return null; }
            if (dto == null) return null;

            var s = new GameState
            {
                Money = dto.money,
                Day = Mathf.Max(1, dto.day),
                Reputation = dto.reputation,
                DusterCharge = dto.dusterCharge,
                JobsCompleted = dto.jobsCompleted,
                TodayIncome = dto.todayIncome,
                TodayExpense = dto.todayExpense,
                TutorialDone = dto.tutorialDone,
                PakWiraDone = dto.pakWiraDone,
                EndlessUnlocked = dto.endlessUnlocked,
                ShutterOpen = dto.shutterOpen,
                Licenses = new HashSet<string>(),
                Inventory = new Dictionary<string, int>(),
                Pending = new List<DeliveryEntry>()
            };

            if (dto.licenses != null)
                foreach (var lic in dto.licenses) s.Licenses.Add(lic);

            if (dto.invKeys != null)
                for (int i = 0; i < dto.invKeys.Count && i < dto.invValues.Count; i++)
                    s.Inventory[dto.invKeys[i]] = dto.invValues[i];

            if (dto.pendingKeys != null)
                for (int i = 0; i < dto.pendingKeys.Count && i < dto.pendingValues.Count; i++)
                    s.Pending.Add(new DeliveryEntry { itemId = dto.pendingKeys[i], amount = dto.pendingValues[i] });

            if (dto.hasActive && dto.active != null) s.ActiveJob = dto.active.ToJob();
            if (dto.hasUnpaid && dto.unpaid != null) s.UnpaidJob = dto.unpaid.ToJob();
            if (dto.queued != null)
                foreach (var q in dto.queued)
                    if (q != null) s.QueuedJobs.Add(q.ToJob());

            minute = Mathf.Clamp(dto.minute, GameClock.OpenMinute, GameClock.CloseMinute);
            return s;
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
