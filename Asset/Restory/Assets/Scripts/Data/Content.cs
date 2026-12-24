using System.Collections.Generic;

namespace Restory
{
    public class ShopItem
    {
        public string id;
        public string name;
        public string desc;
        public string category;   // license | part | tool | marketplace
        public string licenseId;
        public int price;
        public bool locked;
        public string lockNote = "Segera hadir";
    }

    public class DialogueLine
    {
        public string text;
        public int expression;

        public DialogueLine(string text, int expression)
        {
            this.text = text;
            this.expression = expression;
        }
    }

    public class CustomerDef
    {
        public string id;
        public string name;
        public string greeting;
        public DialogueLine[] lines;
        public string device;
        public string fault;
        public int reward;
        public int tip;
    }

    public static class Content
    {
        public const int HintCost = 20000;

        public static readonly List<ShopItem> ShopItems = new List<ShopItem>
        {
            new ShopItem { id = "license_pc", name = "Lisensi Servis PC", desc = "Buka pekerjaan PC dan penjualan suku cadang PC.", category = "license", licenseId = "pc", price = 450000 },
            new ShopItem { id = "license_flip", name = "Lisensi Flip Phone", desc = "Modul baru untuk servis ponsel lipat.", category = "license", licenseId = "flip", price = 999000, locked = true, lockNote = "Segera hadir" },
            new ShopItem { id = "battery", name = "Baterai Laptop", desc = "Baterai cadangan universal 6-cell.", category = "part", price = 90000 },
            new ShopItem { id = "ram", name = "RAM 512 MB", desc = "Modul memori SO-DIMM bekas teruji.", category = "part", price = 120000 },
            new ShopItem { id = "paste", name = "Pasta Termal", desc = "Pasta pendingin untuk pekerjaan PC.", category = "part", price = 35000 },
            new ShopItem { id = "duster_refill", name = "Isi Ulang Air Duster", desc = "Mengisi penuh tabung air duster.", category = "part", price = 25000 },
            new ShopItem { id = "air_duster", name = "Air Duster", desc = "Semprotan angin pembersih debu. Upgrade dari sikat.", category = "tool", price = 200000 },
            new ShopItem { id = "electric_screwdriver", name = "Obeng Listrik", desc = "Memutar baut jauh lebih cepat.", category = "tool", price = 250000 },
            new ShopItem { id = "laptop_broken", name = "Laptop Rusak", desc = "Unit bekas untuk dipugar dan dijual.", category = "marketplace", price = 150000, locked = true, lockNote = "Segera hadir" },
            new ShopItem { id = "pc_broken", name = "PC Rusak", desc = "Tower bekas untuk dipugar dan dijual.", category = "marketplace", price = 200000, locked = true, lockNote = "Segera hadir" }
        };

        public static ShopItem FindItem(string id)
        {
            for (int i = 0; i < ShopItems.Count; i++)
                if (ShopItems[i].id == id) return ShopItems[i];
            return null;
        }

        public static RepairJob LauraJob()
        {
            return new RepairJob { device = "laptop", fault = "battery_dead", customerId = "laura", reward = 350000, tip = 50000 };
        }

        public static RepairJob PakWiraJob()
        {
            return new RepairJob { device = "pc", fault = "dust_clog", customerId = "pakwira", reward = 600000, tip = 80000 };
        }

        public static readonly CustomerDef Laura = new CustomerDef
        {
            id = "laura",
            name = "Laura",
            greeting = "Permisi! Apakah toko masih buka?",
            device = "laptop",
            fault = "battery_dead",
            reward = 350000,
            tip = 50000,
            lines = new[]
            {
                new DialogueLine("Permisi! Apakah toko masih buka?", 1),
                new DialogueLine("Laptopku tiba-tiba mati total sejak semalam. Padahal besok aku harus mengumpulkan tugas.", 2),
                new DialogueLine("Sudah kucoba cas, tapi tetap tidak mau menyala. Mungkin baterainya sudah habis usia?", 6),
                new DialogueLine("Aku dengar Pak Wira sering servis di sini. Bisa tolong dilihat dulu?", 3),
                new DialogueLine("Kalau bisa diperbaiki hari ini, aku sangat berterima kasih. Aku tunggu ya.", 1)
            }
        };

        public static readonly CustomerDef PakWira = new CustomerDef
        {
            id = "pakwira",
            name = "Pak Wira",
            greeting = "Selamat pagi, Mas. Saya dengar toko ini buka lagi.",
            device = "pc",
            fault = "dust_clog",
            reward = 600000,
            tip = 80000,
            lines = new[]
            {
                new DialogueLine("Selamat pagi, Mas. Saya dengar toko ini buka lagi.", 7),
                new DialogueLine("PC di warung saya sering mati sendiri. Kipasnya berisik sekali, seperti ada yang menyumbat.", 2),
                new DialogueLine("Saya butuh PC itu untuk mencatat pesanan. Kalau bisa hari ini, saya bayar lebih.", 6),
                new DialogueLine("Tolong dibersihkan dan diperiksa. Saya percayakan pada Mas.", 1)
            }
        };

        public static readonly string[] RandomNames = { "Bu Sari", "Mas Dedi", "Kak Nia", "Pak Wayan", "Bu Ayu", "Mas Rio", "Kak Sinta", "Pak Gede" };

        public static readonly string[] RandomRequests =
        {
            "Laptop saya mati saat dipakai. Kira-kira bisa diperiksa?",
            "Komputer di rumah berdebu sekali dan kipasnya berisik.",
            "Baterai laptop saya cepat habis, mungkin sudah waktunya ganti.",
            "Tolong cek PC saya, kadang menyala kadang tidak.",
            "Laptop ini warisan kakak saya, ingin dirawat lagi.",
            "Ada yang aneh dengan mesin ini, tolong dilihat sebentar."
        };
    }
}
