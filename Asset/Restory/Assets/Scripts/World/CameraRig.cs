using System.Collections;
using UnityEngine;

namespace Restory
{
    public class CameraRig : MonoBehaviour
    {
        public Camera Cam;
        public bool ShopMode = true;

        private static readonly Vector3 ShopPos = new Vector3(0f, 1.82f, 2.05f);
        private static readonly Vector3 ShopPivot = new Vector3(0f, 1.16f, -0.20f);
        private const float ShopFov = 42f;
        private const float MaxPanDeg = 6f;

        private bool transitioning;
        private int transitionToken;
        private float pan;
        private float panTarget;

        public void Build()
        {
            var go = new GameObject("MainCamera");
            go.transform.SetParent(transform, false);
            Cam = go.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color32(0x16, 0x12, 0x0E, 0xFF);
            Cam.nearClipPlane = 0.03f;
            Cam.farClipPlane = 60f;
            Cam.allowHDR = false;
            go.AddComponent<AudioListener>();
            go.tag = "MainCamera";
            ShopInstant();
        }

        public void ShopInstant()
        {
            transitionToken++;
            ShopMode = true;
            transitioning = false;
            pan = panTarget = 0f;
            Cam.fieldOfView = ShopFov;
            ApplyShop(0f);
        }

        private void ApplyShop(float yawDeg)
        {
            Vector3 offset = ShopPos - ShopPivot;
            offset = Quaternion.Euler(0f, yawDeg, 0f) * offset;
            Cam.transform.position = ShopPivot + offset;
            Cam.transform.rotation = Quaternion.LookRotation((ShopPivot - Cam.transform.position).normalized, Vector3.up);
        }

        public void SetPan(float t)
        {
            panTarget = Mathf.Clamp(t, -1f, 1f) * MaxPanDeg;
        }

        public IEnumerator ToBench(Vector3 devicePos, bool pc, float duration = 0.65f)
        {
            int token = ++transitionToken;
            ShopMode = false;
            transitioning = true;
            float back = pc ? 1.08f : 0.62f;
            float height = pc ? 0.72f : 0.52f;
            Vector3 targetPos = devicePos + new Vector3(0f, height, back);
            Vector3 lookAt = devicePos + new Vector3(0f, 0.03f, 0.02f);
            Quaternion targetRot = Quaternion.LookRotation((lookAt - targetPos).normalized, Vector3.up);

            Vector3 startPos = Cam.transform.position;
            Quaternion startRot = Cam.transform.rotation;
            float startFov = Cam.fieldOfView;
            float t = 0f;
            if (duration <= 0.01f) duration = 0.01f;
            while (t < duration)
            {
                if (token != transitionToken) yield break;
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
                Cam.transform.position = Vector3.Lerp(startPos, targetPos, k);
                Cam.transform.rotation = Quaternion.Slerp(startRot, targetRot, k);
                Cam.fieldOfView = Mathf.Lerp(startFov, 40f, k);
                yield return null;
            }
            if (token != transitionToken) yield break;
            Cam.transform.position = targetPos;
            Cam.transform.rotation = targetRot;
            Cam.fieldOfView = 40f;
            transitioning = false;
        }

        public IEnumerator ToShop(float duration = 0.6f)
        {
            int token = ++transitionToken;
            transitioning = true;
            Vector3 startPos = Cam.transform.position;
            Quaternion startRot = Cam.transform.rotation;
            float startFov = Cam.fieldOfView;

            Quaternion panRot = Quaternion.Euler(0f, pan, 0f);
            Vector3 endPos = ShopPivot + panRot * (ShopPos - ShopPivot);
            Quaternion endRot = Quaternion.LookRotation((ShopPivot - endPos).normalized, Vector3.up);

            float t = 0f;
            if (duration <= 0.01f) duration = 0.01f;
            while (t < duration)
            {
                if (token != transitionToken) yield break;
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
                Cam.transform.position = Vector3.Lerp(startPos, endPos, k);
                Cam.transform.rotation = Quaternion.Slerp(startRot, endRot, k);
                Cam.fieldOfView = Mathf.Lerp(startFov, ShopFov, k);
                yield return null;
            }
            if (token != transitionToken) yield break;
            Cam.transform.position = endPos;
            Cam.transform.rotation = endRot;
            Cam.fieldOfView = ShopFov;
            ShopMode = true;
            transitioning = false;
        }

        private void Update()
        {
            if (!ShopMode || transitioning || Cam == null) return;

            float width = Mathf.Max(1f, Screen.width);
            float mx = Input.mousePosition.x;
            float edge = Mathf.Min(140f, width * 0.15f);
            float target = 0f;
            if (mx < edge) target = -(1f - mx / edge);
            else if (mx > width - edge) target = (1f - (width - mx) / edge);

            panTarget = Mathf.Clamp(target, -1f, 1f) * MaxPanDeg;
            pan = Mathf.Lerp(pan, panTarget, Time.deltaTime * 4f);
            ApplyShop(pan);
        }
    }
}
