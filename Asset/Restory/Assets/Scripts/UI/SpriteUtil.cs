using UnityEngine;

namespace Restory
{
    public static class SpriteUtil
    {
        private static Sprite silhouette;

        public static Sprite LoadSprite(string resourcePath)
        {
            var s = Resources.Load<Sprite>(resourcePath);
            if (s != null) return s;
            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite[] LauraExpressions()
        {
            var arr = new Sprite[8];
            for (int i = 0; i < 8; i++)
                arr[i] = LoadSprite("UI/laura_" + i);
            return arr;
        }

        public static Sprite LauraFull()
        {
            return LoadSprite("UI/laura_full");
        }

        public static Sprite Silhouette()
        {
            if (silhouette != null) return silhouette;

            const int w = 256, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[w * h];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 body = new Color32(0x6A, 0x6A, 0x72, 0xFF);
            Color32 edge = new Color32(0x4A, 0x4A, 0x52, 0xFF);

            Vector2 head = new Vector2(128, 172);
            Vector2 shoulder = new Vector2(128, 54);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dh = Vector2.Distance(new Vector2(x, y), head);
                    float dx = (x - shoulder.x) / 88f;
                    float dy = (y - shoulder.y) / 76f;
                    float ds = dx * dx + dy * dy;

                    if (dh <= 46f)
                    {
                        px[y * w + x] = dh > 43f ? edge : body;
                    }
                    else if (ds <= 1f && y < 150)
                    {
                        px[y * w + x] = ds > 0.92f ? edge : body;
                    }
                    else
                    {
                        px[y * w + x] = clear;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            silhouette = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return silhouette;
        }
    }
}
