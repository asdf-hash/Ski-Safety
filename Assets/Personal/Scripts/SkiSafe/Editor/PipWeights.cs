using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkiSafe.EditorTools
{
    /// <summary>
    /// Repaints the penguin's skin weights. The model's auto-rig ties parts of the head, belly and scarf to the shoulders and the
    /// whole backside to a tail he doesn't have, so a raised flipper dented his head. Every vertex is given to the bones
    /// <see cref="PipRig"/> drives by where it sits (Pip space: metres, feet at 0, facing +Z), then the borders are smoothed.
    /// Also moves the shoulder pivots out to where the flippers join the body. Works on a copy; the FBX is untouched.
    /// </summary>
    public static class PipWeights
    {
        enum B { Hips, Spine, Head, ArmL, ForeL, ArmR, ForeR, FootL, FootR }
        static readonly string[] Names = { "Hips", "Spine1", "Head", "LeftShoulder", "LeftForeArm", "RightShoulder", "RightForeArm", "LeftHindFoot", "RightHindFoot" };
        const int SmoothRounds = 3;

        static float Ramp(float from, float to, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, v));

        public static Mesh Repaint(SkinnedMeshRenderer smr, Transform root, string path)
        {
            // where every vertex is now, before any bone moves
            var baked = new Mesh();
            smr.BakeMesh(baked, false);
            var toRoot = root.worldToLocalMatrix * Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            var v = baked.vertices;
            for (int i = 0; i < v.Length; i++) v[i] = toRoot.MultiplyPoint3x4(v[i]);
            Object.DestroyImmediate(baked);

            MoveShoulder(root, "Left");
            MoveShoulder(root, "Right");

            var mesh = Object.Instantiate(smr.sharedMesh);
            var bones = smr.bones;
            var index = new int[Names.Length];
            for (int k = 0; k < Names.Length; k++)
            {
                index[k] = System.Array.FindIndex(bones, b => b.name == Names[k]);
                if (index[k] < 0) throw new System.Exception("bone not skinned: " + Names[k]);
            }
            // the pose he stands in now is the bind pose
            var l2w = smr.localToWorldMatrix;
            var meshToRoot = root.worldToLocalMatrix * l2w;
            var bind = new Matrix4x4[bones.Length];
            for (int k = 0; k < bones.Length; k++) bind[k] = bones[k].worldToLocalMatrix * l2w;
            var local = new Vector3[v.Length];
            var back = meshToRoot.inverse;
            for (int i = 0; i < v.Length; i++) local[i] = back.MultiplyPoint3x4(v[i]);

            // vertices split by UV seams share one weight
            var ids = new Dictionary<Vector3Int, int>();
            var id = new int[v.Length];
            var at = new List<Vector3>();
            for (int i = 0; i < v.Length; i++)
            {
                var key = Vector3Int.RoundToInt(v[i] * 5000f);
                if (!ids.TryGetValue(key, out id[i])) { ids[key] = id[i] = at.Count; at.Add(v[i]); }
            }
            var near = new HashSet<int>[at.Count];
            for (int i = 0; i < near.Length; i++) near[i] = new HashSet<int>();
            var tris = mesh.triangles;
            for (int i = 0; i < tris.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = id[tris[i + e]], b = id[tris[i + (e + 1) % 3]];
                    if (a != b) { near[a].Add(b); near[b].Add(a); }
                }

            var orange = Orange(mesh, id, at.Count);
            var w = new float[at.Count][];
            var foreL = root.InverseTransformPoint(bones[index[(int)B.ForeL]].position);
            var foreR = root.InverseTransformPoint(bones[index[(int)B.ForeR]].position);
            for (int i = 0; i < w.Length; i++) w[i] = Paint(at[i], orange[i], at[i].x < 0 ? foreL : foreR);
            for (int r = 0; r < SmoothRounds; r++)
            {
                var next = new float[w.Length][];
                for (int i = 0; i < w.Length; i++)
                {
                    var n = next[i] = (float[])w[i].Clone();
                    if (near[i].Count == 0) continue;
                    for (int k = 0; k < n.Length; k++)
                    {
                        float sum = 0;
                        foreach (int j in near[i]) sum += w[j][k];
                        n[k] = 0.5f * n[k] + 0.5f * sum / near[i].Count;
                    }
                }
                w = next;
            }

            var bw = new BoneWeight[v.Length];
            for (int i = 0; i < bw.Length; i++) bw[i] = Top4(w[id[i]], index);
            mesh.vertices = local;
            mesh.boneWeights = bw;
            mesh.bindposes = bind;
            mesh.RecalculateBounds();
            mesh.name = "Biscuit";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, saved);
            Object.DestroyImmediate(mesh);
            return saved;
        }

        /// <summary>The auto-rig's shoulder sits deep inside the body: put it where its upper arm starts, so the flipper turns at its root.</summary>
        static void MoveShoulder(Transform root, string side)
        {
            var shoulder = InstructorArmIK.FindDeep(root, side + "Shoulder");
            var arm = InstructorArmIK.FindDeep(root, side + "Arm");
            var p = arm.position;
            shoulder.position = p;
            arm.position = p;                            // the rest of the flipper stays where it was
        }

        static float[] Paint(Vector3 p, bool orange, Vector3 fore)
        {
            var w = new float[Names.Length];
            bool left = p.x < 0;
            if (p.y < 0.05f || orange && p.y < 0.25f) { w[(int)(left ? B.FootL : B.FootR)] = 1; return w; }
            float x = Mathf.Abs(p.x);
            // the flipper joins the body along a nearly upright line: wide and soft at the shoulder, tight in the armpit
            float from = Mathf.Lerp(0.58f, 0.46f, Mathf.InverseLerp(0.6f, 0.85f, p.y));
            float flipper = p.y > 0.3f && p.y < 1.0f ? Ramp(from, from + 0.12f, x) : 0;
            // outward and down along the flipper, from its elbow
            float along = (x - Mathf.Abs(fore.x)) * 0.8f - (p.y - fore.y) * 0.6f;
            float bend = Ramp(-0.05f, 0.14f, along);
            float head = Ramp(0.9f, 1.1f, p.y) * (1 - flipper);     // the scarf shares the turn, so it never tears
            float body = 1 - flipper - head, chest = Ramp(0.35f, 0.75f, p.y);
            w[(int)(left ? B.ArmL : B.ArmR)] = flipper * (1 - bend);
            w[(int)(left ? B.ForeL : B.ForeR)] = flipper * bend;
            w[(int)B.Head] = head;
            w[(int)B.Spine] = body * chest;
            w[(int)B.Hips] = body * (1 - chest);
            return w;
        }

        /// <summary>Which welded vertices are painted orange (feet and beak).</summary>
        static bool[] Orange(Mesh mesh, int[] id, int count)
        {
            var t = new Texture2D(2, 2);
            t.LoadImage(System.IO.File.ReadAllBytes(PipModelBuilder.Texture));
            var uv = mesh.uv;
            var orange = new bool[count];
            for (int i = 0; i < id.Length; i++)
            {
                var c = t.GetPixelBilinear(uv[i].x, uv[i].y);
                if (c.r > 0.6f && c.g > 0.3f && c.b < 0.4f && c.g > c.b + 0.15f) orange[id[i]] = true;
            }
            Object.DestroyImmediate(t);
            return orange;
        }

        static BoneWeight Top4(float[] w, int[] index)
        {
            var order = new List<int>();
            for (int k = 0; k < w.Length; k++) order.Add(k);
            order.Sort((a, b) => w[b].CompareTo(w[a]));
            float sum = w[order[0]] + w[order[1]] + w[order[2]] + w[order[3]];
            return new BoneWeight
            {
                boneIndex0 = index[order[0]], weight0 = w[order[0]] / sum, boneIndex1 = index[order[1]], weight1 = w[order[1]] / sum,
                boneIndex2 = index[order[2]], weight2 = w[order[2]] / sum, boneIndex3 = index[order[3]], weight3 = w[order[3]] / sum,
            };
        }
    }
}
