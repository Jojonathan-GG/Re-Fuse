using System;
using UnityEngine;
using UnityEngine.UI;

namespace Restory
{
    public class TitleUI : MonoBehaviour
    {
        private Canvas canvas;
        private RectTransform root;
        private bool built;

        public bool Visible { get { return canvas != null && canvas.gameObject.activeSelf; } }

        private void Build()
        {
            if (built) return;
            built = true;
            canvas = UIFactory.Canvas("TitleCanvas", 100);
            canvas.transform.SetParent(transform, false);
            root = UIFactory.Rect(canvas.transform, "Root");
            UIFactory.SetFullScreen(root);
        }

        public void Show(bool hasSave, Action onNew, Action onContinue)
        {
            Build();
            canvas.gameObject.SetActive(true);
            for (int i = root.childCount - 1; i >= 0; i--)
                Destroy(root.GetChild(i).gameObject);

            var bg = UIFactory.Raw(root, UIFactory.LoadTexture("UI/bg_morning"), Color.white);
            UIFactory.SetFullScreen(bg.rectTransform);
            bg.rectTransform.anchorMin = Vector2.zero;
            bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;
            bg.uvRect = new Rect(0, 0.1f, 1, 1);

            var dim = UIFactory.Panel(root, "Dim", new Color(0.05f, 0.03f, 0.02f, 0.32f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var bottom = UIFactory.Panel(root, "BottomShade", new Color(0.03f, 0.02f, 0.02f, 0.78f),
                new Vector2(0, 0), new Vector2(1, 0.42f), Vector2.zero, Vector2.zero);

            var title = UIFactory.Label(root, "Restory", 118, new Color32(0xF2, 0xE6, 0xC8, 0xFF), TextAnchor.MiddleCenter, true);
            var trt = title.rectTransform;
            trt.anchorMin = new Vector2(0, 0.60f);
            trt.anchorMax = new Vector2(1, 0.85f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            var sub = UIFactory.Label(root, "Servis Elektronik  •  2004", 30, new Color32(0xD8, 0xC4, 0x9A, 0xFF), TextAnchor.MiddleCenter);
            var srt = sub.rectTransform;
            srt.anchorMin = new Vector2(0, 0.53f);
            srt.anchorMax = new Vector2(1, 0.61f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;

            var newBtn = UIFactory.Button(root, "Mulai Baru", new Color32(0x4A, 0x33, 0x22, 0xFF), new Color32(0xF2, 0xE6, 0xC8, 0xFF), () =>
            {
                if (onNew != null) onNew();
            });
            var nrt = newBtn.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0.5f, 0.34f);
            nrt.anchorMax = new Vector2(0.5f, 0.34f);
            nrt.sizeDelta = new Vector2(340, 62);
            nrt.anchoredPosition = Vector2.zero;

            var contBtn = UIFactory.Button(root, "Lanjutkan", new Color32(0x3A, 0x4A, 0x5A, 0xFF), new Color32(0xF2, 0xE6, 0xC8, 0xFF), () =>
            {
                if (onContinue != null) onContinue();
            });
            var crt = contBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.24f);
            crt.anchorMax = new Vector2(0.5f, 0.24f);
            crt.sizeDelta = new Vector2(340, 62);
            crt.anchoredPosition = Vector2.zero;
            contBtn.interactable = hasSave;

            var foot = UIFactory.Label(root,
                "Klik untuk memilih  •  Esc untuk menu  •  Spasi untuk petunjuk di meja kerja",
                18, new Color32(0xBC, 0xAE, 0x92, 0xFF), TextAnchor.MiddleCenter);
            var frt = foot.rectTransform;
            frt.anchorMin = new Vector2(0, 0.04f);
            frt.anchorMax = new Vector2(1, 0.10f);
            frt.offsetMin = new Vector2(24, 0);
            frt.offsetMax = new Vector2(-24, 0);
        }

        public void Hide()
        {
            if (canvas != null) canvas.gameObject.SetActive(false);
        }
    }
}
