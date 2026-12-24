using System;
using System.Collections.Generic;

namespace Restory
{
    public static class DirectorRules
    {
        public const float DayOneCustomerDelay = 2f;

        public static bool CanOpenShutter(bool hasActiveJob)
        {
            return !hasActiveJob;
        }

        public static bool ShouldPakWiraArrive(int day, bool hasPcLicense, bool alreadyDone)
        {
            return day >= 2 && !alreadyDone && hasPcLicense;
        }

        public static string RandomDevice(Random r, bool pcUnlocked)
        {
            bool pc = pcUnlocked && r.NextDouble() < 0.5;
            return pc ? "pc" : "laptop";
        }

        /// <summary>
        /// Day one laptop walk-ins stay on the tutorial battery service. Later
        /// days rotate between battery, RAM replacement and cleaning jobs.
        /// </summary>
        public static string RandomFault(Random r, string device, int day)
        {
            if (device == "pc") return "dust_clog";
            if (day <= 1) return "battery_dead";
            int pick = r.Next(0, 3);
            if (pick == 0) return "battery_dead";
            if (pick == 1) return "ram_dead";
            return "dust_clog";
        }
    }

    public static class RandomCustomer
    {
        private static readonly string[] LaptopBatteryRequests =
        {
            "Laptop saya mati total sejak semalam. Kayaknya baterainya sudah habis.",
            "Baterai laptop saya cepat sekali habis, mungkin sudah waktunya diganti."
        };

        private static readonly string[] LaptopRamRequests =
        {
            "Laptop saya sering restart sendiri dan terasa lambat. Mungkin RAM-nya bermasalah?",
            "Kata teman saya RAM laptop ini harus diganti. Bisa dicek?"
        };

        private static readonly string[] LaptopCleaningRequests =
        {
            "Laptop saya cepat panas dan kipasnya berisik. Mungkin berdebu?",
            "Tolong bersihkan laptop saya, debunya sudah tebal sekali."
        };

        private static readonly string[] PcRequests =
        {
            "Komputer di rumah berdebu sekali dan kipasnya berisik.",
            "Tolong bersihkan PC saya sekalian cek RAM-nya."
        };

        private static string RequestFor(Random r, string device, string fault)
        {
            string[] pool;
            if (device == "pc") pool = PcRequests;
            else if (fault == "ram_dead") pool = LaptopRamRequests;
            else if (fault == "dust_clog") pool = LaptopCleaningRequests;
            else pool = LaptopBatteryRequests;
            return pool[r.Next(pool.Length)];
        }

        public static CustomerDef Next(Random r, bool pcUnlocked, int day = 2)
        {
            string device = DirectorRules.RandomDevice(r, pcUnlocked);
            string fault = DirectorRules.RandomFault(r, device, day);
            int reward = 250000 + r.Next(0, 26) * 10000; // 250k..500k
            int tip = r.Next(0, 4) * 10000;

            string name = Content.RandomNames[r.Next(Content.RandomNames.Length)];
            string request = RequestFor(r, device, fault);

            string detail;
            if (device == "pc")
                detail = "Ini PC lama saya. Tolong diperiksa bagian dalamnya ya, Mas.";
            else if (fault == "ram_dead")
                detail = "Kalau memang perlu, ganti saja RAM-nya, Mas.";
            else if (fault == "dust_clog")
                detail = "Tolong dibersihkan sampai bersih ya, Mas.";
            else
                detail = "Ini laptop saya. Kalau bisa hari ini sudah bisa dipakai lagi.";

            var lines = new List<DialogueLine>
            {
                new DialogueLine("Permisi, selamat siang. " + request, 1),
                new DialogueLine(detail, 6),
                new DialogueLine("Berapa lama kira-kira? Saya bisa menunggu di depan.", 3)
            };

            return new CustomerDef
            {
                id = "random_" + name.GetHashCode().ToString(),
                name = name,
                greeting = lines[0].text,
                device = device,
                fault = fault,
                reward = reward,
                tip = tip,
                lines = lines.ToArray()
            };
        }

        public static RepairJob MakeJob(CustomerDef def, GameState state)
        {
            var job = new RepairJob
            {
                device = def.device,
                fault = def.fault,
                customerId = def.id,
                reward = def.reward,
                tip = def.tip
            };

            if (def.device == "laptop" && def.fault == "battery_dead" && state.Count("battery") <= 0)
                job.suppliedBattery = true;

            return job;
        }
    }
}
