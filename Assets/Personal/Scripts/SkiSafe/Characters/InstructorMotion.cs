using UnityEngine;

namespace SkiSafe
{
    /// <summary>
    /// The instructor's body language, on top of posing, pointing and looking: breathing, weight shifts from ski to ski, glances
    /// around while idle, lively nods while talking, a cheer on praise, a gentle head shake after a wrong answer, and bent knees
    /// while he glides. Only writes small offsets (<see cref="InstructorPosture.Offset"/>, <see cref="HeadPitch"/>...), all of
    /// them eased, so it can never fight the lessons for his arms or root.
    /// </summary>
    [DefaultExecutionOrder(ExecOrder.Gestures)]
    public class InstructorMotion : MonoBehaviour
    {
        public enum Mood { None, Yes, No }

        /// <summary>Off = he stands still (tests, comparisons).</summary>
        public static bool Enabled = true;

        /// <summary>Extra head turn, degrees about the character's right / up / forward.</summary>
        public float HeadPitch { get; private set; }
        public float HeadYaw { get; private set; }
        public float HeadRoll { get; private set; }
        public Mood Current { get; private set; }

        /// <summary>He is skiing along: hands stay down, a good example.</summary>
        public bool Gliding => glide > 0.15f;

        const float YesSeconds = 1.1f, NoSeconds = 1.3f;

        Instructor coach;
        KidLife life;
        readonly System.Random rng = new System.Random(7);
        float clock, moodAt, lively;
        float shift, shiftVel, shiftTo, nextShift;
        float glance, glanceVel, glanceTo, glanceUntil, nextGlance = 3f;
        float glide, glideVel, cheer, cheerVel;
        Vector3 lastPos;
        bool haveLast;

        public static InstructorMotion Attach(Instructor coach)
        {
            var m = coach.gameObject.AddComponent<InstructorMotion>();
            m.coach = coach;
            m.life = coach.GetComponent<KidLife>();
            coach.LineStarted += m.OnLine;
            return m;
        }

        void OnDestroy() { if (coach != null) coach.LineStarted -= OnLine; }

        /// <summary>What a line's key says about its mood.</summary>
        public static Mood MoodOf(string key)
        {
            if (string.IsNullOrEmpty(key)) return Mood.None;
            if (key.Contains(".good.") || key.Contains(".finale")) return Mood.Yes;
            return key.Contains(".wrong.") ? Mood.No : Mood.None;
        }

        void OnLine(string key)
        {
            Current = Enabled ? MoodOf(key) : Mood.None;
            moodAt = clock;
            if (Current == Mood.None) return;
            if (Current == Mood.Yes)
            {
                if (life != null) life.Express(KidLife.Face.Happy, 2f);
                if (coach.Gestures != null) coach.Gestures.Cheer();
            }
        }

        float Range(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        void Update()
        {
            float dt = GameClock.DeltaTime;
            var posture = coach.Posture;
            if (dt <= 0f || posture == null) return;
            if (!Enabled) { posture.Offset = default; HeadPitch = HeadYaw = HeadRoll = 0f; return; }
            clock += dt;
            float standing = 1f - posture.SeatedBlend;
            lively = Mathf.MoveTowards(lively, coach.IsTalking ? 1f : 0f, dt / 0.6f);
            float talk = Mathf.SmoothStep(0f, 1f, lively);

            // weight from one ski to the other every few seconds
            if (clock >= nextShift)
            {
                shiftTo = shiftTo > 0f ? -Range(0.4f, 1f) : Range(0.4f, 1f);
                nextShift = clock + (coach.IsTalking ? Range(1.8f, 3.2f) : Range(3f, 5.5f));
            }
            shift = Mathf.SmoothDamp(shift, shiftTo, ref shiftVel, 0.55f, Mathf.Infinity, dt);

            // skiing along: knees bent, leaning into it (a jump of the root is a placement, not speed)
            Vector3 p = transform.position;
            float speed = haveLast && standing > 0.99f ? (p - lastPos).magnitude / dt : 0f;
            lastPos = p; haveLast = true;
            glide = Mathf.SmoothDamp(glide, speed > 15f ? 0f : Mathf.InverseLerp(0.4f, 1.6f, speed), ref glideVel, 0.3f, Mathf.Infinity, dt);

            bool cheering = coach.Gestures != null && coach.Gestures.Current == InstructorGestures.Kind.Cheer;
            cheer = Mathf.SmoothDamp(cheer, cheering ? 1f : 0f, ref cheerVel, 0.12f, Mathf.Infinity, dt);

            float breath = Mathf.Sin(clock * (2f * Mathf.PI / 3.6f));
            float bounce = 0.5f - 0.5f * Mathf.Cos(clock * InstructorGestures.CheerBeat);
            float calm = standing * (1f - 0.8f * glide);
            posture.Offset = new InstructorPosture.BodyOffset
            {
                side = 0.06f * shift * calm,
                // hips back over the heels and the chest a little forward, or he slouches with his belly out
                back = standing * (0.035f + 0.03f * glide),
                // the knees give a little on every shift (straight legs cannot reach sideways) and bounce in a cheer
                up = standing * (-0.012f - 0.018f * Mathf.Abs(shift) - 0.045f * glide - 0.035f * cheer * bounce),
                pitch = standing * 5f + 0.9f * breath + standing * 6f * glide + talk * 1.4f * Mathf.Sin(clock * 1.9f) - 3f * cheer * standing,
                // weight on one leg: that hip goes up, the shoulders tilt the other way
                hipRoll = calm * 6f * shift,
                roll = calm * -8f * shift,
                yaw = calm * (2.5f * shift + talk * 3f * Mathf.Sin(clock * 1.3f)),
            };

            // looks around now and then when nothing is going on
            bool free = !coach.IsTalking && coach.CueTarget == null && coach.LookTarget == null;
            if (free && clock >= nextGlance)
            {
                glanceTo = (rng.Next(2) == 0 ? -1f : 1f) * Range(10f, 20f);
                glanceUntil = clock + Range(1f, 1.8f);
                nextGlance = glanceUntil + Range(3.5f, 6f);
            }
            if (!free || clock >= glanceUntil) glanceTo = 0f;
            glance = Mathf.SmoothDamp(glance, glanceTo, ref glanceVel, 0.22f, Mathf.Infinity, dt);

            float nod = 0f, shake = 0f, at = clock - moodAt;
            if (Current == Mood.Yes) { if (at < YesSeconds) nod = 8f * Envelope(at / YesSeconds) * Mathf.Sin(at * 2f * Mathf.PI * 2f / YesSeconds); else Current = Mood.None; }
            else if (Current == Mood.No) { if (at < NoSeconds) shake = 9f * Envelope(at / NoSeconds) * Mathf.Sin(at * 2f * Mathf.PI * 2f / NoSeconds); else Current = Mood.None; }
            HeadPitch = nod - standing * 4f - 0.6f * breath - 4f * glide;            // the eyes stay up while the chest moves
            HeadYaw = glance + shake + talk * 2.5f * Mathf.Sin(clock * 1.1f + 0.7f);
            HeadRoll = 2.5f * shift * calm + talk * 3f * Mathf.Sin(clock * 1.7f);
        }

        static float Envelope(float t) => Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
    }
}
