using System;
using System.Collections.Generic;
using UnityEngine;

namespace Restory
{
    public class RepairDevice : MonoBehaviour
    {
        public RepairModel Model;
        public bool IsPc;
        public GameObject Instance;

        public Transform[] Screws = new Transform[0];
        public Transform Cover;
        public Transform Battery;
        public Transform Ram1;
        public Transform Ram2;
        public Renderer[] Dust = new Renderer[0];

        private Vector3 coverHome;
        private Vector3 coverSeat;
        private Vector3 batteryHome;
        private Vector3 batteryPark;
        private Vector3 coverPoint;
        private Vector3 batteryPoint;
        private Vector3 ramPoint0;
        private Vector3 ramPoint1;
        private Vector3 dustPoint;
        private Vector3 powerPoint;
        private bool bound;

        private Vector3[] screwHomePos = new Vector3[0];
        private Vector3[] screwHomeLocal = new Vector3[0];
        private Transform modelRoot;
        private Vector3 coverHomeLocal, coverSeatLocal, batteryHomeLocal, batteryParkLocal;
        private Vector3 ramPoint0Local, ramPoint1Local;
        private Vector3 ramRootHome0Local, ramRootHome1Local;
        private Vector3 ramPark0Local, ramPark1Local;
        private Quaternion[] screwHomeRot = new Quaternion[0];
        private Vector3 trayPoint;
        private bool hasTray;
        private int screwAnims;

        public void Bind(RepairModel model, GameObject instance, bool isPc)
        {
            Model = model;
            Instance = instance;
            IsPc = isPc;
            modelRoot = instance.transform;

            if (isPc)
            {
                Screws = CollectPrefix(instance.transform, "Screw_panel_");
                Cover = FindDeep(instance.transform, "Side_Panel_L");
                Ram1 = FindDeep(instance.transform, "RAM_1");
                Ram2 = FindDeep(instance.transform, "RAM_2");
            }
            else
            {
                Screws = CollectPrefix(instance.transform, "Screw_cover_");
                Cover = FindDeep(instance.transform, "Bottom_Cover");
                Battery = FindDeep(instance.transform, "Battery");
                Ram1 = FindDeep(instance.transform, "RAM_1");
                Ram2 = FindDeep(instance.transform, "RAM_2");
            }

            if (Battery != null)
            {
                batteryHome = Battery.position;
                batteryPark = batteryHome + new Vector3(-0.30f, 0f, 0.14f);
                batteryPoint = CenterOf(Battery);
                batteryHomeLocal = modelRoot.InverseTransformPoint(batteryHome);
                batteryParkLocal = modelRoot.InverseTransformPoint(batteryPark);
            }
            if (Cover != null)
            {
                coverHome = Cover.position;
                coverPoint = CenterOf(Cover);
                if (IsPc) SnapPcPanelFlush(instance);
                // A 2 mm seat offset avoids z-fighting between the removable
                // cover and the device shell (the source of the flicker).
                var centre = WorldBounds.center;
                Vector3 outward = coverPoint - centre;
                if (outward.sqrMagnitude < 0.0001f) outward = Vector3.down;
                coverSeat = coverHome + outward.normalized * 0.0022f;
                coverHomeLocal = modelRoot.InverseTransformPoint(coverHome);
                coverSeatLocal = modelRoot.InverseTransformPoint(coverSeat);
                foreach (var r in Cover.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (Ram1 != null)
            {
                ramPoint0 = CenterOf(Ram1);
                ramPoint0Local = modelRoot.InverseTransformPoint(ramPoint0);
                ramRootHome0Local = modelRoot.InverseTransformPoint(Ram1.position);
                Vector3 park = Ram1.position + new Vector3(-0.18f, 0f, 0.14f);
                ramPark0Local = modelRoot.InverseTransformPoint(park);
            }
            if (Ram2 != null)
            {
                ramPoint1 = CenterOf(Ram2);
                ramPoint1Local = modelRoot.InverseTransformPoint(ramPoint1);
                ramRootHome1Local = modelRoot.InverseTransformPoint(Ram2.position);
                Vector3 park = Ram2.position + new Vector3(-0.27f, 0f, 0.10f);
                ramPark1Local = modelRoot.InverseTransformPoint(park);
            }

            screwHomePos = new Vector3[Screws.Length];
            screwHomeLocal = new Vector3[Screws.Length];
            screwHomeRot = new Quaternion[Screws.Length];
            for (int i = 0; i < Screws.Length; i++)
            {
                if (Screws[i] == null) continue;
                screwHomePos[i] = Screws[i].position;
                screwHomeLocal[i] = modelRoot.InverseTransformPoint(screwHomePos[i]);
                screwHomeRot[i] = Screws[i].rotation;
                foreach (var r in Screws[i].GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var dustList = new List<Renderer>();
            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.IndexOf("Dust", StringComparison.OrdinalIgnoreCase) >= 0)
                    dustList.Add(r);
            }
            Dust = dustList.ToArray();

            var startBounds = WorldBounds;
            dustPoint = new Vector3(startBounds.center.x, startBounds.max.y + 0.02f, startBounds.center.z);
            powerPoint = new Vector3(startBounds.max.x + 0.03f, startBounds.center.y, startBounds.center.z);

            bound = true;
            ApplyAll();
        }

        /// <summary>
        /// The PC asset stores its removable side panel exploded 0.25 m along
        /// local X for display. Local X=0 is the assembled position.
        /// </summary>
        private void SnapPcPanelFlush(GameObject instance)
        {
            Vector3 lp = Cover.localPosition;
            lp.x = 0f;
            Cover.localPosition = lp;
            coverHome = Cover.position;
            coverPoint = CenterOf(Cover);
        }

        private static Transform[] CollectPrefix(Transform root, string prefix)
        {
            var list = new List<Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith(prefix, StringComparison.Ordinal))
                    list.Add(t);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list.ToArray();
        }

        private static Vector3 CenterOf(Transform t)
        {
            if (t == null) return Vector3.zero;
            var renderers = t.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return t.position;
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b.center;
        }

        public static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        public Vector3 ScrewPoint(int i)
        {
            if (i >= 0 && i < Screws.Length && Screws[i] != null) return Screws[i].position;
            return transform.position;
        }

        public Vector3 CoverPoint
        {
            get { return Cover != null ? coverPoint : transform.position; }
        }

        public Vector3 BatteryPoint
        {
            get { return Battery != null ? batteryPoint : transform.position; }
        }

        public Vector3 RamPoint(int index)
        {
            if (index == 0) return Ram1 != null ? ramPoint0 : transform.position;
            return Ram2 != null ? ramPoint1 : transform.position;
        }

        public Vector3 DustPoint
        {
            get { return dustPoint; }
        }

        public Vector3 PowerPoint
        {
            get { return powerPoint; }
        }

        public Bounds WorldBounds
        {
            get
            {
                var renderers = GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) return new Bounds(transform.position, Vector3.one * 0.2f);
                var b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    if (!renderers[i].enabled) continue;
                    b.Encapsulate(renderers[i].bounds);
                }
                return b;
            }
        }

        public Vector3 TrayPoint { get { return trayPoint; } }

        public void SetTray(Vector3 point)
        {
            trayPoint = point;
            hasTray = true;
            ApplyAll();
        }

        private Vector3 TraySlot(int index)
        {
            return ScrewPlacements.TraySlot(index, trayPoint);
        }

        public Vector3 BatteryHome { get { return W(batteryHomeLocal); } }
        public Vector3 BatteryPark { get { return W(batteryParkLocal); } }
        public Vector3 RamHome(int index) { return W(index == 0 ? ramPoint0Local : ramPoint1Local); }
        public Vector3 CoverSocket { get { return W(coverSeatLocal); } }

        private Vector3 W(Vector3 local)
        {
            return modelRoot != null ? modelRoot.TransformPoint(local) : local;
        }

        public Vector3 ScrewHome(int index)
        {
            return index >= 0 && index < screwHomeLocal.Length ? W(screwHomeLocal[index]) : transform.position;
        }

        public int IndexOf(Transform screw)
        {
            for (int i = 0; i < Screws.Length; i++)
                if (Screws[i] == screw) return i;
            return -1;
        }

        public void ApplyAll()
        {
            if (Model == null || !bound) return;

            // A screw is parked in the tray once removed and returns to its
            // home position after it is re-installed. While an animation is
            // running its positions are owned by the coroutine.
            for (int i = 0; i < Screws.Length; i++)
            {
                if (Screws[i] == null) continue;
                bool atHome = i >= Model.ScrewsRemoved || i < Model.ScrewsInstalled;
                Screws[i].gameObject.SetActive(true);
                if (screwAnims > 0) continue;
                if (atHome || !hasTray)
                {
                    Screws[i].position = W(screwHomeLocal[i]);
                    Screws[i].rotation = screwHomeRot[i];
                }
                else
                {
                    Screws[i].position = TraySlot(i);
                    Screws[i].rotation = screwHomeRot[i];
                }
            }

            if (Cover != null)
            {
                // Lift the lid/panel up and aside so it does not hide the parts
                // underneath from the overhead workbench camera.
                Vector3 aside = Model.CoverOpen
                    ? (IsPc ? new Vector3(0.34f, 0.22f, 0f) : new Vector3(0.28f, 0.20f, 0.02f))
                    : Vector3.zero;
                Cover.position = Model.CoverOpen
                    ? W(coverHomeLocal) + modelRoot.TransformDirection(aside)
                    : W(coverSeatLocal);
            }

            if (Battery != null)
            {
                bool parked = Model.BatteryRemoved && !Model.BatteryInstalled;
                Battery.gameObject.SetActive(true);
                Battery.position = parked ? W(batteryParkLocal) : W(batteryHomeLocal);
            }

            if (Model.NeedsRamService && Model.RamRemovalRequired)
            {
                ApplyRamSlot(Ram1, 0, ramRootHome0Local, ramPark0Local);
                ApplyRamSlot(Ram2, 1, ramRootHome1Local, ramPark1Local);
            }

            ApplyDust(Model.Dirt);
        }

        private void ApplyRamSlot(Transform ram, int index, Vector3 homeLocal, Vector3 parkLocal)
        {
            if (ram == null) return;
            bool removed = Model.IsRamRemoved(index);
            bool installed = Model.IsRamInstalled(index);
            if (removed && !installed) ram.position = W(parkLocal);
            else ram.position = W(homeLocal);
        }

        public void ApplyDust(float dirt)
        {
            if (Dust == null || Dust.Length == 0) return;
            int visible = Mathf.CeilToInt(Mathf.Clamp01(dirt) * Dust.Length);
            for (int i = 0; i < Dust.Length; i++)
                if (Dust[i] != null) Dust[i].enabled = i < visible;
        }

        /// <summary>Spins the screw loose, lifts it and drops it into the tray.</summary>
        public void PlayScrewRemoval(int index)
        {
            if (index < 0 || index >= Screws.Length || Screws[index] == null) return;
            StartCoroutine(RemoveScrewRoutine(index));
        }

        private System.Collections.IEnumerator RemoveScrewRoutine(int index)
        {
            screwAnims++;
            ApplyAll();

            var t = Screws[index];
            Vector3 from = t.position;
            Vector3 lift = W(screwHomeLocal[index]) + Vector3.up * 0.11f;
            Vector3 to = TraySlot(index);
            float dur = 0.5f;
            float time = 0f;
            while (time < dur && t != null)
            {
                float dt = Time.deltaTime;
                time += dt;
                float k = Mathf.Clamp01(time / dur);
                Vector3 pos;
                if (k < 0.35f)
                {
                    pos = Vector3.Lerp(from, lift, k / 0.35f);
                }
                else
                {
                    float q = (k - 0.35f) / 0.65f;
                    pos = Vector3.Lerp(lift, to, q) + Vector3.up * Mathf.Sin(q * Mathf.PI) * 0.03f;
                }
                t.position = pos;
                t.Rotate(0f, 900f * dt, 0f, Space.Self);
                yield return null;
            }

            if (t != null)
            {
                t.position = to;
                t.rotation = screwHomeRot[index];
            }
            screwAnims--;
            ApplyAll();
        }

        /// <summary>Flies the installed screws from the tray back into their holes.</summary>
        public void PlayScrewInstall(int count)
        {
            if (count <= 0) return;
            StartCoroutine(InstallScrewRoutine(count));
        }

        private System.Collections.IEnumerator InstallScrewRoutine(int count)
        {
            screwAnims++;
            ApplyAll();

            for (int i = 0; i < count && i < Screws.Length; i++)
            {
                var t = Screws[i];
                if (t == null) continue;
                Vector3 from = TraySlot(i);
                Vector3 to = W(screwHomeLocal[i]);
                float dur = 0.28f;
                float time = 0f;
                while (time < dur && t != null)
                {
                    float dt = Time.deltaTime;
                    time += dt;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / dur));
                    Vector3 pos = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.05f;
                    t.position = pos;
                    t.Rotate(0f, -720f * dt, 0f, Space.Self);
                    yield return null;
                }
                if (t != null)
                {
                    t.position = to;
                    t.rotation = screwHomeRot[i];
                }
                yield return new WaitForSeconds(0.05f);
            }

            screwAnims--;
            ApplyAll();
        }

        /// <summary>Manual install: fly one dragged screw from its current position into its hole.</summary>
        public void PlayScrewInstallOne(int index)
        {
            if (index < 0 || index >= Screws.Length || Screws[index] == null) return;
            StartCoroutine(InstallOneRoutine(index));
        }

        private System.Collections.IEnumerator InstallOneRoutine(int index)
        {
            screwAnims++;
            ApplyAll();

            var t = Screws[index];
            Vector3 from = t.position;
            Vector3 to = W(screwHomeLocal[index]);
            float dur = 0.22f;
            float time = 0f;
            while (time < dur && t != null)
            {
                float dt = Time.deltaTime;
                time += dt;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / dur));
                t.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.035f;
                t.Rotate(0f, -720f * dt, 0f, Space.Self);
                yield return null;
            }
            if (t != null)
            {
                t.position = to;
                t.rotation = screwHomeRot[index];
            }

            screwAnims--;
            ApplyAll();
        }

        public void PulseRam(int index)
        {
            var t = index == 0 ? Ram1 : Ram2;
            if (t == null) return;
            StartCoroutine(Wiggle(t));
        }

        private System.Collections.IEnumerator Wiggle(Transform t)
        {
            Vector3 home = t.localPosition;
            float time = 0f;
            while (time < 0.35f)
            {
                time += Time.deltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(time / 0.35f) * Mathf.PI);
                t.localPosition = home + new Vector3(0.015f * k, 0.02f * k, 0f);
                yield return null;
            }
            t.localPosition = home;
        }
    }
}
