using System;
using System.Collections.Generic;
using UnityEngine;

namespace Restory
{
    [Serializable]
    public class DeliveryEntry
    {
        public string itemId;
        public int amount = 1;
    }

    public class PartPlacement
    {
        public string id;
        public Vector3 pos;
        public Quaternion rot;
    }

    public class RepairJob
    {
        public string device;   // "laptop" | "pc"
        public string fault;    // "battery_dead" | "dust_clog" | "ram_dead"
        public string customerId;
        public int reward;
        public int tip;
        public bool hintUsed;
        public bool fixedDevice;
        public bool paid;
        public bool suppliedBattery;
        public bool pasteApplied;

        public bool HasPlacement;
        public Vector3 DevicePos;
        public Quaternion DeviceRot = Quaternion.identity;
        public readonly List<PartPlacement> Parts = new List<PartPlacement>();

        public int Payment
        {
            get
            {
                int p = reward + tip;
                if (pasteApplied) p += 20000;
                if (hintUsed) p -= Content.HintCost;
                if (suppliedBattery) p -= 90000;
                return Math.Max(0, p);
            }
        }

        public string Title
        {
            get
            {
                if (device == "pc") return "Servis PC — " + RepairModel.FaultLabel(device, fault);
                return "Servis Laptop — " + RepairModel.FaultLabel(device, fault);
            }
        }
    }

    public class GameState
    {
        public int Money = 1_200_000;
        public int Day = 1;
        public int Reputation = 3;
        public int DusterCharge = 100;

        public HashSet<string> Licenses = new HashSet<string>();
        public Dictionary<string, int> Inventory = new Dictionary<string, int>();
        public List<DeliveryEntry> Pending = new List<DeliveryEntry>();

        public RepairJob ActiveJob;
        public RepairJob UnpaidJob;
        public List<RepairJob> QueuedJobs = new List<RepairJob>();

        public const int MaxQueue = 3;

        public bool TutorialDone;
        public bool PakWiraDone;
        public bool EndlessUnlocked;
        public bool ShutterOpen;

        public int JobsCompleted;
        public int TodayIncome;
        public int TodayExpense;

        public event Action Changed;

        public void Raise() { Changed?.Invoke(); }

        public void ResetNewGame()
        {
            Money = 1_200_000;
            Day = 1;
            Reputation = 3;
            DusterCharge = 100;
            Licenses = new HashSet<string>();
            Inventory = new Dictionary<string, int>();
            Pending = new List<DeliveryEntry>();
            ActiveJob = null;
            UnpaidJob = null;
            QueuedJobs = new List<RepairJob>();
            TutorialDone = false;
            PakWiraDone = false;
            EndlessUnlocked = false;
            ShutterOpen = false;
            JobsCompleted = 0;
            TodayIncome = 0;
            TodayExpense = 0;
            Inventory["battery"] = 1;
            Inventory["paste"] = 1;
            Inventory["tool_screwdriver"] = 1;
            Inventory["tool_brush"] = 1;
            Raise();
        }

        public bool HasLicense(string id)
        {
            return !string.IsNullOrEmpty(id) && Licenses.Contains(id);
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0) return false;
            if (Money < amount) return false;
            Money -= amount;
            TodayExpense += amount;
            Raise();
            return true;
        }

        public void AddMoney(int amount, bool income = true)
        {
            if (amount == 0) return;
            Money += amount;
            if (income) TodayIncome += amount;
            Raise();
        }

        public int Count(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            int n;
            return Inventory.TryGetValue(id, out n) ? n : 0;
        }

        public void AddItem(string id, int n = 1)
        {
            if (string.IsNullOrEmpty(id) || n <= 0) return;
            Inventory[id] = Count(id) + n;
            Raise();
        }

        public bool ConsumeItem(string id, int n = 1)
        {
            if (Count(id) < n) return false;
            Inventory[id] = Count(id) - n;
            Raise();
            return true;
        }

        public bool Purchase(ShopItem item)
        {
            if (item == null || item.locked) return false;
            if (item.category == "license" && HasLicense(item.licenseId)) return false;
            if (Money < item.price) return false;
            Money -= item.price;
            TodayExpense += item.price;
            if (item.category == "license")
            {
                if (!string.IsNullOrEmpty(item.licenseId)) Licenses.Add(item.licenseId);
            }
            else
            {
                Pending.Add(new DeliveryEntry { itemId = item.id, amount = 1 });
            }
            Raise();
            return true;
        }

        public void DeliverPending()
        {
            foreach (var entry in Pending)
            {
                if (entry == null) continue;
                if (entry.itemId == "duster_refill") DusterCharge = 100;
                else AddItem(ToolRules.ShopItemToInventory(entry.itemId), entry.amount);
            }
            Pending.Clear();
            Raise();
        }

        public void StartJob(RepairJob job)
        {
            ActiveJob = job;
            Raise();
        }

        /// <summary>Adds a walk-in device to the work queue. Returns false when full.</summary>
        public bool EnqueueJob(RepairJob job)
        {
            if (job == null) return false;
            if (QueuedJobs.Count >= MaxQueue) return false;
            QueuedJobs.Add(job);
            Raise();
            return true;
        }

        public RepairJob TakeQueuedJob()
        {
            if (QueuedJobs.Count == 0) return null;
            var job = QueuedJobs[0];
            QueuedJobs.RemoveAt(0);
            Raise();
            return job;
        }

        public void FinishJob(RepairJob job)
        {
            if (job == null) return;
            job.fixedDevice = true;
            ActiveJob = null;
            UnpaidJob = job;
            Raise();
        }

        public void CollectPayment()
        {
            if (UnpaidJob == null) return;
            int p = UnpaidJob.Payment;
            Money += p;
            TodayIncome += p;
            JobsCompleted++;
            UnpaidJob.paid = true;
            UnpaidJob = null;
            Raise();
        }

        /// <summary>Test helper: advance the calendar day without touching unpaid work.</summary>
        public void ResetDayForTest()
        {
            Day++;
            TodayIncome = 0;
            TodayExpense = 0;
            Raise();
        }

        public void AdvanceDay()
        {
            Day++;
            TodayIncome = 0;
            TodayExpense = 0;
            ShutterOpen = false;
            Raise();
        }

        public bool OwnsTool(string id)
        {
            return Count(id) > 0;
        }

        public void CopyFrom(GameState o)
        {
            if (o == null) return;
            Money = o.Money;
            Day = o.Day;
            Reputation = o.Reputation;
            DusterCharge = o.DusterCharge;
            Licenses = new HashSet<string>(o.Licenses);
            Inventory = new Dictionary<string, int>(o.Inventory);
            Pending = new List<DeliveryEntry>();
            foreach (var p in o.Pending)
                Pending.Add(new DeliveryEntry { itemId = p.itemId, amount = p.amount });
            ActiveJob = o.ActiveJob;
            UnpaidJob = o.UnpaidJob;
            QueuedJobs = new List<RepairJob>(o.QueuedJobs);
            TutorialDone = o.TutorialDone;
            PakWiraDone = o.PakWiraDone;
            EndlessUnlocked = o.EndlessUnlocked;
            ShutterOpen = o.ShutterOpen;
            JobsCompleted = o.JobsCompleted;
            TodayIncome = o.TodayIncome;
            TodayExpense = o.TodayExpense;
            Raise();
        }
    }
}
