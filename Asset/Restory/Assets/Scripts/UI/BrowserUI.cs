using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Restory
{
    public class BrowserUI : MonoBehaviour
    {
        private GameDirector director;
        private Canvas canvas;
        private RectTransform window;
        private RectTransform content;
        private Text balanceText;
        private Text cartText;
        private Text statusText;
        private readonly Cart cart = new Cart();
        private string tab = "parts";
        private string[] tabIds = { "market", "parts", "tools" };
        private string[] tabNames = { "Toko", "Suku Cadang", "Alat & Lisensi" };

        private static readonly Color Paper = new Color32(0xEF, 0xE9, 0xDA, 0xFF);
        private static readonly Color Ink = new Color32(0x22, 0x22, 0x22, 0xFF);

        public bool Visible { get { return canvas != null && canvas.gameObject.activeSelf; } }

        public void Open(GameDirector d)
        {
            director = d;
            if (canvas == null) Build();
            canvas.gameObject.SetActive(true);
            cart.Clear();
            tab = d.State != null && !d.State.HasLicense("pc") ? "tools" : "parts";
            statusText.text = "";
            Refresh();
        }

        public void Close()
        {
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        private void Build()
        {
            canvas = UIFactory.Canvas("BrowserCanvas", 65);
            canvas.transform.SetParent(transform, false);

            window = UIFactory.RoundedPanel(canvas.transform, "Window", new Color32(0xD4, 0xD0, 0xC8, 0xFF), 8,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-610, -360), new Vector2(610, 360));

            var titleBar = UIFactory.Panel(window, "TitleBar", new Color32(0x1F, 0x36, 0x5A, 0xFF),
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -44), new Vector2(0, 0));
            var tb = UIFactory.Label(titleBar, "RestoryNet — Toko Online", 20, Color.white, TextAnchor.MiddleLeft);
            UIFactory.SetFullScreen(tb.rectTransform);
            tb.rectTransform.offsetMin = new Vector2(16, 0);
            tb.rectTransform.offsetMax = new Vector2(-60, 0);

            var close = UIFactory.Button(titleBar, "X", new Color32(0xC0, 0x39, 0x2B, 0xFF), Color.white, () =>
            {
                if (director != null) director.CloseBrowser();
            });
            var xrt = close.GetComponent<RectTransform>();
            xrt.anchorMin = new Vector2(1, 0.5f);
            xrt.anchorMax = new Vector2(1, 0.5f);
            xrt.pivot = new Vector2(1, 0.5f);
            xrt.sizeDelta = new Vector2(40, 34);
            xrt.anchoredPosition = new Vector2(-8, 0);
            close.GetComponentInChildren<Text>().fontSize = 18;

            // Tabs.
            float tx = 16f;
            for (int i = 0; i < tabIds.Length; i++)
            {
                string id = tabIds[i];
                var btn = UIFactory.Button(window, tabNames[i], new Color32(0xBF, 0xBA, 0xB0, 0xFF), Ink, () => { tab = id; Refresh(); });
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 1);
                rt.sizeDelta = new Vector2(220, 40);
                rt.anchoredPosition = new Vector2(tx, -52);
                btn.GetComponentInChildren<Text>().fontSize = 18;
                tx += 228;
            }

            balanceText = UIFactory.Label(window, "Saldo: Rp 1.200.000", 22, new Color32(0x1B, 0x5C, 0x2A, 0xFF), TextAnchor.MiddleRight, false, true);
            var brt = balanceText.rectTransform;
            brt.anchorMin = new Vector2(0.5f, 1);
            brt.anchorMax = new Vector2(1, 1);
            brt.offsetMin = new Vector2(0, -92);
            brt.offsetMax = new Vector2(-18, -54);

            content = UIFactory.Rect(window, "Content");
            content.anchorMin = new Vector2(0, 0);
            content.anchorMax = new Vector2(1, 1);
            content.offsetMin = new Vector2(16, 80);
            content.offsetMax = new Vector2(-16, -100);

            // Bottom bar.
            var bar = UIFactory.Panel(window, "BottomBar", new Color32(0xC3, 0xBE, 0xB2, 0xFF),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 66));
            cartText = UIFactory.Label(bar, "Keranjang: 0 item · Rp 0", 20, Ink, TextAnchor.MiddleLeft, false, true);
            UIFactory.SetFullScreen(cartText.rectTransform);
            cartText.rectTransform.offsetMin = new Vector2(18, 0);
            cartText.rectTransform.offsetMax = new Vector2(-260, 0);

            statusText = UIFactory.Label(bar, "", 16, new Color32(0x8B, 0x1A, 0x1A, 0xFF), TextAnchor.MiddleLeft);
            UIFactory.SetFullScreen(statusText.rectTransform);
            statusText.rectTransform.offsetMin = new Vector2(380, 0);
            statusText.rectTransform.offsetMax = new Vector2(-260, 0);

            var checkout = UIFactory.Button(bar, "Bayar", new Color32(0x2E, 0x6B, 0x35, 0xFF), Color.white, Checkout);
            var crt = checkout.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1, 0.5f);
            crt.anchorMax = new Vector2(1, 0.5f);
            crt.pivot = new Vector2(1, 0.5f);
            crt.sizeDelta = new Vector2(210, 44);
            crt.anchoredPosition = new Vector2(-16, 0);
            checkout.GetComponentInChildren<Text>().fontSize = 19;

            canvas.gameObject.SetActive(false);
        }

        private List<ShopItem> Filter()
        {
            var list = new List<ShopItem>();
            foreach (var it in Content.ShopItems)
            {
                if (tab == "market" && it.category == "marketplace") list.Add(it);
                else if (tab == "parts" && it.category == "part") list.Add(it);
                else if (tab == "tools" && (it.category == "tool" || it.category == "license")) list.Add(it);
            }
            return list;
        }

        public void Refresh()
        {
            if (director == null || director.State == null) return;
            balanceText.text = "Saldo: " + Hud.Rp(director.State.Money);
            cartText.text = "Keranjang: " + cart.Count + " item · " + Hud.Rp(cart.Total());

            UIFactory.Clear(content);
            var items = Filter();
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                int col = i % 3;
                int row = i / 3;
                float x = -380 + col * 380;
                float y = 110 - row * 190;

                var card = UIFactory.RoundedPanel(content, "Card_" + item.id, Paper, 10,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x - 175, y - 82), new Vector2(x + 175, y + 82));

                var nameText = UIFactory.Label(card, item.name, 21, Ink, TextAnchor.UpperLeft);
                var nrt = nameText.rectTransform;
                nrt.anchorMin = new Vector2(0, 0.62f);
                nrt.anchorMax = new Vector2(1, 0.95f);
                nrt.offsetMin = new Vector2(14, 0);
                nrt.offsetMax = new Vector2(-14, 0);

                var descText = UIFactory.Label(card, item.desc, 15, new Color(0.28f, 0.28f, 0.28f), TextAnchor.UpperLeft);
                var drt = descText.rectTransform;
                drt.anchorMin = new Vector2(0, 0.30f);
                drt.anchorMax = new Vector2(1, 0.62f);
                drt.offsetMin = new Vector2(14, 0);
                drt.offsetMax = new Vector2(-14, 0);

                var priceText = UIFactory.Label(card, Hud.Rp(item.price), 19, new Color32(0x7A, 0x3A, 0x12, 0xFF), TextAnchor.MiddleLeft, false, true);
                var prt = priceText.rectTransform;
                prt.anchorMin = new Vector2(0, 0.04f);
                prt.anchorMax = new Vector2(0.55f, 0.30f);
                prt.offsetMin = new Vector2(14, 0);
                prt.offsetMax = new Vector2(0, 0);

                bool ownedLicense = item.category == "license" &&
                    !string.IsNullOrEmpty(item.licenseId) && director.State.HasLicense(item.licenseId);
                if (item.locked)
                {
                    var soon = UIFactory.Label(card, item.lockNote, 16, new Color(0.5f, 0.5f, 0.5f), TextAnchor.MiddleRight);
                    var srt = soon.rectTransform;
                    srt.anchorMin = new Vector2(0.45f, 0.04f);
                    srt.anchorMax = new Vector2(0.96f, 0.30f);
                    srt.offsetMin = Vector2.zero;
                    srt.offsetMax = Vector2.zero;
                }
                else if (ownedLicense)
                {
                    var owned = UIFactory.Label(card, "Dimiliki", 17, new Color32(0x1B, 0x5C, 0x2A, 0xFF), TextAnchor.MiddleRight);
                    var ort = owned.rectTransform;
                    ort.anchorMin = new Vector2(0.45f, 0.04f);
                    ort.anchorMax = new Vector2(0.96f, 0.30f);
                    ort.offsetMin = Vector2.zero;
                    ort.offsetMax = Vector2.zero;
                }
                else
                {
                    var buy = UIFactory.Button(card, "Beli", new Color32(0x1F, 0x36, 0x5A, 0xFF), Color.white, () =>
                    {
                        if (cart.Add(item))
                        {
                            statusText.text = item.name + " masuk keranjang.";
                            Refresh();
                        }
                    });
                    var brt = buy.GetComponent<RectTransform>();
                    brt.anchorMin = new Vector2(0.60f, 0.05f);
                    brt.anchorMax = new Vector2(0.96f, 0.28f);
                    brt.offsetMin = Vector2.zero;
                    brt.offsetMax = Vector2.zero;
                    buy.GetComponentInChildren<Text>().fontSize = 17;
                }
            }
        }

        private void Checkout()
        {
            if (director == null || director.State == null) return;
            if (cart.Count == 0)
            {
                statusText.text = "Keranjang masih kosong.";
                if (AudioManager.I != null) AudioManager.I.Sfx("SFX/ui/error_buzz", 0.8f);
                return;
            }

            if (director.State.Money < cart.Total())
            {
                statusText.text = "Uang tidak cukup untuk pesanan ini.";
                if (AudioManager.I != null) AudioManager.I.Sfx("SFX/ui/error_buzz", 0.9f);
                return;
            }

            bool anyLicense = false;
            var names = new List<string>();
            foreach (var item in cart.Items)
            {
                if (director.State.Purchase(item))
                {
                    names.Add(item.name);
                    if (item.category == "license") anyLicense = true;
                }
            }

            cart.Clear();
            Refresh();

            if (AudioManager.I != null)
            {
                AudioManager.I.Sfx("SFX/cash_register/drawer_open", 0.7f);
                AudioManager.I.Sfx("SFX/cash_register/cha_ching", 0.8f);
            }

            if (anyLicense) statusText.text = "Lisensi aktif! Barang lain dikirim besok pagi.";
            else statusText.text = "Pesanan diterima. Kiriman tiba besok pagi.";
            if (director.Hud != null) director.Hud.Toast(anyLicense ? "Lisensi aktif — segera bisa servis PC." : "Pesanan dikirim besok pagi.");
        }
    }
}
