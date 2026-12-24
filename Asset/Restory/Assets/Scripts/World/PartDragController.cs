using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Restory
{
    /// <summary>
    /// Grab a loose component with the bare hand (Tangan) and drop it onto its
    /// socket to install it, or anywhere on the desk (on or beside the mat) to
    /// store it. Parts are picked by their real mesh surface, obey side/tier
    /// access rules, and are never magnetised while resting on the desk.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class PartDragController : MonoBehaviour
    {
        public BenchView Bench;
        public RepairDevice Device;

        private readonly List<string> ids = new List<string>();
        private readonly List<Renderer[]> renderers = new List<Renderer[]>();
        private readonly List<List<PartPickMesh>> pickMeshes = new List<List<PartPickMesh>>();
        private readonly List<PartPickMesh> activePick = new List<PartPickMesh>();
        private readonly Dictionary<Mesh, Vector3[]> meshVertexCache = new Dictionary<Mesh, Vector3[]>();
        private readonly Dictionary<Mesh, int[]> meshTriCache = new Dictionary<Mesh, int[]>();
        private readonly List<string> ruleIds = new List<string>();
        private readonly List<bool> ruleDetached = new List<bool>();
        private readonly List<Bounds> dropObstacles = new List<Bounds>();

        private RepairDevice boundDevice;
        private RepairJob placementJob;
        private Camera cam;
        private MaterialPropertyBlock mpb;
        private int hovered = -1;
        private int dragging = -1;
        private bool dragMagnet;
        private bool dragWasDetached;
        private const float SocketRadius = 0.18f;
        private const float MatTopY = 0.758f;

        private void Awake()
        {
            mpb = new MaterialPropertyBlock();
        }

        private void OnDisable()
        {
            ClearHover();
        }

        private void Update()
        {
            cam = Camera.main;
            if (cam == null || Bench == null || Device == null || Bench.BenchHud == null ||
                !Bench.BenchHud.Visible || Bench.Model == null || Bench.Model.Fixed)
            {
                ClearHover();
                return;
            }

            if (boundDevice != Device) Rebuild();
            RestorePlacements();

            if (dragging >= 0)
            {
                DragStep();
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                ClearHover();
                return;
            }

            if (!BenchInputGuard.IsFreeOr("part"))
            {
                ClearHover();
                return;
            }

            if (!PartDragResolver.CanGrab(Bench.BenchHud.Tool))
            {
                ClearHover();
                return;
            }

            int hit = RaycastPart();
            if (hit < 0)
            {
                ClearHover();
                return;
            }

            if (hit != hovered)
            {
                ClearHover();
                hovered = hit;
                Highlight(hovered, true);
            }

            Bench.BenchHud.ShowCursorProgress(1f, "Seret " + Label(ids[hovered]));
            if ((Input.GetMouseButtonDown(0) ||
                 (Input.GetMouseButtonDown(1) && !Input.GetKey(KeyCode.R))) &&
                BenchInputGuard.TryClaim("part"))
            {
                dragging = hit;
                var t = PartTransform(hit);
                Vector3 grabCenter = VisualCenter(t);
                Vector3 grabSocket = SocketFor(hit);
                dragWasDetached = Device.IsPartDetached(ids[hit]);
                // Magnet assists when bringing a displaced part back home; it
                // must not fight the player when pulling a seated part out.
                dragMagnet = !PartDragResolver.IsNear(grabCenter, grabSocket, 0.07f);
            }
        }

        private void DragStep()
        {
            var t = PartTransform(dragging);
            if (t == null) { dragging = -1; BenchInputGuard.Release("part"); return; }

            Vector3 socket = SocketFor(dragging);
            bool magnet = false;
            bool overDevice = false;
            Plane plane = new Plane(Vector3.up, new Vector3(0f, 0.79f, 0f));
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            float enter;
            if (plane.Raycast(ray, out enter))
            {
                Vector3 point = ray.GetPoint(enter);
                var db = Device.BodyBounds;
                overDevice = db.size.sqrMagnitude <= 0f || PartDragResolver.ContainsXZ(db, point);
                magnet = dragMagnet && PartDragResolver.CanMagnet(point, db, socket);
                Vector3 aim = magnet ? new Vector3(socket.x, point.y, socket.z) : point;
                Vector3 currentCenter = VisualCenter(t);
                float centerY = DragCenterHeight(t, aim);
                Vector3 desiredCenter = new Vector3(aim.x, centerY, aim.z);
                Vector3 rootTarget = PartDragResolver.RootForCenter(desiredCenter, t.position, currentCenter);
                float speed = magnet ? 30f : 18f;
                float blend = 1f - Mathf.Exp(-speed * Time.deltaTime);
                t.position = Vector3.Lerp(t.position, rootTarget, blend);
            }

            Vector3 center = VisualCenter(t);
            bool near = magnet ||
                        (overDevice && (PartDragResolver.IsNear(center, socket, SocketRadius) ||
                                        PartDragResolver.WithinMagnet(center, socket)));
            string block = null;
            bool canSeat = false;
            if (near) canSeat = CanSeatPart(Bench.Model, ids[dragging], out block);
            Color highlightColor = near && canSeat
                ? new Color(0.5f, 1f, 0.6f)
                : near ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.82f, 0.25f);
            Highlight(dragging, true, highlightColor);

            string label;
            float progress;
            if (near && canSeat)
            {
                progress = 1f;
                label = magnet ? "Magnet — lepaskan" : "Lepaskan di soket";
            }
            else if (near)
            {
                progress = 0f;
                label = string.IsNullOrEmpty(block) ? "Tidak bisa dipasang di situ" : block;
            }
            else
            {
                progress = 0f;
                label = "Seret ke soket / ke meja";
            }
            Bench.BenchHud.ShowCursorProgress(progress, label);

            if (!Input.GetMouseButtonUp(0) && !Input.GetMouseButtonUp(1)) return;

            ApplyDrop(dragging, near);
            dragging = -1;
            dragMagnet = false;
            dragWasDetached = false;
            BenchInputGuard.Release("part");
            Bench.BenchHud.HideCursorProgress();
            ClearHover();
        }

        /// <summary>
        /// Keeps a dragged part just above whatever surface is directly beneath
        /// it. Only renderers that overlap the part's footprint count, so a
        /// raised cover does not lift every drop across the whole device.
        /// </summary>
        private float DragCenterHeight(Transform dragged, Vector3 target)
        {
            Bounds foot;
            var own = dragged != null ? dragged.GetComponentsInChildren<Renderer>(true) : null;
            if (own != null && own.Length > 0)
            {
                foot = BoundsOf(own);
                foot.center = new Vector3(target.x, foot.center.y, target.z);
            }
            else
            {
                foot = new Bounds(target, new Vector3(0.06f, 0.02f, 0.06f));
            }

            var mat = Bench != null ? Bench.MatRect : Device.MatRect;
            float floor = PartDragResolver.SupportFloor(mat, target, MatTopY);
            float surface = floor;
            var all = Device.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i];
                if (r == null || !r.enabled) continue;
                if (r.transform == dragged || r.transform.IsChildOf(dragged)) continue;
                var b = r.bounds;
                if (b.max.x < foot.min.x || b.min.x > foot.max.x) continue;
                if (b.max.z < foot.min.z || b.min.z > foot.max.z) continue;
                if (b.max.y > surface) surface = b.max.y;
            }

            float half = Mathf.Max(0.004f, foot.extents.y);
            return Mathf.Max(surface + half + 0.006f, floor + half + 0.012f);
        }

        /// <summary>
        /// Restores loose parts that were dropped during an earlier visit to the
        /// same suspended job.
        /// </summary>
        private void RestorePlacements()
        {
            var job = Bench == null ? null : Bench.Job;
            if (job == null || job == placementJob) return;
            placementJob = job;
            for (int i = 0; i < ids.Count; i++)
            {
                Vector3 pos;
                Quaternion rot;
                if (JobPlacement.TryGetPart(job, ids[i], out pos, out rot))
                    Device.SetPartLoose(ids[i], pos, rot);
            }
        }

        private System.Collections.IEnumerator Settle(Transform t)
        {
            if (t == null) yield break;
            Vector3 start = t.position;
            Quaternion rot = t.rotation;
            float time = 0f;
            while (time < 0.25f)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / 0.25f);
                float arc = Mathf.Sin(k * Mathf.PI) * 0.03f;
                t.position = start + Vector3.up * arc;
                t.rotation = rot * Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI * 2f) * 6f);
                yield return null;
            }
            t.position = start;
            t.rotation = rot;
        }

        private void ApplyDrop(int index, bool near)
        {
            var m = Bench.Model;
            string id = ids[index];
            if (m == null || !PartDragResolver.IsKnownPart(id)) return;
            var b = Device.FindBinding(id);
            if (b == null) return;
            var t = b.transform;
            Vector3 dropPos = t != null ? t.position : Vector3.zero;
            Quaternion dropRot = t != null ? t.rotation : Quaternion.identity;

            if (near)
            {
                string reason;
                if (!CanSeatPart(m, id, out reason)) { RejectDrop(t, reason); return; }
                if (!TrySeatPart(m, id))
                {
                    RejectDrop(t, "Tidak bisa dipasang di situ");
                    return;
                }
                Device.ApplyAll();
                if (Bench.Job != null) JobPlacement.ClearPart(Bench.Job, id);
                if (AudioManager.I != null) AudioManager.I.Sfx("SFX/shop/counter_knock", 0.6f);
                return;
            }

            if (!CanDropLoose(id, t))
            {
                RejectDrop(t, "Tempat itu terhalang");
                return;
            }
            if (!SetLoosePart(m, id, dropPos, dropRot))
            {
                RejectDrop(t, "Belum bisa dilepas");
                return;
            }
            Device.ApplyAll();
            if (Bench.Job != null) JobPlacement.StorePart(Bench.Job, id, dropPos, dropRot);
            StartCoroutine(Settle(t));
            if (AudioManager.I != null) AudioManager.I.Sfx("SFX/shop/counter_knock", 0.6f);
        }

        private void RejectDrop(Transform t, string reason)
        {
            Device.ApplyAll();
            if (Bench != null && Bench.BenchHud != null && !string.IsNullOrEmpty(reason))
                Bench.BenchHud.Notify(reason);
        }

        private bool TrySeatPart(RepairModel m, string id)
        {
            if (id == "cover")
            {
                if (!m.CoverOpen) return false;
                m.CloseCover();
                Device.ClearPartLoose(id);
                return m.CoverClosed;
            }
            if (PartDragResolver.IsGenericComponent(id))
            {
                Device.ClearPartLoose(id);
                return !Device.IsPartDetached(id);
            }
            switch (id)
            {
                case "battery":
                    if (!m.NeedsBatteryReplacement)
                    {
                        Device.ClearPartLoose(id);
                        return !Device.IsPartDetached(id);
                    }
                    if (m.CanInstallBattery())
                    {
                        bool ok = Bench.BenchHud != null
                            ? Bench.BenchHud.InstallBatteryFromDrag()
                            : InstallBatteryDirect(m);
                        if (!ok) return false;
                        Device.ClearPartLoose(id);
                        return true;
                    }
                    if (!dragWasDetached && m.BatteryInstalled)
                    {
                        Device.ClearPartLoose(id);
                        return true;
                    }
                    return false;
                case "ram0":
                case "ram1":
                    int ramIndex = id == "ram1" ? 1 : 0;
                    if (m.NeedsRamService && m.RamRemovalRequired)
                    {
                        if (m.CanInstallRam(ramIndex))
                        {
                            m.InstallRam(ramIndex);
                            Device.ClearPartLoose(id);
                            return m.IsRamInstalled(ramIndex);
                        }
                        if (!dragWasDetached && m.IsRamInstalled(ramIndex))
                        {
                            Device.ClearPartLoose(id);
                            return true;
                        }
                        return false;
                    }
                    if (m.NeedsRamService && m.CanReseatRam()) m.ReseatRam();
                    Device.ClearPartLoose(id);
                    return !Device.IsPartDetached(id);
                default:
                    return false;
            }
        }

        private bool SetLoosePart(RepairModel m, string id, Vector3 pos, Quaternion rot)
        {
            switch (id)
            {
                case "battery":
                    if (m.NeedsBatteryReplacement && m.CanRemoveBattery()) m.RemoveBattery();
                    break;
                case "ram0":
                case "ram1":
                    int ramIndex = id == "ram1" ? 1 : 0;
                    if (m.NeedsRamService && m.RamRemovalRequired && m.CanRemoveRam(ramIndex))
                        m.RemoveRam(ramIndex);
                    break;
                case "cover":
                    if (!m.CoverOpen)
                    {
                        if (m.ScrewsRemoved < m.ScrewTotal) return false;
                        m.OpenCover();
                    }
                    break;
                default:
                    if (!PartDragResolver.IsGenericComponent(id)) return false;
                    break;
            }
            Device.SetPartLoose(id, pos, rot);
            return true;
        }

        private bool CanDropLoose(string id, Transform t)
        {
            var dragRenderers = t != null ? t.GetComponentsInChildren<Renderer>(true) : null;
            Bounds footprint = BoundsOf(dragRenderers);
            if (footprint.size.sqrMagnitude < 1e-12f)
                footprint = new Bounds(t != null ? t.position : Vector3.zero, new Vector3(0.05f, 0.01f, 0.05f));

            dropObstacles.Clear();
            if (Device.BodyBounds.size.sqrMagnitude > 0f) dropObstacles.Add(Device.BodyBounds);
            if (Bench != null && Bench.TrayBounds.size.sqrMagnitude > 0f) dropObstacles.Add(Bench.TrayBounds);
            for (int i = 0; i < Device.PartBindings.Count; i++)
            {
                var b = Device.PartBindings[i];
                if (b == null || b.id == id || b.transform == null) continue;
                if (!Device.IsPartDetached(b.id)) continue;
                Bounds ob = BoundsOf(b.renderers);
                if (ob.size.sqrMagnitude > 1e-10f) dropObstacles.Add(ob);
            }
            return PartDragResolver.CanPlaceLoose(PartDragResolver.DeskRect, footprint, dropObstacles);
        }

        private bool CanSeatPart(RepairModel m, string id, out string reason)
        {
            reason = null;
            if (m == null) { reason = "Tidak bisa dipasang"; return false; }
            var b = Device.FindBinding(id);
            if (b == null) return false;
            if (!FacesCameraFor(id)) { reason = "Balik perangkat dulu"; return false; }
            if (!LayerInstallAllowed(id)) { reason = "Pasang bagian bawah dulu"; return false; }
            if (id == "cover")
            {
                if (!m.CoverOpen) { reason = "Tutup sudah terpasang"; return false; }
                return true;
            }
            bool requiresCover = Device.IsPc || !PartDragResolver.IsLaptopTopPart(id);
            if (requiresCover && !m.CoverOpen) { reason = "Buka tutup dulu"; return false; }
            return true;
        }

        private static bool InstallBatteryDirect(RepairModel m)
        {
            if (!m.CanInstallBattery()) return false;
            m.InstallBattery();
            return m.BatteryInstalled;
        }

        /// <summary>Test/debug hook: simulate dragging a part out of its socket.</summary>
        public bool DebugRemove(string partId)
        {
            var m = Bench == null ? null : Bench.Model;
            if (m == null || Device == null) return false;
            var b = Device.FindBinding(partId);
            if (b == null) return false;
            if (Device.IsPartDetached(partId)) return false;
            string reason;
            if (!CanInteract(partId, out reason)) return false;

            Vector3 loosePos = b.transform.position + new Vector3(-0.20f, 0f, 0.14f);
            Quaternion looseRot = b.transform.rotation;
            switch (partId)
            {
                case "battery":
                    if (m.NeedsBatteryReplacement)
                    {
                        if (!m.CanRemoveBattery()) return false;
                        m.RemoveBattery();
                        Device.SetPartLoose(partId, loosePos, looseRot);
                        return true;
                    }
                    Device.SetPartLoose(partId, loosePos, looseRot);
                    return true;
                case "ram0":
                case "ram1":
                    if (m.NeedsRamService && m.RamRemovalRequired)
                    {
                        int idx = partId == "ram1" ? 1 : 0;
                        if (!m.RemoveRam(idx)) return false;
                        Device.SetPartLoose(partId, loosePos, looseRot);
                        return true;
                    }
                    Device.SetPartLoose(partId, loosePos, looseRot);
                    return true;
                case "cover":
                    if (m.CoverOpen || m.ScrewsRemoved < m.ScrewTotal) return false;
                    m.OpenCover();
                    Device.ApplyAll();
                    return true;
                default:
                    if (!PartDragResolver.IsGenericComponent(partId)) return false;
                    Device.SetPartLoose(partId, loosePos, looseRot);
                    return true;
            }
        }

        /// <summary>Test/debug hook: simulate dragging a part onto its socket.</summary>
        public bool DebugInstall(string partId)
        {
            var m = Bench == null ? null : Bench.Model;
            if (m == null || Device == null) return false;
            var b = Device.FindBinding(partId);
            if (b == null) return false;
            string reason;
            if (!CanSeatPart(m, partId, out reason)) return false;
            dragWasDetached = Device.IsPartDetached(partId);
            bool ok = TrySeatPart(m, partId);
            dragWasDetached = false;
            if (!ok) return false;
            Device.ApplyAll();
            if (Bench.Job != null) JobPlacement.ClearPart(Bench.Job, partId);
            return true;
        }

        private void Rebuild()
        {
            ids.Clear();
            renderers.Clear();
            pickMeshes.Clear();
            meshVertexCache.Clear();
            meshTriCache.Clear();
            boundDevice = Device;
            placementJob = null;

            for (int i = 0; i < Device.PartBindings.Count; i++)
                AddPart(Device.PartBindings[i]);
        }

        private void AddPart(PartBinding binding)
        {
            if (binding == null || binding.transform == null) return;
            ids.Add(binding.id);
            var rs = binding.renderers ?? new Renderer[0];
            foreach (var r in rs)
                if (r != null && r.sharedMaterial != null) r.sharedMaterial.EnableKeyword("_EMISSION");
            renderers.Add(rs);

            var list = new List<PartPickMesh>();
            for (int i = 0; i < rs.Length; i++)
            {
                var r = rs[i];
                if (r == null) continue;
                Mesh mesh = null;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null) mesh = mf.sharedMesh;
                if (mesh == null)
                {
                    var smr = r as SkinnedMeshRenderer;
                    if (smr != null) mesh = smr.sharedMesh;
                }
                if (mesh == null) continue;
                Vector3[] verts;
                int[] tris;
                if (!meshVertexCache.TryGetValue(mesh, out verts))
                {
                    verts = mesh.vertices;
                    tris = mesh.triangles;
                    meshVertexCache[mesh] = verts;
                    meshTriCache[mesh] = tris;
                }
                else
                {
                    meshTriCache.TryGetValue(mesh, out tris);
                }
                if (verts == null || tris == null || tris.Length == 0) continue;
                var entry = new PartPickMesh
                {
                    partId = binding.id,
                    vertices = verts,
                    triangles = tris,
                    renderer = r
                };
                UpdatePickMesh(entry);
                list.Add(entry);
            }
            pickMeshes.Add(list);
        }

        private static void UpdatePickMesh(PartPickMesh mesh)
        {
            if (mesh == null || mesh.renderer == null) return;
            mesh.localToWorld = mesh.renderer.transform.localToWorldMatrix;
            mesh.bounds = mesh.renderer.bounds;
        }

        private bool CanInteract(string id)
        {
            string reason;
            return CanInteract(id, out reason);
        }

        private bool CanInteract(string id, out string reason)
        {
            reason = null;
            var m = Bench == null ? null : Bench.Model;
            if (m == null || Device == null) return false;
            var b = Device.FindBinding(id);
            if (b == null) return false;
            bool detached = Device.IsPartDetached(id);
            if (detached) return true;
            if (!FacesCameraFor(id)) { reason = "Balik perangkat dulu"; return false; }
            if (!LayerRemoveAllowed(id)) { reason = "Bongkar bagian di atasnya dulu"; return false; }
            switch (id)
            {
                case "cover":
                    return m.ScrewsRemoved >= m.ScrewTotal;
                case "battery":
                    if (m.NeedsBatteryReplacement)
                        return m.CoverOpen && m.CanRemoveBattery();
                    return m.CoverOpen;
                case "ram0":
                case "ram1":
                    int idx = id == "ram1" ? 1 : 0;
                    if (m.NeedsRamService && m.RamRemovalRequired)
                        return m.CoverOpen && m.CanRemoveRam(idx);
                    return m.CoverOpen;
                default:
                    if (!PartDragResolver.IsGenericComponent(id)) return false;
                    // Laptop top-side parts are accessible from outside, but
                    // every internal part (laptop or PC) needs the cover open.
                    bool accessible = PartDragResolver.IsLaptopTopPart(id) || m.CoverOpen;
                    return accessible;
            }
        }

        private bool LayerRemoveAllowed(string id)
        {
            FillRuleState();
            return PartDragResolver.CanRemoveByLayer(Device.IsPc, id, ruleIds, ruleDetached);
        }

        private bool LayerInstallAllowed(string id)
        {
            FillRuleState();
            return PartDragResolver.CanInstallByLayer(Device.IsPc, id, ruleIds, ruleDetached);
        }

        private void FillRuleState()
        {
            ruleIds.Clear();
            ruleDetached.Clear();
            for (int i = 0; i < Device.PartBindings.Count; i++)
            {
                var b = Device.PartBindings[i];
                if (b == null) continue;
                ruleIds.Add(b.id);
                ruleDetached.Add(Device.IsPartDetached(b.id));
            }
        }

        private bool FacesCameraFor(string id)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null || Device == null) return true;
            Vector3 dir = cam.transform.position - Device.PartPoint(id);
            return PartDragResolver.FacesCamera(Device.IsPc, id, Device.SideNormalWorld, dir);
        }

        private Transform PartTransform(int index)
        {
            if (index < 0 || index >= ids.Count) return null;
            var b = Device.FindBinding(ids[index]);
            return b != null ? b.transform : null;
        }

        private Vector3 SocketFor(int index)
        {
            if (index < 0 || index >= ids.Count) return Device.transform.position;
            return Device.PartPoint(ids[index]);
        }

        private int RaycastPart()
        {
            string id = PickIdAt(Input.mousePosition);
            return id != null ? ids.IndexOf(id) : -1;
        }

        private string PickIdAt(Vector2 screenPos)
        {
            activePick.Clear();
            for (int i = 0; i < ids.Count; i++)
            {
                if (!CanInteract(ids[i])) continue;
                var list = pickMeshes[i];
                for (int j = 0; j < list.Count; j++)
                {
                    var m = list[j];
                    if (m.renderer == null || !m.renderer.enabled || !m.renderer.gameObject.activeInHierarchy)
                        continue;
                    UpdatePickMesh(m);
                    activePick.Add(m);
                }
            }
            if (activePick.Count == 0) return null;
            var ray = cam.ScreenPointToRay(screenPos);
            float distance;
            return PartPickResolver.PickNearest(ray, activePick, out distance);
        }

        /// <summary>Test hook: run the real triangle picker at a screen point.</summary>
        public string DebugPickAt(Vector2 screenPos)
        {
            cam = Camera.main;
            if (cam == null || Bench == null || Device == null || Bench.Model == null) return null;
            if (boundDevice != Device) Rebuild();
            return PickIdAt(screenPos);
        }

        private static Bounds BoundsOf(Renderer[] rs)
        {
            if (rs == null || rs.Length == 0) return new Bounds(Vector3.zero, Vector3.zero);
            bool any = false;
            Bounds b = new Bounds();
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null) continue;
                if (!any) { b = rs[i].bounds; any = true; }
                else b.Encapsulate(rs[i].bounds);
            }
            return any ? b : new Bounds(Vector3.zero, Vector3.zero);
        }

        private static Vector3 VisualCenter(Transform t)
        {
            if (t == null) return Vector3.zero;
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return t.position;
            bool any = false;
            Bounds b = new Bounds();
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null || !rs[i].enabled) continue;
                if (!any) { b = rs[i].bounds; any = true; }
                else b.Encapsulate(rs[i].bounds);
            }
            return any ? b.center : t.position;
        }

        private void Highlight(int index, bool on, Color? color = null)
        {
            if (index < 0 || index >= renderers.Count) return;
            Color c = color ?? new Color(1f, 0.78f, 0.22f);
            foreach (var r in renderers[index])
            {
                if (r == null) continue;
                if (on)
                {
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_EmissionColor", c * 1.5f);
                    mpb.SetColor("_Color", c);
                    r.SetPropertyBlock(mpb);
                }
                else r.SetPropertyBlock(null);
            }
        }

        private void ClearHover()
        {
            if (hovered >= 0) Highlight(hovered, false);
            hovered = -1;
            if (Bench != null && Bench.BenchHud != null) Bench.BenchHud.HideCursorProgress();
        }

        private string Label(string id)
        {
            return Device != null ? Device.LabelFor(id) : "bagian";
        }
    }
}
