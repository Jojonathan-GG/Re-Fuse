using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Restory
{
    /// <summary>
    /// Grab a loose component with the bare hand (Tangan) and drop it onto its
    /// socket to install it, or away from the socket to remove it. Every
    /// physical component is removable, even when the current service does not
    /// require touching it. Parts are caught by a magnet when brought close to
    /// their home socket.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class PartDragController : MonoBehaviour
    {
        public BenchView Bench;
        public RepairDevice Device;

        private readonly List<Transform> hits = new List<Transform>();
        private readonly List<string> ids = new List<string>();
        private readonly List<Renderer[]> renderers = new List<Renderer[]>();
        private RepairDevice boundDevice;
        private RepairJob placementJob;
        private Camera cam;
        private MaterialPropertyBlock mpb;
        private int hovered = -1;
        private int dragging = -1;
        private bool dragMagnet;
        private bool dragWasDetached;
        private const float HitRadius = 0.045f;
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
            SyncHits();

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
            Plane plane = new Plane(Vector3.up, new Vector3(0f, 0.79f, 0f));
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            float enter;
            if (plane.Raycast(ray, out enter))
            {
                Vector3 point = ray.GetPoint(enter);
                magnet = dragMagnet && PartDragResolver.WithinMagnet(point, socket);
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
                        PartDragResolver.IsNear(center, socket, SocketRadius) ||
                        PartDragResolver.WithinMagnet(center, socket);
            Highlight(dragging, true, near ? new Color(0.5f, 1f, 0.6f) : new Color(1f, 0.82f, 0.25f));
            Bench.BenchHud.ShowCursorProgress(near ? 1f : 0f,
                near ? (magnet ? "Magnet — lepaskan" : "Lepaskan di soket") : "Seret ke soket / ke mat");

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
                foot = own[0].bounds;
                for (int i = 1; i < own.Length; i++) foot.Encapsulate(own[i].bounds);
                foot.center = new Vector3(target.x, foot.center.y, target.z);
            }
            else
            {
                foot = new Bounds(target, new Vector3(0.06f, 0.02f, 0.06f));
            }

            float surface = MatTopY;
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
            return Mathf.Max(surface + half + 0.006f, MatTopY + half + 0.012f);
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
            bool installed = false;
            bool canSeat = m.CoverOpen && near;
            bool seal = canSeat || (id == "cover" && near);

            if (PartDragResolver.IsGenericComponent(id))
            {
                if (seal)
                {
                    Device.ClearPartLoose(id);
                    installed = true;
                }
                else
                {
                    Device.SetPartLoose(id, dropPos, dropRot);
                }
            }
            else
            {
                switch (id)
                {
                    case "battery":
                        if (seal)
                        {
                            if (!m.NeedsBatteryReplacement)
                            {
                                Device.ClearPartLoose(id);
                                installed = true;
                            }
                            else if (m.CanInstallBattery())
                            {
                                bool ok = Bench.BenchHud != null
                                    ? Bench.BenchHud.InstallBatteryFromDrag()
                                    : InstallBatteryDirect(m);
                                if (ok)
                                {
                                    Device.ClearPartLoose(id);
                                    installed = true;
                                }
                            }
                            else if (!dragWasDetached && m.BatteryInstalled)
                            {
                                Device.ClearPartLoose(id);
                                installed = true;
                            }
                        }
                        else if (m.CoverOpen || Device.IsPartDetached(id))
                        {
                            if (m.NeedsBatteryReplacement && m.CanRemoveBattery()) m.RemoveBattery();
                            Device.SetPartLoose(id, dropPos, dropRot);
                        }
                        break;
                    case "ram0":
                    case "ram1":
                        int ramIndex = id == "ram1" ? 1 : 0;
                        if (seal)
                        {
                            if (m.NeedsRamService && m.RamRemovalRequired)
                            {
                                if (m.CanInstallRam(ramIndex))
                                {
                                    m.InstallRam(ramIndex);
                                    Device.ClearPartLoose(id);
                                    installed = m.IsRamInstalled(ramIndex);
                                }
                                else if (!dragWasDetached && m.IsRamInstalled(ramIndex))
                                {
                                    Device.ClearPartLoose(id);
                                    installed = true;
                                }
                            }
                            else
                            {
                                if (m.NeedsRamService && m.CanReseatRam()) m.ReseatRam();
                                Device.ClearPartLoose(id);
                                installed = true;
                            }
                        }
                        else if (m.CoverOpen || Device.IsPartDetached(id))
                        {
                            if (m.NeedsRamService && m.RamRemovalRequired && m.CanRemoveRam(ramIndex))
                                m.RemoveRam(ramIndex);
                            Device.SetPartLoose(id, dropPos, dropRot);
                        }
                        break;
                    case "cover":
                        if (near && m.CoverOpen)
                        {
                            m.CloseCover();
                            installed = true;
                        }
                        else if (!near && !m.CoverOpen && m.ScrewsRemoved >= m.ScrewTotal)
                        {
                            m.OpenCover();
                            installed = true;
                        }
                        else
                        {
                            installed = true;
                        }
                        break;
                }
            }

            Device.ApplyAll();

            if (installed)
            {
                JobPlacement.ClearPart(Bench.Job, id);
            }
            else if (t != null)
            {
                // Keep the exact drop position for loose parts and reapply it
                // if the model refreshes later in the session.
                Device.SetPartLoose(id, dropPos, dropRot);
                JobPlacement.StorePart(Bench.Job, id, dropPos, dropRot);
                StartCoroutine(Settle(t));
            }
            if (AudioManager.I != null) AudioManager.I.Sfx("SFX/shop/counter_knock", 0.6f);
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
            Vector3 loosePos = b.transform.position + new Vector3(-0.20f, 0f, 0.14f);
            switch (partId)
            {
                case "battery":
                    if (m.NeedsBatteryReplacement)
                    {
                        if (!m.CanRemoveBattery()) return false;
                        m.RemoveBattery();
                        Device.ApplyAll();
                        return true;
                    }
                    if (!m.CoverOpen || Device.IsPartDetached(partId)) return false;
                    Device.SetPartLoose(partId, loosePos, b.transform.rotation);
                    return true;
                case "ram0":
                case "ram1":
                    if (m.NeedsRamService && m.RamRemovalRequired)
                    {
                        int idx = partId == "ram1" ? 1 : 0;
                        if (!m.RemoveRam(idx)) return false;
                        Device.ApplyAll();
                        return true;
                    }
                    if (!m.CoverOpen || Device.IsPartDetached(partId)) return false;
                    Device.SetPartLoose(partId, loosePos, b.transform.rotation);
                    return true;
                case "cover":
                    if (m.CoverOpen || m.ScrewsRemoved < m.ScrewTotal) return false;
                    m.OpenCover();
                    Device.ApplyAll();
                    return true;
                default:
                    if (!PartDragResolver.IsGenericComponent(partId) ||
                        !m.CoverOpen || Device.IsPartDetached(partId)) return false;
                    Device.SetPartLoose(partId, loosePos, b.transform.rotation);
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
            switch (partId)
            {
                case "battery":
                    if (m.NeedsBatteryReplacement)
                    {
                        if (!m.CanInstallBattery()) return false;
                        if (Bench.BenchHud != null)
                        {
                            if (!Bench.BenchHud.InstallBatteryFromDrag()) return false;
                        }
                        else
                        {
                            m.InstallBattery();
                        }
                        Device.ClearPartLoose(partId);
                        Device.ApplyAll();
                        return m.BatteryInstalled;
                    }
                    if (!m.CoverOpen) return false;
                    Device.ClearPartLoose(partId);
                    return !Device.IsPartDetached(partId);
                case "ram0":
                case "ram1":
                    int ramIndex = partId == "ram1" ? 1 : 0;
                    if (m.NeedsRamService && m.RamRemovalRequired)
                    {
                        if (!m.InstallRam(ramIndex)) return false;
                        Device.ClearPartLoose(partId);
                        Device.ApplyAll();
                        return m.IsRamInstalled(ramIndex);
                    }
                    if (!m.CoverOpen) return false;
                    if (m.NeedsRamService && m.CanReseatRam()) m.ReseatRam();
                    Device.ClearPartLoose(partId);
                    Device.ApplyAll();
                    return true;
                case "cover":
                    if (!m.CoverOpen) return false;
                    m.CloseCover();
                    Device.ApplyAll();
                    return m.CoverClosed;
                default:
                    if (!PartDragResolver.IsGenericComponent(partId) || !m.CoverOpen) return false;
                    Device.ClearPartLoose(partId);
                    Device.ApplyAll();
                    return !Device.IsPartDetached(partId);
            }
        }

        private void Rebuild()
        {
            foreach (var h in hits) if (h != null) Destroy(h.gameObject);
            hits.Clear();
            ids.Clear();
            renderers.Clear();
            boundDevice = Device;
            placementJob = null;

            for (int i = 0; i < Device.PartBindings.Count; i++)
                AddPart(Device.PartBindings[i]);
        }

        private void AddPart(PartBinding binding)
        {
            if (binding == null || binding.transform == null)
                return;
            var go = new GameObject("PartHit_" + binding.id);
            go.transform.SetParent(transform, false);
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = HitRadius;
            var rs = binding.renderers;
            if (binding.id != "cover" && rs != null && rs.Length > 0)
            {
                var b = BoundsOf(rs);
                col.radius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * 0.55f, HitRadius, 0.11f);
            }
            go.AddComponent<PartHandle>().partId = binding.id;
            hits.Add(go.transform);
            ids.Add(binding.id);
            if (rs != null)
                foreach (var r in rs)
                    if (r != null && r.sharedMaterial != null) r.sharedMaterial.EnableKeyword("_EMISSION");
            renderers.Add(rs ?? new Renderer[0]);
        }

        private void SyncHits()
        {
            for (int i = 0; i < hits.Count; i++)
            {
                var hit = hits[i];
                if (hit == null) continue;
                var t = PartTransform(i);
                bool active = t != null && CanInteract(ids[i]);
                if (hit.gameObject.activeSelf != active) hit.gameObject.SetActive(active);
                if (t != null) hit.position = VisualCenter(t);
            }
        }

        private bool CanInteract(string id)
        {
            var m = Bench == null ? null : Bench.Model;
            if (m == null || Device.FindBinding(id) == null) return false;
            bool detached = Device.IsPartDetached(id);
            switch (id)
            {
                case "cover":
                    return detached || m.ScrewsRemoved >= m.ScrewTotal;
                case "battery":
                    if (m.NeedsBatteryReplacement)
                        return detached || (m.CoverOpen && m.CanRemoveBattery());
                    return detached || m.CoverOpen;
                case "ram0":
                case "ram1":
                    int idx = id == "ram1" ? 1 : 0;
                    if (m.NeedsRamService && m.RamRemovalRequired)
                        return detached || (m.CoverOpen && m.CanRemoveRam(idx));
                    return detached || m.CoverOpen;
                default:
                    return detached || m.CoverOpen;
            }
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
            var ray = cam.ScreenPointToRay(Input.mousePosition);
            var found = Physics.RaycastAll(ray, 5f);
            float best = float.MaxValue;
            int result = -1;
            for (int i = 0; i < found.Length; i++)
            {
                var handle = found[i].collider.GetComponent<PartHandle>();
                if (handle == null) continue;
                int idx = ids.IndexOf(handle.partId);
                if (idx < 0) continue;
                if (found[i].distance < best)
                {
                    best = found[i].distance;
                    result = idx;
                }
            }
            return result;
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
