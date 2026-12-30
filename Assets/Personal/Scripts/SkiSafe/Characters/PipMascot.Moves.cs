using System.Collections;
using UnityEngine;

namespace SkiSafe
{
    /// <summary>
    /// Pip's moves: each frame sets the Reaction Pivot (hop, spin, squash, sway) and a <see cref="PipPose"/>.
    /// Pose numbers are degrees from the relaxed stance. Flipper + forearm stay under about 105 together (the model's big
    /// head overhangs the shoulders; higher goes through the cheeks), and hanging flippers at or above 0 (lower pinches
    /// the belly). Squash stays within a few percent and is always eased: he is a solid little penguin, not a jelly
    /// (user: "he kinda gets squished and looks weird"). PipRig smooths the joints between moves.
    /// </summary>
    public partial class PipMascot
    {
        static float Ease(float k) => k * k * (3 - 2 * k);
        static float Hop(float k) => 4f * k * (1 - k);                       // 0 → 1 → 0 parabola over one hop
        /// <summary>Squash on landing / take-off, stretch in the air (volume kept).</summary>
        /// <summary>1 at the ground, 0 from <paramref name="width"/> of the hop on: eased landing / take-off weight.</summary>
        static float Ground(float hop, float width = 0.35f) => 1f - Ease(Mathf.Clamp01(hop / width));
        void Squash(float s) => pivot.localScale = new Vector3(1 / Mathf.Sqrt(s), s, 1 / Mathf.Sqrt(s));

        // two happy hops with a spin and flapping flippers (≈1.6 s)
        IEnumerator CheerRoutine()
        {
            const float dur = 1.6f;
            for (float t = 0; t < dur; t += GameClock.DeltaTime)
            {
                float k = t / dur;
                float hop = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f));
                Squash(1f - 0.04f * Ground(hop) * Mathf.Clamp01(Mathf.Min(t, dur - t) / 0.12f));
                pivot.localPosition = Vector3.up * hop * 0.45f;
                pivot.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, 360, Mathf.Clamp01((k - 0.25f) * 2f)), 0);
                float flap = Mathf.Sin(t * 22f);
                var p = PipPose.Relaxed;
                p.flipL = p.flipR = 58f + 22f * flap;
                p.foreL = p.foreR = 10f + 12f * flap;
                p.headPitch = -8f * hop;
                p.headRoll = Mathf.Sin(t * 9f) * 10f;
                p.footL = p.footR = 25f * hop;
                p.tail = Mathf.Sin(t * 18f) * 25f;
                rig.Pose = p;
                yield return null;
            }
        }

        // droop, sink a little, slow head shake, then perk back up (≈2 s); gentle, never a fall
        IEnumerator SadRoutine()
        {
            const float dur = 2f;
            for (float t = 0; t < dur; t += GameClock.DeltaTime)
            {
                float env = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);       // in and out
                pivot.localRotation = Quaternion.Euler(6f * env, Mathf.Sin(t * 4f) * 10f * env, 0);
                pivot.localScale = new Vector3(1 + 0.01f * env, 1 - 0.02f * env, 1 + 0.01f * env);
                var p = PipPose.Relaxed;
                p.flipL = p.flipR = 3f * env;
                p.headPitch = 13f * env;
                p.headRoll = 7f * env;
                p.headYaw = Mathf.Sin(t * 4f) * 8f * env;
                p.bodyPitch = 6f * env;
                rig.Pose = p;
                yield return null;
            }
        }

        // hi! the right flipper up, forearm waving, head tilted, a little bounce on the knees (≈2.4 s)
        IEnumerator WaveRoutine()
        {
            const float dur = 2.4f, rise = 0.3f;
            for (float t = 0; t < dur; t += GameClock.DeltaTime)
            {
                float up = Ease(Mathf.Clamp01(t / rise)) * Ease(Mathf.Clamp01((dur - t) / rise));
                float wag = Mathf.Sin((t - rise) * 11f);
                var p = PipPose.Relaxed;
                p.flipR = 75f * up;
                p.foreR = (16f + 22f * wag) * up;
                p.swingR = 12f * up;
                p.flipL = 8f * up;
                p.headRoll = -9f * up;
                p.headYaw = 6f * up;
                p.bodyRoll = -4f * up + 2f * wag * up;
                p.tail = Mathf.Sin(t * 7f) * 18f * up;
                rig.Pose = p;
                float bounce = Mathf.Abs(Mathf.Sin(t * 5.5f)) * up;
                pivot.localPosition = Vector3.up * bounce * 0.05f;
                Squash(1f - 0.015f * (1 - bounce) * up);
                yield return null;
            }
        }

        // from hidden (depth below the spot, small) spring up past the spot and settle: surprise, both flippers flung out and held (≈1.3 s)
        IEnumerator PopUpRoutine(float depth, bool arms)
        {
            const float rise = 0.45f, dur = 1.3f;
            for (float t = 0; t < dur; t += GameClock.DeltaTime)
            {
                float y, s, grow = 1f;
                if (t < rise)
                {
                    float k = t / rise;
                    y = Mathf.Lerp(-depth, 0.35f, 1 - (1 - k) * (1 - k));       // fast out, slowing at the top
                    grow = Mathf.Lerp(0.6f, 1f, Ease(k));                       // small, never flattened
                    s = 1f + 0.03f * Ease(k);
                }
                else
                {
                    float k = (t - rise) / (dur - rise);                        // damped settle back onto the spot
                    float spring = Mathf.Exp(-7f * k) * Mathf.Cos(k * 14f);
                    y = 0.35f * spring;
                    s = 1f + 0.03f * spring;
                }
                pivot.localPosition = Vector3.up * y;
                Squash(s);
                pivot.localScale *= grow;
                float k2 = Mathf.Clamp01(t / rise);
                // surprise: flippers flung up and out as he comes out, held (with a fading flutter), head back
                float tada = arms ? Ease(Mathf.Clamp01(t / 0.25f)) : 0f;
                float flutter = Mathf.Sin(t * 24f) * 9f * Mathf.Exp(-2.5f * t);
                var p = PipPose.Relaxed;
                p.flipL = p.flipR = (80f + flutter * 0.6f) * tada;
                p.foreL = p.foreR = 20f * tada;
                p.headPitch = -14f * tada;
                p.headRoll = Mathf.Sin(t * 6f) * 4f * tada;
                p.footL = p.footR = arms ? 20f * (1 - k2) : 0f;
                rig.Pose = p;
                yield return null;
            }
        }

        // 3 stars: four hops left-right-left-right with flapping flippers, a spin jump, then a big star jump (≈4.6 s)
        IEnumerator CelebrateRoutine()
        {
            const float hopTime = 0.42f, spinTime = 0.8f, starTime = 0.9f, side = 0.55f;
            float x = 0;
            // hops across: each lands at the next side
            for (int i = 0; i < 4; i++)
            {
                float from = x, to = i % 2 == 0 ? side : -side;
                if (i == 3) to = 0;
                for (float t = 0; t < hopTime; t += GameClock.DeltaTime)
                {
                    float k = t / hopTime, h = Hop(k);
                    x = Mathf.Lerp(from, to, Ease(k));
                    pivot.localPosition = new Vector3(x, h * 0.55f, 0);
                    pivot.localRotation = Quaternion.Euler(0, (to - from) * 18f * h, (from - to) * 10f * h);
                    Squash(1f - 0.04f * Ground(h) + 0.03f * h);
                    var p = PipPose.Relaxed;
                    float flap = Mathf.Sin(t * 26f);
                    p.flipL = p.flipR = 48f + 14f * h + 18f * flap;
                    p.foreL = p.foreR = 10f + 10f * flap;
                    p.headPitch = -10f * h;
                    p.headRoll = (to - from) * 12f;
                    p.footL = p.footR = 30f * h;
                    p.tail = Mathf.Sin(t * 20f) * 25f;
                    rig.Pose = p;
                    yield return null;
                }
                x = to;
            }
            // spin jump
            for (float t = 0; t < spinTime; t += GameClock.DeltaTime)
            {
                float k = t / spinTime, h = Hop(k);
                pivot.localPosition = new Vector3(0, h * 0.9f, 0);
                pivot.localRotation = Quaternion.Euler(0, Ease(k) * 360f, 0);
                Squash(1f - 0.04f * Ground(h) + 0.03f * h);
                var p = PipPose.Relaxed;
                p.flipL = p.flipR = 40f + 40f * h;
                p.foreL = p.foreR = 20f * h;
                p.footL = p.footR = 35f * h;
                rig.Pose = p;
                yield return null;
            }
            // star jump: crouch, launch with flippers up and head back, land, settle
            for (float t = 0; t < starTime; t += GameClock.DeltaTime)
            {
                float k = t / starTime;
                float crouch = Mathf.Clamp01(1 - Mathf.Abs(k - 0.1f) / 0.1f);
                float air = k > 0.18f && k < 0.82f ? Hop((k - 0.18f) / 0.64f) : 0;
                float land = Mathf.Clamp01(1 - Mathf.Abs(k - 0.88f) / 0.08f);
                pivot.localPosition = new Vector3(0, air * 1.1f, 0);
                pivot.localRotation = Quaternion.identity;
                Squash(1f - 0.05f * Ease(crouch) - 0.04f * Ease(land) + 0.03f * air);
                var p = PipPose.Relaxed;
                p.flipL = p.flipR = 78f * air + 4f * crouch + Mathf.Sin(t * 30f) * 5f * air;
                p.foreL = p.foreR = 20f * air;
                p.headPitch = -14f * air + 8f * crouch;
                p.footL = p.footR = 40f * air;
                p.tail = Mathf.Sin(t * 24f) * 30f * air;
                rig.Pose = p;
                yield return null;
            }
        }
    }
}
