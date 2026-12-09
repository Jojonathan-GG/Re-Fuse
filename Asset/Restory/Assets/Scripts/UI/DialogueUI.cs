using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Restory
{
    public class DialogueUI : MonoBehaviour
    {
        private Canvas canvas;
        private RectTransform root;
        private Image portrait;
        private RawImage fullBody;
        private Text nameText;
        private Text bodyText;
        private GameObject hint;
        private RectTransform choicesRoot;

        private DialogueLine[] lines;
        private Sprite[] expressions;
        private Action onDone;
        private (string, Action)[] choices;
        private int index;
        private float typeTimer;
        private bool typing;
        private bool choicesShown;

        public bool Visible { get { return canvas != null && canvas.gameObject.activeSelf; } }

        private void Build()
        {
            if (canvas != null) return;
            canvas = UIFactory.Canvas("DialogueCanvas", 70);
            canvas.transform.SetParent(transform, false);
            root = UIFactory.Rect(canvas.transform, "Root");
            UIFactory.SetFullScreen(root);

            var box = UIFactory.RoundedPanel(root, "Box", new Color(0.96f, 0.92f, 0.82f, 0.97f), 16,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(40, 30), new Vector2(-40, 300));
            UIFactory.SetPivotKeepRect(box, new Vector2(0.5f, 0));

            var portraitPanel = UIFactory.RoundedPanel(box, "PortraitFrame", new Color(0.32f, 0.24f, 0.18f, 0.95f), 12,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, -120), new Vector2(254, 120));
            UIFactory.SetPivotKeepRect(portraitPanel, new Vector2(0, 0.5f));
            portrait = UIFactory.Image(portraitPanel, Texture2D.whiteTexture, new Color(1, 1, 1, 0));
            UIFactory.SetFullScreen(portrait.rectTransform);
            portrait.rectTransform.offsetMin = new Vector2(6, 6);
            portrait.rectTransform.offsetMax = new Vector2(-6, -6);

            nameText = UIFactory.Label(box, "Laura", 28, new Color32(0x5A, 0x2A, 0x22, 0xFF), TextAnchor.MiddleLeft, true);
            var nrt = nameText.rectTransform;
            nrt.anchorMin = new Vector2(0, 0.78f);
            nrt.anchorMax = new Vector2(0.55f, 0.98f);
            nrt.offsetMin = new Vector2(276, 0);
            nrt.offsetMax = new Vector2(0, 0);

            bodyText = UIFactory.Label(box, "", 25, new Color32(0x2C, 0x22, 0x18, 0xFF), TextAnchor.UpperLeft);
            var brt = bodyText.rectTransform;
            brt.anchorMin = new Vector2(0, 0.18f);
            brt.anchorMax = new Vector2(1, 0.78f);
            brt.offsetMin = new Vector2(276, 0);
            brt.offsetMax = new Vector2(-24, 0);
            bodyText.lineSpacing = 1.15f;

            var hintLabel = UIFactory.Label(box, "Klik atau Spasi untuk lanjut  ▶", 17, new Color(0.45f, 0.36f, 0.27f, 0.9f), TextAnchor.MiddleRight);
            var hrt = hintLabel.rectTransform;
            hrt.anchorMin = new Vector2(0, 0.02f);
            hrt.anchorMax = new Vector2(1, 0.16f);
            hrt.offsetMin = new Vector2(276, 0);
            hrt.offsetMax = new Vector2(-24, 0);
            hint = hintLabel.gameObject;

            var fullFrame = UIFactory.Rect(root, "FullBody");
            fullFrame.anchorMin = new Vector2(1, 0.36f);
            fullFrame.anchorMax = new Vector2(1, 0.36f);
            fullFrame.pivot = new Vector2(1, 0.5f);
            fullFrame.sizeDelta = new Vector2(200, 632);
            fullFrame.anchoredPosition = new Vector2(-30, 0);
            fullBody = fullFrame.gameObject.AddComponent<RawImage>();
            fullBody.color = Color.white;
            fullBody.raycastTarget = false;
            fullBody.enabled = false;
            fullFrame.SetAsFirstSibling();

            choicesRoot = UIFactory.Rect(root, "Choices");
            choicesRoot.anchorMin = new Vector2(0.5f, 0f);
            choicesRoot.anchorMax = new Vector2(0.5f, 0f);
            choicesRoot.pivot = new Vector2(0.5f, 0f);
            choicesRoot.sizeDelta = new Vector2(760, 160);
            choicesRoot.anchoredPosition = new Vector2(0, 320);

            canvas.gameObject.SetActive(false);
        }

        public void Show(string speaker, Sprite[] expressions, DialogueLine[] lines, Action onDone,
            (string, Action)[] choices = null, Sprite fullBodySprite = null)
        {
            Build();
            this.lines = lines ?? new[] { new DialogueLine("...", 0) };
            this.expressions = expressions;
            this.onDone = onDone;
            this.choices = choices;
            this.index = 0;
            this.choicesShown = false;
            this.typeTimer = 0f;
            this.typing = true;

            UIFactory.Clear(choicesRoot);
            choicesRoot.gameObject.SetActive(false);

            nameText.text = speaker;
            if (fullBody != null)
            {
                if (fullBodySprite != null)
                {
                    fullBody.texture = fullBodySprite.texture;
                    fullBody.enabled = true;
                }
                else fullBody.enabled = false;
            }

            canvas.gameObject.SetActive(true);
            RenderLine();
        }

        public void Hide()
        {
            if (canvas != null) canvas.gameObject.SetActive(false);
            if (choicesRoot != null) choicesRoot.gameObject.SetActive(false);
        }

        private void RenderLine()
        {
            var line = lines[Mathf.Clamp(index, 0, lines.Length - 1)];
            if (expressions != null && expressions.Length > 0 && portrait != null)
            {
                var sp = expressions[Mathf.Abs(line.expression) % expressions.Length];
                if (sp != null)
                {
                    portrait.sprite = sp;
                    portrait.color = Color.white;
                    portrait.preserveAspect = true;
                }
            }
            bodyText.text = "";
            typeTimer = 0f;
            typing = true;
            hint.SetActive(false);
        }

        private void Advance()
        {
            if (typing)
            {
                CompleteLine();
                return;
            }

            if (index >= lines.Length - 1)
            {
                if (choices != null && choices.Length > 0)
                {
                    ShowChoices();
                }
                else
                {
                    Finish();
                }
                return;
            }

            index++;
            RenderLine();
        }

        private void CompleteLine()
        {
            var line = lines[Mathf.Clamp(index, 0, lines.Length - 1)];
            bodyText.text = line.text;
            typing = false;
            hint.SetActive(true);
        }

        private void ShowChoices()
        {
            if (choicesShown) return;
            choicesShown = true;
            UIFactory.Clear(choicesRoot);
            choicesRoot.gameObject.SetActive(true);

            float h = 64f;
            float gap = 12f;
            float total = choices.Length * h + (choices.Length - 1) * gap;
            for (int i = 0; i < choices.Length; i++)
            {
                int captured = i;
                var btn = UIFactory.Button(choicesRoot, choices[i].Item1, new Color32(0x4A, 0x33, 0x22, 0xFF),
                    new Color32(0xF2, 0xE6, 0xC8, 0xFF), () =>
                    {
                        choicesRoot.gameObject.SetActive(false);
                        var cb = choices[captured].Item2;
                        Hide();
                        if (cb != null) cb();
                    });
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(380, h);
                rt.anchoredPosition = new Vector2(0, total / 2f - h / 2f - i * (h + gap));
            }
        }

        private void Finish()
        {
            var cb = onDone;
            Hide();
            if (cb != null) cb();
        }

        public void SkipToEnd()
        {
            if (!Visible) return;
            CompleteLine();
            if (choices != null && choices.Length > 0) ShowChoices();
            else Finish();
        }

        /// <summary>Programmatically chooses a dialogue option (used by autotest).</summary>
        public void Choose(int index)
        {
            if (choices == null || index < 0 || index >= choices.Length) return;
            choicesRoot.gameObject.SetActive(false);
            var cb = choices[index].Item2;
            Hide();
            if (cb != null) cb();
        }

        private void Update()
        {
            if (!Visible) return;

            if (typing)
            {
                typeTimer += Time.unscaledDeltaTime;
                var line = lines[Mathf.Clamp(index, 0, lines.Length - 1)];
                int reveal = Mathf.Min(line.text.Length, Mathf.FloorToInt(typeTimer * 45f));
                bodyText.text = line.text.Substring(0, reveal);
                if (reveal >= line.text.Length)
                {
                    typing = false;
                    hint.SetActive(true);
                }
            }

            if (choicesShown) return;

            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                Advance();
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                CompleteLine();
            }
        }
    }
}
