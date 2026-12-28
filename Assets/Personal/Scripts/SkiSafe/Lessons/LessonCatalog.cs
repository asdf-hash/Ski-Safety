namespace SkiSafe
{
    /// <summary>
    /// The lesson spots on the map hub, in final game order. Only lessons with a scene are playable, and each one opens
    /// only once the lesson before it is complete (has stars, as every finished run earns at least one, or was skipped by
    /// a grown-up in settings). Lessons not built yet are passed over, so they never lock the ones after them.
    /// </summary>
    public static class LessonCatalog
    {
        public struct Spot
        {
            public string id;
            /// <summary>Scene to load, or null while the lesson is not built yet.</summary>
            public string scene;
            public string NameKey => "lesson." + id + ".name";
            public bool Playable => !string.IsNullOrEmpty(scene);
            public Spot(string id, string scene) { this.id = id; this.scene = scene; }
        }

        public static readonly Spot[] Spots =
        {
            new Spot(GearUpRules.Lesson, SceneFlow.GearUp),
            new Spot(FallRules.Lesson, SceneFlow.Falling),
            new Spot(LiftRules.Lesson, SceneFlow.Lift),
            new Spot(LiftOffRules.Lesson, SceneFlow.LiftOff),
            new Spot("slope", null),
            new Spot("help", null),
        };

        /// <summary>Spot i can be played: it has a scene and it is the first, or the built spot before it is complete.</summary>
        public static bool IsOpen(int i, ProfileData profile) => IsOpen(Spots, i, profile);

        public static bool IsOpen(Spot[] spots, int i, ProfileData profile)
        {
            if (i < 0 || i >= spots.Length || !spots[i].Playable) return false;
            int before = i - 1;
            while (before >= 0 && !spots[before].Playable) before--;
            return before < 0 || IsComplete(spots[before], profile);
        }

        /// <summary>Scene of the next built lesson after <paramref name="lesson"/>, or null (none after it).</summary>
        public static string NextScene(string lesson) => NextScene(Spots, lesson);

        public static string NextScene(Spot[] spots, string lesson)
        {
            int i = System.Array.FindIndex(spots, s => s.id == lesson);
            if (i < 0) return null;
            for (i++; i < spots.Length; i++)
                if (spots[i].Playable) return spots[i].scene;
            return null;
        }

        /// <summary>Unlock entry a grown-up's "skip this level" leaves (opens the next level, gives no stars).</summary>
        public static string SkippedKey(string lesson) => "skipped." + lesson;

        /// <summary>Spot i has been finished at least once, or a grown-up skipped it.</summary>
        public static bool IsComplete(int i, ProfileData profile) =>
            i >= 0 && i < Spots.Length && IsComplete(Spots[i], profile);

        static bool IsComplete(Spot spot, ProfileData profile) =>
            profile != null && (profile.GetStars(spot.id) > 0 || profile.IsUnlocked(SkippedKey(spot.id)));
    }
}
