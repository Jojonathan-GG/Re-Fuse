using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Restory
{
    public static class UIFactory
    {
        public static Font Body { get { EnsureFonts(); return body; } }
        public static Font Hand { get { EnsureFonts(); return hand; } }
        public static Font Mono { get { EnsureFonts(); return mono; } }

        private static Font body, hand, mono;
        private static bool fontsReady;
        private static readonly Dictionary<int, Sprite> roundedCache = new Dictionary<int, Sprite>();

        private static void EnsureFonts()
        {
            if (fontsReady) return;
            fontsReady = true;
            body = MakeFont("Segoe UI", 16);
            hand = MakeFont("Segoe Script", 16);
            mono = MakeFont("Consolas", 16);
        }

        private static Font MakeFont(string name, int size)
        {
            try
            {
                var f = Font.CreateDynamicFontFromOSFont(name, size);
                if (f != null) return f;
            }
            catch { }
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public static Canvas Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Panel(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = Rect(parent, name);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        public static RectTransform RoundedPanel(Transform parent, string name, Color color, int radius,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = Panel(parent, name, color, anchorMin, anchorMax, offsetMin, offsetMax);
            var img = rt.GetComponent<Image>();
            img.sprite = Rounded(radius);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            return rt;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor,
            bool hand = false, bool mono = false)
        {
            var rt = Rect(parent, "Label");
            var t = rt.gameObject.AddComponent<Text>();
            t.text = text;
            t.font = hand ? Hand : (mono ? Mono : Body);
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string text, Color bg, Color fg, Action onClick)
        {
            var rt = Rect(parent, "Button");
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = Rounded(12);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = bg;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.96f, 0.86f);
            colors.pressedColor = new Color(0.85f, 0.8f, 0.72f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var label = Label(rt, text, 22, fg, TextAnchor.MiddleCenter);
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(8, 4);
            lrt.offsetMax = new Vector2(-8, -4);
            return btn;
        }

        public static UnityEngine.UI.Image Image(Transform parent, Texture2D tex, Color tint)
        {
            var rt = Rect(parent, "Image");
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            img.color = tint;
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        public static RawImage Raw(Transform parent, Texture2D tex, Color tint)
        {
            var rt = Rect(parent, "Raw");
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.color = tint;
            img.raycastTarget = false;
            return img;
        }

        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
        }

        public static Sprite Rounded(int radius)
        {
            if (radius < 2) radius = 2;
            Sprite cached;
            if (roundedCache.TryGetValue(radius, out cached) && cached != null) return cached;

            int size = Mathf.Max(radius * 2 + 2, 32);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = 0f, dy = 0f;
                    if (x < radius) dx = radius - x;
                    else if (x >= size - radius) dx = x - (size - radius - 1);
                    if (y < radius) dy = radius - y;
                    else if (y >= size - radius) dy = y - (size - radius - 1);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = d <= radius - 0.5f ? 1f : (d >= radius + 0.5f ? 0f : 1f - (d - (radius - 0.5f)));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
            roundedCache[radius] = sprite;
            return sprite;
        }

        public static void SetFullScreen(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Change the pivot without moving the rect. Assigning pivot alone shifts a
        /// panel whose offsets were already set, so re-apply them afterwards.
        /// </summary>
        public static void SetPivotKeepRect(RectTransform rt, Vector2 pivot)
        {
            if (rt == null) return;
            Vector2 min = rt.offsetMin;
            Vector2 max = rt.offsetMax;
            rt.pivot = pivot;
            rt.offsetMin = min;
            rt.offsetMax = max;
        }

        public static Texture2D LoadTexture(string resourcePath)
        {
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null) return sprite.texture;
            return Resources.Load<Texture2D>(resourcePath);
        }

        public static Color Hex(string hex)
        {
            Color c;
            if (ColorUtility.TryParseHtmlString(hex, out c)) return c;
            return Color.white;
        }
    }
}
