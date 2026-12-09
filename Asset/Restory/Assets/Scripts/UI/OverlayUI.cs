using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Restory
{
    public class OverlayUI : MonoBehaviour
    {
        private Canvas canvas;
        private Image fadeImage;
        private RectTransform dayCardRoot;
        private CanvasGroup dayCardGroup;
        private Text dayCardTitle;
        private Text dayCardSub;
        private RectTransform modalRoot;

        private static readonly Color Paper = new Color32(0xF2, 0xE6, 0xC8, 0xFF);
        private static readonly Color Ink = new Color32(0x3A, 0x2A, 0x1E, 0xFF);
        private static readonly Color Wood = new Color32(0x4A, 0x33, 0x22, 0xFF);

        public void Build()
        {
            canvas = UIFactory.Canvas("OverlayCanvas", 90);
            canvas.transform.SetParent(transform, false);

            var fadeRt = UIFactory.Rect(canvas.transform, "Fade");
            UIFactory.SetFullScreen(fadeRt);
            fadeImage = fadeRt.gameObject.AddComponent<Image>();
            fadeImage.color = new Color(0, 0, 0, 0);
            fadeImage.raycastTarget = false;

            dayCardRoot = UIFactory.Rect(canvas.transform, "DayCard");
            UIFactory.SetFullScreen(dayCardRoot);
            var bg = dayCardRoot.gameObject.AddComponent<Image>();
            bg.color = Color.black;
            bg.raycastTarget = false;
            dayCardGroup = dayCardRoot.gameObject.AddComponent<CanvasGroup>();
            dayCardGroup.alpha = 0f;
            dayCardGroup.blocksRaycasts = false;

            dayCardTitle = UIFactory.Label(dayCardRoot, "HARI 1", 86, Paper, TextAnchor.MiddleCenter, true);
            var trt = dayCardTitle.rectTransform;
            trt.anchorMin = new Vector2(0, 0.45f);
            trt.anchorMax = new Vector2(1, 0.68f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            dayCardSub = UIFactory.Label(dayCardRoot, "Kamis, 10:00", 30, new Color(0.85f, 0.8f, 0.7f), TextAnchor.MiddleCenter);
            var srt = dayCardSub.rectTransform;
            srt.anchorMin = new Vector2(0, 0.36f);
            srt.anchorMax = new Vector2(1, 0.45f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;

            modalRoot = UIFactory.Rect(canvas.transform, "Modals");
            UIFactory.SetFullScreen(modalRoot);
        }

        public void Fade(bool toBlack, float duration)
        {
            StopAllCoroutines();
            StartCoroutine(FadeRoutine(toBlack, duration));
        }

        private IEnumerator FadeRoutine(bool toBlack, float duration)
        {
            float start = fadeImage.color.a;
            float target = toBlack ? 1f : 0f;
            float t = 0f;
            if (duration <= 0.01f) duration = 0.01f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
                fadeImage.color = new Color(0, 0, 0, Mathf.Lerp(start, target, k));
                yield return null;
            }
            fadeImage.color = new Color(0, 0, 0, target);
        }

        public IEnumerator DayCard(int day, string label)
        {
            dayCardTitle.text = "HARI " + day;
            dayCardSub.text = label;
            dayCardRoot.SetAsLastSibling();
            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.unscaledDeltaTime;
                dayCardGroup.alpha = Mathf.Clamp01(t / 0.45f);
                yield return null;
            }
            dayCardGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(1.1f);
            t = 0f;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                dayCardGroup.alpha = 1f - Mathf.Clamp01(t / 0.5f);
                yield return null;
            }
            dayCardGroup.alpha = 0f;
        }

        public void DaySummary(GameState s, Action onNext)
        {
            ClearModals();
            var root = MakeModalRoot();
            var card = UIFactory.RoundedPanel(root, "SummaryCard", Paper, 16,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-320, -280), new Vector2(320, 280));

            var title = UIFactory.Label(card, "Hari " + s.Day + " Selesai", 40, Ink, TextAnchor.MiddleCenter, true);
            var trt = title.rectTransform;
            trt.anchorMin = new Vector2(0, 0.78f);
            trt.anchorMax = new Vector2(1, 0.98f);
            trt.offsetMin = new Vector2(20, 0);
            trt.offsetMax = new Vector2(-20, 0);

            string body =
                "Pendapatan hari ini     " + Hud.Rp(s.TodayIncome) + "\n" +
                "Pengeluaran hari ini    " + Hud.Rp(s.TodayExpense) + "\n" +
                "Pekerjaan selesai       " + s.JobsCompleted + "\n" +
                "Reputasi toko           " + new string('*', Mathf.Clamp(s.Reputation, 1, 5));

            var bodyText = UIFactory.Label(card, body, 24, Ink, TextAnchor.UpperLeft);
            var brt = bodyText.rectTransform;
            brt.anchorMin = new Vector2(0.08f, 0.28f);
            brt.anchorMax = new Vector2(0.92f, 0.74f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            bodyText.lineSpacing = 1.5f;

            var next = UIFactory.Button(card, "Lanjut ke Hari " + (s.Day + 1), Wood, Paper, () =>
            {
                ClearModals();
                if (onNext != null) onNext();
            });
            var nrt = next.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0.25f, 0.07f);
            nrt.anchorMax = new Vector2(0.75f, 0.19f);
            nrt.offsetMin = Vector2.zero;
            nrt.offsetMax = Vector2.zero;
        }

        public void Confirm(string title, string body, Action yes, Action no)
        {
            ClearModals();
            var root = MakeModalRoot();
            var card = UIFactory.RoundedPanel(root, "Confirm", Paper, 16,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, -180), new Vector2(300, 180));

            var t = UIFactory.Label(card, title, 32, Ink, TextAnchor.MiddleCenter, true);
            var trt = t.rectTransform;
            trt.anchorMin = new Vector2(0, 0.66f);
            trt.anchorMax = new Vector2(1, 0.95f);
            trt.offsetMin = new Vector2(16, 0);
            trt.offsetMax = new Vector2(-16, 0);

            var b = UIFactory.Label(card, body, 22, Ink, TextAnchor.MiddleCenter);
            var brt = b.rectTransform;
            brt.anchorMin = new Vector2(0.08f, 0.32f);
            brt.anchorMax = new Vector2(0.92f, 0.66f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            var yesBtn = UIFactory.Button(card, "Ya", Wood, Paper, () => { ClearModals(); if (yes != null) yes(); });
            var yrt = yesBtn.GetComponent<RectTransform>();
            yrt.anchorMin = new Vector2(0.10f, 0.08f);
            yrt.anchorMax = new Vector2(0.45f, 0.26f);
            yrt.offsetMin = Vector2.zero;
            yrt.offsetMax = Vector2.zero;

            var noBtn = UIFactory.Button(card, "Batal", new Color(0.72f, 0.66f, 0.56f), Ink, () => { ClearModals(); if (no != null) no(); });
            var nrt = noBtn.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0.55f, 0.08f);
            nrt.anchorMax = new Vector2(0.90f, 0.26f);
            nrt.offsetMin = Vector2.zero;
            nrt.offsetMax = Vector2.zero;
        }

        public void Pause(Action resume, Action saveQuit)
        {
            ClearModals();
            var root = MakeModalRoot();
            var card = UIFactory.RoundedPanel(root, "Pause", Paper, 16,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280, -250), new Vector2(280, 250));

            var title = UIFactory.Label(card, "Jeda", 42, Ink, TextAnchor.MiddleCenter, true);
            var trt = title.rectTransform;
            trt.anchorMin = new Vector2(0, 0.80f);
            trt.anchorMax = new Vector2(1, 0.97f);
            trt.offsetMin = new Vector2(16, 0);
            trt.offsetMax = new Vector2(-16, 0);

            BuildVolumeRow(card, "Musik", 0.62f, v => { if (AudioManager.I != null) AudioManager.I.SetMusicVolume(v); });
            BuildVolumeRow(card, "Efek Suara", 0.42f, v => { if (AudioManager.I != null) AudioManager.I.SetSfxVolume(v); });

            var resumeBtn = UIFactory.Button(card, "Lanjutkan", Wood, Paper, () => { ClearModals(); if (resume != null) resume(); });
            var rrt = resumeBtn.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.18f, 0.20f);
            rrt.anchorMax = new Vector2(0.82f, 0.30f);
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;

            var quitBtn = UIFactory.Button(card, "Simpan & Keluar", new Color(0.72f, 0.66f, 0.56f), Ink, () => { ClearModals(); if (saveQuit != null) saveQuit(); });
            var qrt = quitBtn.GetComponent<RectTransform>();
            qrt.anchorMin = new Vector2(0.18f, 0.06f);
            qrt.anchorMax = new Vector2(0.82f, 0.16f);
            qrt.offsetMin = Vector2.zero;
            qrt.offsetMax = Vector2.zero;
        }

        private void BuildVolumeRow(RectTransform card, string label, float y, Action<float> onChange)
        {
            float baseVolume = label == "Musik"
                ? (AudioManager.I != null ? AudioManager.I.MusicVolume : 0.55f)
                : (AudioManager.I != null ? AudioManager.I.SfxVolume : 0.85f);

            var name = UIFactory.Label(card, label, 22, Ink, TextAnchor.MiddleLeft);
            var nrt = name.rectTransform;
            nrt.anchorMin = new Vector2(0.10f, y);
            nrt.anchorMax = new Vector2(0.36f, y + 0.10f);
            nrt.offsetMin = Vector2.zero;
            nrt.offsetMax = Vector2.zero;

            var value = UIFactory.Label(card, Mathf.RoundToInt(baseVolume * 100f) + "%", 22, Ink, TextAnchor.MiddleCenter, false, true);
            var vrt = value.rectTransform;
            vrt.anchorMin = new Vector2(0.64f, y);
            vrt.anchorMax = new Vector2(0.80f, y + 0.10f);
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;

            float vol = baseVolume;

            var minus = UIFactory.Button(card, "-", new Color(0.72f, 0.66f, 0.56f), Ink, () =>
            {
                vol = Mathf.Clamp01(vol - 0.1f);
                value.text = Mathf.RoundToInt(vol * 100f) + "%";
                onChange(vol);
            });
            var mrt = minus.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.38f, y);
            mrt.anchorMax = new Vector2(0.48f, y + 0.10f);
            mrt.offsetMin = Vector2.zero;
            mrt.offsetMax = Vector2.zero;

            var plus = UIFactory.Button(card, "+", new Color(0.72f, 0.66f, 0.56f), Ink, () =>
            {
                vol = Mathf.Clamp01(vol + 0.1f);
                value.text = Mathf.RoundToInt(vol * 100f) + "%";
                onChange(vol);
            });
            var prt = plus.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.82f, y);
            prt.anchorMax = new Vector2(0.92f, y + 0.10f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;
        }

        private RectTransform MakeModalRoot()
        {
            var root = UIFactory.Rect(modalRoot, "Modal");
            UIFactory.SetFullScreen(root);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0.55f);
            dim.raycastTarget = true;
            return root;
        }

        public void ClearModals()
        {
            if (modalRoot == null) return;
            for (int i = modalRoot.childCount - 1; i >= 0; i--)
                Destroy(modalRoot.GetChild(i).gameObject);
        }

        public bool HasModal
        {
            get { return modalRoot != null && modalRoot.childCount > 0; }
        }
    }
}
