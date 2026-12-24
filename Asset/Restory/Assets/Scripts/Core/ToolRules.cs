using System.Collections.Generic;

namespace Restory
{
    /// <summary>Tool selection rules and shop-to-inventory mapping.</summary>
    public static class ToolRules
    {
        public const string Hand = "hand";
        public const string Screwdriver = "screwdriver";
        public const string Electric = "electric";
        public const string Brush = "brush";
        public const string Duster = "duster";

        public const string ElectricInventory = "tool_electric_screwdriver";
        public const string DusterInventory = "tool_air_duster";

        public static bool CanSelect(string tool, GameState state)
        {
            switch (tool)
            {
                case Electric:
                    return state != null && state.OwnsTool(ElectricInventory);
                case Duster:
                    return state != null && state.OwnsTool(DusterInventory);
                default:
                    return !string.IsNullOrEmpty(tool);
            }
        }

        /// <summary>
        /// Equipment tray visibility: unowned upgrades are hidden, and an owned
        /// upgrade replaces its level-1 tool in the same slot.
        /// </summary>
        public static bool IsToolVisible(string tool, GameState state)
        {
            switch (tool)
            {
                case Electric:
                    return CanSelect(Electric, state);
                case Duster:
                    return CanSelect(Duster, state);
                case Screwdriver:
                    return state == null || !state.OwnsTool(ElectricInventory);
                case Brush:
                    return state == null || !state.OwnsTool(DusterInventory);
                default:
                    return !string.IsNullOrEmpty(tool);
            }
        }

        public static List<string> VisibleTools(GameState state)
        {
            var list = new List<string>();
            list.Add(Hand);
            list.Add(state != null && state.OwnsTool(ElectricInventory) ? Electric : Screwdriver);
            list.Add(state != null && state.OwnsTool(DusterInventory) ? Duster : Brush);
            return list;
        }

        public static string MissingMessage(string tool)
        {
            switch (tool)
            {
                case Electric:
                    return "Obeng listrik belum dibeli. Beli di komputer.";
                case Duster:
                    return "Air Duster belum dibeli. Beli di komputer.";
                default:
                    return "Alat belum dimiliki.";
            }
        }

        /// <summary>Maps a store item id to the inventory id delivered the next morning.</summary>
        public static string ShopItemToInventory(string itemId)
        {
            switch (itemId)
            {
                case "electric_screwdriver":
                    return ElectricInventory;
                case "air_duster":
                    return DusterInventory;
                default:
                    return itemId;
            }
        }
    }
}
