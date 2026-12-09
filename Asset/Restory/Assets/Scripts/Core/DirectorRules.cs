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
    }

    public static class RandomCustomer
    {
        public static CustomerDef Next(Random r, bool pcUnlocked)
        {
            string device = DirectorRules.RandomDevice(r, pcUnlocked);
            string fault = device == "pc" ? "dust_clog" : "battery_dead";
            int reward = 250000 + r.Next(0, 26) * 10000; // 250k..500k
            int tip = r.Next(0, 4) * 10000;

            string name = Content.RandomNames[r.Next(Content.RandomNames.Length)];
            string request = Content.RandomRequests[r.Next(Content.RandomRequests.Length)];

            var lines = new List<DialogueLine>
            {
                new DialogueLine("Permisi, selamat siang. " + request, 1),
                new DialogueLine(device == "pc"
                    ? "Ini PC lama saya. Tolong diperiksa bagian dalamnya ya, Mas."
                    : "Ini laptop saya. Kalau bisa hari ini sudah bisa dipakai lagi.", 6),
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
