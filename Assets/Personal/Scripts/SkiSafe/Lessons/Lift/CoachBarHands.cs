using UnityEngine;

namespace SkiSafe
{
    /// <summary>
    /// The instructor's hands on the safety bar while he rides (both lift lessons): one each side of his jacket, over
    /// the crossbar, following it as it swings. Left resting on his lap, the closing bar went through his forearms.
    /// A hand that is pointing or waving is left alone.
    /// </summary>
    public static class CoachBarHands
    {
        /// <summary>His hands' distance from the middle (character space): the inner one as wide as the jacket, the outer one straight ahead of the shoulder, its elbow tucked in, because the bar's side arm passes right beside him.</summary>
        const float Wide = 0.25f, WideWait = 0.3f, WideOuter = 0.15f;
        /// <summary>Wrist above and behind the crossbar (chair metres), so the mitt lies over it.</summary>
        const float Up = 0.13f, UpOuter = 0.18f, Back = 0.06f;
        /// <summary>How far down the bar is when his hands meet it: in front of his chest (above that he waits for it with raised hands).</summary>
        const float GrabDown = 0.6f;

        const float LeanBack = 22f;
        /// <summary>Degrees he leans toward the kid, away from the bar's side arm: while it swings past his outer shoulder / with the bar closed.</summary>
        const float LeanAside = 10f, LeanRest = 9f;

        /// <summary>How quickly the hands follow while the bar swings (1/s). The easing trails a moving goal by 2 / this, so on an opening bar, which comes up under them, they aim where it will be by then; on a closing one trailing it keeps them above it.</summary>
        const float SwingFollow = 26f;
        static float lastDown, speed, aside, asideSpeed;

        /// <summary>Every frame while riding: holds on (<paramref name="hold"/>) or lets go. <paramref name="seatX"/> = his seat, chair space.</summary>
        public static void Tick(Instructor coach, Transform bar, float seatX, bool hold)
        {
            if (coach == null || coach.Arms == null || bar == null) return;
            var arms = coach.Arms;
            float down = Down(bar);
            float dt = GameClock.DeltaTime, moved = down - lastDown;
            // he leans back and aside while the crossbar passes his face and chest: already before it comes down
            // (hold), and until it is nearly closed
            bool sits = coach.Posture != null && coach.Posture.IsSeated;
            float want = sits && (hold || down > 0.02f) ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 0.7f, down)) * (hold ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.25f, down))) : 0f;
            aside = sits && dt > 0f ? Mathf.SmoothDamp(aside, want, ref asideSpeed, 0.1f, Mathf.Infinity, dt) : sits ? aside : asideSpeed = 0f;
            if (coach.Posture != null)
            {
                coach.Posture.Straighten = LeanBack * aside;
                coach.Posture.Lean = sits ? -Mathf.Sign(seatX) * Mathf.Max(LeanAside * aside, LeanRest * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.4f, down))) : 0f;
            }
            lastDown = down;
            speed = dt > 0f && Mathf.Abs(moved) < 0.15f ? moved / dt : 0f;   // a bigger step = another bar or a reset
            bool gesture = coach.Gestures != null && coach.Gestures.Current != InstructorGestures.Kind.None;
            if (gesture) return;
            // keep up with the bar while it swings (the usual easing trails it by a hand's width)
            arms.FollowSpeed = hold && down > 0.02f && down < 0.98f ? SwingFollow : 9f;
            float at = Mathf.Clamp01(down + Mathf.Min(0f, speed) * 4f / arms.FollowSpeed);
            bool on = hold && coach.Posture != null && coach.Posture.IsSeated;
            var body = coach.transform;
            float over = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 0.97f, at));   // the bar passes in front of his raised hands first; then they come down over it
            Vector3 end = Vector3.Lerp(LiftChairGeo.BarEnd(LiftChairGeo.BarAngle(GrabDown)), LiftChairGeo.BarEnd(LiftChairGeo.BarAngle(Mathf.Max(at, GrabDown))), over);
            Vector3 crossbar = bar.parent.TransformPoint(new Vector3(seatX, end.y, end.z));
            for (int i = 0; i < 2; i++)
            {
                bool right = i == 0;
                if (!on) { arms.Relax(right); continue; }
                if (arms.Pointing(right)) continue;
                float side = right ? 1f : -1f, L = arms.ArmLength(right);
                bool outer = side * seatX > 0f;
                Vector3 hand = crossbar + body.right * (side * (outer ? WideOuter : Mathf.Lerp(WideWait, Wide, over)) * body.lossyScale.y) + body.up * ((outer ? UpOuter : Up) * over) - body.forward * Mathf.Lerp(0.26f, Back, over);
                hand -= body.up * Mathf.Max(0f, Vector3.Dot(hand - arms.Shoulder(right), body.up) + 0.03f);   // never above the shoulders
                Vector3 elbow = arms.Shoulder(right) + body.right * (side * (outer ? 0.3f : 0.7f) * L) - body.up * ((outer ? 0.6f : 0.4f) * L) - body.forward * ((outer ? -0.1f : 0f) * L);
                arms.Drive(right, hand, elbow, Vector3.Slerp(body.up, (body.forward - body.up * 0.35f).normalized, over), Vector3.Slerp(-body.forward, body.up, over));
            }
        }

        /// <summary>How far down a bar is now (0 up, 1 closed).</summary>
        public static float Down(Transform bar) =>
            bar == null ? 0f : Mathf.InverseLerp(LiftChairGeo.BarUpDeg, LiftChairGeo.BarDownDeg, Mathf.DeltaAngle(0f, bar.localEulerAngles.x));
    }
}
