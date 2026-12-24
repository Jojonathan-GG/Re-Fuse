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
    /// Screw interaction: with Obeng / Obeng Listrik selected, hover a bright
    /// screw and hold to remove or install it. Tangan cannot turn screws.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class ScrewInteraction : MonoBehaviour
    {
        public BenchView Bench;
        public RepairDevice Device;

        private readonly List<Transform> hits = new List<Transform>();
        private readonly List<Renderer[]> renderers = new List<Renderer[]>();
        private RepairDevice boundDevice;
        private Camera cam;
        private MaterialPropertyBlock mpb;
        private int hovered = -1;
        private bool holding;
        private bool holdInstall;
        private int holdIndex;
        private float holdTime;
        private Quaternion holdRotation;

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
                return;
            }

            var model = Bench.Model;
            if (model == null || model.Fixed) { ClearHover(); return; }

            if (boundDevice != Device) Rebuild();
            SyncHitPositions();

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                if (holding) FinishHold(false, model);
                ClearHover();
                return;
            }

            if (!BenchInputGuard.IsFreeOr("screw"))
            {
                if (holding) FinishHold(false, model);
                ClearHover();
                return;
            }

            string tool = Bench.BenchHud.Tool;
            if (!ScrewPlacements.HasDriver(tool))
            {
                // Screws cannot be opened or installed while bare-handed.
                if (holding) FinishHold(false, model);
                ClearHover();
                return;
            }

            if (holding && !FacingCamera(holdIndex)) FinishHold(false, model);

            int hit = RaycastScrew();
            if (hit >= 0 && !FacingCamera(hit)) hit = -1;
            bool removable = hit >= 0 && hit < Device.Screws.Length &&
                             !model.CoverOpen &&
                             ScrewPlacements.CanRemove(model, hit);
            bool installable = hit >= 0 && hit < Device.Screws.Length &&
                               model.CoverOpenedOnce && model.CoverClosed &&
                               ScrewPlacements.CanInstall(model, hit);
            if (hit < 0 || hit >= Device.Screws.Length || Device.Screws[hit] == null ||
                (!removable && !installable))
            {
                if (holding) FinishHold(false, model);
                ClearHover();
                return;
            }

            if (hit != hovered)
            {
                if (holding) FinishHold(false, model);
                ClearHover();
                hovered = hit;
                Highlight(hovered, true);
            }

            if (!holding && Input.GetMouseButtonDown(0) &&
                BenchInputGuard.TryClaim("screw"))
            {
                holding = true;
                holdInstall = installable && !removable;
                holdIndex = hit;
                holdTime = 0f;
                holdRotation = Device.Screws[hit].rotation;
                if (AudioManager.I != null)
                    AudioManager.I.Loop("screw", tool == "electric"
                        ? "SFX/tools/electric_screwdriver_loop" : "SFX/tools/screwdriver_turn_loop", 0.8f);
            }

            if (holding)
                HoldStep(model, tool);
        }

        private void HoldStep(RepairModel model, string tool)
        {
            if (!ScrewPlacements.HasDriver(tool)) { FinishHold(false, model); return; }
            float need = tool == "electric" ? ScrewHead.ElectricHoldSeconds : ScrewHead.HoldSeconds;
            if (Input.GetMouseButton(0))
            {
                holdTime += Time.deltaTime;
                float k = Mathf.Clamp01(holdTime / need);
                int idx = holdIndex;
                if (idx >= 0 && idx < Device.Screws.Length && Device.Screws[idx] != null)
                {
                    float spin = holdInstall ? -720f : 720f;
                    Device.Screws[idx].Rotate(Vector3.up, spin * Time.deltaTime, Space.Self);
                }
                Bench.BenchHud.ShowCursorProgress(k, holdInstall ? "Memasang baut" : "Melepas baut");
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
            int idx = holdIndex;
            if (idx >= 0 && idx < Device.Screws.Length && Device.Screws[idx] != null)
                Device.Screws[idx].rotation = holdRotation;

            if (success && model != null && idx >= 0 && idx < Device.Screws.Length)
            {
                if (holdInstall && model.CoverClosed && ScrewPlacements.CanInstall(model, idx))
                {
                    if (model.InstallScrew())
                    {
                        Device.PlayScrewInstallOne(idx);
                        if (Bench.Job != null) JobPlacement.ClearPart(Bench.Job, "screw_" + idx);
                        if (AudioManager.I != null) AudioManager.I.Sfx("SFX/tools/screw_tighten", 0.9f);
                    }
                    ClearHover();
                }
                else if (!holdInstall && !model.CoverOpen && ScrewPlacements.CanRemove(model, idx))
                {
                    model.RemoveOneScrew();
                    Device.PlayScrewRemoval(idx);
                    if (AudioManager.I != null) AudioManager.I.Sfx("SFX/tools/screw_unscrew", 0.8f);
                    ClearHover();
                }
            }
            holdInstall = false;
        }

        private bool FacingCamera(int index)
        {
            if (Device == null) return true;
            cam = cam != null ? cam : Camera.main;
            if (cam == null) return true;
            return Device.ScrewFacingCamera(index, cam.transform.position);
        }

        /// <summary>Test/debug hook: simulate turning one screw out, in order.</summary>
        public bool DebugRemove(int index)
        {
            var m = Bench == null ? null : Bench.Model;
            if (m == null || Device == null || !ScrewPlacements.CanRemove(m, index)) return false;
            if (!FacingCamera(index)) return false;
            m.RemoveOneScrew();
            Device.PlayScrewRemoval(index);
            return true;
        }

        /// <summary>Test/debug hook: simulate turning one screw in, in order.</summary>
        public bool DebugInstall(int index)
        {
            var m = Bench == null ? null : Bench.Model;
            if (m == null || Device == null || !m.CoverClosed ||
                !ScrewPlacements.CanInstall(m, index)) return false;
            if (!FacingCamera(index)) return false;
            if (!m.InstallScrew()) return false;
            Device.PlayScrewInstallOne(index);
            if (Bench.Job != null) JobPlacement.ClearPart(Bench.Job, "screw_" + index);
            return true;
        }

        private void Rebuild()
        {
            foreach (var h in hits) if (h != null) Destroy(h.gameObject);
            hits.Clear();
            renderers.Clear();
            boundDevice = Device;

            for (int i = 0; i < Device.Screws.Length; i++)
            {
                if (Device.Screws[i] == null) { hits.Add(null); renderers.Add(new Renderer[0]); continue; }
                var go = new GameObject("ScrewHit_" + i);
                go.transform.SetParent(transform, false);
                var col = go.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = ScrewHead.Radius;
                go.AddComponent<ScrewHandle>().Index = i;
                hits.Add(go.transform);

                var rs = Device.Screws[i].GetComponentsInChildren<Renderer>(true);
                foreach (var r in rs) r.sharedMaterial.EnableKeyword("_EMISSION");
                renderers.Add(rs);
            }
        }

        private void SyncHitPositions()
        {
            for (int i = 0; i < hits.Count; i++)
            {
                if (i >= Device.Screws.Length || Device.Screws[i] == null) continue;
                if (hits[i] != null) hits[i].position = Device.Screws[i].position;
            }
        }

        private int RaycastScrew()
        {
            var ray = cam.ScreenPointToRay(Input.mousePosition);
            var found = Physics.RaycastAll(ray, 5f);
            float best = float.MaxValue;
            int result = -1;
            for (int i = 0; i < found.Length; i++)
            {
                var handle = found[i].collider.GetComponent<ScrewHandle>();
                if (handle == null || found[i].distance >= best) continue;
                best = found[i].distance;
                result = handle.Index;
            }
            return result;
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
