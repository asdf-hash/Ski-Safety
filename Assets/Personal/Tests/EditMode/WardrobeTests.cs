using NUnit.Framework;

namespace SkiSafe.Tests
{
    public class WardrobeTests
    {
        static ProfileData Kid() => ProfileData.Create(new ProfileAvatar(AvatarAnimal.Fox, 0), AgeTier.Little, Lang.En);

        [Test]
        public void Colours_AreKept_AndCanBeUndone()
        {
            var p = Kid();
            Assert.AreEqual(KidColors.Original, KidColors.Index(p, KidColors.Jacket));
            KidColors.Set(p, KidColors.Jacket, 2);
            KidColors.Set(p, KidColors.Jacket, 4);
            Assert.AreEqual(4, KidColors.Index(p, KidColors.Jacket));
            Assert.AreEqual(1, p.outfit.Count);
            KidColors.Set(p, KidColors.Jacket, KidColors.Original);
            Assert.IsFalse(KidColors.TryGet(p, KidColors.Jacket, out _));
        }

        [Test]
        public void Skis_LockedDesign_NeedsThreeStars()
        {
            var p = Kid();
            var prize = new SkiDesign("prize", "falling");
            Assert.IsFalse(SkiDesigns.Select(p, prize));
            Stars.Award(null, p, "falling", 3);
            Assert.IsTrue(SkiDesigns.Select(p, prize));
            Assert.AreEqual(SkiDesigns.Classic, SkiDesigns.Selected(p).id);   // not on offer yet
        }

        [Test]
        public void EverySlot_HasAGearName()
        {
            foreach (var s in KidColors.Slots) Assert.IsTrue(Loc.Has(GearUpRules.NameKey(KidColors.ItemId(s))), s);
        }
    }
}
