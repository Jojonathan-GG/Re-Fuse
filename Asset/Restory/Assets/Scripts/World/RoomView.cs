using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Restory
{
    public class RoomView : MonoBehaviour
    {
        public Camera Cam;
        public CameraRig Rig;
        public bool Interactive = true;
        public Action<string> onClick;
        public Action<string> onHover;
        public ParcelProp Parcel;
        public GameState State;
        public GameClock Clock;
        public Vector3 RegisterPoint { get; private set; }

        private Transform roomRoot;
        private Transform windowQuad;
        private Vector3 windowBase;
        private Renderer windowRenderer;
        private Material windowMat;
        private GameObject shutterPanel;
        private Material shutterMat;
        private Coroutine shutterCo;
        private Light windowDir;
        private Light lampLight;
        private bool night;
        private readonly List<Renderer> shafts = new List<Renderer>();
        private readonly DayNightBackdrop backdrop = new DayNightBackdrop();
        private readonly List<Pedestrian> pedestrians = new List<Pedestrian>();
        private SpriteRenderer customerPortrait;
        private TextMesh clockMesh;
        private TextMesh moneyMesh;

        private class Pedestrian
        {
            public Transform transform;
            public SpriteRenderer renderer;
            public SpriteRenderer shadow;
            public float t;
            public float speed;
            public float phase;
            public int lane;
            public Color baseColor;
        }

        private const float ShutterClosedY = 1.35f;
        private const float ShutterOpenY = 1.66f;
        private const float ShutterClosedScaleY = 0.66f;

        private Interactable hovered;
        private MaterialPropertyBlock mpb;

        public void Build(Action<string> clickHandler)
        {
            onClick = clickHandler;
            mpb = new MaterialPropertyBlock();

            var prefab = Resources.Load<GameObject>("Models/WorkPlace");
            if (prefab == null)
            {
                Debug.LogError("[Room] Models/WorkPlace missing");
                return;
            }

            var room = Instantiate(prefab, transform);
            room.name = "WorkPlace";
            roomRoot = room.transform;

            foreach (var c in room.GetComponentsInChildren<Camera>(true)) Destroy(c.gameObject);
            foreach (var l in room.GetComponentsInChildren<Light>(true)) Destroy(l.gameObject);

            MaterialFixer.Apply(room, "WorkPlace");
            SetupWorkplaceOverlays();

            var mat = FindDeep(roomRoot, "Mat");
            if (mat != null)
            {
                var gridMat = MaterialUtil.Textured(MatPalette.GridTexture(), MatPalette.Blue);
                foreach (var r in mat.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = gridMat;
                var matCol = mat.GetComponent<BoxCollider>();
                if (matCol == null) matCol = mat.gameObject.AddComponent<BoxCollider>();
                matCol.isTrigger = false;
            }

            BuildWindow();
            BuildLights();
            BuildParcelRoot();

            Wire("Cutting_Mat", "desk", "Meja Kerja");
            Wire("Retro_PC", "pc", "Komputer");
            Wire("Cash_Register", "register", "Kasir");
            WireShutter();

            SetShutter(true, true);
            SetNight(false);
        }

        private void BuildParcelRoot()
        {
            var pgo = new GameObject("ParcelProp");
            pgo.transform.SetParent(transform, false);
            Parcel = pgo.AddComponent<ParcelProp>();
            Parcel.Build(onClick);
            Parcel.Show(false);
        }

        private void SetupWorkplaceOverlays()
        {
            var fakeClock = FindDeep(roomRoot, "Time");
            clockMesh = ReplaceText(fakeClock, "ClockText", new Color(0.25f, 1f, 0.55f), 0.028f);

            var fakePrice = FindDeep(roomRoot, "Price");
            moneyMesh = ReplaceText(fakePrice, "MoneyText", new Color(1f, 0.82f, 0.35f), 0.006f);
            if (fakePrice != null && moneyMesh != null)
            {
                // The baked Price plane already sits on the register display;
                // nudge it a couple of millimetres towards the player and keep
                // the text small enough to stay inside the display window.
                moneyMesh.transform.position = fakePrice.position + new Vector3(0f, 0f, 0.003f);
            }

            var doubleShutter = FindDeep(roomRoot, "Shutter_Blind");
            if (doubleShutter != null)
                foreach (var r in doubleShutter.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;

            string[] toolProps = { "Loose_Screwdriver", "Precision_Driver", "Spudger", "Tweezers",
                                   "Tool_Rack", "Brush_Cup", "Multimeter", "Thermal_Paste_Syringe" };
            foreach (string name in toolProps)
            {
                var node = FindDeep(roomRoot, name);
                if (node == null) continue;
                foreach (var r in node.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
        }

        private TextMesh ReplaceText(Transform source, string name, Color color, float size)
        {
            if (source == null) return null;
            foreach (var r in source.GetComponentsInChildren<Renderer>(true)) r.enabled = false;

            var go = new GameObject(name);
            go.transform.SetParent(roomRoot, false);
            go.transform.position = source.position;
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.fontSize = 48;
            mesh.characterSize = size * 0.4f;
            mesh.color = color;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            return mesh;
        }

        public void SetWorldLabelsVisible(bool visible)
        {
            if (clockMesh != null) clockMesh.gameObject.SetActive(visible);
            if (moneyMesh != null) moneyMesh.gameObject.SetActive(visible);
        }

        public void UpdateWorkplaceNumbers()
        {
            if (clockMesh != null)
                clockMesh.text = Clock != null ? Clock.TimeText() : "10:00";
            if (moneyMesh != null)
                moneyMesh.text = State != null
                    ? "Rp " + State.Money.ToString("N0", new System.Globalization.CultureInfo("id-ID"))
                    : "Rp 1,200,000";
        }

        private void BuildWindow()
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "WindowBG";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(roomRoot, false);
            // Sit the street art well outside the shop, with a window reveal in
            // between. The parallax then reads as real depth instead of a poster.
            quad.transform.localPosition = new Vector3(0f, 1.34f, -1.55f);
            // The double-sided unlit shader renders the back face, so keep the
            // quad upright instead of rotating it (which would mirror the art).
            quad.transform.localRotation = Quaternion.identity;
            quad.transform.localScale = new Vector3(2.65f, 1.30f, 1f);
            windowQuad = quad.transform;
            windowBase = quad.transform.localPosition;

            var shader = Shader.Find("Restory/CityBackdrop");
            windowMat = new Material(shader != null ? shader : Shader.Find("Unlit/Texture"));
            windowMat.SetTexture("_MorningTex", UIFactory.LoadTexture("UI/bg_morning"));
            windowMat.SetTexture("_AfternoonTex", UIFactory.LoadTexture("UI/bg_afternoon"));
            windowMat.SetFloat("_DayToDusk", 0f);
            windowMat.SetFloat("_Night", 0f);
            windowMat.SetFloat("_Brightness", 1f);
            windowRenderer = quad.GetComponent<MeshRenderer>();
            windowRenderer.sharedMaterial = windowMat;
            windowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            windowRenderer.receiveShadows = false;

            BuildWindowFrame();
            BuildPedestrians();
            AddHaze();
            AddDustMotes();
            AddLightShafts();

            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = "ShutterPanel";
            Destroy(panel.GetComponent<Collider>());
            panel.transform.SetParent(roomRoot, false);
            panel.transform.localPosition = new Vector3(0f, ShutterClosedY, -0.48f);
            panel.transform.localRotation = Quaternion.identity;
            panel.transform.localScale = new Vector3(1.74f, ShutterClosedScaleY, 1f);
            shutterMat = MaterialUtil.Textured(MakeSlatTexture(), new Color(0.52f, 0.36f, 0.22f));
            panel.GetComponent<MeshRenderer>().sharedMaterial = shutterMat;
            shutterPanel = panel;
        }

        private void BuildWindowFrame()
        {
            var wood = MaterialUtil.Lit(new Color(0.28f, 0.18f, 0.11f));
            var dark = MaterialUtil.Lit(new Color(0.18f, 0.12f, 0.08f));
            AddBox("FrameTop", new Vector3(0f, 1.78f, -0.56f), new Vector3(1.92f, 0.10f, 0.30f), wood);
            AddBox("FrameBottom", new Vector3(0f, 0.885f, -0.56f), new Vector3(1.92f, 0.07f, 0.30f), dark);
            AddBox("FrameLeft", new Vector3(-0.915f, 1.33f, -0.56f), new Vector3(0.09f, 0.96f, 0.30f), wood);
            AddBox("FrameRight", new Vector3(0.915f, 1.33f, -0.56f), new Vector3(0.09f, 0.96f, 0.30f), wood);
            AddBox("Mullion", new Vector3(0f, 1.33f, -0.55f), new Vector3(0.05f, 0.86f, 0.12f), wood);
            AddBox("Transom", new Vector3(0f, 1.52f, -0.55f), new Vector3(1.80f, 0.045f, 0.10f), dark);
            // No extra sill beam here: the baked Counter_Ledge already forms the
            // window ledge, and an overlay at y=0.85 used to cut through the
            // cash register that sits on the desk below.
        }

        private void AddBox(string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(roomRoot, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private void AddLightShafts()
        {
            var shader = Shader.Find("Restory/Haze");
            if (shader == null) shader = Resources.Load<Shader>("Shaders/Haze");
            if (shader == null) return;

            var tex = MakeShaftTexture();
            var mat = new Material(shader);
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_Color", new Color(1f, 0.88f, 0.66f, 0.14f));

            AddShaft(mat, -0.56f, 1.14f, -0.22f, 0.34f, 1.05f, 11f);
            AddShaft(mat, 0.00f, 1.20f, -0.06f, 0.28f, 1.18f, 3f);
            AddShaft(mat, 0.50f, 1.12f, -0.28f, 0.30f, 0.96f, -9f);
            SetShaftsVisible(false);
        }

        private void AddShaft(Material mat, float x, float y, float z, float width, float height, float angle)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "LightShaft";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(roomRoot, false);
            quad.transform.localPosition = new Vector3(x, y, z);
            quad.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            quad.transform.localScale = new Vector3(width, height, 1f);
            var r = quad.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            shafts.Add(r);
        }

        private void SetShaftsVisible(bool on)
        {
            bool show = on && !night;
            for (int i = 0; i < shafts.Count; i++)
                if (shafts[i] != null) shafts[i].enabled = show;
        }

        private static Texture2D MakeShaftTexture()
        {
            const int w = 32, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                float fade = Mathf.SmoothStep(0f, 0.80f, v);
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    float edge = Mathf.SmoothStep(0f, 0.32f, u) * Mathf.SmoothStep(1f, 0.68f, u);
                    byte a = (byte)(Mathf.Clamp01(fade * edge * 0.9f) * 255f);
                    px[y * w + x] = new Color32(255, 246, 226, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private void BuildPedestrians()
        {
            var sprite = MakePersonSprite();
            var shadowSprite = MakeShadowSprite();
            for (int i = 0; i < 8; i++)
            {
                var go = new GameObject("Pedestrian_" + i);
                go.transform.SetParent(roomRoot, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = new Color(0.84f, 0.64f, 0.49f, 0.9f);
                sr.sortingOrder = 2;

                var shadowGo = new GameObject("Shadow");
                shadowGo.transform.SetParent(go.transform, false);
                shadowGo.transform.localPosition = new Vector3(0f, 0.006f, 0.01f);
                shadowGo.transform.localScale = new Vector3(0.58f, 0.20f, 1f);
                var shadow = shadowGo.AddComponent<SpriteRenderer>();
                shadow.sprite = shadowSprite;
                shadow.color = new Color(0.03f, 0.03f, 0.05f, 0.24f);
                shadow.sortingOrder = 1;

                int lane = i % 2;
                float t = Mathf.Repeat(i / 8f + 0.03f, 1f);
                go.transform.localPosition = RoadPoint(t, lane);
                float scale = RoadScale(t, lane);
                go.transform.localScale = new Vector3(scale, scale, 1f);
                pedestrians.Add(new Pedestrian
                {
                    transform = go.transform,
                    renderer = sr,
                    shadow = shadow,
                    t = t,
                    speed = (0.016f + (i % 4) * 0.0045f) * (i % 3 == 0 ? -1f : 1f),
                    phase = i * 1.7f,
                    lane = lane,
                    baseColor = PedestrianColor(i)
                });
            }
        }

        private static Vector3 RoadPoint(float t, int lane)
        {
            float x = Mathf.Lerp(-1.16f, 1.16f, t);
            float y = Mathf.Lerp(0.805f, 0.942f, Mathf.SmoothStep(0f, 1f, t));
            // Stay on the painted street plane so the walkers share the
            // background's perspective instead of drifting in front of it.
            float z = Mathf.Lerp(-1.485f, -1.515f, Mathf.SmoothStep(0f, 1f, t));
            if (lane == 1)
            {
                y += 0.006f;
                z -= 0.012f;
            }
            return new Vector3(x, y, z);
        }

        private static float RoadScale(float t, int lane)
        {
            float s = Mathf.Lerp(0.36f, 0.25f, t);
            return lane == 1 ? s * 0.94f : s;
        }

        private static Color PedestrianColor(int i)
        {
            switch (i % 5)
            {
                case 0: return new Color(0.80f, 0.61f, 0.47f, 0.94f);
                case 1: return new Color(0.74f, 0.68f, 0.55f, 0.94f);
                case 2: return new Color(0.55f, 0.62f, 0.67f, 0.94f);
                case 3: return new Color(0.68f, 0.53f, 0.47f, 0.94f);
                default: return new Color(0.83f, 0.74f, 0.58f, 0.94f);
            }
        }

        private static Sprite MakeShadowSprite()
        {
            const int w = 32, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) / w * 2f - 1f;
                    float dy = (y + 0.5f) / h * 2f - 1f;
                    float d = dx * dx + dy * dy;
                    float a = Mathf.Clamp01(1f - d) * 0.65f;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
        }

        private static Sprite MakePersonSprite()
        {
            const int w = 32, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool head = (x - 16) * (x - 16) + (y - 51) * (y - 51) < 40;
                    bool neck = x >= 14 && x <= 18 && y >= 45 && y < 48;
                    bool body = x >= 10 && x <= 22 && y >= 20 && y < 46;
                    bool arms = (x >= 7 && x <= 10 || x >= 22 && x <= 25) && y >= 23 && y < 43;
                    bool legs = (x >= 11 && x <= 15 || x >= 17 && x <= 21) && y >= 3 && y < 21;
                    bool feet = (x >= 10 && x <= 15 || x >= 17 && x <= 22) && y >= 0 && y < 4;
                    px[y * w + x] = head || neck || body || arms || legs || feet
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(255, 255, 255, 0);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.06f), 64f);
        }

        public void SetCustomerPortrait(Sprite sprite, bool visible)
        {
            if (customerPortrait == null)
            {
                var go = new GameObject("CustomerPortrait");
                go.transform.SetParent(roomRoot, false);
                go.transform.localPosition = new Vector3(0.28f, 1.30f, -0.95f);
                go.transform.localScale = new Vector3(0.55f, 1.0f, 1f);
                customerPortrait = go.AddComponent<SpriteRenderer>();
                customerPortrait.sortingOrder = 2;
            }
            if (sprite != null) customerPortrait.sprite = sprite;
            customerPortrait.enabled = visible;
        }

        public void TickBackdrop(float hour24, float dt)
        {
            if (backdrop != null && windowRenderer != null)
                backdrop.Apply(hour24, windowRenderer, windowDir);

            UpdateWorkplaceNumbers();
            float n = DayNightCurve.Night(hour24);
            float dark = Mathf.Clamp01((hour24 - 16.5f) / 2.5f);
            int active = Mathf.RoundToInt(Mathf.Lerp(8f, 2f, n));
            Color tint = Color.Lerp(new Color(0.84f, 0.64f, 0.49f, 0.9f),
                new Color(0.06f, 0.08f, 0.14f, 0.85f), dark);
            for (int i = 0; i < pedestrians.Count; i++)
            {
                var p = pedestrians[i];
                if (p.transform == null || p.renderer == null) continue;
                bool visible = i < active;
                p.renderer.enabled = visible;
                if (p.shadow != null) p.shadow.enabled = visible;
                if (!visible) continue;

                p.t = Mathf.Repeat(p.t + p.speed * dt, 1f);
                Vector3 pos = RoadPoint(p.t, p.lane);
                pos.y += Mathf.Abs(Mathf.Sin(Time.time * 5.4f + p.phase)) * 0.006f;
                p.transform.localPosition = pos;
                float scale = RoadScale(p.t, p.lane);
                p.transform.localScale = new Vector3(scale, scale, 1f);

                float fade = Mathf.Clamp01(Mathf.Min(p.t, 1f - p.t) * 12f);
                Color c = Color.Lerp(p.baseColor, tint, dark);
                c.a = p.baseColor.a * tint.a * fade;
                p.renderer.color = c;
                if (p.shadow != null)
                    p.shadow.color = new Color(0.03f, 0.03f, 0.05f, 0.24f * fade);
            }
        }

        private void AddHaze()
        {
            var shader = Resources.Load<Shader>("Shaders/Haze");
            if (shader == null) shader = Shader.Find("Restory/Haze");
            if (shader == null) return;
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "WindowHaze";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(roomRoot, false);
            quad.transform.localPosition = new Vector3(0f, 1.36f, -1.35f);
            quad.transform.localScale = new Vector3(2.6f, 1.28f, 1f);
            var mat = new Material(shader);
            mat.SetColor("_Color", new Color(1f, 0.93f, 0.78f, 0.16f));
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;
            quad.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void AddDustMotes()
        {
            var go = new GameObject("WindowDust");
            go.transform.SetParent(roomRoot, false);
            go.transform.localPosition = new Vector3(0f, 1.28f, -0.55f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.005f, 0.02f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.004f, 0.012f);
            main.startColor = new Color(1f, 0.92f, 0.72f, 0.30f);
            main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 7f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.7f, 0.75f, 0.4f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.006f, 0.006f);
            vel.y = new ParticleSystem.MinMaxCurve(0.004f, 0.012f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.006f, 0.006f);

            var shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var mat = new Material(shader);
                mat.SetColor("_Color", new Color(1f, 0.95f, 0.85f, 0.55f));
                go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            }
        }

        private static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        /// <summary>Cheap separable box blur used to fake distance blur on the street art.</summary>
        private static Texture2D Blur(Texture2D src, int radius)
        {
            if (src == null || radius <= 0) return src;
            if (!src.isReadable) return src;
            int w = src.width, h = src.height;
            var pixels = src.GetPixels32();
            var tmp = new Color32[pixels.Length];
            for (int pass = 0; pass < 2; pass++)
            {
                bool horizontal = pass == 0;
                int len = horizontal ? h : w;
                int lineLen = horizontal ? w : h;
                for (int line = 0; line < len; line++)
                {
                    for (int i = 0; i < lineLen; i++)
                    {
                        int r = 0, g = 0, b = 0, a = 0, n = 0;
                        for (int d = -radius; d <= radius; d++)
                        {
                            int j = Mathf.Clamp(i + d, 0, lineLen - 1);
                            int idx = horizontal ? line * w + j : j * w + line;
                            var c = pixels[idx];
                            r += c.r; g += c.g; b += c.b; a += c.a; n++;
                        }
                        int oi = horizontal ? line * w + i : i * w + line;
                        tmp[oi] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n));
                    }
                }
                var swap = pixels; pixels = tmp; tmp = swap;
            }
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            outTex.filterMode = FilterMode.Bilinear;
            outTex.wrapMode = TextureWrapMode.Clamp;
            outTex.SetPixels32(pixels);
            outTex.Apply();
            return outTex;
        }

        private static Texture2D MakeSlatTexture()
        {
            const int w = 64, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                bool dark = (y % 8) < 3;
                Color32 c = dark ? new Color32(92, 64, 40, 255) : new Color32(150, 112, 72, 255);
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private void BuildLights()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.33f, 0.29f);
            RenderSettings.fog = false;

            var dirGo = new GameObject("WindowLight");
            dirGo.transform.SetParent(transform, false);
            windowDir = dirGo.AddComponent<Light>();
            windowDir.type = LightType.Directional;
            windowDir.color = new Color(1f, 0.93f, 0.8f);
            windowDir.intensity = 1.15f;
            windowDir.shadows = LightShadows.Soft;
            windowDir.shadowBias = 0.02f;
            windowDir.shadowNormalBias = 0.32f;
            dirGo.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.55f, 1f).normalized);

            var lampGo = new GameObject("DeskLampLight");
            lampGo.transform.SetParent(transform, false);
            lampGo.transform.localPosition = new Vector3(0.663f, 1.318f, -0.08f);
            lampLight = lampGo.AddComponent<Light>();
            lampLight.type = LightType.Point;
            lampLight.color = new Color(1f, 0.80f, 0.55f);
            lampLight.intensity = 1.35f;
            lampLight.range = 3.2f;
            lampLight.shadows = LightShadows.Soft;
            lampLight.shadowBias = 0.025f;
            lampLight.shadowNormalBias = 0.35f;

            AddPoint("CeilingLeft", new Vector3(-1.9f, 2.15f, 0.2f), new Color(1f, 0.9f, 0.75f), 0.85f, 5f);
            AddPoint("CeilingRight", new Vector3(1.9f, 2.15f, 0.2f), new Color(1f, 0.9f, 0.75f), 0.85f, 5f);
            AddPoint("Lantern", new Vector3(1.35f, 0.95f, -0.38f), new Color(1f, 0.55f, 0.2f), 0.7f, 2.2f);
        }

        private void AddPoint(string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        private void Wire(string objectName, string id, string tooltip)
        {
            if (roomRoot == null) return;
            var t = FindDeep(roomRoot, objectName);
            if (t == null)
            {
                Debug.LogWarning("[Room] missing hotspot object: " + objectName);
                return;
            }

            var go = t.gameObject;
            var col = go.GetComponent<BoxCollider>();
            if (col == null) col = go.AddComponent<BoxCollider>();
            FitCollider(go, col);

            var it = go.GetComponent<Interactable>();
            if (it == null) it = go.AddComponent<Interactable>();
            it.id = id;
            it.tooltip = tooltip;
            it.onClick = onClick;

            if (id == "register") RegisterPoint = go.transform.TransformPoint(col.center);
        }

        private void WireShutter()
        {
            var go = new GameObject("ShutterHotspot");
            go.transform.SetParent(roomRoot, false);
            go.transform.localPosition = new Vector3(0f, 1.36f, -0.55f);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.78f, 0.98f, 0.22f);
            var it = go.AddComponent<Interactable>();
            it.id = "shutter";
            it.tooltip = "Tirai";
            it.onClick = onClick;
        }

        private static void FitCollider(GameObject go, BoxCollider col)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                col.size = new Vector3(0.15f, 0.15f, 0.15f);
                return;
            }

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

            Vector3 scale = go.transform.lossyScale;
            Vector3 center = go.transform.InverseTransformPoint(b.center);
            Vector3 size = new Vector3(
                b.size.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
                b.size.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)),
                b.size.z / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));
            col.center = center;
            col.size = size * 1.04f;
        }

        public void SetShutter(bool closed, bool instant = false)
        {
            if (shutterPanel == null) return;
            if (shutterCo != null) StopCoroutine(shutterCo);

            if (instant)
            {
                ApplyShutter(closed ? ShutterClosedY : ShutterOpenY,
                    closed ? ShutterClosedScaleY : 0.02f);
                shutterPanel.SetActive(closed);
                SetShaftsVisible(!closed);
                return;
            }
            shutterCo = StartCoroutine(ShutterRoutine(closed));
        }

        private void ApplyShutter(float y, float scaleY)
        {
            if (shutterPanel == null) return;
            var p = shutterPanel.transform.localPosition;
            p.y = y;
            shutterPanel.transform.localPosition = p;
            var s = shutterPanel.transform.localScale;
            s.y = Mathf.Max(0.01f, scaleY);
            shutterPanel.transform.localScale = s;
        }

        private IEnumerator ShutterRoutine(bool closed)
        {
            if (closed)
            {
                shutterPanel.SetActive(true);
                if (AudioManager.I != null) AudioManager.I.Sfx("SFX/shop/blind_close", 0.9f);
            }
            else
            {
                SetShaftsVisible(true);
                if (AudioManager.I != null) AudioManager.I.Sfx("SFX/shop/blind_open", 0.9f);
            }

            float fromY = shutterPanel.transform.localPosition.y;
            float fromScale = shutterPanel.transform.localScale.y;
            float toY = closed ? ShutterClosedY : ShutterOpenY;
            float toScale = closed ? ShutterClosedScaleY : 0.02f;
            float t = 0f;
            while (t < 0.7f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.7f));
                ApplyShutter(Mathf.Lerp(fromY, toY, k), Mathf.Lerp(fromScale, toScale, k));
                yield return null;
            }
            ApplyShutter(toY, toScale);
            if (!closed) shutterPanel.SetActive(false);
            SetShaftsVisible(!closed);
        }

        public void ShowParcel(bool on)
        {
            if (Parcel != null) Parcel.Show(on);
        }

        public void SetTooltip(string text)
        {
            if (onHover != null) onHover(text);
        }

        public void SetNight(bool on)
        {
            night = on;
            if (windowMat != null)
                windowMat.SetColor("_Color", on ? new Color(0.34f, 0.42f, 0.68f, 1f) : Color.white);
            if (windowDir != null) windowDir.intensity = on ? 0.2f : 1.15f;
            if (lampLight != null) lampLight.intensity = on ? 2.0f : 1.35f;
            RenderSettings.ambientLight = on
                ? new Color(0.14f, 0.15f, 0.22f)
                : new Color(0.36f, 0.33f, 0.29f);
            bool shutterClosed = shutterPanel != null && shutterPanel.activeSelf &&
                                 shutterPanel.transform.localScale.y > 0.1f;
            SetShaftsVisible(!shutterClosed);
        }

        private void SetHover(Interactable it)
        {
            if (hovered == it)
            {
                if (it != null && onHover != null) onHover(it.tooltip);
                return;
            }

            if (hovered != null) ClearTint(hovered);
            hovered = it;
            if (hovered != null)
            {
                ApplyTint(hovered);
                if (onHover != null) onHover(hovered.tooltip);
            }
            else
            {
                if (onHover != null) onHover(null);
            }
        }

        private void ApplyTint(Interactable it)
        {
            foreach (var r in it.GetComponentsInChildren<Renderer>())
            {
                if (r.sharedMaterial == null) continue;
                Color c = r.sharedMaterial.color;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_Color", new Color(
                    Mathf.Min(1f, c.r * 1.18f + 0.05f),
                    Mathf.Min(1f, c.g * 1.18f + 0.04f),
                    Mathf.Min(1f, c.b * 1.18f + 0.02f), c.a));
                r.SetPropertyBlock(mpb);
            }
        }

        private void ClearTint(Interactable it)
        {
            foreach (var r in it.GetComponentsInChildren<Renderer>())
                r.SetPropertyBlock(null);
        }

        private void Update()
        {
            if (windowQuad != null && Cam != null)
            {
                float nx = Mathf.Clamp(Input.mousePosition.x / Mathf.Max(1f, Screen.width) * 2f - 1f, -1f, 1f);
                float ny = Mathf.Clamp(Input.mousePosition.y / Mathf.Max(1f, Screen.height) * 2f - 1f, -1f, 1f);
                Vector3 target = windowBase + new Vector3(nx * 0.030f, (ny - 0.5f) * 0.012f, 0f);
                windowQuad.localPosition = Vector3.Lerp(windowQuad.localPosition, target, Time.deltaTime * 2.4f);
            }

            if (!Interactive || Cam == null) return;

            Interactable found = null;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!overUi)
            {
                Ray ray = Cam.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit, 30f))
                    found = hit.collider.GetComponentInParent<Interactable>();
            }

            SetHover(found);

            if (found != null && Input.GetMouseButtonDown(0) && !overUi)
                found.Click();
        }
    }
}
