using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace SkiSafe.Tests
{
    /// <summary>
    /// The falling lesson's poses on the real kid models: sitting means the seat is on the snow, pushing up means both
    /// hands are on it. (They once hovered 12 to 30 cm above it, and every joint and clipping check passed.)
    /// </summary>
    public class FallPoseContactTests
    {
        const float SnowY = -0.02f;     // the skis' running surface under the character's root
        const float Sink = 0.06f;       // soft snow: a mitt or seat may press in this far

        GameObject kid;

        [TearDown]
        public void TearDown() { if (kid != null) Object.DestroyImmediate(kid); }

        /// <summary>Height above the snow of the lowest skinned vertex of each bone, with the kid in a pose.</summary>
        Dictionary<string, float> Lowest(string model, SkierPose pose)
        {
            if (kid != null) Object.DestroyImmediate(kid);
            kid = Object.Instantiate(Resources.Load<GameObject>(model));
            SkiStance.Straighten(kid.transform);
            var rig = SkierPoseRig.Build(kid.transform);
            rig.Set(pose);
            typeof(SkierPoseRig).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(rig, null);
            var low = new Dictionary<string, float>();
            foreach (var skin in kid.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                var v = mesh.vertices; var w = skin.sharedMesh.boneWeights;
                for (int i = 0; i < w.Length && i < v.Length; i++)
                {
                    string bone = skin.bones[w[i].boneIndex0].name;
                    float y = skin.transform.TransformPoint(v[i]).y - SnowY;
                    if (!low.TryGetValue(bone, out float was) || y < was) low[bone] = y;
                }
                Object.DestroyImmediate(mesh);
            }
            return low;
        }

        static void On(float height, float max, string what) =>
            Assert.That(height, Is.InRange(-Sink, max), what + " (m above the snow)");

        [Test]
        public void Sitting_IsOnTheSnow([Values(KidModels.Boy, KidModels.Girl)] string model)
        {
            foreach (var (name, pose) in new[] { ("sit", FallPoses.Sit), ("reach", FallPoses.Reach), ("push", FallPoses.PushHands) })
            {
                var low = Lowest(model, pose);
                On(Mathf.Min(low["Bone.002"], low["leg.L"]), 0.08f, name + ": seat");
                On(low["fingers.L"], 0.10f, name + ": uphill hand");
            }
        }

        [Test]
        public void PushingUp_HasBothHandsOnTheSnow([Values(KidModels.Boy, KidModels.Girl)] string model)
        {
            foreach (var (name, pose) in new[] { ("push", FallPoses.PushHands), ("mid", FallPoses.PushMid) })
            {
                var low = Lowest(model, pose);
                On(low["fingers.L"], 0.10f, name + ": left hand");
                On(low["fingers.R"], 0.10f, name + ": right hand");
            }
        }
    }
}
