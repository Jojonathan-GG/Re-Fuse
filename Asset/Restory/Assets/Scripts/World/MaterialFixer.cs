using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Restory
{
    /// <summary>Applies the flat base colours exported from Blender to imported FBX materials.</summary>
    public static class MaterialFixer
    {
        private static readonly Dictionary<string, Dictionary<string, Color>> cache =
            new Dictionary<string, Dictionary<string, Color>>();
        private static Dictionary<string, Color> v2Cache;

        public static void Apply(GameObject root, string modelName)
        {
            if (root == null) return;
            Dictionary<string, Color> map;
            if (!cache.TryGetValue(modelName, out map))
            {
                map = Load(modelName);
                cache[modelName] = map;
            }
            if (map == null || map.Count == 0) return;

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string key = CleanName(mats[i].name);
                    Color c;
                    if (map.TryGetValue(key, out c))
                    {
                        mats[i].color = c;
                    }
                }
            }
        }

        private static string CleanName(string n)
        {
            if (string.IsNullOrEmpty(n)) return n;
            int idx = n.IndexOf(" (Instance)");
            if (idx >= 0) n = n.Substring(0, idx);
            return n;
        }

        // ------------------------------------------------------------------
        // v2 assets are exported from procedural Blender shaders, which glTF
        // and FBX cannot carry. Map the material key back to its palette colour
        // and give metals a sensible gloss so the props do not import as grey.
        // ------------------------------------------------------------------

        public static void ApplyV2(GameObject root)
        {
            if (root == null) return;
            if (v2Cache == null) v2Cache = BuildV2Palette();

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    string key = CleanName(m.name).ToLowerInvariant();
                    Color c;
                    if (!v2Cache.TryGetValue(key, out c)) continue;

                    bool metal = IsMetal(key);
                    bool emissive = IsEmissive(key);
                    bool glass = key.StartsWith("glass");

                    if (glass)
                    {
                        c.a = key == "glass_clear" ? 0.30f : 0.55f;
                        SetupTransparent(m);
                    }

                    m.color = c;
                    if (m.HasProperty("_Glossiness"))
                        m.SetFloat("_Glossiness", glass ? 0.85f : (metal ? 0.58f : Gloss(key)));
                    if (m.HasProperty("_Metallic"))
                        m.SetFloat("_Metallic", metal ? 0.85f : 0f);
                    if (emissive && m.HasProperty("_EmissionColor"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", c * 0.55f);
                    }
                }
            }
        }

        private static bool IsMetal(string key)
        {
            switch (key)
            {
                case "steel":
                case "alu":
                case "steel_dark":
                case "chrome":
                case "black_oxide":
                case "tip":
                case "screw":
                case "screw_dark":
                case "gold":
                case "brass":
                case "copper":
                case "solder":
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsEmissive(string key)
        {
            switch (key)
            {
                case "screen_blue":
                case "crt_screen":
                case "screen_green":
                case "led":
                case "led_red":
                case "led_amber":
                case "bulb":
                case "lantern":
                case "clock_digit":
                case "hot_tip":
                    return true;
                default:
                    return false;
            }
        }

        private static float Gloss(string key)
        {
            if (key.StartsWith("rubber") || key == "pad" || key == "cloth_red" || key == "cloth_beige")
                return 0.08f;
            if (key.StartsWith("wood") || key == "cardboard" || key == "paper" || key == "paper_lined" ||
                key == "newsprint" || key == "wall" || key == "plaster" || key == "mat_grid")
                return 0.18f;
            if (key == "leaf" || key == "terracotta")
                return 0.15f;
            return 0.38f;
        }

        private static void SetupTransparent(Material m)
        {
            m.SetFloat("_Mode", 2f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
        }

        private static Dictionary<string, Color> BuildV2Palette()
        {
            var d = new Dictionary<string, Color>();
            void Add(string key, string hex)
            {
                Color c;
                if (ColorUtility.TryParseHtmlString(hex, out c)) d[key] = c;
            }

            Add("abs_beige", "#d8cdb0"); Add("beige", "#d8cdb0"); Add("cream", "#e4dcc4");
            Add("white", "#e9e9e6"); Add("black", "#0c0c0e"); Add("plastic", "#26272b");
            Add("plastic_dark", "#1a1b1e"); Add("dark", "#222428"); Add("grey", "#7a7d82");
            Add("grey_bin", "#8a8d92"); Add("key_blue", "#5d83b5"); Add("key_orange", "#d9732a");
            Add("key_grey", "#b8b4a6"); Add("handle_red", "#d03a2c"); Add("handle_yellow", "#e5b928");
            Add("yellow", "#e3b52b"); Add("orange", "#e8791e"); Add("red", "#c9302c");
            Add("tool_red", "#c9302c"); Add("tool_green", "#2d9a5a"); Add("tool_blue", "#2f62b8");
            Add("tool_yellow", "#e5b928"); Add("green_box", "#5d8a6a"); Add("label_blue", "#1f55b0");
            Add("tan", "#d9c8a0"); Add("pad", "#2c3036"); Add("jelly_purple", "#6a3fc0");
            Add("jelly_teal", "#2aa9a0"); Add("smoke", "#222428"); Add("rubber", "#141416");
            Add("rubber_grey", "#4a4d52"); Add("bristle_black", "#1b1b1d"); Add("rubber_dome", "#c9c3b0");
            Add("steel", "#b4b9bf"); Add("alu", "#a8adb3"); Add("steel_dark", "#5d6167");
            Add("chrome", "#dfe3e8"); Add("black_oxide", "#17181a"); Add("tip", "#8d9096");
            Add("screw", "#c2c6cb"); Add("screw_dark", "#25272a"); Add("gold", "#d6aa45");
            Add("brass", "#b89037"); Add("copper", "#b86a3c"); Add("solder", "#d5d6d8");
            Add("tool_box", "#c53a2a"); Add("green_paint", "#3d7a54"); Add("grey_enamel", "#7d8288");
            Add("red_dark", "#8f2a25"); Add("blind_slat", "#b3382c"); Add("wood", "#a76b38");
            Add("wood_light", "#b98a50"); Add("wood_dark", "#5c361b"); Add("wood_dip", "#24489f");
            Add("mat_grid", "#2c6e8f"); Add("pcb", "#0f5a2e"); Add("pcb_blue", "#14407a");
            Add("pcb_flat", "#0f5a2e"); Add("paper", "#e8e0c8"); Add("paper_lined", "#e8e0c8");
            Add("newsprint", "#d8d3c0"); Add("ink", "#1a1a1c"); Add("cardboard", "#b98a52");
            Add("wall", "#8a6b4e"); Add("plaster", "#b9a58a"); Add("screen_blue", "#4c8bd6");
            Add("crt_screen", "#4c8bd6"); Add("lcd_green", "#9bbc0f"); Add("lcd_grey", "#b8c4b0");
            Add("screen_green", "#7cf29a"); Add("led", "#3ddc84"); Add("led_red", "#ff3b30");
            Add("led_amber", "#ffae3a"); Add("bulb", "#ffe2a8"); Add("lantern", "#ffb25a");
            Add("clock_digit", "#ff5a2a"); Add("hot_tip", "#ff6a1a"); Add("glass", "#e8f2f4");
            Add("glass_amber", "#c47a22"); Add("glass_green", "#3f8f5a"); Add("glass_clear", "#ffffff");
            Add("leaf", "#4aa36a"); Add("terracotta", "#b4552e"); Add("cloth_red", "#a93a30");
            Add("cloth_beige", "#c9b790"); Add("darumared", "#c42d2a"); Add("pin_green", "#4aa36a");
            Add("label_white", "#f2f2ee"); Add("label_red", "#d42f2a");
            return d;
        }

        private static Dictionary<string, Color> Load(string modelName)
        {
            var ta = Resources.Load<TextAsset>("Models/" + modelName + "_materials");
            if (ta == null) return null;

            var map = new Dictionary<string, Color>();
            string[] lines = ta.text.Split(new[] { '\n', '\r' },
                System.StringSplitOptions.RemoveEmptyEntries);

            string currentKey = null;
            var values = new List<float>(4);

            foreach (var raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;

                if (currentKey == null)
                {
                    int firstQuote = line.IndexOf('"');
                    int secondQuote = firstQuote >= 0 ? line.IndexOf('"', firstQuote + 1) : -1;
                    int lb = line.IndexOf('[');
                    if (firstQuote < 0 || secondQuote <= firstQuote || lb < 0) continue;

                    currentKey = line.Substring(firstQuote + 1, secondQuote - firstQuote - 1);
                    values.Clear();
                    string after = line.Substring(lb + 1);
                    int rb = after.IndexOf(']');
                    ParseNumbers(rb >= 0 ? after.Substring(0, rb) : after, values);
                    if (rb >= 0)
                    {
                        Store(map, currentKey, values);
                        currentKey = null;
                    }
                }
                else
                {
                    int rb = line.IndexOf(']');
                    ParseNumbers(rb >= 0 ? line.Substring(0, rb) : line, values);
                    if (rb >= 0)
                    {
                        Store(map, currentKey, values);
                        currentKey = null;
                    }
                }
            }

            return map;
        }

        private static void ParseNumbers(string text, List<float> values)
        {
            string[] parts = text.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string token = parts[i].Trim().Trim('[', ']', '{', '}');
                if (token.Length == 0) continue;
                float value;
                if (float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    values.Add(value);
            }
        }

        private static void Store(Dictionary<string, Color> map, string key, List<float> values)
        {
            if (string.IsNullOrEmpty(key) || values.Count < 3) return;
            float a = values.Count >= 4 ? values[3] : 1f;
            map[key] = new Color(values[0], values[1], values[2], a);
        }
    }
}
