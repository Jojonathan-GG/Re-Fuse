using UnityEngine;

namespace Restory
{
    public static class MatPalette
    {
        public static readonly Color Blue = new Color(0.14f, 0.42f, 0.62f, 1f);

        public static Texture2D GridTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool minor = x % 8 == 0 || y % 8 == 0;
                    bool major = x == 0 || y == 0;
                    px[y * size + x] = major
                        ? new Color32(214, 240, 255, 255)
                        : minor
                            ? new Color32(172, 214, 235, 255)
                            : new Color32(232, 240, 244, 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
