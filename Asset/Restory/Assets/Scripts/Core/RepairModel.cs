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

        public bool BatteryRemoved;
        public bool BatteryInstalled;

        public float Dirt = 1f;
        public bool DustCleaned;

        public int RamNeeded = 2;
        public int RamSeated;
        public bool RamReseated;

        public bool PasteApplied;
        public bool HintUsed;
        public bool Fixed;

        private float screwAccum;

        public static RepairModel Laptop(string fault)
        {
            var m = new RepairModel
            {
                Device = "laptop",
                Fault = fault,
                ScrewTotal = 8,
                RamNeeded = 0,
                CoverClosed = true
            };
            m.screwRemoved = new bool[8];
            return m;
        }

        public static RepairModel PC(string fault = "dust_clog")
        {
            var m = new RepairModel
            {
                Device = "pc",
                Fault = fault,
                ScrewTotal = 2,
                RamNeeded = 2,
                CoverClosed = true
            };
            m.screwRemoved = new bool[2];
            return m;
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
            return CoverOpen && !BatteryRemoved;
        }

        public void RemoveBattery()
        {
            if (!CanRemoveBattery()) return;
            BatteryRemoved = true;
            BatteryInstalled = false;
        }

        public bool CanInstallBattery()
        {
            return CoverOpen && BatteryRemoved && !BatteryInstalled;
        }

        public void InstallBattery()
        {
            if (!CanInstallBattery()) return;
            BatteryInstalled = true;
        }

        public bool CanClean()
        {
            return CoverOpen && Dirt > 0.05f;
        }

        public void Spray(float dt)
        {
            if (!CoverOpen) return;
            Dirt = Mathf.Max(0f, Dirt - 0.30f * Mathf.Max(0f, dt));
            DustCleaned = Dirt <= 0.05f;
        }

        public void Brush(float dt)
        {
            if (!CoverOpen) return;
            Dirt = Mathf.Max(0f, Dirt - 0.20f * Mathf.Max(0f, dt));
            DustCleaned = Dirt <= 0.05f;
        }

        public bool CanReseatRam()
        {
            return CoverOpen && RamNeeded > 0 && RamSeated < RamNeeded;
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
                if (!BatteryInstalled)
                {
                    reason = "Baterai belum terpasang";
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
                if (Dirt > 0.05f)
                {
                    reason = "Debu masih menempel";
                    return false;
                }
                if (!RamReseated)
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
