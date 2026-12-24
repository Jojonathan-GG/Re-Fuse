using System;
using System.Collections.Generic;
using UnityEngine;

namespace Restory
{
    /// <summary>
    /// Runtime binding for one physical component that can be detached with
    /// Tangan and placed back onto its home socket.
    /// </summary>
    public class PartBinding
    {
        public string id;
        public string label;
        public Transform transform;
        public Renderer[] renderers;
        public Vector3 homeLocalPos;
        public Quaternion homeLocalRot = Quaternion.identity;
        public Vector3 homeCenterLocal;
        public Vector3 parkLocal;
        public bool detached;
        public bool hasLoose;
        public Vector3 loosePos;
        public Quaternion looseRot = Quaternion.identity;
    }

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

        private const string CoverId = "cover";
        private const string BatteryId = "battery";
        private const string Ram0Id = "ram0";
        private const string Ram1Id = "ram1";

        private readonly List<PartBinding> partBindings = new List<PartBinding>();

        private Vector3 coverHome;
        private Vector3 coverSeat;
        private Vector3 batteryHome;
        private Vector3 batteryPark;
        private Vector3 coverPoint;
        private Vector3 batteryPoint;
        private Vector3 ramPoint0;
        private Vector3 ramPoint1;
        private Vector3 dustPointLocal;
        private Vector3 powerPointLocal;
        private bool bound;

        private Vector3[] screwHomePos = new Vector3[0];
        private Vector3[] screwHomeLocal = new Vector3[0];
        private Transform modelRoot;
        private Vector3 coverHomeLocal, coverSeatLocal, batteryHomeLocal, batteryParkLocal;
        private Vector3 coverPointLocal, batteryPointLocal;
        private Vector3 ramPoint0Local, ramPoint1Local;
        private Vector3 ramRootHome0Local, ramRootHome1Local;
        private Vector3 ramPark0Local, ramPark1Local;
        private Quaternion[] screwHomeRot = new Quaternion[0];
        private Vector3 trayPoint;
        private bool hasTray;
        private int screwAnims;
        private Vector3 topLocalNormal = Vector3.up;
        private Vector3 openLocalNormal = Vector3.left;
        private Quaternion coverFlatWorldRot = Quaternion.identity;
        private Bounds coverBounds;
        private Vector3 coverCenterOffsetWorld = Vector3.zero;
        private Vector3 coverHalfExtents = new Vector3(0.16f, 0.004f, 0.11f);
        private Bounds bodyBounds;
        private Quaternion lastModelRotation = Quaternion.identity;
        private Vector3 lastModelPosition;

        public Rect MatRect = new Rect(-0.625f, -0.13f, 1.25f, 0.62f);
        public float MatTopY = 0.758f;

        public IReadOnlyList<PartBinding> PartBindings { get { return partBindings; } }
        public Bounds BodyBounds { get { return bodyBounds; } }
        public Vector3 TopNormalWorld
        {
            get { return modelRoot != null ? modelRoot.TransformDirection(topLocalNormal).normalized : Vector3.up; }
        }
        public Vector3 OpenNormalWorld
        {
            get { return modelRoot != null ? modelRoot.TransformDirection(openLocalNormal).normalized : Vector3.left; }
        }
        public Vector3 SideNormalWorld { get { return IsPc ? OpenNormalWorld : TopNormalWorld; } }

        public void Bind(RepairModel model, GameObject instance, bool isPc)
        {
            Model = model;
            Instance = instance;
            IsPc = isPc;
            modelRoot = instance.transform;
            partBindings.Clear();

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
                batteryPointLocal = modelRoot.InverseTransformPoint(batteryPoint);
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
                coverPointLocal = modelRoot.InverseTransformPoint(coverPoint);
                coverFlatWorldRot = Cover.rotation;
                coverCenterOffsetWorld = coverPoint - coverHome;
                Bounds cb = BoundsOf(Cover.GetComponentsInChildren<Renderer>(true));
                coverBounds = cb;
                if (cb.size.sqrMagnitude > 0f) coverHalfExtents = cb.extents;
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

            // The source PC asset has its casing screws parked between the
            // exploded panel and the case, which leaves them hovering above the
            // closed panel. Seat them on the panel surface before caching home.
            if (IsPc && Cover != null) SeatPcPanelScrews(instance);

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
            dustPointLocal = modelRoot.InverseTransformPoint(
                new Vector3(startBounds.center.x, startBounds.max.y + 0.02f, startBounds.center.z));
            powerPointLocal = modelRoot.InverseTransformPoint(
                new Vector3(startBounds.max.x + 0.03f, startBounds.center.y, startBounds.center.z));

            AttachComponentScrews(instance.transform);
            BuildPartBindings(instance, isPc);
            Bounds full = WorldBounds;
            if (isPc)
            {
                Vector3 outward = coverPoint - full.center;
                if (outward.sqrMagnitude < 1e-8f) outward = Vector3.left;
                openLocalNormal = modelRoot.InverseTransformDirection(outward.normalized).normalized;
            }
            else
            {
                var lid = FindDeep(instance.transform, "Display_Lid");
                Vector3 top = lid != null ? CenterOf(lid) - full.center : Vector3.up;
                if (top.sqrMagnitude < 1e-8f) top = Vector3.up;
                topLocalNormal = modelRoot.InverseTransformDirection(top.normalized).normalized;
            }
            bodyBounds = full;
            bound = true;
            ApplyAll();
            lastModelRotation = modelRoot.rotation;
            lastModelPosition = modelRoot.position;
        }

        private void LateUpdate()
        {
            if (!bound || modelRoot == null) return;
            if (modelRoot.rotation == lastModelRotation && modelRoot.position == lastModelPosition) return;
            lastModelRotation = modelRoot.rotation;
            lastModelPosition = modelRoot.position;
            ApplyAll();
        }

        private static Bounds BoundsOf(Renderer[] renderers)
        {
            if (renderers == null || renderers.Length == 0) return new Bounds();
            bool any = false;
            Bounds b = new Bounds();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (!any) { b = renderers[i].bounds; any = true; }
                else b.Encapsulate(renderers[i].bounds);
            }
            return any ? b : new Bounds();
        }

        private void BuildPartBindings(GameObject instance, bool isPc)
        {
            if (Cover != null)
                AddBinding(CoverId, IsPc ? "panel" : "tutup", Cover, coverHomeLocal, Vector3.zero);
            if (Battery != null)
                AddBinding(BatteryId, "baterai", Battery, batteryHomeLocal, batteryParkLocal);
            if (Ram1 != null)
                AddBinding(Ram0Id, "RAM", Ram1, ramRootHome0Local, ramPark0Local);
            if (Ram2 != null)
                AddBinding(Ram1Id, "RAM", Ram2, ramRootHome1Local, ramPark1Local);

            Transform partsRoot = PartsRoot(instance.transform);

            var children = new List<Transform>();
            for (int i = 0; i < partsRoot.childCount; i++) children.Add(partsRoot.GetChild(i));
            children.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            for (int i = 0; i < children.Count; i++)
            {
                var child = children[i];
                if (child == null) continue;
                if (child == Cover || child == Battery || child == Ram1 || child == Ram2) continue;
                // Small screws belong to their component (and are handled by
                // the screwdriver for casing screws), never loose hand parts.
                if (child.name.StartsWith("Screw_", StringComparison.Ordinal)) continue;
                if (isPc)
                {
                    if (child.name == "Case_Frame" || child.name == "Side_Panel_L") continue;
                }
                else
                {
                    if (child.name == "Top_Case" || child.name == "Bottom_Cover") continue;
                }
                var rs = child.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) continue;
                Vector3 park = modelRoot.InverseTransformPoint(
                    CenterOf(child) + new Vector3(-0.20f, 0f, 0.14f));
                AddGenericBinding("comp_" + child.name, LabelForComponent(child.name), child, park);
            }
        }

        private void AddBinding(string id, string label, Transform part, Vector3 homeLocal, Vector3 parkLocal)
        {
            if (part == null) return;
            var b = new PartBinding
            {
                id = id,
                label = label,
                transform = part,
                renderers = part.GetComponentsInChildren<Renderer>(true),
                homeLocalPos = homeLocal,
                homeLocalRot = part.localRotation,
                homeCenterLocal = modelRoot.InverseTransformPoint(CenterOf(part)),
                parkLocal = parkLocal
            };
            partBindings.Add(b);
        }

        private void AddGenericBinding(string id, string label, Transform part, Vector3 parkLocal)
        {
            if (part == null) return;
            var b = new PartBinding
            {
                id = id,
                label = label,
                transform = part,
                renderers = part.GetComponentsInChildren<Renderer>(true),
                homeLocalPos = modelRoot.InverseTransformPoint(part.position),
                homeLocalRot = part.localRotation,
                homeCenterLocal = modelRoot.InverseTransformPoint(CenterOf(part)),
                parkLocal = parkLocal
            };
            partBindings.Add(b);
        }

        private static string LabelForComponent(string raw)
        {
            switch (raw)
            {
                case "CMOS_Cell": return "Baterai CMOS";
                case "CPU_Fan": return "Kipas CPU";
                case "CPU_Cooler": return "Pendingin CPU";
                case "Display_Lid": return "Layar";
                case "Heatsink": return "Heatsink";
                case "Hinge_L": return "Engsel L";
                case "Hinge_R": return "Engsel R";
                case "Keyboard": return "Keyboard";
                case "Motherboard": return "Motherboard";
                case "SSD_M2": return "SSD M.2";
                case "Speaker_L": return "Speaker L";
                case "Speaker_R": return "Speaker R";
                case "Trackpad": return "Trackpad";
                case "WiFi_Card": return "Kartu WiFi";
                case "CPU": return "CPU";
                case "Fan_Front_1": return "Kipas Depan 1";
                case "Fan_Front_2": return "Kipas Depan 2";
                case "Fan_Rear": return "Kipas Belakang";
                case "GPU": return "GPU";
                case "HDD_3_5": return "HDD";
                case "PSU": return "PSU";
                default: return raw.Replace('_', ' ');
            }
        }

        private static float ExtentAlong(Vector3 extents, Vector3 dir)
        {
            return Mathf.Abs(dir.x) * extents.x + Mathf.Abs(dir.y) * extents.y + Mathf.Abs(dir.z) * extents.z;
        }

        /// <summary>
        /// Moves the PC casing screws from their exploded source position onto
        /// the outer face of the closed side panel.
        /// </summary>
        private void SeatPcPanelScrews(GameObject instance)
        {
            if (coverBounds.size.sqrMagnitude < 1e-10f) return;
            var frame = FindDeep(instance.transform, "Case_Frame");
            if (frame == null) return;
            Bounds fb = BoundsOf(frame.GetComponentsInChildren<Renderer>(true));
            if (fb.size.sqrMagnitude < 1e-10f) return;
            Vector3 outward = coverBounds.center - fb.center;
            if (outward.sqrMagnitude < 1e-10f) return;
            outward.Normalize();
            float panelExtent = ExtentAlong(coverBounds.extents, outward);
            for (int i = 0; i < Screws.Length; i++)
            {
                var s = Screws[i];
                if (s == null) continue;
                Bounds sb = BoundsOf(s.GetComponentsInChildren<Renderer>(true));
                if (sb.size.sqrMagnitude < 1e-12f) continue;
                float half = ExtentAlong(sb.extents, outward);
                float current = Vector3.Dot(s.position - coverBounds.center, outward);
                float desired = panelExtent + half - 0.0015f;
                s.position += outward * (desired - current);
            }
        }

        private static string[] ScrewOwnerCandidates(string screwName)
        {
            if (screwName.StartsWith("Screw_cover_", StringComparison.Ordinal) ||
                screwName.StartsWith("Screw_panel_", StringComparison.Ordinal)) return null;
            if (screwName.StartsWith("Screw_fan_front_", StringComparison.Ordinal))
                return new[] { "Fan_Front_1", "Fan_Front_2" };
            if (screwName.StartsWith("Screw_fan_rear_", StringComparison.Ordinal)) return new[] { "Fan_Rear" };
            if (screwName.StartsWith("Screw_board_", StringComparison.Ordinal)) return new[] { "Motherboard" };
            if (screwName.StartsWith("Screw_cooler_", StringComparison.Ordinal)) return new[] { "CPU_Cooler" };
            if (screwName.StartsWith("Screw_gpu_", StringComparison.Ordinal)) return new[] { "GPU" };
            if (screwName.StartsWith("Screw_hdd_", StringComparison.Ordinal)) return new[] { "HDD_3_5" };
            if (screwName.StartsWith("Screw_psu_", StringComparison.Ordinal)) return new[] { "PSU" };
            if (screwName.StartsWith("Screw_ssd_", StringComparison.Ordinal)) return new[] { "SSD_M2" };
            if (screwName.StartsWith("Screw_battery_", StringComparison.Ordinal)) return new[] { "Battery" };
            if (screwName.StartsWith("Screw_fan_", StringComparison.Ordinal)) return new[] { "CPU_Fan" };
            if (screwName.StartsWith("Screw_heat_", StringComparison.Ordinal)) return new[] { "Heatsink" };
            if (screwName.StartsWith("Screw_hinge_", StringComparison.Ordinal)) return new[] { "Hinge_L", "Hinge_R" };
            if (screwName.StartsWith("Screw_wifi_", StringComparison.Ordinal)) return new[] { "WiFi_Card" };
            if (screwName.StartsWith("Screw_cmos_", StringComparison.Ordinal)) return new[] { "CMOS_Cell" };
            return null;
        }

        /// <summary>
        /// Some FBX imports keep a single root wrapper around the component
        /// children. Unwrap it so every top-level component is collectable.
        /// </summary>
        private static Transform PartsRoot(Transform instanceRoot)
        {
            Transform partsRoot = instanceRoot;
            while (partsRoot.childCount == 1)
            {
                var only = partsRoot.GetChild(0);
                if (only.name.EndsWith("_Root", StringComparison.Ordinal)) partsRoot = only;
                else break;
            }
            return partsRoot;
        }

        /// <summary>
        /// Component screws are separate top-level nodes in the source FBX.
        /// Parent them to the component they hold so they travel with it and
        /// never stay floating when that component is removed.
        /// </summary>
        private void AttachComponentScrews(Transform instanceRoot)
        {
            if (instanceRoot == null) return;
            Transform partsRoot = PartsRoot(instanceRoot);
            if (partsRoot == null) return;
            var all = partsRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                var screw = all[i];
                if (screw == null || screw.parent != partsRoot) continue;
                if (!screw.name.StartsWith("Screw_", StringComparison.Ordinal)) continue;
                if (Array.IndexOf(Screws, screw) >= 0) continue;
                var owners = ScrewOwnerCandidates(screw.name);
                if (owners == null) continue;
                Transform best = null;
                float bestDist = float.MaxValue;
                for (int j = 0; j < owners.Length; j++)
                {
                    var candidate = FindDeep(partsRoot, owners[j]);
                    if (candidate == null || candidate == screw) continue;
                    float d = (CenterOf(candidate) - screw.position).sqrMagnitude;
                    if (d < bestDist) { bestDist = d; best = candidate; }
                }
                if (best != null) screw.SetParent(best, true);
            }
        }

        public bool ScrewFacingCamera(int index, Vector3 cameraPosition)
        {
            if (index < 0 || index >= Screws.Length) return false;
            Vector3 point = ScrewHome(index);
            return PartDragResolver.FacesCamera(IsPc, "cover", SideNormalWorld, cameraPosition - point);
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
            get { return Cover != null ? W(coverPointLocal) : transform.position; }
        }

        public Vector3 BatteryPoint
        {
            get { return Battery != null ? W(batteryPointLocal) : transform.position; }
        }

        public Vector3 RamPoint(int index)
        {
            if (index == 0) return Ram1 != null ? W(ramPoint0Local) : transform.position;
            return Ram2 != null ? W(ramPoint1Local) : transform.position;
        }

        public Vector3 PartPoint(string id)
        {
            var b = FindBinding(id);
            return b != null ? W(b.homeCenterLocal) : transform.position;
        }

        public Vector3 PartCurrentCenter(string id)
        {
            var b = FindBinding(id);
            return b != null ? CenterOf(b.transform) : transform.position;
        }

        public PartBinding FindBinding(string id)
        {
            for (int i = 0; i < partBindings.Count; i++)
                if (partBindings[i].id == id) return partBindings[i];
            return null;
        }

        public string LabelFor(string id)
        {
            var b = FindBinding(id);
            return b != null ? b.label : "bagian";
        }

        public bool IsPartDetached(string id)
        {
            if (Model == null) return false;
            var b = FindBinding(id);
            if (id == CoverId) return Model.CoverOpen;
            if (id == BatteryId)
            {
                bool quest = Model.NeedsBatteryReplacement && Model.BatteryRemoved && !Model.BatteryInstalled;
                return quest || (b != null && b.detached);
            }
            if (id == Ram0Id || id == Ram1Id)
            {
                int index = id == Ram1Id ? 1 : 0;
                bool quest = Model.NeedsRamService && Model.RamRemovalRequired &&
                             Model.IsRamRemoved(index) && !Model.IsRamInstalled(index);
                return quest || (b != null && b.detached);
            }
            return b != null && b.detached;
        }

        /// <summary>Marks a part as loose at a world position and re-applies visuals.</summary>
        public void SetPartLoose(string id, Vector3 worldPos, Quaternion worldRot)
        {
            var b = FindBinding(id);
            if (b == null) return;
            b.detached = true;
            b.hasLoose = true;
            b.loosePos = worldPos;
            b.looseRot = worldRot;
            ApplyAll();
        }

        /// <summary>Clears loose state so the part returns to its home socket.</summary>
        public void ClearPartLoose(string id)
        {
            var b = FindBinding(id);
            if (b == null) return;
            b.detached = false;
            b.hasLoose = false;
            ApplyAll();
        }

        public Vector3 DustPoint
        {
            get { return W(dustPointLocal); }
        }

        public Vector3 PowerPoint
        {
            get { return W(powerPointLocal); }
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
                var cb = FindBinding(CoverId);
                if (Model.CoverOpen)
                {
                    // An opened cover is a loose item resting on the mat, not a
                    // magnetised appendage of the device.
                    if (cb != null)
                    {
                        if (!cb.hasLoose) PlaceCoverOnDefaultMat(cb);
                        Cover.position = cb.loosePos;
                        Cover.rotation = cb.looseRot;
                        cb.detached = true;
                    }
                    else
                    {
                        Cover.position = W(coverHomeLocal) + modelRoot.TransformDirection(
                            IsPc ? new Vector3(0.34f, 0.22f, 0f) : new Vector3(-0.32f, 0.02f, 0f));
                    }
                }
                else
                {
                    Cover.position = W(coverSeatLocal);
                    if (cb != null)
                    {
                        Cover.localRotation = cb.homeLocalRot;
                        cb.hasLoose = false;
                        cb.detached = false;
                    }
                }
            }

            if (Battery != null)
            {
                var b = FindBinding(BatteryId);
                bool questDetached = Model.NeedsBatteryReplacement && Model.BatteryRemoved && !Model.BatteryInstalled;
                bool detached = questDetached || (b != null && b.detached);
                Battery.gameObject.SetActive(true);
                if (detached)
                {
                    if (b != null && b.hasLoose)
                    {
                        Battery.position = b.loosePos;
                        Battery.rotation = b.looseRot;
                    }
                    else Battery.position = W(batteryParkLocal);
                }
                else
                {
                    Battery.position = W(batteryHomeLocal);
                    if (b != null) Battery.localRotation = b.homeLocalRot;
                }
            }

            ApplyRamSlot(Ram1, 0, ramRootHome0Local, ramPark0Local);
            ApplyRamSlot(Ram2, 1, ramRootHome1Local, ramPark1Local);

            for (int i = 0; i < partBindings.Count; i++)
            {
                var b = partBindings[i];
                if (b.transform == null) continue;
                if (b.id == CoverId || b.id == BatteryId || b.id == Ram0Id || b.id == Ram1Id) continue;
                if (b.detached && b.hasLoose)
                {
                    b.transform.position = b.loosePos;
                    b.transform.rotation = b.looseRot;
                }
                else
                {
                    b.transform.position = W(b.homeLocalPos);
                    b.transform.localRotation = b.homeLocalRot;
                }
            }

            ApplyDust(Model.Dirt);
        }

        private void PlaceCoverOnDefaultMat(PartBinding cb)
        {
            // Place the opened cover clear of the device to its left. Large
            // covers (PC side panel) may overhang the mat edge, which is fine:
            // loose parts are allowed anywhere on the desk.
            float targetX = bodyBounds.min.x - coverHalfExtents.x - 0.03f;
            float targetZ = MatRect.center.y;
            float floor = PartDragResolver.SupportFloor(MatRect,
                new Vector3(targetX, 0f, targetZ), MatTopY);
            float targetY = floor + coverHalfExtents.y + 0.012f;
            Vector3 targetCenter = new Vector3(targetX, targetY, targetZ);
            cb.detached = true;
            cb.hasLoose = true;
            cb.looseRot = coverFlatWorldRot;
            cb.loosePos = targetCenter - coverCenterOffsetWorld;
        }

        private void ApplyRamSlot(Transform ram, int index, Vector3 homeLocal, Vector3 parkLocal)
        {
            if (ram == null) return;
            var b = FindBinding(index == 0 ? Ram0Id : Ram1Id);
            bool questDetached = Model.NeedsRamService && Model.RamRemovalRequired &&
                                 Model.IsRamRemoved(index) && !Model.IsRamInstalled(index);
            bool detached = questDetached || (b != null && b.detached);
            if (detached)
            {
                if (b != null && b.hasLoose)
                {
                    ram.position = b.loosePos;
                    ram.rotation = b.looseRot;
                }
                else ram.position = W(parkLocal);
            }
            else
            {
                ram.position = W(homeLocal);
                if (b != null) ram.localRotation = b.homeLocalRot;
            }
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

        /// <summary>Manual install: fly one tightened screw from the tray into its hole.</summary>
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
