using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Restory
{
    public class Hud : MonoBehaviour
    {
        private Canvas canvas;
        private RectTransform root;
        private Text dayText;
        private Text clockText;
        private Text moneyText;
        private Text starText;
        private Text taskText;
        private RectTransform taskCard;
        private Button closeShopButton;
        private Action closeShopAction;
        private RectTransform queueCard;
        private Text queueText;

        private RectTransform toastPanel;
        private Text toastText;
        private readonly Queue<string> toastQueue = new Queue<string>();
        private bool toastRunning;

        private RectTransform tooltip;
        private Text tooltipText;
        private RectTransform floatLayer;

        private static readonly Color Paper = new Color32(0xF2, 0xE6, 0xC8, 0xFF);
        private static readonly Color Ink = new Color32(0x3A, 0x2A, 0x1E, 0xFF);
        private static readonly Color Wood = new Color32(0x3A, 0x2A, 0x1E, 0xF0);

        public void Build(GameState s, Action onCloseShop)
        {
            closeShopAction = onCloseShop;
            canvas = UIFactory.Canvas("HudCanvas", 50);
            canvas.transform.SetParent(transform, false);
            root = UIFactory.Rect(canvas.transform, "Root");
            UIFactory.SetFullScreen(root);

            var card = UIFactory.RoundedPanel(root, "HudCard", Wood, 14,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-324, -186), new Vector2(-24, -20));
            UIFactory.SetPivotKeepRect(card, new Vector2(1, 1));

            dayText = UIFactory.Label(card, "Hari 1 · Kamis", 20, new Color(0.85f, 0.78f, 0.64f), TextAnchor.MiddleLeft);
            var drt = dayText.rectTransform;
            drt.anchorMin = new Vector2(0, 0.78f);
            drt.anchorMax = new Vector2(1, 0.98f);
            drt.offsetMin = new Vector2(18, 0);
            drt.offsetMax = new Vector2(-18, 0);

            clockText = UIFactory.Label(card, "10:00", 38, Paper, TextAnchor.MiddleLeft, false, true);
            var crt = clockText.rectTransform;
            crt.anchorMin = new Vector2(0, 0.42f);
            crt.anchorMax = new Vector2(0.6f, 0.78f);
            crt.offsetMin = new Vector2(18, 0);
            crt.offsetMax = new Vector2(0, 0);

            moneyText = UIFactory.Label(card, "Rp 1.200.000", 24, new Color(1f, 0.86f, 0.55f), TextAnchor.MiddleLeft, false, true);
            var mrt = moneyText.rectTransform;
            mrt.anchorMin = new Vector2(0, 0.18f);
            mrt.anchorMax = new Vector2(1, 0.44f);
            mrt.offsetMin = new Vector2(18, 0);
            mrt.offsetMax = new Vector2(-18, 0);

            starText = UIFactory.Label(card, "***", 22, new Color(1f, 0.86f, 0.55f), TextAnchor.MiddleRight);
            var srt = starText.rectTransform;
            srt.anchorMin = new Vector2(0.6f, 0.42f);
            srt.anchorMax = new Vector2(1, 0.78f);
            srt.offsetMin = new Vector2(0, 0);
            srt.offsetMax = new Vector2(-18, 0);

            closeShopButton = UIFactory.Button(root, "Tutup Toko", new Color32(0x5A, 0x2A, 0x22, 0xF0), Paper, () =>
            {
                if (closeShopAction != null) closeShopAction();
            });
            var brt = closeShopButton.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1, 1);
            brt.anchorMax = new Vector2(1, 1);
            brt.pivot = new Vector2(1, 1);
            brt.sizeDelta = new Vector2(300, 46);
            brt.anchoredPosition = new Vector2(-24, -196);

            queueCard = UIFactory.RoundedPanel(root, "QueueCard", new Color(0.96f, 0.89f, 0.72f, 0.95f), 10,
                new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            UIFactory.SetPivotKeepRect(queueCard, new Vector2(1, 1));
            queueCard.sizeDelta = new Vector2(300, 40);
            queueCard.anchoredPosition = new Vector2(-24, -252);
            queueText = UIFactory.Label(queueCard, "Antrean 0/3", 18, Ink, TextAnchor.MiddleCenter);
            UIFactory.SetFullScreen(queueText.rectTransform);
            queueCard.gameObject.SetActive(false);

            taskCard = UIFactory.RoundedPanel(root, "TaskCard", new Color(0.96f, 0.91f, 0.78f, 0.94f), 12,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-444, 24), new Vector2(-24, 136));
            UIFactory.SetPivotKeepRect(taskCard, new Vector2(1, 0));
            var taskHeader = UIFactory.Label(taskCard, "CATATAN HARI INI", 15, new Color(0.45f, 0.35f, 0.24f), TextAnchor.UpperLeft);
            var thrt = taskHeader.rectTransform;
            thrt.anchorMin = new Vector2(0, 0.66f);
            thrt.anchorMax = new Vector2(1, 0.95f);
            thrt.offsetMin = new Vector2(18, 0);
            thrt.offsetMax = new Vector2(-18, 0);

            taskText = UIFactory.Label(taskCard, "Buka tirai toko", 21, Ink, TextAnchor.UpperLeft, true);
            var trt = taskText.rectTransform;
            trt.anchorMin = new Vector2(0, 0.08f);
            trt.anchorMax = new Vector2(1, 0.66f);
            trt.offsetMin = new Vector2(18, 0);
            trt.offsetMax = new Vector2(-18, 0);

            toastPanel = UIFactory.RoundedPanel(root, "Toast", new Color(0.08f, 0.06f, 0.05f, 0.86f), 10,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 24), new Vector2(584, 92));
            UIFactory.SetPivotKeepRect(toastPanel, new Vector2(0, 0));
            toastText = UIFactory.Label(toastPanel, "", 20, Paper, TextAnchor.MiddleLeft);
            UIFactory.SetFullScreen(toastText.rectTransform);
            toastText.rectTransform.offsetMin = new Vector2(18, 6);
            toastText.rectTransform.offsetMax = new Vector2(-18, -6);
            toastPanel.gameObject.SetActive(false);

            tooltip = UIFactory.RoundedPanel(root, "Tooltip", new Color(0.08f, 0.06f, 0.05f, 0.9f), 8,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(240, 34));
            tooltip.pivot = new Vector2(0, 0);
            tooltipText = UIFactory.Label(tooltip, "", 18, Paper, TextAnchor.MiddleCenter);
            UIFactory.SetFullScreen(tooltipText.rectTransform);
            tooltip.gameObject.SetActive(false);

            floatLayer = UIFactory.Rect(root, "FloatLayer");
            UIFactory.SetFullScreen(floatLayer);

            Refresh(s, null);
        }

        public static string Rp(int value)
        {
            bool neg = value < 0;
            long v = Math.Abs((long)value);
            string digits = v.ToString();
            string outStr = "";
            int count = 0;
            for (int i = digits.Length - 1; i >= 0; i--)
            {
                outStr = digits[i] + outStr;
                count++;
                if (count % 3 == 0 && i > 0) outStr = "." + outStr;
            }
            return (neg ? "-Rp " : "Rp ") + outStr;
        }

        public void Refresh(GameState s, GameClock c)
        {
            if (s == null) return;
            if (dayText != null)
                dayText.text = "Hari " + s.Day + " · " + GameClock.Weekday(s.Day);
            if (clockText != null && c != null)
                clockText.text = c.TimeText();
            if (moneyText != null)
                moneyText.text = Rp(s.Money);
            if (starText != null)
                starText.text = new string('*', Mathf.Clamp(s.Reputation, 1, 5));
            if (queueCard != null)
            {
                bool show = s.QueuedJobs != null && s.QueuedJobs.Count > 0;
                queueCard.gameObject.SetActive(show);
                if (show && queueText != null)
                    queueText.text = "Antrean  " + s.QueuedJobs.Count + "/" + GameState.MaxQueue;
            }
        }

        public void SetTask(string text)
        {
            if (taskText != null) taskText.text = text;
        }

        public void ShowCloseShop(bool on, Action cb = null)
        {
            if (cb != null) closeShopAction = cb;
            if (closeShopButton != null) closeShopButton.gameObject.SetActive(on);
        }

        public void Toast(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return;
            toastQueue.Enqueue(msg);
            if (!toastRunning) StartCoroutine(ToastRoutine());
        }

        private IEnumerator ToastRoutine()
        {
            toastRunning = true;
            while (toastQueue.Count > 0)
            {
                toastText.text = toastQueue.Dequeue();
                toastPanel.gameObject.SetActive(true);
                yield return new WaitForSecondsRealtime(2.6f);
            }
            toastPanel.gameObject.SetActive(false);
            toastRunning = false;
        }

        public void FloatMoney(string text, Vector2 screenPos)
        {
            var label = UIFactory.Label(floatLayer, text, 30, new Color(1f, 0.88f, 0.5f), TextAnchor.MiddleCenter, false, true);
            var rt = label.rectTransform;
            rt.sizeDelta = new Vector2(320, 44);
            Vector2 local;
            var canvasRect = (RectTransform)canvas.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, null, out local);
            rt.anchoredPosition = local;
            StartCoroutine(FloatRoutine(rt, label));
        }

        private IEnumerator FloatRoutine(RectTransform rt, Text label)
        {
            float t = 0f;
            Vector2 start = rt.anchoredPosition;
            while (t < 1.2f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 1.2f);
                rt.anchoredPosition = start + new Vector2(0, 70f * k);
                var c = label.color;
                c.a = 1f - k;
                label.color = c;
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }

        public void SetTooltip(string text)
        {
            if (tooltip == null) return;
            if (string.IsNullOrEmpty(text))
            {
                tooltip.gameObject.SetActive(false);
                return;
            }
            tooltipText.text = text;
            tooltip.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (tooltip != null && tooltip.gameObject.activeSelf && canvas != null)
            {
                Vector2 local;
                var canvasRect = (RectTransform)canvas.transform;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, Input.mousePosition, null, out local);
                Rect r = canvasRect.rect;
                float x = Mathf.Clamp(local.x + 16f, r.xMin, r.xMax - 246f);
                float y = Mathf.Clamp(local.y + 14f, r.yMin, r.yMax - 40f);
                tooltip.anchoredPosition = new Vector2(x, y);
            }
        }

        public bool Visible
        {
            get { return canvas != null && canvas.gameObject.activeSelf; }
        }

        public void SetVisible(bool on)
        {
            if (canvas != null) canvas.gameObject.SetActive(on);
        }
    }
}
