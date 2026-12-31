using UnityEngine;

namespace SkiSafe
{
    /// <summary>
    /// Arm gestures for the instructor, driven through <see cref="InstructorArmIK"/> (hand target + elbow hint per
    /// frame, in the character's own frame so they follow its turn and scale):
    /// <see cref="Wave"/> (right hand up, waving), <see cref="ReachOut"/> (both hands forward at chest height, e.g.
    /// "give me your poles"), <see cref="Cheer"/> (hands up, pumping), and talking hands on their own while he speaks
    /// with nothing else to do. Pointing (<see cref="Instructor.Cue"/>) takes its arm back from a gesture.
    /// </summary>
    [DefaultExecutionOrder(ExecOrder.Gestures)]
    public class InstructorGestures : MonoBehaviour
    {
        const string Area = "instructor.gesture";

        public enum Kind { None, Wave, ReachOut, Talk, Cheer }

        /// <summary>Arm pumps and knee bounces of a cheer (rad/s).</summary>
        public const float CheerBeat = 11f;
        const float CheerSeconds = 1.5f;

        InstructorArmIK arms;
        Instructor coach;
        Kind kind;
        float until;
        float started;

        public Kind Current => kind;

        public static InstructorGestures Attach(GameObject go, InstructorArmIK arms)
        {
            if (arms == null) return null;
            var g = go.GetComponent<InstructorGestures>() ?? go.AddComponent<InstructorGestures>();
            g.arms = arms;
            g.coach = go.GetComponent<Instructor>();
            return g;
        }

        /// <summary>Wave hello with the right hand for a few seconds (unscaled time).</summary>
        public void Wave(float seconds = 2.4f) => Begin(Kind.Wave, seconds);

        /// <summary>Hands up for a right answer. Skipped while his arms are busy (seated on the lift, pointing, reaching out, waving).</summary>
        public void Cheer()
        {
            if (!HandsFree || (kind != Kind.None && kind != Kind.Talk)) return;
            Begin(Kind.Cheer, CheerSeconds);
        }

        /// <summary>Standing still, and not pointing at anything.</summary>
        bool HandsFree => InstructorMotion.Enabled && coach != null && coach.CueTarget == null && !(coach.Motion != null && coach.Motion.Gliding) &&
                          coach.Posture != null && !coach.Posture.IsSeated && coach.Posture.SeatedBlend <= 0f;

        /// <summary>Hold both hands out in front (on = true) until called again with false.</summary>
        public void ReachOut(bool on)
        {
            if (on) Begin(Kind.ReachOut, float.PositiveInfinity);
            else if (kind == Kind.ReachOut) Stop();
        }

        public void Stop()
        {
            if (kind == Kind.None) return;
            Log.State(Area, kind.ToString(), "None");
            kind = Kind.None;
            arms.Relax(true);
            arms.Relax(false);
        }

        void Begin(Kind k, float seconds)
        {
            if (arms == null) return;
            if (kind != k) Log.State(Area, kind.ToString(), k.ToString());
            if (kind != Kind.None && kind != k) { arms.Relax(true); arms.Relax(false); }
            kind = k;
            started = GameClock.Time;
            until = GameClock.Time + seconds;
            DebugInfo.Set(Area, k.ToString());
        }

        void Update()
        {
            if (arms == null) return;
            // hands that talk along, only when nobody else wants them
            if (kind == Kind.None && HandsFree && coach.IsTalking) Begin(Kind.Talk, float.PositiveInfinity);
            else if (kind == Kind.Talk && !(HandsFree && coach.IsTalking)) Stop();
            else if (kind == Kind.Cheer && !HandsFree) Stop();
            if (kind == Kind.None) return;
            float t = GameClock.Time;
            if (t > until) { Stop(); DebugInfo.Set(Area, "None"); return; }

            Vector3 fwd = transform.forward; fwd.y = 0; fwd.Normalize();
            Vector3 up = Vector3.up;
            switch (kind)
            {
                case Kind.Wave:
                {
                    const bool rightArm = true;
                    Vector3 sh = arms.Shoulder(rightArm);
                    float L = arms.ArmLength(rightArm);
                    Vector3 o = arms.Outward(rightArm);
                    float ramp = Mathf.Clamp01((t - started) / 0.35f);
                    // the model has a big head and short arms: hand well out to the side, about ear height,
                    // swaying side to side; elbow out and below the shoulder
                    // swaying side to side; elbow out, below and a little behind the shoulder (well off the
                    // shoulder→hand line, so the elbow can't flip). Fingers up and tilting with the sway, the side
                    // of the hand that faced forward at rest still faces forward (toward the kid), not backwards.
                    float sway = Mathf.Sin((t - started) * 7f) * ramp;
                    // hand a little forward with the elbow under it (not behind): hand beside the ear with the elbow
                    // behind needed 105° of outward upper-arm roll (joint probe limit 100°)
                    Vector3 hand = sh + o * ((0.66f + 0.09f * sway) * L) + up * (0.46f * L) + fwd * (0.36f * L);
                    Vector3 elbow = sh + o * (0.6f * L) - up * (0.6f * L) - fwd * (0.2f * L);
                    Vector3 along = (up + o * (0.35f * sway)).normalized;
                    arms.Drive(rightArm, hand, elbow, along, fwd);
                    break;
                }
                case Kind.Talk:
                {
                    // right hand, rest, both hands, left hand, rest: a new one every other second
                    float s = t - started;
                    int step = (int)(s / 1.9f) % 5;   // short lines get the right hand only
                    foreach (bool rightArm in new[] { true, false })
                    {
                        bool up1 = step == 2 || step == (rightArm ? 0 : 3);
                        if (!up1 || (!rightArm && coach.leftHandBusy)) { arms.Relax(rightArm); continue; }
                        Vector3 sh = arms.Shoulder(rightArm);
                        float L = arms.ArmLength(rightArm);
                        Vector3 o = arms.Outward(rightArm);
                        float beat = Mathf.Sin(s * 5.2f + (rightArm ? 0f : 0.6f));
                        // open hand in front of the ribs, elbow low at the side, beating with the words
                        Vector3 hand = sh + fwd * (0.6f * L) + o * ((0.44f + 0.05f * beat) * L) - up * ((0.5f - 0.08f * beat) * L);
                        Vector3 elbow = sh - up * (0.7f * L) + o * (0.7f * L) + fwd * (0.05f * L);
                        arms.Drive(rightArm, hand, elbow, (fwd + o * 0.5f + up * (0.1f + 0.15f * beat)).normalized, up);
                    }
                    break;
                }
                case Kind.Cheer:
                {
                    foreach (bool rightArm in new[] { true, false })
                    {
                        if (!rightArm && coach.leftHandBusy) { arms.Relax(false); continue; }
                        Vector3 sh = arms.Shoulder(rightArm);
                        float L = arms.ArmLength(rightArm);
                        Vector3 o = arms.Outward(rightArm);
                        float pump = -Mathf.Cos((t - started) * CheerBeat) * Mathf.Clamp01((t - started) / 0.3f);
                        Vector3 hand = sh + o * (0.5f * L) + up * ((0.56f + 0.09f * pump) * L) + fwd * (0.42f * L);
                        Vector3 elbow = sh + o * (0.45f * L) - up * (0.6f * L) - fwd * (0.2f * L);
                        arms.Drive(rightArm, hand, elbow, (up + o * 0.2f).normalized, fwd);
                    }
                    break;
                }
                case Kind.ReachOut:
                {
                    foreach (bool rightArm in new[] { true, false })
                    {
                        Vector3 sh = arms.Shoulder(rightArm);
                        float L = arms.ArmLength(rightArm);
                        Vector3 o = arms.Outward(rightArm);
                        Vector3 hand = sh + fwd * (0.78f * L) - up * (0.3f * L) + o * (0.06f * L);
                        Vector3 elbow = sh + fwd * (0.2f * L) - up * (0.75f * L) + o * (0.35f * L);
                        // fingers forward; the side that faced forward at rest turns up (the natural roll of
                        // lifting a hanging arm forward)
                        arms.Drive(rightArm, hand, elbow, fwd, up);
                    }
                    break;
                }
            }
        }
    }
}
