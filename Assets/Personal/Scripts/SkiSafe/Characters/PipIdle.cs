using UnityEngine;

namespace SkiSafe
{
    /// <summary>
    /// Pip's idle: bob, gentle flipper flap, breathing, a tail wiggle, and a look-around every few seconds. Pauses while a
    /// PipMascot move runs (so its poses are not overwritten). Writes <see cref="PipRig.Pose"/> in Update.
    /// </summary>
    public class PipIdle : MonoBehaviour
    {
        public float baseY;
        /// <summary>Off = no head glances or tilt: he looks straight ahead.</summary>
        public bool lookAround = true;
        PipMascot mascot;
        PipRig rig;
        float bobTime;                 // restarts on the ground after a move
        float lookAt, lookStart, lookYaw, lookPitch;

        void Start()
        {
            mascot = GetComponent<PipMascot>();
            rig = GetComponent<PipRig>();
            lookAt = Time.time + Random.Range(2f, 4f);
        }

        /// <summary>Call after moving Pip so the bob starts from the new ground height.</summary>
        public void Rebase() => baseY = transform.position.y;

        void Update()
        {
            var p = transform.position;
            if (mascot != null && mascot.Current != PipMascot.Mood.Idle)
            {
                // a move starts mid-bob: down onto the ground, not floating through the whole move
                bobTime = 0f;
                transform.position = new Vector3(p.x, Mathf.MoveTowards(p.y, baseY, GameClock.DeltaTime * 0.6f * transform.localScale.y), p.z);
                return;
            }
            float t = Time.time;
            bobTime += Time.deltaTime;
            transform.position = new Vector3(p.x, baseY + Mathf.Abs(Mathf.Sin(bobTime * 3f)) * 0.08f * transform.localScale.y, p.z);
            if (rig == null) return;
            // both flippers down at the sides with a small, gentle flap (no raised-arm pose)
            float flap = Mathf.Sin(t * 4f) * 6f;
            var pose = PipPose.Relaxed;
            pose.flipL = pose.flipR = 8f + flap;
            pose.bodyPitch = Mathf.Sin(t * 1.7f) * 1.5f;
            pose.tail = Mathf.Sin(t * 3f) * 10f;
            // every few seconds: glance a little to one side and back (a 1.6 s eased turn; the body keeps facing the camera)
            if (t >= lookAt)
            {
                lookStart = t;
                lookYaw = Random.Range(7f, 11f) * (Random.value < 0.5f ? -1 : 1);
                lookPitch = Random.Range(-6f, 4f);
                lookAt = t + Random.Range(4f, 7f);
            }
            float k = Mathf.Clamp01((t - lookStart) / 1.6f);
            float glance = lookStart > 0 ? Mathf.Sin(k * Mathf.PI) : 0f;
            pose.headYaw = lookYaw * glance;
            pose.headPitch = lookPitch * glance;
            pose.headRoll = Mathf.Sin(t * 1.3f) * 3f;
            if (!lookAround) pose.headYaw = pose.headPitch = pose.headRoll = 0f;
            rig.Pose = pose;
        }
    }
}
