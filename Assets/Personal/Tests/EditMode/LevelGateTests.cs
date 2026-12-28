using NUnit.Framework;

namespace SkiSafe.Tests
{
    public class LevelGateTests
    {
        static ProfileData Kid() => ProfileData.Create(new ProfileAvatar(AvatarAnimal.Fox, 0), AgeTier.Little, Lang.En);

        [Test]
        public void NewPlayer_OnlyTheFirstLevelIsOpen()
        {
            var p = Kid();
            Assert.IsTrue(LessonCatalog.IsOpen(0, p));
            for (int i = 1; i < LessonCatalog.Spots.Length; i++) Assert.IsFalse(LessonCatalog.IsOpen(i, p), "spot " + i);
        }

        [Test]
        public void NoProfile_OnlyTheFirstLevelIsOpen()
        {
            Assert.IsTrue(LessonCatalog.IsOpen(0, null));
            Assert.IsFalse(LessonCatalog.IsOpen(1, null));
        }

        [Test]
        public void AnyStars_OpenTheNextLevelOnly()
        {
            var p = Kid();
            p.RecordStars(LessonCatalog.Spots[0].id, 1);
            Assert.IsTrue(LessonCatalog.IsOpen(1, p));
            Assert.IsFalse(LessonCatalog.IsOpen(2, p));
            p.RecordStars(LessonCatalog.Spots[1].id, 3);
            Assert.IsTrue(LessonCatalog.IsOpen(2, p));
        }

        [Test]
        public void GrownUpSkip_OpensTheNextLevel_WithoutStars()
        {
            var p = Kid();
            p.Unlock(LessonCatalog.SkippedKey(LessonCatalog.Spots[0].id));
            Assert.IsTrue(LessonCatalog.IsOpen(1, p));
            Assert.AreEqual(0, p.GetStars(LessonCatalog.Spots[0].id));
        }

        [Test]
        public void UnbuiltLevel_StaysClosed_EvenWhenTheOneBeforeIsDone()
        {
            var p = Kid();
            foreach (var s in LessonCatalog.Spots) p.RecordStars(s.id, 3);
            for (int i = 0; i < LessonCatalog.Spots.Length; i++)
                Assert.AreEqual(LessonCatalog.Spots[i].Playable, LessonCatalog.IsOpen(i, p), "spot " + i);
        }

        [Test]
        public void UnbuiltLevelInBetween_IsPassedOver()
        {
            var spots = new[]
            {
                new LessonCatalog.Spot("a", "A"),
                new LessonCatalog.Spot("not_built", null),
                new LessonCatalog.Spot("b", "B"),
            };
            var p = Kid();
            Assert.IsFalse(LessonCatalog.IsOpen(spots, 2, p), "a is not done yet");
            p.RecordStars("a", 1);
            Assert.IsFalse(LessonCatalog.IsOpen(spots, 1, p), "not built");
            Assert.IsTrue(LessonCatalog.IsOpen(spots, 2, p));
            Assert.AreEqual("B", LessonCatalog.NextScene(spots, "a"));
            Assert.IsNull(LessonCatalog.NextScene(spots, "b"));
        }

        [Test]
        public void ResetProgress_LocksAgain()
        {
            var p = Kid();
            p.RecordStars(LessonCatalog.Spots[0].id, 2);
            p.Unlock(LessonCatalog.SkippedKey(LessonCatalog.Spots[1].id));
            p.ResetProgress();
            Assert.IsFalse(LessonCatalog.IsOpen(1, p));
            Assert.IsFalse(LessonCatalog.IsOpen(2, p));
        }
    }
}
