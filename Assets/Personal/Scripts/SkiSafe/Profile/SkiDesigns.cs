namespace SkiSafe
{
    /// <summary>One pair of skis a kid can own. <see cref="lesson"/> = the lesson whose 3 stars unlock it (null = free).</summary>
    public class SkiDesign
    {
        public readonly string id, lesson;
        public SkiDesign(string id, string lesson = null) { this.id = id; this.lesson = lesson; }
    }

    /// <summary>
    /// The skis on offer. Only the plain pair exists so far. A later module adds the custom ones: list them in
    /// <see cref="All"/> with the lesson that unlocks each, paint them in <c>KidDress</c>, and give the menu their
    /// pictures (it shows a design row once there is more than one). Unlocking already works: <see cref="Stars"/>
    /// records <see cref="StarRules.UnlockFor"/> at 3 stars.
    /// </summary>
    public static class SkiDesigns
    {
        public const string Classic = "classic";

        public static readonly SkiDesign[] All = { new SkiDesign(Classic) };

        public static bool IsUnlocked(ProfileData p, SkiDesign d) =>
            d.lesson == null || (p != null && p.IsUnlocked(StarRules.UnlockFor(d.lesson)));

        /// <summary>The pair the kid rides: their pick while it is still unlocked, else the plain one.</summary>
        public static SkiDesign Selected(ProfileData p)
        {
            string id = KidColors.Item(p, KidColors.Skis);
            foreach (var d in All) if (d.id == id && IsUnlocked(p, d)) return d;
            return All[0];
        }

        public static bool Select(ProfileData p, SkiDesign d)
        {
            if (p == null || !IsUnlocked(p, d)) return false;
            KidColors.Ensure(p, KidColors.Skis).item = d.id;
            return true;
        }
    }
}
