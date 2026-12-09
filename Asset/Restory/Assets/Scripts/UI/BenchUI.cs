using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Restory
{
    public class BenchUI : MonoBehaviour
    {
        private GameDirector director;
        private BenchView bench;

        private Canvas canvas;
        private RectTransform root;
        private RectTransform markerLayer;
        private Text titleText;
        private Text hintText;
        private Text checklistText;
        private Text taskLine;
        private readonly MarkerView[] markers = new MarkerView[20];

        private readonly Dictionary<string, Button> toolButtons = new Dictionary<string, Button>();
        private string tool = "hand";

        private float sprayAccum;
        private float hintPulse;
        private float toastCooldown;
        private RectTransform noticeCard;
        private Text noticeText;
        private Coroutine noticeCo;

        private class MarkerView
        {
            public RectTransform rt;
            public Image bg;
            public Image fill;
            public Text label;
            public HoldMarker hold;
        }

        private class Spec
        {
            public Vector3 world;
            public string label;
            public float need;
            public bool continuous;
            public float size = 64f;
            public System.Action<float> tick;
            public System.Action done;
            public System.Action start;
            public System.Action stop;
        }

        public bool Visible { get { return canvas != null && canvas.gameObject.activeSelf; } }
        public string Tool { get { return tool; } }

        public void Build(GameDirector d, BenchView b)
        {
            director = d;
            bench = b;

            canvas = UIFactory.Canvas("BenchCanvas", 60);
            canvas.transform.SetParent(transform, false);
            root = UIFactory.Rect(canvas.transform, "Root");
            UIFactory.SetFullScreen(root);

            markerLayer = UIFactory.Rect(root, "Markers");
            UIFactory.SetFullScreen(markerLayer);

            // Title / controls card (top-left).
            var titleCard = UIFactory.RoundedPanel(root, "TitleCard", new Color(0.10f, 0.08f, 0.06f, 0.82f), 12,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -150), new Vector2(344, -20));
            UIFactory.SetPivotKeepRect(titleCard, new Vector2(0, 1));
            titleText = UIFactory.Label(titleCard, "Meja Kerja", 26, new Color32(0xF2, 0xE6, 0xC8, 0xFF), TextAnchor.UpperLeft, true);
            var trt = titleText.rectTransform;
            trt.anchorMin = new Vector2(0, 0.66f);
            trt.anchorMax = new Vector2(1, 0.98f);
            trt.offsetMin = new Vector2(16, 0);
            trt.offsetMax = new Vector2(-16, 0);

            taskLine = UIFactory.Label(titleCard, "", 16, new Color(0.78f, 0.72f, 0.6f), TextAnchor.UpperLeft);
            var lrt = taskLine.rectTransform;
            lrt.anchorMin = new Vector2(0, 0.30f);
            lrt.anchorMax = new Vector2(1, 0.66f);
            lrt.offsetMin = new Vector2(16, 0);
            lrt.offsetMax = new Vector2(-16, 0);

            hintText = UIFactory.Label(titleCard, "Spasi = petunjuk", 15, new Color(0.95f, 0.8f, 0.45f), TextAnchor.LowerLeft, true);
            var hrt = hintText.rectTransform;
            hrt.anchorMin = new Vector2(0, 0.02f);
            hrt.anchorMax = new Vector2(1, 0.30f);
            hrt.offsetMin = new Vector2(16, 0);
            hrt.offsetMax = new Vector2(-16, 0);

            // Checklist card (top-right, below HUD).
            var checkCard = UIFactory.RoundedPanel(root, "ChecklistCard", new Color(0.96f, 0.92f, 0.82f, 0.96f), 12,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-364, -560), new Vector2(-24, -210));
            UIFactory.SetPivotKeepRect(checkCard, new Vector2(1, 1));

            var checkTitle = UIFactory.Label(checkCard, "PROSEDUR", 16, new Color(0.45f, 0.35f, 0.24f), TextAnchor.UpperLeft);
            var crt = checkTitle.rectTransform;
            crt.anchorMin = new Vector2(0, 0.86f);
            crt.anchorMax = new Vector2(1, 0.98f);
            crt.offsetMin = new Vector2(18, 0);
            crt.offsetMax = new Vector2(-18, 0);

            checklistText = UIFactory.Label(checkCard, "", 19, new Color32(0x2C, 0x22, 0x18, 0xFF), TextAnchor.UpperLeft);
            var clrt = checklistText.rectTransform;
            clrt.anchorMin = new Vector2(0, 0.06f);
            clrt.anchorMax = new Vector2(1, 0.86f);
            clrt.offsetMin = new Vector2(18, 0);
            clrt.offsetMax = new Vector2(-18, 0);
            checklistText.lineSpacing = 1.25f;

            var close = UIFactory.Button(checkCard, "X", new Color32(0x5A, 0x2A, 0x22, 0xFF), new Color32(0xF2, 0xE6, 0xC8, 0xFF), () =>
            {
                if (director != null) director.LeaveBench(false);
            });
            var xrt = close.GetComponent<RectTransform>();
            xrt.anchorMin = new Vector2(0.86f, 0.88f);
            xrt.anchorMax = new Vector2(0.98f, 0.985f);
            xrt.offsetMin = Vector2.zero;
            xrt.offsetMax = Vector2.zero;
            close.GetComponentInChildren<Text>().fontSize = 18;

            // Tool tray (bottom centre).
            var tray = UIFactory.RoundedPanel(root, "ToolTray", new Color(0.10f, 0.08f, 0.06f, 0.9f), 14,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-490, 20), new Vector2(490, 128));
            UIFactory.SetPivotKeepRect(tray, new Vector2(0.5f, 0));

            AddTool(tray, "hand", "Tangan", 0.02f, 0.21f);
            AddTool(tray, "screwdriver", "Obeng", 0.22f, 0.41f);
            AddTool(tray, "electric", "Obeng Listrik", 0.42f, 0.61f);
            AddTool(tray, "duster", "Duster", 0.62f, 0.79f);
            AddTool(tray, "brush", "Sikat", 0.80f, 0.98f);

            for (int i = 0; i < markers.Length; i++)
                markers[i] = CreateMarker(i);

            noticeCard = UIFactory.RoundedPanel(root, "NoticeCard", new Color(0.96f, 0.89f, 0.72f, 0.97f), 10,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            UIFactory.SetPivotKeepRect(noticeCard, new Vector2(0.5f, 1));
            noticeCard.sizeDelta = new Vector2(560, 48);
            noticeCard.anchoredPosition = new Vector2(0, -26);
            noticeText = UIFactory.Label(noticeCard, "", 19, new Color32(0x2C, 0x22, 0x18, 0xFF), TextAnchor.MiddleCenter);
            UIFactory.SetFullScreen(noticeText.rectTransform);
            noticeText.rectTransform.offsetMin = new Vector2(14, 4);
            noticeText.rectTransform.offsetMax = new Vector2(-14, -4);
            noticeCard.gameObject.SetActive(false);

            canvas.gameObject.SetActive(false);
        }

        public void Notify(string message)
        {
            if (noticeCard == null || string.IsNullOrEmpty(message)) return;
            if (noticeCo != null) StopCoroutine(noticeCo);
            noticeCo = StartCoroutine(NoticeRoutine(message));
        }

        private System.Collections.IEnumerator NoticeRoutine(string message)
        {
            noticeText.text = message;
            noticeCard.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(3.2f);
            noticeCard.gameObject.SetActive(false);
            noticeCo = null;
        }

        private void AddTool(RectTransform tray, string id, string label, float aMin, float aMax)
        {
            var btn = UIFactory.Button(tray, label, new Color(0.28f, 0.22f, 0.16f), new Color32(0xF2, 0xE6, 0xC8, 0xFF), () => SelectTool(id));
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(aMin, 0.16f);
            rt.anchorMax = new Vector2(aMax, 0.84f);
            rt.offsetMin = new Vector2(4, 0);
            rt.offsetMax = new Vector2(-4, 0);
            btn.GetComponentInChildren<Text>().fontSize = 18;
            toolButtons[id] = btn;
        }

        private MarkerView CreateMarker(int i)
        {
            var mv = new MarkerView();
            var go = UIFactory.Rect(markerLayer, "Marker" + i);
            mv.rt = go;
            mv.rt.sizeDelta = new Vector2(64, 64);
            mv.bg = go.gameObject.AddComponent<Image>();
            mv.bg.sprite = UIFactory.Rounded(16);
            mv.bg.type = Image.Type.Sliced;
            mv.bg.color = new Color(0.12f, 0.10f, 0.08f, 0.92f);
            mv.bg.raycastTarget = true;

            var fillRt = UIFactory.Rect(go, "Fill");
            fillRt.anchorMin = new Vector2(0.08f, 0.04f);
            fillRt.anchorMax = new Vector2(0.92f, 0.22f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            mv.fill = fillRt.gameObject.AddComponent<Image>();
            mv.fill.sprite = UIFactory.Rounded(4);
            mv.fill.type = Image.Type.Filled;
            mv.fill.fillMethod = Image.FillMethod.Horizontal;
            mv.fill.fillOrigin = 0;
            mv.fill.fillAmount = 0f;
            mv.fill.color = new Color(0.45f, 0.85f, 0.42f);
            mv.fill.raycastTarget = false;

            mv.label = UIFactory.Label(go, "", 14, new Color32(0xF6, 0xEE, 0xDA, 0xFF), TextAnchor.MiddleCenter);
            UIFactory.SetFullScreen(mv.label.rectTransform);
            mv.label.rectTransform.offsetMin = new Vector2(4, 8);
            mv.label.rectTransform.offsetMax = new Vector2(-4, -4);
            mv.label.horizontalOverflow = HorizontalWrapMode.Wrap;

            mv.hold = go.gameObject.AddComponent<HoldMarker>();
            mv.hold.Fill = mv.fill;

            go.gameObject.SetActive(false);
            return mv;
        }

        public void Show()
        {
            if (canvas == null) return;
            canvas.gameObject.SetActive(true);
            tool = "hand";
            sprayAccum = 0f;
            hintPulse = 0f;
            UpdateTrayHighlight();
            if (bench != null && bench.Device != null && bench.Device.IsPc) tool = "hand";
        }

        public void Hide()
        {
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        private void SelectTool(string id)
        {
            if (id == "electric" && (director == null || director.State == null || !director.State.OwnsTool("tool_electric_screwdriver")))
            {
                Toast("Obeng listrik belum dibeli. Beli di komputer.");
                return;
            }
            tool = id;
            if (AudioManager.I != null) AudioManager.I.Sfx("SFX/ui/tool_select", 0.8f);
            UpdateTrayHighlight();
        }

        private void UpdateTrayHighlight()
        {
            foreach (var kv in toolButtons)
            {
                var img = kv.Value.GetComponent<Image>();
                if (img == null) continue;
                bool active = kv.Key == tool;
                bool owned = kv.Key != "electric" || (director != null && director.State != null && director.State.OwnsTool("tool_electric_screwdriver"));
                img.color = active
                    ? new Color(0.62f, 0.42f, 0.20f)
                    : (owned ? new Color(0.28f, 0.22f, 0.16f) : new Color(0.18f, 0.16f, 0.14f));
            }
        }

        private void Toast(string msg)
        {
            if (director != null && director.Hud != null) director.Hud.Toast(msg);
        }

        private void Update()
        {
            if (!Visible || bench == null || bench.Model == null) return;
            if (director == null || director.Phase != Phase.Bench) return;

            if (director.Rig == null || director.Rig.Cam == null) return;

            var specs = BuildSpecs();
            var canvasRect = (RectTransform)canvas.transform;

            for (int i = 0; i < markers.Length; i++)
            {
                var mv = markers[i];
                if (i >= specs.Count)
                {
                    mv.rt.gameObject.SetActive(false);
                    continue;
                }

                var spec = specs[i];
                Vector3 sp = director.Rig.Cam.WorldToScreenPoint(spec.world);
                if (sp.z < 0.05f)
                {
                    mv.rt.gameObject.SetActive(false);
                    continue;
                }

                Vector2 local;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out local))
                {
                    mv.rt.gameObject.SetActive(false);
                    continue;
                }

                mv.rt.gameObject.SetActive(true);
                float scale = 1f;
                if (hintPulse > 0f)
                {
                    scale = 1f + 0.18f * Mathf.Sin(Time.time * 16f);
                }
                mv.rt.sizeDelta = new Vector2(spec.size, spec.size) * scale;
                mv.rt.anchoredPosition = local;
                if (mv.label.text != spec.label && mv.hold.Holding)
                    mv.hold.Cancel();
                mv.label.text = spec.label;
                mv.bg.color = spec.continuous
                    ? new Color(0.18f, 0.16f, 0.10f, 0.92f)
                    : new Color(0.12f, 0.10f, 0.08f, 0.92f);

                mv.hold.Setup(spec.need, spec.continuous, spec.tick, spec.done, spec.start, spec.stop);

                if (spec.continuous && bench.Model != null)
                {
                    if (bench.Device != null && bench.Device.IsPc)
                        mv.fill.fillAmount = Mathf.Clamp01(1f - bench.Model.Dirt);
                    else
                        mv.fill.fillAmount = Mathf.Clamp01(1f - bench.Model.Dirt);
                }
            }

            hintPulse -= Time.deltaTime;
            toastCooldown -= Time.deltaTime;
            UpdateChecklist();
            UpdateTrayHighlight();

            if (Input.GetKeyDown(KeyCode.Space)) UseHint();
        }

        private void UpdateChecklist()
        {
            var m = bench.Model;
            if (m == null) return;
            string s = "";
            if (bench.Device != null && bench.Device.IsPc)
            {
                s += (m.ScrewsRemoved >= m.ScrewTotal ? "[x] " : "[ ] ") + "Baut panel  " + m.ScrewsRemoved + "/" + m.ScrewTotal + "\n";
                s += (m.CoverOpen || m.CoverOpenedOnce ? "[x] " : "[ ] ") + "Panel samping\n";
                s += (m.Dirt <= 0.05f ? "[x] " : "[ ] ") + "Bersihkan debu  " + Mathf.RoundToInt((1f - m.Dirt) * 100f) + "%\n";
                s += (m.RamReseated ? "[x] " : "[ ] ") + "Pasang ulang RAM  " + m.RamSeated + "/" + m.RamNeeded + "\n";
                s += (m.PasteApplied ? "[x] " : "[~] ") + "Pasta termal (opsional)\n";
                s += (m.CoverClosed && m.CoverOpenedOnce ? "[x] " : "[ ] ") + "Pasang panel\n";
                s += (m.ScrewsInstalled >= m.ScrewTotal ? "[x] " : "[ ] ") + "Pasang baut  " + m.ScrewsInstalled + "/" + m.ScrewTotal + "\n";
            }
            else
            {
                s += (m.ScrewsRemoved >= m.ScrewTotal ? "[x] " : "[ ] ") + "Baut tutup  " + m.ScrewsRemoved + "/" + m.ScrewTotal + "\n";
                s += (m.CoverOpen || m.CoverOpenedOnce ? "[x] " : "[ ] ") + "Buka tutup bawah\n";
                s += (m.BatteryInstalled ? "[x] " : (m.BatteryRemoved ? "[ ] " : "[ ] ")) + "Ganti baterai\n";
                s += (m.CoverClosed && m.CoverOpenedOnce ? "[x] " : "[ ] ") + "Pasang tutup\n";
                s += (m.ScrewsInstalled >= 4 ? "[x] " : "[ ] ") + "Pasang baut  " + m.ScrewsInstalled + "/" + m.ScrewTotal + "\n";
            }
            s += (m.Fixed ? "[x] " : "[ ] ") + "Uji nyala";
            checklistText.text = s;

            if (titleText != null)
                titleText.text = (bench.Device != null && bench.Device.IsPc) ? "Servis PC" : "Servis Laptop";

            taskLine.text = "Seret = putar · Scroll = zoom\nEsc = keluar · Spasi = petunjuk";
        }

        private List<Spec> BuildSpecs()
        {
            var list = new List<Spec>();
            var m = bench.Model;
            var dev = bench.Device;
            if (m == null || dev == null) return list;

            if (m.Fixed) return list;

            bool hasScrewdriver = tool == "screwdriver" || tool == "electric";
            bool fast = tool == "electric";

            if (!m.CoverOpen)
            {
                if (!m.CoverOpenedOnce)
                {
                    if (!hasScrewdriver && m.ScrewsRemoved < m.ScrewTotal)
                    {
                        list.Add(new Spec
                        {
                            world = dev.ScrewPoint(0),
                            label = "Pilih\nObeng",
                            need = 0.30f,
                            done = () => SelectTool("screwdriver")
                        });
                        return list;
                    }

                    if (m.ScrewsRemoved < m.ScrewTotal && hasScrewdriver)
                    {
                        for (int i = 0; i < m.ScrewTotal && i < dev.Screws.Length; i++)
                        {
                            if (m.screwRemoved[i]) continue;
                            int idx = i;
                            float need = fast ? 0.20f : 0.42f;
                            list.Add(new Spec
                            {
                                world = dev.ScrewPoint(i),
                                label = "Baut\n" + (i + 1),
                                need = need,
                                tick = dt => { if (dev.Screws[idx] != null) dev.Screws[idx].Rotate(Vector3.up, 720f * dt, Space.Self); },
                                start = () => { if (AudioManager.I != null) AudioManager.I.Loop("screw", fast ? "SFX/tools/electric_screwdriver_loop" : "SFX/tools/screwdriver_turn_loop", 0.8f); },
                                stop = () => { if (AudioManager.I != null) AudioManager.I.StopLoop("screw"); },
                                done = () =>
                                {
                                    m.RemoveOneScrew();
                                    dev.PlayScrewRemoval(idx);
                                    if (AudioManager.I != null) AudioManager.I.Sfx("SFX/tools/screw_unscrew", 0.8f);
                                }
                            });
                        }
                        if (list.Count > 0) return list;
                    }

                    if (m.ScrewsRemoved >= m.ScrewTotal)
                    {
                        list.Add(new Spec
                        {
                            world = dev.CoverPoint,
                            label = m.Device == "pc" ? "Buka\npanel" : "Buka\ntutup",
                            need = 0.55f,
                            done = () =>
                            {
                                m.OpenCover();
                                dev.ApplyAll();
                                if (AudioManager.I != null)
                                    AudioManager.I.Sfx(m.Device == "pc" ? "SFX/pc/side_panel_slide" : "SFX/laptop/cover_clips_pop", 0.9f);
                            }
                        });
                        return list;
                    }
                    return list;
                }

                // Cover has been closed after the repair.
                if (m.CanInstallScrew() && hasScrewdriver)
                {
                    list.Add(new Spec
                    {
                        world = dev.CoverPoint,
                        label = "Pasang\nbaut",
                        need = 0.75f,
                        done = () =>
                        {
                            while (m.CanInstallScrew()) m.InstallScrew();
                            dev.PlayScrewInstall(m.ScrewsInstalled);
                            if (AudioManager.I != null) AudioManager.I.Sfx("SFX/tools/screw_tighten", 0.9f);
                        }
                    });
                }
                list.Add(PowerSpec(m, dev));
                return list;
            }

            // Cover is open.
            if (dev.IsPc)
            {
                if (m.Dirt > 0.05f)
                {
                    if (tool == "duster")
                    {
                        list.Add(new Spec
                        {
                            world = dev.DustPoint,
                            label = "Semprot",
                            need = 0.2f,
                            continuous = true,
                            size = 76f,
                            tick = SprayTick,
                            start = () => { if (AudioManager.I != null) AudioManager.I.Loop("duster", "SFX/tools/air_duster_spray_loop", 0.9f); },
                            stop = () => { if (AudioManager.I != null) AudioManager.I.StopLoop("duster"); }
                        });
                    }
                    else if (tool == "brush")
                    {
                        list.Add(new Spec
                        {
                            world = dev.DustPoint,
                            label = "Sikat",
                            need = 0.2f,
                            continuous = true,
                            size = 76f,
                            tick = BrushTick
                        });
                    }
                    else
                    {
                        list.Add(new Spec
                        {
                            world = dev.DustPoint,
                            label = "Pilih\nDuster",
                            need = 0.3f,
                            done = () => SelectTool("duster")
                        });
                    }
                }

                if (tool != "hand" && m.Dirt <= 0.05f &&
                    (m.RamSeated < m.RamNeeded || (m.CanApplyPaste() && director.State.Count("paste") > 0)))
                {
                    list.Add(new Spec
                    {
                        world = dev.CoverPoint,
                        label = "Pilih\nTangan",
                        need = 0.25f,
                        done = () => SelectTool("hand")
                    });
                }

                if (tool == "hand")
                {
                    if (m.RamSeated < 1)
                        list.Add(RamSpec(m, dev, 0));
                    if (m.RamSeated < 2)
                        list.Add(RamSpec(m, dev, 1));

                    if (m.CanApplyPaste() && m.Dirt <= 0.05f && director.State.Count("paste") > 0)
                    {
                        list.Add(new Spec
                        {
                            world = dev.CoverPoint,
                            label = "Pasta",
                            need = 0.6f,
                            done = () =>
                            {
                                if (director.State.ConsumeItem("paste"))
                                {
                                    m.ApplyPaste();
                                    if (director.State.ActiveJob != null)
                                        director.State.ActiveJob.pasteApplied = true;
                                    if (AudioManager.I != null) AudioManager.I.Sfx("SFX/components/thermal_paste_squeeze", 0.9f);
                                    Toast("Pasta termal dipakai. Bonus tip +Rp 20.000.");
                                }
                            }
                        });
                    }
                }

                if (m.Dirt <= 0.05f && m.RamReseated)
                {
                    list.Add(new Spec
                    {
                        world = dev.CoverPoint,
                        label = "Pasang\npanel",
                        need = 0.55f,
                        done = () =>
                        {
                            m.CloseCover();
                            dev.ApplyAll();
                            if (AudioManager.I != null) AudioManager.I.Sfx("SFX/pc/side_panel_slide", 0.9f);
                        }
                    });
                }
            }
            else
            {
                if (m.Fault == "battery_dead")
                {
                    if (!m.BatteryRemoved)
                    {
                        list.Add(new Spec
                        {
                            world = dev.BatteryPoint,
                            label = "Lepas\nbaterai",
                            need = 0.6f,
                            done = () =>
                            {
                                m.RemoveBattery();
                                dev.ApplyAll();
                                if (AudioManager.I != null) AudioManager.I.Sfx("SFX/laptop/battery_unclip", 0.9f);
                            }
                        });
                    }
                    else if (!m.BatteryInstalled)
                    {
                        list.Add(new Spec
                        {
                            world = dev.BatteryPoint,
                            label = "Pasang\nbaterai",
                            need = 0.7f,
                            done = () => InstallBattery(m, dev)
                        });
                    }
                }

                if (m.Fault != "battery_dead" || m.BatteryInstalled)
                {
                    list.Add(new Spec
                    {
                        world = dev.CoverPoint,
                        label = "Pasang\ntutup",
                        need = 0.55f,
                        done = () =>
                        {
                            m.CloseCover();
                            dev.ApplyAll();
                            if (AudioManager.I != null) AudioManager.I.Sfx("SFX/laptop/lid_close", 0.8f);
                        }
                    });
                }
            }

            return list;
        }

        private Spec RamSpec(RepairModel m, RepairDevice dev, int index)
        {
            return new Spec
            {
                world = dev.RamPoint(index),
                label = "RAM\n" + (index + 1),
                need = 0.5f,
                done = () =>
                {
                    m.ReseatRam();
                    dev.PulseRam(index);
                    if (AudioManager.I != null) AudioManager.I.Sfx("SFX/components/ram_insert", 0.9f);
                }
            };
        }

        private void InstallBattery(RepairModel m, RepairDevice dev)
        {
            var state = director.State;
            var job = state.ActiveJob;
            bool supplied = job != null && job.suppliedBattery;
            if (!supplied && state.Count("battery") <= 0)
            {
                Toast("Baterai cadangan habis. Beli di komputer.");
                return;
            }
            if (!supplied) state.ConsumeItem("battery");
            m.InstallBattery();
            dev.ApplyAll();
            if (AudioManager.I != null) AudioManager.I.Sfx("SFX/components/ram_insert", 0.9f);
        }

        private Spec PowerSpec(RepairModel m, RepairDevice dev)
        {
            return new Spec
            {
                world = dev.PowerPoint,
                label = "Uji\nNyala",
                need = 0.55f,
                size = 74f,
                done = () =>
                {
                    string why;
                    if (m.PowerTest(out why))
                    {
                        if (AudioManager.I != null)
                        {
                            AudioManager.I.Sfx("SFX/ui/repair_success", 1f);
                            AudioManager.I.Sfx(m.Device == "pc" ? "SFX/pc/power_on" : "SFX/laptop/startup_chime", 0.9f);
                        }
                        if (director != null) director.BenchPowerSuccess();
                    }
                    else
                    {
                        Toast("Gagal: " + why);
                        if (AudioManager.I != null) AudioManager.I.Sfx("SFX/ui/repair_fail", 0.9f);
                    }
                }
            };
        }

        private void SprayTick(float dt)
        {
            var state = director.State;
            if (state.DusterCharge <= 0)
            {
                if (toastCooldown <= 0f)
                {
                    Toast("Duster habis — beli isi ulang di komputer.");
                    toastCooldown = 3f;
                }
                return;
            }

            sprayAccum += dt * 10f;
            if (sprayAccum >= 1f)
            {
                int use = Mathf.FloorToInt(sprayAccum);
                sprayAccum -= use;
                state.DusterCharge = Mathf.Max(0, state.DusterCharge - use);
            }

            bench.Model.Spray(dt);
            bench.Device.ApplyDust(bench.Model.Dirt);
        }

        private void BrushTick(float dt)
        {
            bench.Model.Brush(dt);
            bench.Device.ApplyDust(bench.Model.Dirt);
        }

        private void UseHint()
        {
            var m = bench.Model;
            if (m == null) return;

            if (!m.HintUsed)
            {
                m.HintUsed = true;
                if (director.State != null && director.State.ActiveJob != null)
                    director.State.ActiveJob.hintUsed = true;
                Toast("Petunjuk dipakai. Bayaran berkurang Rp 20.000.");
            }

            hintPulse = 1.6f;
            hintText.text = NextHint(m);
        }

        private string NextHint(RepairModel m)
        {
            if (!m.CoverOpenedOnce)
            {
                if (m.ScrewsRemoved < m.ScrewTotal) return "Putar semua baut dengan obeng (tahan klik).";
                return "Buka tutup perangkat dengan tangan.";
            }
            if (m.Device == "pc")
            {
                if (m.Dirt > 0.05f) return "Pilih Duster atau Sikat, lalu tahan di titik debu.";
                if (!m.RamReseated) return "Pilih Tangan, lalu pasang ulang kedua modul RAM.";
                if (!m.CoverClosed) return "Pasang panel samping kembali.";
                if (m.ScrewsInstalled < m.ScrewTotal) return "Pasang baut panel dengan obeng.";
            }
            else
            {
                if (m.Fault == "battery_dead" && !m.BatteryRemoved) return "Lepas baterai lama dengan tangan.";
                if (m.Fault == "battery_dead" && !m.BatteryInstalled) return "Pasang baterai cadangan.";
                if (!m.CoverClosed) return "Pasang kembali tutup bawah.";
                if (m.ScrewsInstalled < 4) return "Pasang baut dengan obeng.";
            }
            return "Tekan Uji Nyala.";
        }
    }
}
