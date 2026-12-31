using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SkiSafe.Tests
{
    /// <summary>The drawn talking mouth: moves through several shapes while the voice plays, gone when it stops.</summary>
    public class InstructorMouthTests
    {
        GameObject spot;
        Instructor coach;

        [SetUp]
        public void SetUp()
        {
            QuickSpeech.Use();
            spot = new GameObject("Spot");
            coach = Instructor.Spawn(Resources.Load<GameObject>(KidModels.Coach), spot.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(coach.gameObject);
            Object.Destroy(spot);
            QuickSpeech.Reset();
        }

        [UnityTest]
        public IEnumerator Mouth_MovesOnlyWhileTheVoicePlays()
        {
            Assert.IsNotNull(coach.Mouth, "the instructor model has a talking mouth");
            yield return null;
            Assert.IsFalse(coach.Mouth.Moving, "still at rest");

            coach.SayText("Hello there, skiers!", "test");
            var seen = new HashSet<InstructorMouth.Shape>();
            float limit = GameClock.Time + 10f;
            while (coach.IsTalking && GameClock.Time < limit)
            {
                yield return null;
                if (coach.Mouth.Moving) seen.Add(coach.Mouth.Current);
            }
            yield return null;
            Assert.GreaterOrEqual(seen.Count, 2, "the mouth moves");   // the stand-in voice lasts 0.4 s
            Assert.IsFalse(coach.Mouth.Moving, "still again after the line");
        }

        /// <summary>With the real voice clip, the patch shows the shape the clip's track has at its play time.</summary>
        [UnityTest]
        public IEnumerator Mouth_FollowsTheClipsTrack()
        {
            QuickSpeech.Reset();
            string text = Loc.Get("gear.poles.why", Lang.En);
            var clip = VoiceClips.Find(text, Lang.En);
            Assert.IsNotNull(clip);
            var seen = new HashSet<InstructorMouth.Shape>();
            coach.SayText(text, "test");
            float end = Time.realtimeSinceStartup + clip.length + 3f;   // real sound plays in real time
            while (coach.IsTalking && seen.Count < 3 && Time.realtimeSinceStartup < end)
            {
                System.Threading.Thread.Sleep(12);   // the game clock runs flat out: without this the line is over after half a second of sound
                yield return null;
                if (coach.Mouth.Moving && Speech.Mouth.HasValue) seen.Add(coach.Mouth.Current);
            }
            if (seen.Count == 0 && AudioSettings.driverCapabilities == 0) Assert.Ignore("no audio device");
            Assert.GreaterOrEqual(seen.Count, 3, "follows the track");
        }

        /// <summary>The talking head bob eases into the idle sway: no jump when a line starts or ends.</summary>
        [UnityTest]
        public IEnumerator HeadBob_DoesNotSnap_WhenALineEnds()
        {
            yield return null;
            float last = coach.Nod, worst = 0f, still = 0f;
            coach.SayText("Hello there, skiers!", "test");
            float limit = GameClock.Time + 10f;
            while (still < 1f && GameClock.Time < limit)
            {
                yield return null;
                still = coach.IsTalking ? 0f : still + GameClock.DeltaTime;
                worst = Mathf.Max(worst, Mathf.Abs(coach.Nod - last) / Mathf.Max(GameClock.DeltaTime, 0.001f));
                last = coach.Nod;
            }
            Assert.Greater(still, 0.9f, "the line ended");
            Assert.Less(worst, 60f, "degrees per second");   // the bob itself peaks at 33, a snap is over 100
        }

        /// <summary>He breathes and shifts his weight on his own, and cheers for a right answer, then lets his hands down.</summary>
        [UnityTest]
        public IEnumerator Motion_IdlesAndCheersOnPraise()
        {
            yield return null;
            var hips = InstructorArmIK.FindDeep(coach.transform, "Bone.002");
            Vector3 lo = hips.position, hi = lo;
            for (float t = 0f; t < 6f; t += GameClock.DeltaTime) { yield return null; lo = Vector3.Min(lo, hips.position); hi = Vector3.Max(hi, hips.position); }
            Assert.Greater((hi - lo).magnitude, 0.02f, "weight shifts");
            coach.Say("falling.good.sit");
            bool cheered = false;
            for (float t = 0f; t < 15f && (coach.IsTalking || t < 3f); t += GameClock.DeltaTime) { yield return null; cheered |= coach.Gestures.Current == InstructorGestures.Kind.Cheer; }
            yield return null;
            Assert.IsTrue(cheered, "cheers on praise");
            Assert.AreEqual(InstructorGestures.Kind.None, coach.Gestures.Current, "hands down again");
        }

        [Test]
        public void LineKeys_GiveTheMood()
        {
            Assert.AreEqual(InstructorMotion.Mood.Yes, InstructorMotion.MoodOf("lift_on.good.sit.big"));
            Assert.AreEqual(InstructorMotion.Mood.Yes, InstructorMotion.MoodOf("falling.coach.finale"));
            Assert.AreEqual(InstructorMotion.Mood.No, InstructorMotion.MoodOf("falling.wrong.sit_back"));
            Assert.AreEqual(InstructorMotion.Mood.None, InstructorMotion.MoodOf("falling.step.sit.big"));
            Assert.AreEqual(InstructorMotion.Mood.None, InstructorMotion.MoodOf(null));
        }

        [Test]
        public void SheetOffsets_StayOnTheSheet()
        {
            Assert.AreEqual(new Vector4(1, 1, 0, 0), InstructorMouth.SheetOffset(InstructorMouth.Shape.Closed));
            Assert.AreEqual(new Vector4(1, 1, 0.75f, -0.5f), InstructorMouth.SheetOffset(InstructorMouth.Shape.Bite));
        }
    }
}
