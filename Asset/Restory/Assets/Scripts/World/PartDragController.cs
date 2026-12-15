using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Restory
{
    /// <summary>
    /// Grab a loose component with the left mouse button and drop it onto its
    /// socket to install it, or away from the socket to remove it.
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
        private Camera cam;
        private MaterialPropertyBlock mpb;
        private int hovered = -1;
        private int dragging = -1;
        private Vector3 dragPoint;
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
            SyncHits();

            if (dragging >= 0)
            {
                DragStep();
                return;
            }
            RestoreOverrides();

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
                dragPoint = PartTransform(hit).position;
            }
        }

        private void DragStep()
        {
            var t = PartTransform(dragging);
            if (t == null) { dragging = -1; BenchInputGuard.Release("part"); return; }

            Plane plane = new Plane(Vector3.up, new Vector3(0f, 0.79f, 0f));
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            float enter;
            if (plane.Raycast(ray, out enter))
            {
                dragPoint = ray.GetPoint(enter);
                dragPoint.y = DragHeight(t, dragPoint);
                t.position = Vector3.Lerp(t.position, dragPoint, Time.deltaTime * 18f);
            }

            Vector3 socket = SocketFor(dragging);
            bool near = PartDragResolver.IsNear(t.position, socket, SocketRadius);
            Highlight(dragging, true, near ? new Color(0.5f, 1f, 0.6f) : new Color(1f, 0.82f, 0.25f));
            Bench.BenchHud.ShowCursorProgress(near ? 1f : 0f, near ? "Lepaskan di soket" : "Seret ke soket / ke mat");

            if (!Input.GetMouseButtonUp(0) && !Input.GetMouseButtonUp(1)) return;

            ApplyDrop(dragging, near);
            dragging = -1;
            BenchInputGuard.Release("part");
            Bench.BenchHud.HideCursorProgress();
            ClearHover();
        }

        /// <summary>
        /// Keeps a dragged part just above whatever surface is directly beneath
        /// it. Only renderers that overlap the part's footprint count, so a
        /// raised cover does not lift every drop across the whole device.
        /// </summary>
        private float DragHeight(Transform dragged, Vector3 target)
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
            return Mathf.Max(surface + half + 0.004f, MatTopY + 0.012f);
        }

        private void RestoreOverrides()
        {
            var job = Bench == null ? null : Bench.Job;
            if (job == null) return;
            for (int i = 0; i < ids.Count; i++)
                JobPlacement.ApplyPart(job, ids[i], PartTransform(i));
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
            if (!PartDragResolver.IsKnownPart(id)) return;
            var t = PartTransform(index);
            Vector3 dropPos = t != null ? t.position : Vector3.zero;
            Quaternion dropRot = t != null ? t.rotation : Quaternion.identity;
            bool installed = false;
            switch (id)
            {
                case "battery":
                    if (near && m.CanInstallBattery()) { Bench.BenchHud.InstallBatteryFromDrag(); installed = true; }
                    else if (!near && m.CanRemoveBattery()) m.RemoveBattery();
                    break;
                case "ram0":
                case "ram1":
                    if (near && m.CanReseatRam()) { m.ReseatRam(); installed = true; }
                    break;
                case "cover":
                    if (near && m.CoverOpen) { m.CloseCover(); installed = true; }
                    else if (!near && !m.CoverOpen && m.ScrewsRemoved >= m.ScrewTotal) m.OpenCover();
                    break;
            }
            Device.ApplyAll();

            var t2 = t;
            if (t2 == null) t2 = PartTransform(index);
            if (!installed && t2 != null)
            {
                t2.position = dropPos;
                t2.rotation = dropRot;
                JobPlacement.StorePart(Bench.Job, id, dropPos, dropRot);
                StartCoroutine(Settle(t2));
            }
            else
            {
                JobPlacement.ClearPart(Bench.Job, id);
            }
            if (AudioManager.I != null) AudioManager.I.Sfx("SFX/shop/counter_knock", 0.6f);
        }

        /// <summary>Test/debug hook: simulate dragging a part out of its socket.</summary>
        public bool DebugRemove(string partId)
        {
            var m = Bench == null ? null : Bench.Model;
            if (m == null || Device == null) return false;
            switch (partId)
            {
                case "battery":
                    if (!m.CanRemoveBattery()) return false;
                    m.RemoveBattery();
                    break;
                case "cover":
                    if (m.CoverOpen || m.ScrewsRemoved < m.ScrewTotal) return false;
                    m.OpenCover();
                    break;
                default: return false;
            }
            Device.ApplyAll();
            return true;
        }

        /// <summary>Test/debug hook: simulate dragging a part onto its socket.</summary>
        public bool DebugInstall(string partId)
        {
            var m = Bench == null ? null : Bench.Model;
            if (m == null || Device == null) return false;
            switch (partId)
            {
                case "battery":
                    if (!m.CanInstallBattery()) return false;
                    if (Bench.BenchHud != null) Bench.BenchHud.InstallBatteryFromDrag();
                    else { m.InstallBattery(); Device.ApplyAll(); }
                    break;
                case "ram0":
                case "ram1":
                    if (!m.CanReseatRam()) return false;
                    m.ReseatRam();
                    Device.ApplyAll();
                    break;
                case "cover":
                    if (!m.CoverOpen) return false;
                    m.CloseCover();
                    Device.ApplyAll();
                    break;
                default: return false;
            }
            return true;
        }

        private void Rebuild()
        {
            foreach (var h in hits) if (h != null) Destroy(h.gameObject);
            hits.Clear(); ids.Clear(); renderers.Clear();
            boundDevice = Device;
            AddPart("battery", Device.Battery);
            AddPart("ram0", Device.Ram1);
            AddPart("ram1", Device.Ram2);
            AddPart("cover", Device.Cover);
        }

        private void AddPart(string id, Transform part)
        {
            if (part == null) { hits.Add(null); ids.Add(id); renderers.Add(new Renderer[0]); return; }
            var go = new GameObject("PartHit_" + id);
            go.transform.SetParent(transform, false);
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = HitRadius;
            go.AddComponent<PartHandle>().partId = id;
            hits.Add(go.transform);
            ids.Add(id);
            var rs = part.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rs) r.sharedMaterial.EnableKeyword("_EMISSION");
            renderers.Add(rs);
        }

        private void SyncHits()
        {
            for (int i = 0; i < hits.Count; i++)
            {
                var t = PartTransform(i);
                if (hits[i] != null && t != null) hits[i].position = t.position;
            }
        }

        private Transform PartTransform(int index)
        {
            if (index < 0 || index >= ids.Count) return null;
            switch (ids[index])
            {
                case "battery": return Device.Battery;
                case "ram0": return Device.Ram1;
                case "ram1": return Device.Ram2;
                case "cover": return Device.Cover;
                default: return null;
            }
        }

        private Vector3 SocketFor(int index)
        {
            switch (ids[index])
            {
                case "battery": return Device.BatteryHome;
                case "ram0": return Device.RamHome(0);
                case "ram1": return Device.RamHome(1);
                case "cover": return Device.CoverSocket;
                default: return Device.transform.position;
            }
        }

        private int RaycastPart()
        {
            var ray = cam.ScreenPointToRay(Input.mousePosition);
            var found = Physics.RaycastAll(ray, 5f);
            for (int i = 0; i < found.Length; i++)
            {
                var handle = found[i].collider.GetComponent<PartHandle>();
                if (handle != null) return ids.IndexOf(handle.partId);
            }
            return -1;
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

        private static string Label(string id)
        {
            switch (id)
            {
                case "battery": return "baterai";
                case "ram0":
                case "ram1": return "RAM";
                case "cover": return "tutup";
                default: return "bagian";
            }
        }
    }
}
