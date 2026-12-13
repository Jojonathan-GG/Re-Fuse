using UnityEngine;
using UnityEngine.EventSystems;

namespace Restory
{
    [DefaultExecutionOrder(200)]
    /// <summary>
    /// Lets the player slide and yaw the whole device on the cutting mat.
    /// Placement is stored on the RepairJob for this bench session only.
    /// </summary>
    public class DevicePlacer : MonoBehaviour
    {
        public BenchView Bench;
        public Transform Root;
        public RepairJob Job;

        private Quaternion baseRotation;
        private bool dragging;
        private bool rotating;
        private Vector2 startMouse;
        private Quaternion startRotation;
        private Vector3 grabOffset;

        private const float MinX = -0.60f, MaxX = 0.60f;
        private const float MinZ = -0.11f, MaxZ = 0.47f;

        public void Init(BenchView bench, Transform root, RepairJob job)
        {
            Bench = bench;
            Root = root;
            Job = job;
            baseRotation = root.rotation;
        }

        private void Update()
        {
            if (Bench == null || Root == null || Bench.BenchHud == null || !Bench.BenchHud.Visible) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (!BenchInputGuard.IsFreeOr("device")) return;

            bool overDevice = HitDeviceBody();
            if (Input.GetMouseButtonDown(0) && overDevice && !dragging && !rotating)
            {
                BenchInputGuard.TryClaim("device");
                dragging = true;
                Vector3 p;
                if (PlanePoint(out p)) grabOffset = Root.position - p;
            }
            if (Input.GetMouseButtonDown(1) && overDevice && !dragging && !rotating)
            {
                BenchInputGuard.TryClaim("device");
                rotating = true;
                startMouse = Input.mousePosition;
                startRotation = Root.rotation;
            }

            if (dragging)
            {
                Vector3 p;
                if (PlanePoint(out p))
                {
                    p += grabOffset;
                    p.x = Mathf.Clamp(p.x, MinX, MaxX);
                    p.z = Mathf.Clamp(p.z, MinZ, MaxZ);
                    p.y = 0.758f;
                    Root.position = p;
                }
                if (!Input.GetMouseButton(0)) End();
            }
            else if (rotating)
            {
                float yaw = (Input.mousePosition.x - startMouse.x) * 0.25f;
                Root.rotation = Quaternion.Euler(0f, yaw, 0f) * baseRotation;
                if (!Input.GetMouseButton(1)) End();
            }
        }

        private bool HitDeviceBody()
        {
            var cam = Camera.main;
            if (cam == null || Root == null) return false;
            var hits = Physics.RaycastAll(cam.ScreenPointToRay(Input.mousePosition), 5f);
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i].collider;
                if (c == null || c.isTrigger) continue;
                if (c.GetComponent<ScrewHandle>() != null || c.GetComponent<PartHandle>() != null)
                    return false;
                if (c.transform.IsChildOf(Root)) return true;
            }
            return false;
        }

        private bool PlanePoint(out Vector3 point)
        {
            var cam = Camera.main;
            if (cam == null) { point = Root.position; return false; }
            Plane plane = new Plane(Vector3.up, new Vector3(0f, 0.79f, 0f));
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            float enter;
            if (!plane.Raycast(ray, out enter)) { point = Root.position; return false; }
            point = ray.GetPoint(enter);
            return true;
        }

        private void End()
        {
            dragging = false;
            rotating = false;
            BenchInputGuard.Release("device");
            if (Job != null) JobPlacement.StoreDevice(Job, Root.position, Root.rotation);
        }
    }
}
