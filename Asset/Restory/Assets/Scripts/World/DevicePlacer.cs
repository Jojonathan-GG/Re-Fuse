using UnityEngine;
using UnityEngine.EventSystems;

namespace Restory
{
    [DefaultExecutionOrder(200)]
    /// <summary>
    /// Device rotation only: hold R plus right mouse and drag for full 360°
    /// XYZ rotation. The device never leaves its mat position.
    /// </summary>
    public class DevicePlacer : MonoBehaviour
    {
        public BenchView Bench;
        public Transform Root;
        public RepairJob Job;

        private Vector3 lockedPosition;
        private Vector2 lastMouse;
        private bool rotating;

        public void Init(BenchView bench, Transform root, RepairJob job)
        {
            Bench = bench;
            Root = root;
            Job = job;
            lockedPosition = root.position;
            if (job != null && job.HasPlacement) root.rotation = job.DeviceRot;
        }

        private void Update()
        {
            if (Bench == null || Root == null || Bench.BenchHud == null || !Bench.BenchHud.Visible) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (!BenchInputGuard.IsFreeOr("device")) return;

            bool rotateKey = Input.GetKey(KeyCode.R);
            if (!rotateKey)
            {
                if (rotating) End();
                return;
            }

            if (Input.GetMouseButtonDown(1) && HitDeviceBody() && !rotating)
            {
                BenchInputGuard.TryClaim("device");
                rotating = true;
                lastMouse = Input.mousePosition;
            }

            if (rotating)
            {
                Vector2 now = Input.mousePosition;
                Vector2 delta = now - lastMouse;
                lastMouse = now;

                float roll = Input.GetKey(KeyCode.LeftShift) ? delta.x * 0.4f : 0f;
                Root.rotation = Quaternion.Euler(delta.y * 0.4f, delta.x * 0.4f, roll) * Root.rotation;
                Root.position = lockedPosition;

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

        private void End()
        {
            rotating = false;
            BenchInputGuard.Release("device");
            if (Job != null) JobPlacement.StoreDevice(Job, lockedPosition, Root.rotation);
        }
    }
}
