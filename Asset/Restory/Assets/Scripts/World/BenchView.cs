using System;
using UnityEngine;

namespace Restory
{
    public class BenchView : MonoBehaviour
    {
        public RepairDevice Device;
        public RepairModel Model;
        public BenchUI BenchHud;
        public ScrewInteraction Screws { get { return screwInteraction; } }
        public PartDragController Parts { get { return partDrag; } }
        public RepairJob Job { get { return currentJob; } }
        public Action Changed;
        public Vector3 DeviceCenter { get; private set; }
        public Rect MatRect { get; private set; }
        public Bounds TrayBounds { get; private set; }

        private GameObject current;
        private RepairJob currentJob;
        private RepairModel suspendedModel;
        private RepairJob suspendedJob;

        private GameObject tray;
        private Vector3 trayPoint;
        private BenchToolView toolView;
        private ScrewInteraction screwInteraction;
        private PartDragController partDrag;
        private DevicePlacer placer;

        private static readonly Vector3 MatCenter = new Vector3(0f, 0.758f, 0.18f);
        private const float MatHalfWidth = 0.625f;
        private const float MatHalfDepth = 0.31f;

        public void Enter(RepairJob job)
        {
            var keepModel = suspendedModel;
            var keepJob = suspendedJob;
            Exit(false);

            bool isPc = job != null && job.device == "pc";
            if (job != null && keepModel != null && keepJob == job)
                Model = keepModel;
            else
                Model = isPc ? RepairModel.PC(job.fault) : RepairModel.Laptop(job.fault);
            suspendedModel = null;
            suspendedJob = null;
            currentJob = job;

            string modelName;
            if (isPc) modelName = job.fault == "dust_clog" ? "DustyPC" : "PC";
            else modelName = job.fault == "dust_clog" ? "DustyLaptop" : "Laptop";

            var prefab = Resources.Load<GameObject>("Models/" + modelName);
            if (prefab == null)
            {
                Debug.LogError("[Bench] missing model " + modelName);
                return;
            }

            current = new GameObject("DeviceRoot");
            current.transform.SetParent(transform, false);
            var inst = Instantiate(prefab, current.transform);
            inst.name = modelName;
            inst.transform.localPosition = Vector3.zero;
            // Keep the imported root rotation/scale: the FBX carries the
            // Blender Z-up to Unity Y-up conversion and a 100x unit scale.

            MaterialFixer.Apply(inst, modelName);

            current.transform.rotation = isPc ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.Euler(180f, 0f, 0f);

            Bounds b = GetBounds(inst);
            Vector3 delta = new Vector3(
                MatCenter.x - b.center.x,
                MatCenter.y - b.min.y + 0.0012f,
                MatCenter.z - b.center.z);
            current.transform.position += delta;
            b = GetBounds(inst);
            DeviceCenter = b.center;

            float right = Mathf.Max(0.34f, b.extents.x + 0.10f);
            CreateScrewTray(new Vector3(b.center.x + right, MatCenter.y, b.center.z + 0.04f));

            Device = current.AddComponent<RepairDevice>();
            MatRect = new Rect(MatCenter.x - MatHalfWidth, MatCenter.z - MatHalfDepth,
                MatHalfWidth * 2f, MatHalfDepth * 2f);
            Device.Bind(Model, inst, isPc);
            Device.MatRect = MatRect;
            Device.MatTopY = MatCenter.y;
            Device.SetTray(trayPoint);
            DeviceCenter = Device.WorldBounds.center;

            var body = current.AddComponent<BoxCollider>();
            var bb = Device.WorldBounds;
            Vector3 scale = current.transform.lossyScale;
            body.center = current.transform.InverseTransformPoint(bb.center);
            body.size = new Vector3(
                bb.size.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
                bb.size.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)),
                bb.size.z / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));

            if (placer == null) placer = gameObject.AddComponent<DevicePlacer>();
            placer.Init(this, current.transform, currentJob);

            if (screwInteraction == null)
            {
                screwInteraction = gameObject.AddComponent<ScrewInteraction>();
            }
            screwInteraction.Bench = this;
            screwInteraction.Device = Device;

            if (partDrag == null)
                partDrag = gameObject.AddComponent<PartDragController>();
            partDrag.Bench = this;
            partDrag.Device = Device;

            if (toolView == null)
            {
                toolView = gameObject.AddComponent<BenchToolView>();
                toolView.Bench = this;
            }
        }

        private void CreateScrewTray(Vector3 position)
        {
            trayPoint = position;
            var prefab = Resources.Load<GameObject>("ModelsV2/Screw_Tray");
            if (prefab == null)
            {
                TrayBounds = new Bounds(position, new Vector3(0.09f, 0.02f, 0.05f));
                return;
            }
            tray = Instantiate(prefab, transform);
            tray.name = "ScrewTray";
            MaterialFixer.ApplyV2(tray);
            foreach (var c in tray.GetComponentsInChildren<Collider>(true)) Destroy(c);
            var b = GetBounds(tray);
            tray.transform.position += new Vector3(
                position.x - b.center.x,
                position.y - b.min.y,
                position.z - b.center.z);
            TrayBounds = GetBounds(tray);
            trayPoint = TrayBounds.center + Vector3.up * 0.006f;
        }

        private static Bounds GetBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.2f);
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        public void Exit(bool suspend = true)
        {
            if (suspend && currentJob != null && Model != null && !Model.Fixed)
            {
                suspendedModel = Model;
                suspendedJob = currentJob;
            }
            if (current != null) Destroy(current);
            current = null;
            if (tray != null) Destroy(tray);
            tray = null;
            Device = null;
            Model = null;
            currentJob = null;
        }

        public void NotifyChanged()
        {
            if (Changed != null) Changed();
        }
    }
}
