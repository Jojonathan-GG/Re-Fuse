using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Restory
{
    public class ScrewHandle : MonoBehaviour
    {
        public int Index;
    }

    /// <summary>
    /// Screw interaction without world-space marker UI: hovering a screw lights
    /// it up; hold with a driver to remove it, or drag a screw from the tray back
    /// into its hole one at a time.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class ScrewInteraction : MonoBehaviour
    {
        public BenchView Bench;
        public RepairDevice Device;

        private readonly List<Transform> hits = new List<Transform>();
        private readonly List<Transform> heads = new List<Transform>();
        private readonly List<Renderer[]> renderers = new List<Renderer[]>();
        private RepairDevice boundDevice;
        private Camera cam;
        private MaterialPropertyBlock mpb;
        private int hovered = -1;
        private int dragging = -1;
        private bool holding;
        private float holdTime;
        private Quaternion holdRotation;
        private Vector3 dragPoint;

        private const float HoleRadius = 0.055f;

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
                !Bench.BenchHud.Visible)
            {
                ClearHover();
                foreach (var h in heads) if (h != null) h.gameObject.SetActive(false);
                return;
            }

            var model = Bench.Model;
            if (model == null || model.Fixed) { ClearHover(); return; }

            if (boundDevice != Device) Rebuild();
            SyncHitPositions();
            UpdateHeadColors(model);
            if (dragging < 0 && Bench.Job != null)
            {
                for (int i = 0; i < Device.Screws.Length; i++)
                    if (ScrewPlacements.IsInTray(model, i))
                        JobPlacement.ApplyPart(Bench.Job, "screw_" + i, Device.Screws[i]);
            }

            if (dragging >= 0)
            {
                DragStep(model);
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                ClearHover();
                return;
            }

            if (!BenchInputGuard.IsFreeOr("screw"))
            {
                ClearHover();
                return;
            }

            int hit = RaycastScrew();
            bool removable = hit >= 0 && hit < Device.Screws.Length &&
                             ScrewPlacements.CanRemove(model, hit);
            bool installable = hit >= 0 && hit < Device.Screws.Length &&
                               ScrewPlacements.CanInstall(model, hit);
            if (hit < 0 || hit >= Device.Screws.Length || Device.Screws[hit] == null ||
                (!removable && !installable))
            {
                ClearHover();
                FinishHold(false, model);
                return;
            }

            if (hit != hovered)
            {
                ClearHover();
                hovered = hit;
                Highlight(hovered, true);
            }

            string tool = Bench.BenchHud.Tool;
            bool hasDriver = tool == "screwdriver" || tool == "electric";

            if (installable && model.CoverClosed && Input.GetMouseButtonDown(0) &&
                BenchInputGuard.TryClaim("screw"))
            {
                dragging = hit;
                dragPoint = Device.Screws[hit].position;
                Bench.BenchHud.Notify("Lepaskan baut tepat di lubangnya.");
                return;
            }

            if (removable && hasDriver && Input.GetMouseButtonDown(0) &&
                BenchInputGuard.TryClaim("screw"))
            {
                holding = true;
                holdTime = 0f;
                holdRotation = Device.Screws[hit].rotation;
                if (AudioManager.I != null)
                    AudioManager.I.Loop("screw", tool == "electric"
                        ? "SFX/tools/electric_screwdriver_loop" : "SFX/tools/screwdriver_turn_loop", 0.8f);
            }

            if (holding && hit == hovered)
                HoldStep(model, tool);
        }

        private void HoldStep(RepairModel model, string tool)
        {
            float need = tool == "electric" ? ScrewHead.ElectricHoldSeconds : ScrewHead.HoldSeconds;
            if (Input.GetMouseButton(0))
            {
                holdTime += Time.deltaTime;
                float k = Mathf.Clamp01(holdTime / need);
                if (Device.Screws[hovered] != null)
                    Device.Screws[hovered].Rotate(Vector3.up, 720f * Time.deltaTime, Space.Self);
                Bench.BenchHud.ShowCursorProgress(k, "Melepas baut");
                if (k >= 1f) FinishHold(true, model);
            }
            else
            {
                FinishHold(false, model);
            }
        }

        private void FinishHold(bool success, RepairModel model)
        {
            if (!holding) return;
            holding = false;
            BenchInputGuard.Release("screw");
            if (AudioManager.I != null) AudioManager.I.StopLoop("screw");
            Bench.BenchHud.HideCursorProgress();
            if (hovered >= 0 && hovered < Device.Screws.Length && Device.Screws[hovered] != null)
                Device.Screws[hovered].rotation = holdRotation;

            if (success && model != null && ScrewPlacements.CanRemove(model, hovered))
            {
                int idx = hovered;
                model.RemoveOneScrew();
                Device.PlayScrewRemoval(idx);
                if (AudioManager.I != null) AudioManager.I.Sfx("SFX/tools/screw_unscrew", 0.8f);
                ClearHover();
            }
        }

        private void DragStep(RepairModel model)
        {
            var t = Device.Screws[dragging];
            if (t == null) { dragging = -1; BenchInputGuard.Release("screw"); return; }

            Plane plane = new Plane(Vector3.up, new Vector3(0f, 0.79f, 0f));
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            float enter;
            if (plane.Raycast(ray, out enter))
            {
                dragPoint = ray.GetPoint(enter) + Vector3.up * 0.035f;
                t.position = Vector3.Lerp(t.position, dragPoint, Time.deltaTime * 18f);
            }

            Vector3 home = Device.ScrewHome(dragging);
            bool nearHole = Vector3.Distance(t.position, home) < HoleRadius;
            Highlight(dragging, true, nearHole ? new Color(0.5f, 1f, 0.6f) : new Color(1f, 0.82f, 0.25f));
            Bench.BenchHud.ShowCursorProgress(nearHole ? 1f : 0f, nearHole ? "Lepaskan di lubang" : "Seret baut");

            if (!Input.GetMouseButtonUp(0)) return;

            Bench.BenchHud.HideCursorProgress();
            if (nearHole && model.CoverClosed && ScrewPlacements.CanInstall(model, dragging))
            {
                model.InstallScrew();
                Device.PlayScrewInstallOne(dragging);
                if (AudioManager.I != null) AudioManager.I.Sfx("SFX/tools/screw_tighten", 0.9f);
            }
            else
            {
                JobPlacement.StorePart(Bench.Job, "screw_" + dragging, t.position, t.rotation);
                StartCoroutine(SettleScrew(t));
            }
            dragging = -1;
            BenchInputGuard.Release("screw");
            ClearHover();
        }

        private System.Collections.IEnumerator SettleScrew(Transform t)
        {
            if (t == null) yield break;
            Vector3 start = t.position;
            Quaternion rot = t.rotation;
            float time = 0f;
            while (time < 0.25f)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / 0.25f);
                t.position = start + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.03f);
                t.rotation = rot * Quaternion.Euler(0f, Mathf.Sin(k * Mathf.PI * 2f) * 6f, 0f);
                yield return null;
            }
            t.position = start;
            t.rotation = rot;
        }

        /// <summary>Test/debug hook: simulate dragging one screw out, in order.</summary>
        public bool DebugRemove(int index)
        {
            var m = Bench == null ? null : Bench.Model;
            if (m == null || Device == null || !ScrewPlacements.CanRemove(m, index)) return false;
            m.RemoveOneScrew();
            Device.PlayScrewRemoval(index);
            return true;
        }

        /// <summary>Test/debug hook: simulate dragging one screw in, in order.</summary>
        public bool DebugInstall(int index)
        {
            var m = Bench == null ? null : Bench.Model;
            if (m == null || Device == null || !m.CoverClosed ||
                !ScrewPlacements.CanInstall(m, index)) return false;
            m.InstallScrew();
            Device.PlayScrewInstallOne(index);
            if (Bench.Job != null) JobPlacement.ClearPart(Bench.Job, "screw_" + index);
            return true;
        }

        private void Rebuild()
        {
            foreach (var h in hits) if (h != null) Destroy(h.gameObject);
            foreach (var h in heads) if (h != null) Destroy(h.gameObject);
            hits.Clear();
            heads.Clear();
            renderers.Clear();
            boundDevice = Device;

            for (int i = 0; i < Device.Screws.Length; i++)
            {
                if (Device.Screws[i] == null) { hits.Add(null); heads.Add(null); renderers.Add(new Renderer[0]); continue; }
                var go = new GameObject("ScrewHit_" + i);
                go.transform.SetParent(transform, false);
                var col = go.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = ScrewHead.Radius;
                go.AddComponent<ScrewHandle>().Index = i;
                hits.Add(go.transform);

                var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.name = "ScrewHead_" + i;
                Destroy(head.GetComponent<Collider>());
                head.transform.SetParent(transform, false);
                head.transform.localScale = Vector3.one * 0.024f;
                head.GetComponent<Renderer>().sharedMaterial =
                    MaterialUtil.Flat(new Color(1f, 0.78f, 0.22f));
                heads.Add(head.transform);

                var rs = Device.Screws[i].GetComponentsInChildren<Renderer>(true);
                foreach (var r in rs) r.sharedMaterial.EnableKeyword("_EMISSION");
                renderers.Add(rs);
            }
        }

        private void UpdateHeadColors(RepairModel model)
        {
            if (model == null) return;
            for (int i = 0; i < heads.Count; i++)
            {
                if (heads[i] == null) continue;
                bool active = ScrewPlacements.CanRemove(model, i) ||
                              (model.CoverClosed && ScrewPlacements.CanInstall(model, i));
                var r = heads[i].GetComponent<Renderer>();
                if (r != null)
                    r.material.color = active ? new Color(1f, 0.78f, 0.22f) : new Color(0.35f, 0.26f, 0.12f);
            }
        }

        private void SyncHitPositions()
        {
            for (int i = 0; i < hits.Count; i++)
            {
                if (i >= Device.Screws.Length || Device.Screws[i] == null) continue;
                if (hits[i] != null) hits[i].position = Device.Screws[i].position;
                if (heads[i] != null) heads[i].position = Device.Screws[i].position;
            }
        }

        private int RaycastScrew()
        {
            var ray = cam.ScreenPointToRay(Input.mousePosition);
            var found = Physics.RaycastAll(ray, 5f);
            for (int i = 0; i < found.Length; i++)
            {
                var handle = found[i].collider.GetComponent<ScrewHandle>();
                if (handle != null) return handle.Index;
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
                    mpb.SetColor("_EmissionColor", c * 1.6f);
                    mpb.SetColor("_Color", c);
                    r.SetPropertyBlock(mpb);
                }
                else
                {
                    r.SetPropertyBlock(null);
                }
            }
        }

        private void ClearHover()
        {
            if (hovered >= 0) Highlight(hovered, false);
            hovered = -1;
            if (Bench != null && Bench.BenchHud != null) Bench.BenchHud.HideCursorProgress();
        }
    }
}
