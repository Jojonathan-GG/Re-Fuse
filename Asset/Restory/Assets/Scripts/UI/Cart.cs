using System.Collections.Generic;

namespace Restory
{
    public class Cart
    {
        public readonly List<ShopItem> Items = new List<ShopItem>();

        public int Count { get { return Items.Count; } }

        public int Total()
        {
            int t = 0;
            for (int i = 0; i < Items.Count; i++) t += Items[i].price;
            return t;
        }

        public bool Add(ShopItem item)
        {
            if (item == null || item.locked) return false;
            if (Items.Contains(item)) return false;
            Items.Add(item);
            return true;
        }

        public void Clear()
        {
            Items.Clear();
        }
    }
}
