using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Restory
{
    /// <summary>
    /// Shows the selected repair tool as a 3D prop above the bench and animates
    /// it while the player holds the mouse button.
    /// </summary>
    public class BenchToolView : MonoBehaviour
    {
        public const bool ShowToolModels = false;
        public BenchView Bench;

        private readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
        private GameObject holder;
        private GameObject model;
        private string shown = "";
        private float hideTimer;

        private static readonly Dictionary<string, string> Assets = new Dictionary<string, string>
        {
            { "screwdriver", "Screwdriver" },
            { "electric", "Electric_Screwdriver" },
            { "duster", "Air_Duster" },
            { "brush", "Thick_Brush" }
        };

        private void Update()
        {
            if (!ShowToolModels)
            {
                Hide();
                return;
            }
            if (Bench == null || Bench.Device == null || Bench.BenchHud == null)
            {
                Hide();
                return;
            }
            if (!Bench.BenchHud.Visible)
            {
                Hide();
                return;
            }

            string tool = Bench.BenchHud.Tool;
            if (string.IsNullOrEmpty(tool) || tool == "hand" || !Assets.ContainsKey(tool))
            {
                Hide();
                return;
            }

            var cam = Camera.main;
            if (cam == null) { Hide(); return; }

            Plane plane = new Plane(Vector3.up, new Vector3(0f, 0.795f, 0f));
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            float enter;
            if (!plane.Raycast(ray, out enter))
            {
                Hide();
                return;
            }

            Vector3 hit = ray.GetPoint(enter);
            if ((hit - Bench.DeviceCenter).sqrMagnitude > 0.85f * 0.85f)
            {
                Hide();
                return;
            }

            Ensure(tool);
            hideTimer = 0.25f;
            holder.SetActive(true);

            float bob = Mathf.Sin(Time.unscaledTime * 2.6f) * 0.004f;
            holder.transform.position = hit + new Vector3(0.02f, 0.045f + bob, 0.02f);

            Vector3 pose = ToolPose.RotationFor(tool);
            float spin = 0f;
            if (Input.GetMouseButton(0))
            {
                if (tool == "screwdriver" || tool == "electric") spin = Time.unscaledTime * 520f;
                else if (tool == "brush") pose.y += Mathf.Sin(Time.unscaledTime * 7f) * 12f;
                else if (tool == "duster") pose.z += Mathf.Sin(Time.unscaledTime * 9f) * 6f;
            }
            holder.transform.rotation = Quaternion.Euler(pose.x, pose.y + spin, pose.z);
        }

        private void Ensure(string tool)
        {
            if (shown == tool && holder != null) return;

            if (holder != null) holder.SetActive(false);
            shown = tool;

            if (!cache.TryGetValue(tool, out holder) || holder == null)
            {
                holder = new GameObject("Tool_" + tool);
                holder.transform.SetParent(transform, false);

                var prefab = Resources.Load<GameObject>("ModelsV2/" + Assets[tool]);
                if (prefab == null) return;
                model = Instantiate(prefab, holder.transform);
                model.name = Assets[tool];
                MaterialFixer.ApplyV2(model);
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) Destroy(c);
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }

                var b = GetBounds(model);
                model.transform.position += holder.transform.position - b.center;
                cache[tool] = holder;
            }
        }

        private void Hide()
        {
            if (holder != null) holder.SetActive(false);
            shown = "";
        }

        private static Bounds GetBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
