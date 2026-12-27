using UnityEngine;

namespace SkiSafe
{
    /// <summary>
    /// The scripted poses of the fall and get-up (no ragdoll): a gentle tip to the LEFT side onto the bottom
    /// (never forward), sitting on the snow behind the skis and a little to the left, then turning to the uphill (left)
    /// side with both hands on the snow by that hip, pushing up over the feet. The lesson turns the skier so the left
    /// side is uphill before the push. Seat and hands really touch the snow (test FallPoseContactTests).
    /// </summary>
    public static class FallPoses
    {
        /// <summary>Gliding: knees soft, hips back over the boots, hands forward where the skier can see them.</summary>
        public static readonly SkierPose Ski = new SkierPose
        {
            hips = new Vector3(0, -0.07f, -0.09f),
            hipsTilt = new Vector3(5f, 0, 0),
            spineTilt = new Vector3(5f, 0, 0),
            head = new Vector3(-4f, 0, 0),
            handL = new Vector3(-0.36f, 0.68f, 0.24f), handLWeight = 1f,
            handR = new Vector3(0.36f, 0.68f, 0.24f), handRWeight = 1f,
        };

        /// <summary>Losing balance to one side (+1 left, −1 right, 0 = steady): arms out, the far one thrown up as a counterweight.</summary>
        public static SkierPose Wobble(float side)
        {
            var p = Ski;
            p.hipsTilt += new Vector3(0, 0, 7f * side);
            p.spineTilt += new Vector3(-3f * Mathf.Abs(side), 0, -4f * side);
            Vector3 low = new Vector3(0.52f, 0.76f, 0.10f), high = new Vector3(0.50f, 0.98f, 0.10f);
            Vector3 l = side > 0 ? low : high, r = side > 0 ? high : low;
            p.handL = Vector3.Lerp(p.handL, new Vector3(-l.x, l.y, l.z), Mathf.Abs(side));
            p.handR = Vector3.Lerp(p.handR, r, Mathf.Abs(side));
            return p;
        }

        /// <summary>Halfway down: leaning left, left hand reaching for the snow.</summary>
        public static readonly SkierPose Tip = new SkierPose
        {
            hips = new Vector3(-0.08f, -0.19f, -0.12f),
            hipsTilt = new Vector3(-6f, 0, 10f),
            spineTilt = new Vector3(-4f, 0, 0),
            handL = new Vector3(-0.50f, 0.28f, -0.18f), handLWeight = 0.8f,
            handR = new Vector3(0.52f, 0.56f, -0.04f), handRWeight = 0.8f,   // out of the knees' way
            kneeUp = 0.4f,
        };

        /// <summary>
        /// Sitting on the snow behind the skis and a little to the left (uphill), knees up, torso upright, a hand
        /// down on each side. The seat is mostly BEHIND the boots so the shins come down in line with the skis: a seat
        /// far to the side made the shins lie flat sideways into forward-pointing boots (looked like broken ankles).
        /// </summary>
        public static readonly SkierPose Sit = new SkierPose
        {
            hips = new Vector3(-0.15f, -0.49f, -0.34f),   // −0.42 left the short-legged kids squatting 12 cm above the snow
            hipsTilt = new Vector3(-15f, 0, 6f),
            spineTilt = new Vector3(-10f, 0, 0),
            handL = new Vector3(-0.52f, 0.02f, -0.42f), handLWeight = 1f,
            handR = new Vector3(0.40f, 0.06f, -0.42f), handRWeight = 1f,
            kneeUp = 0.85f,
        };

        /// <summary>Turning to the uphill side: the left hand stays on the snow, the right one comes round in front of the body (not through it).</summary>
        public static readonly SkierPose Reach = new SkierPose
        {
            hips = new Vector3(-0.15f, -0.49f, -0.32f),
            hipsTilt = new Vector3(-6f, -6f, 8f),
            spineTilt = new Vector3(6f, -22f, 8f),
            head = new Vector3(-4f, 14f, 0),
            handL = new Vector3(-0.56f, 0.08f, -0.38f), handLWeight = 1f,
            handR = new Vector3(0.08f, 0.50f, 0.22f), handRWeight = 1f,
            kneeUp = 0.85f,
        };

        /// <summary>
        /// Both hands planted on the snow by the uphill (left) hip, as the instructor says: the chest turned over that
        /// side, so the right arm reaches there past the body instead of through it.
        /// </summary>
        public static readonly SkierPose PushHands = new SkierPose
        {
            hips = new Vector3(-0.16f, -0.49f, -0.31f),
            hipsTilt = new Vector3(0, -13f, 13f),
            spineTilt = new Vector3(30f, -28f, 20f),
            head = new Vector3(-12f, 20f, 0),
            handL = new Vector3(-0.58f, 0.08f, -0.38f), handLWeight = 1f,
            handR = new Vector3(-0.24f, 0f, 0.30f), handRWeight = 1f,
            kneeUp = 0.85f,
        };

        /// <summary>Halfway up: hips lifting over the feet, both hands still on the snow, pushing.</summary>
        public static readonly SkierPose PushMid = new SkierPose
        {
            hips = new Vector3(-0.13f, -0.37f, -0.29f),
            hipsTilt = new Vector3(4f, 0, 17f),
            spineTilt = new Vector3(45f, -24f, 24f),
            head = new Vector3(-14f, 20f, -20f),
            handL = new Vector3(-0.58f, 0.08f, -0.24f), handLWeight = 1f,
            handR = new Vector3(-0.24f, 0f, 0.26f), handRWeight = 1f,
            kneeUp = 0.45f,
        };

        /// <summary>Hands off the snow, straightening up: the left one comes up outside the thigh, the right one in front.</summary>
        public static readonly SkierPose Rise = new SkierPose
        {
            hips = new Vector3(-0.06f, -0.17f, -0.17f),
            hipsTilt = new Vector3(10f, -4f, 9f),
            spineTilt = new Vector3(18f, -12f, 8f),
            head = new Vector3(-8f, 8f, 0),
            handL = new Vector3(-0.50f, 0.46f, 0.06f), handLWeight = 1f,
            handR = new Vector3(0.10f, 0.52f, 0.30f), handRWeight = 1f,
            kneeUp = 0.2f,
        };

        /// <summary>
        /// Standing up, resting: taller and more upright than the model's bind pose (a hunched ski crouch, head down),
        /// hips raised a little (legs still soft), pelvis and spine tilted back.
        /// </summary>
        public static readonly SkierPose Stand = new SkierPose
        {
            // hips back over the boots, knees soft, chest a touch forward: with hips forward the kid looked
            // like it was leaning back, belly out
            hips = new Vector3(0, -0.05f, -0.09f),
            hipsTilt = new Vector3(2f, 0, 0),
            spineTilt = new Vector3(4f, 0, 0),
            head = new Vector3(3f, 0, 0),
            // relaxed bent arms: hands beside the hips, clear of the puffy jacket, elbows soft (the shoulder sits at about
            // (±0.13, 0.97, 0) and the arm is short, so these targets are ~85% of its reach away)
            handL = new Vector3(-0.31f, 0.70f, 0.16f), handLWeight = 1f,
            handR = new Vector3(0.31f, 0.70f, 0.16f), handRWeight = 1f,
        };

        public static readonly SkierPose.Key[] TipAndSit =
        {
            new SkierPose.Key(Tip, 0.55f),
            new SkierPose.Key(Sit, 0.9f),
        };

        public static readonly SkierPose.Key[] PushUp =
        {
            new SkierPose.Key(Reach, 0.6f),
            new SkierPose.Key(PushHands, 0.6f),
            new SkierPose.Key(PushMid, 0.8f),
            new SkierPose.Key(Rise, 0.6f),
            new SkierPose.Key(Stand, 0.5f),
        };

        /// <summary>Where the hips sit while seated (character space, xz): the pivot the skis swing around.</summary>
        public static Vector3 SitPivot => new Vector3(Sit.hips.x, 0, Sit.hips.z);
    }
}
