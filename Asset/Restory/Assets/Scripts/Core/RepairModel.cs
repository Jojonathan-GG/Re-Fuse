using System;
using UnityEngine;

namespace Restory
{
    /// <summary>
    /// Pure repair logic for the two device types. No Unity scene dependencies,
    /// so the whole flow can be unit tested in EditMode.
    /// </summary>
    public class RepairModel
    {
        public string Device;
        public string Fault;

        public int ScrewTotal;
        public int ScrewsRemoved;
        public int ScrewsInstalled;
        public bool[] screwRemoved = new bool[0];

        public bool CoverOpen;
        public bool CoverClosed = true;
        public bool CoverOpenedOnce;

        // Service type requirements, derived from the job fault.
        public bool NeedsBatteryReplacement;
        public bool NeedsRamService;
        public bool NeedsCleaning;
        public bool RamRemovalRequired;

        public bool BatteryRemoved;
        public bool BatteryInstalled;

        public float Dirt;
        public bool DustCleaned;

        public int RamNeeded;
        public int RamSeated;
        public int RamRemoved;
        public bool RamReseated;
        private bool[] ramRemoved = new bool[2];
        private bool[] ramInstalled = new bool[2];

        public bool PasteApplied;
        public bool HintUsed;
        public bool Fixed;

        private float screwAccum;

        public static RepairModel Laptop(string fault)
        {
            if (string.IsNullOrEmpty(fault)) fault = "battery_dead";
            bool battery = fault == "battery_dead";
            bool ram = fault == "ram_dead";
            bool clean = fault == "dust_clog";
            if (!battery && !ram && !clean)
            {
                fault = "battery_dead";
                battery = true;
            }

            var m = new RepairModel
            {
                Device = "laptop",
                Fault = fault,
                ScrewTotal = 8,
                NeedsBatteryReplacement = battery,
                NeedsRamService = ram,
                RamRemovalRequired = ram,
                NeedsCleaning = clean,
                Dirt = clean ? 1f : 0f,
                RamNeeded = ram ? 2 : 0,
                CoverClosed = true
            };
            m.screwRemoved = new bool[8];
            m.ramRemoved = new bool[2];
            m.ramInstalled = new bool[2];
            return m;
        }

        public static RepairModel PC(string fault = "dust_clog")
        {
            var m = new RepairModel
            {
                Device = "pc",
                Fault = string.IsNullOrEmpty(fault) ? "dust_clog" : fault,
                ScrewTotal = 2,
                NeedsBatteryReplacement = false,
                NeedsRamService = true,
                RamRemovalRequired = false,
                NeedsCleaning = true,
                Dirt = 1f,
                RamNeeded = 2,
                CoverClosed = true
            };
            m.screwRemoved = new bool[2];
            m.ramRemoved = new bool[2];
            m.ramInstalled = new bool[2];
            return m;
        }

        public static string FaultLabel(string device, string fault)
        {
            switch (fault)
            {
                case "battery_dead": return "Ganti Baterai";
                case "ram_dead": return "Ganti RAM";
                case "dust_clog": return device == "pc" ? "Bersihkan Debu & RAM" : "Bersihkan Debu";
                default: return "Servis";
            }
        }

        public bool RemoveOneScrew()
        {
            if (CoverOpen || ScrewsRemoved >= ScrewTotal) return false;
            if (screwRemoved.Length > ScrewsRemoved) screwRemoved[ScrewsRemoved] = true;
            ScrewsRemoved++;
            return true;
        }

        /// <summary>Accumulates screwdriver work; removes a screw every 0.35 units.</summary>
        public bool WorkScrew(float dt, float speed = 1f)
        {
            if (CoverOpen || ScrewsRemoved >= ScrewTotal) return false;
            screwAccum += Mathf.Max(0f, dt) * Mathf.Max(0f, speed);
            bool removed = false;
            while (screwAccum >= 0.35f && ScrewsRemoved < ScrewTotal)
            {
                screwAccum -= 0.35f;
                RemoveOneScrew();
                removed = true;
            }
            screwAccum = Mathf.Min(screwAccum, 0.35f);
            return removed;
        }

        public bool CanOpenCover()
        {
            return !CoverOpen && ScrewsRemoved >= ScrewTotal;
        }

        public void OpenCover()
        {
            if (!CanOpenCover()) return;
            CoverOpen = true;
            CoverClosed = false;
            CoverOpenedOnce = true;
        }

        public bool CanCloseCover()
        {
            return CoverOpen;
        }

        public void CloseCover()
        {
            if (!CanCloseCover()) return;
            CoverOpen = false;
            CoverClosed = true;
        }

        public bool CanRemoveBattery()
        {
            if (!NeedsBatteryReplacement || !CoverOpen) return false;
            // The battery stays physically removable after it has been replaced.
            return !(BatteryRemoved && !BatteryInstalled);
        }

        public void RemoveBattery()
        {
            if (!CanRemoveBattery()) return;
            BatteryRemoved = true;
            BatteryInstalled = false;
        }

        public bool CanInstallBattery()
        {
            return NeedsBatteryReplacement && CoverOpen && BatteryRemoved && !BatteryInstalled;
        }

        public void InstallBattery()
        {
            if (!CanInstallBattery()) return;
            BatteryInstalled = true;
        }

        public bool CanClean()
        {
            return NeedsCleaning && CoverOpen && Dirt > 0.05f;
        }

        public void Spray(float dt)
        {
            if (!CoverOpen || !NeedsCleaning) return;
            Dirt = Mathf.Max(0f, Dirt - 0.30f * Mathf.Max(0f, dt));
            DustCleaned = Dirt <= 0.05f;
        }

        public void Brush(float dt)
        {
            if (!CoverOpen || !NeedsCleaning) return;
            Dirt = Mathf.Max(0f, Dirt - 0.20f * Mathf.Max(0f, dt));
            DustCleaned = Dirt <= 0.05f;
        }

        public bool CanRemoveRam(int index)
        {
            if (!CoverOpen || !NeedsRamService || !RamRemovalRequired) return false;
            if (index < 0 || index >= 2) return false;
            // Installed replacement RAM can still be pulled out again for tinkering.
            return !(ramRemoved[index] && !ramInstalled[index]);
        }

        public bool RemoveRam(int index)
        {
            if (!CanRemoveRam(index)) return false;
            ramRemoved[index] = true;
            ramInstalled[index] = false;
            RamRemoved = 0;
            RamSeated = 0;
            for (int i = 0; i < 2; i++)
            {
                if (ramRemoved[i]) RamRemoved++;
                if (ramInstalled[i]) RamSeated++;
            }
            RamReseated = RamSeated >= RamNeeded;
            return true;
        }

        public bool CanInstallRam(int index)
        {
            if (!CoverOpen || !NeedsRamService) return false;
            if (index < 0 || index >= 2) return false;
            if (RamRemovalRequired) return ramRemoved[index] && !ramInstalled[index];
            return RamSeated < RamNeeded;
        }

        public bool InstallRam(int index)
        {
            if (!CanInstallRam(index)) return false;
            if (RamRemovalRequired)
            {
                ramInstalled[index] = true;
                int count = 0;
                for (int i = 0; i < 2; i++)
                    if (ramInstalled[i]) count++;
                RamSeated = count;
            }
            else
            {
                RamSeated++;
            }
            RamReseated = RamSeated >= RamNeeded;
            return true;
        }

        public bool IsRamRemoved(int index)
        {
            return index >= 0 && index < 2 && ramRemoved[index];
        }

        public bool IsRamInstalled(int index)
        {
            return index >= 0 && index < 2 && ramInstalled[index];
        }

        public bool CanReseatRam()
        {
            return CoverOpen && NeedsRamService && !RamRemovalRequired && RamSeated < RamNeeded;
        }

        public void ReseatRam()
        {
            if (!CanReseatRam()) return;
            RamSeated++;
            RamReseated = RamSeated >= RamNeeded;
        }

        public bool CanApplyPaste()
        {
            return Device == "pc" && CoverOpen && !PasteApplied;
        }

        public void ApplyPaste()
        {
            if (!CanApplyPaste()) return;
            PasteApplied = true;
        }

        public bool CanInstallScrew()
        {
            return CoverClosed && ScrewsInstalled < ScrewTotal;
        }

        public bool InstallScrew()
        {
            if (!CanInstallScrew()) return false;
            ScrewsInstalled++;
            return true;
        }

        public bool CanPowerTest()
        {
            return CoverClosed && !Fixed;
        }

        public bool PowerTest(out string reason)
        {
            reason = "";
            if (Device == "laptop")
            {
                if (NeedsBatteryReplacement && !BatteryInstalled)
                {
                    reason = "Baterai belum terpasang";
                    return false;
                }
                if (NeedsRamService && !RamReseated)
                {
                    reason = "RAM belum diganti";
                    return false;
                }
                if (NeedsCleaning && Dirt > 0.05f)
                {
                    reason = "Debu masih menempel";
                    return false;
                }
                if (!CoverClosed)
                {
                    reason = "Tutup belum terpasang";
                    return false;
                }
                if (ScrewsInstalled < 4)
                {
                    reason = "Baut belum cukup terpasang";
                    return false;
                }
            }
            else
            {
                if (NeedsCleaning && Dirt > 0.05f)
                {
                    reason = "Debu masih menempel";
                    return false;
                }
                if (NeedsRamService && !RamReseated)
                {
                    reason = "RAM belum di-reseat";
                    return false;
                }
                if (!CoverClosed)
                {
                    reason = "Panel belum terpasang";
                    return false;
                }
                if (ScrewsInstalled < 2)
                {
                    reason = "Baut panel belum terpasang";
                    return false;
                }
            }

            Fixed = true;
            reason = "Perangkat menyala normal";
            return true;
        }

        public bool IsFixed()
        {
            return Fixed;
        }
    }
}
