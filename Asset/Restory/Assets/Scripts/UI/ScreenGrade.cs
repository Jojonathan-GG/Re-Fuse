using UnityEngine;
using UnityEngine.UI;

namespace Restory
{
    /// <summary>
    /// A light, warm screen grade: gentle vignette and a very soft amber wash.
    /// Keeps the 3D scene from looking like flat untextured blocks, while the
    /// HUD and dialogs (higher canvas orders) stay untouched.
    /// </summary>
    public class ScreenGrade : MonoBehaviour
    {
        public void Build()
        {
            var canvas = UIFactory.Canvas("GradeCanvas", 30);
            canvas.transform.SetParent(transform, false);

            var warmRt = UIFactory.Rect(canvas.transform, "WarmWash");
            UIFactory.SetFullScreen(warmRt);
            var warm = warmRt.gameObject.AddComponent<Image>();
            warm.color = new Color(1f, 0.68f, 0.40f, 0.045f);
            warm.raycastTarget = false;

            var vigRt = UIFactory.Rect(canvas.transform, "Vignette");
            UIFactory.SetFullScreen(vigRt);
            var vig = vigRt.gameObject.AddComponent<Image>();
            vig.sprite = MakeVignette();
            vig.type = Image.Type.Simple;
            vig.color = Color.white;
            vig.raycastTarget = false;
        }

        private static Sprite MakeVignette()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[size * size];
            var tint = new Color32(20, 11, 6, 255);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx * 0.82f + ny * ny);
                    float a = Mathf.SmoothStep(0.38f, 1.02f, d) * 0.58f;
                    px[y * size + x] = new Color32(tint.r, tint.g, tint.b, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
