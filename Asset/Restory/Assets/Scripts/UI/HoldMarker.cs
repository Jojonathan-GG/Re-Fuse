using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Restory
{
    /// <summary>A circular UI marker that must be held (or continuously) to act on a bench element.</summary>
    public class HoldMarker : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float Need = 0.45f;
        public bool Continuous;
        public Action<float> Tick;
        public Action Done;
        public Action OnStart;
        public Action OnStop;
        public Image Fill;

        public bool Holding { get; private set; }

        private float progress;

        public void Setup(float need, bool continuous, Action<float> tick, Action done, Action onStart = null, Action onStop = null)
        {
            Need = Mathf.Max(0.05f, need);
            Continuous = continuous;
            Tick = tick;
            Done = done;
            OnStart = onStart;
            OnStop = onStop;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!gameObject.activeInHierarchy) return;
            Holding = true;
            progress = 0f;
            if (Fill != null) Fill.fillAmount = 0f;
            if (OnStart != null) OnStart();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            StopHold();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            StopHold();
        }

        private void StopHold()
        {
            if (!Holding) return;
            Holding = false;
            progress = 0f;
            if (Fill != null) Fill.fillAmount = 0f;
            if (OnStop != null) OnStop();
        }

        /// <summary>Abort the current hold (e.g. when the marker's action changes).</summary>
        public void Cancel()
        {
            StopHold();
        }

        private void OnDisable()
        {
            StopHold();
        }

        private void Update()
        {
            if (!Holding) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (Tick != null) Tick(dt);

            if (Continuous) return;

            progress += dt;
            if (Fill != null) Fill.fillAmount = Mathf.Clamp01(progress / Need);
            if (progress >= Need)
            {
                Holding = false;
                progress = 0f;
                if (Fill != null) Fill.fillAmount = 0f;
                if (OnStop != null) OnStop();
                if (Done != null) Done();
            }
        }
    }
}
