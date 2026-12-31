using UnityEngine;

namespace SkiSafe
{
    /// <summary>
    /// The colours a kid picked for their gear, stored in <see cref="ProfileData.outfit"/>. A slot with no choice keeps
    /// the model's own colour. Palette indices are saved: add colours at the end, never reorder.
    /// </summary>
    public static class KidColors
    {
        public const string Jacket = "jacket", Pants = "pants", Boots = "boots", Gloves = "gloves",
                            Helmet = "helmet", Goggles = "goggles", Skis = "skis";

        /// <summary>Menu order (head to toe).</summary>
        public static readonly string[] Slots = { Helmet, Goggles, Jacket, Gloves, Pants, Boots, Skis };

        public const int Original = -1;

        static readonly string[] Hex =
        {
            "#E63946", "#F07A2A", "#FFD23F", "#3FB950", "#1FB5AD", "#38B6FF",
            "#2F5FD0", "#8E5AD8", "#F2619C", "#F4F1EA", "#3A404C",
        };

        public static int Count => Hex.Length;

        public static Color Get(int index)
        {
            ColorUtility.TryParseHtmlString(Hex[Mathf.Clamp(index, 0, Hex.Length - 1)], out var c);
            return c;
        }

        /// <summary>The CSV id of the thing in a slot (gear.&lt;id&gt;.name).</summary>
        public static string ItemId(string slot) =>
            slot == Pants ? "snow_pants" : slot == Boots ? "ski_boots" : slot == Gloves ? "ski_gloves" : slot;

        /// <summary>The slot a Gear Up item is worn in, null when it has none.</summary>
        public static string SlotOfItem(string itemId)
        {
            foreach (var s in Slots) if (ItemId(s) == itemId) return s;
            return null;
        }

        static OutfitPiece Piece(ProfileData p, string slot)
        {
            if (p != null) foreach (var o in p.outfit) if (o.slot == slot) return o;
            return null;
        }

        public static int Index(ProfileData p, string slot)
        {
            var o = Piece(p, slot);
            return o != null && o.color >= 0 && o.color < Hex.Length ? o.color : Original;
        }

        public static bool TryGet(ProfileData p, string slot, out Color c)
        {
            int i = Index(p, slot);
            c = i == Original ? Color.white : Get(i);
            return i != Original;
        }

        public static void Set(ProfileData p, string slot, int index) => Ensure(p, slot).color = index;

        internal static OutfitPiece Ensure(ProfileData p, string slot)
        {
            var o = Piece(p, slot);
            if (o == null) p.outfit.Add(o = new OutfitPiece { slot = slot, color = Original });
            return o;
        }

        internal static string Item(ProfileData p, string slot) => Piece(p, slot)?.item;
    }
}
