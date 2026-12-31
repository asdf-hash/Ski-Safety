using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SkiSafe.EditorTools
{
    /// <summary>
    /// Makes the Pip prefab from the user's rigged penguin (Assets/Imported/Models/Penguin/pip_rigged.fbx: one skinned
    /// mesh, ~2000 tris, a quadruped auto-rig: Hips → Spine..Spine3 → Neck → Neck1 → Head → Jaw; Left/Right Shoulder →
    /// Arm → ForeArm → FrontFoot → FrontToeBase = flippers; Left/Right UpLeg → Leg → HindFoot → HindToeBase = feet;
    /// Tail1..6). The model is wrapped in a "Pip" root facing +Z, feet at y 0, <see cref="PipBuilder.ModelHeight"/> tall,
    /// with the toon material (<c>SkiSafe/Pip Toon</c>) and the outline one (<c>SkiSafe/Pip Outline</c>). Bones are driven in code by <see cref="PipRig"/> (no clips).
    /// The crumpled eye sockets are replaced by smooth painted eyes (<see cref="PipEyes"/>, <see cref="PipEyePaint"/>).
    /// Saved to Resources/SkiSafe/Pip (PipBuilder loads it). Runs once per <see cref="Version"/>;
    /// menu Ski Safe > Rebuild Pip Model; batch -executeMethod SkiSafe.EditorTools.PipModelBuilder.BatchBuild.
    /// </summary>
    [InitializeOnLoad]
    public static class PipModelBuilder
    {
        public const string Version = "pip-rigged-19";
        const string VersionKey = "SkiSafe.PipModel.Version";
        const string Tag = "PIP_BUILDER";
        const string Fbx = "Assets/Imported/Models/Penguin/pip_rigged.fbx";
        const string Texture = "Assets/Imported/Models/Penguin/pip_diffuse.png";
        const string Shader = "SkiSafe/Pip Toon";
        const string OutlineShader = "SkiSafe/Pip Outline";
        const string OutDir = "Assets/Personal/Generated/Pip";
        public const string PrefabPath = "Assets/Personal/Resources/SkiSafe/Pip.prefab";
        /// <summary>Bones PipRig drives: the prefab must have them.</summary>
        public static readonly string[] Required =
        {
            "Hips", "Spine1", "Head", "LeftShoulder", "LeftForeArm", "RightShoulder", "RightForeArm",
            "LeftHindFoot", "RightHindFoot", "Tail1",
        };

        static PipModelBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists(PrefabPath) || EditorPrefs.GetString(VersionKey, "") != Version) Build();
            };
        }

        [MenuItem("Ski Safe/Rebuild Pip Model")]
        static void Menu() { if (EditorUtility.DisplayDialog("Rebuild Pip", "Rebuild the Pip prefab from the rigged penguin?", "Rebuild", "Cancel")) Build(); }

        public static void BatchBuild() { if (!Build()) EditorApplication.Exit(1); }

        public static bool Build()
        {
            try
            {
                PrepareImport();
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Texture);
                if (model == null || tex == null) throw new System.Exception("missing " + (model == null ? Fbx : Texture));
                Directory.CreateDirectory(OutDir);
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                var mat = MakeMaterial("Pip Toon", Shader);
                SavePrefab(model, mat, MakeMaterial("Pip Outline", OutlineShader));
                EditorPrefs.SetString(VersionKey, Version);
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"{Tag} error: {e}");
                return false;
            }
        }

        static void PrepareImport()
        {
            if (AssetImporter.GetAtPath(Fbx) is ModelImporter mi
                && (!mi.isReadable || mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.importAnimation
                    || mi.animationType != ModelImporterAnimationType.Generic
                    || mi.importNormals != ModelImporterNormals.Calculate || mi.normalSmoothingAngle < 180))
            {
                mi.isReadable = true;                   // the builder measures the skinned pose (2000 tris: no cost)
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importAnimation = false;             // the FBX's take is only a bind pose; PipRig animates in code
                mi.animationType = ModelImporterAnimationType.Generic;
                mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importNormals = ModelImporterNormals.Calculate;   // fully smooth: no facets in the cel bands,
                mi.normalSmoothingAngle = 180;                       // no gaps in the outline shell
                mi.SaveAndReimport();
            }
            if (AssetImporter.GetAtPath(Texture) is TextureImporter ti && ti.maxTextureSize != 1024)
            {
                ti.maxTextureSize = 1024;               // mascot size on a phone: 1024² is plenty
                ti.SaveAndReimport();
            }
        }

        static Material MakeMaterial(string name, string shader)
        {
            var path = OutDir + "/" + name + ".mat";
            var sh = UnityEngine.Shader.Find(shader);
            if (sh == null) throw new System.Exception("shader " + shader + " not found");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            var defaults = new Material(sh);             // the shader's defaults are the look
            m.CopyPropertiesFromMaterial(defaults);
            Object.DestroyImmediate(defaults);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void SavePrefab(GameObject model, Material mat, Material outline)
        {
            var root = new GameObject("Pip");
            try
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                inst.name = "Model";
                foreach (var a in inst.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);   // no clips: PipRig poses the bones
                var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>();
                if (smr == null) throw new System.Exception("pip_rigged.fbx: no skinned mesh");
                foreach (var name in Required)
                    if (InstructorArmIK.FindDeep(inst.transform, name) == null) throw new System.Exception("bone missing: " + name);

                // face +Z: the jaw (front of the face) is ahead of the head bone
                var head = InstructorArmIK.FindDeep(inst.transform, "Head");
                var jaw = InstructorArmIK.FindDeep(inst.transform, "Jaw");
                if (jaw != null && jaw.position.z < head.position.z) inst.transform.rotation = Quaternion.Euler(0, 180, 0) * inst.transform.rotation;

                // feet at 0, centred, PipBuilder.ModelHeight tall (measured on the skinned bind pose)
                var b = Measure(smr);
                float k = PipBuilder.ModelHeight / b.size.y;
                inst.transform.localScale *= k;
                b = Measure(smr);
                inst.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
                b = Measure(smr);
                smr.sharedMesh = CleanMesh(smr);
                mat.SetTexture("_BaseMap", PipEyePaint.Build(Texture, OutDir + "/pip_diffuse_eyes.png", smr.sharedMesh));

                smr.sharedMaterials = new[] { mat, outline };   // one submesh, drawn twice: body, then outline
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;    // lit like any other model
                smr.receiveShadows = true;
                smr.quality = SkinQuality.Bone4;             // the auto-rig has up to 11 influences; the 4 biggest keep ~98 %
                smr.updateWhenOffscreen = true;             // hops and flaps never get culled (2000 tris: cheap)

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                var f = InstructorArmIK.FindDeep(inst.transform, "LeftShoulder");
                Debug.Log($"{Tag} ok: {PrefabPath}: {smr.sharedMesh.vertexCount} verts, {smr.bones.Length} bones, scale {k:F4}, " +
                          $"bounds {b.min:F2}..{b.max:F2}, LeftShoulder at {f.position:F2}, head {head.position:F2}");
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>The source mesh, repaired: welded, clean eyes, creases ironed out, round outlines (one subdivision).</summary>
        static Mesh CleanMesh(SkinnedMeshRenderer smr)
        {
            var d = new PipMeshData(smr);
            PipEyes.Fix(d);
            // the tuft's thin tips and the soles keep more of their shape; the eyes are smooth already
            foreach (var p in d.points) p.hold = BeakHold(p.p);
            d.Smooth(6, p => (p.p.y > 1.93f ? 0.35f : p.p.y < 0.05f ? 0.4f : 1f), 0.03f);
            d.Subdivide();
            // light the head as a smooth ball (not the beak and the tuft), so no shadow follows the lumps of the cheeks
            var bones = smr.bones;
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(Texture));
            d.FindBeak(tex);
            Object.DestroyImmediate(tex);
            d.SmoothShading(14, p =>
            {
                float head = p.w.Where(k => bones[k.Key].name == "Head" || bones[k.Key].name == "Jaw").Sum(k => k.Value) / p.w.Values.Sum();
                float share = Mathf.SmoothStep(0, 1, (head - 0.45f) / 0.4f) * (1f - Mathf.SmoothStep(0, 1, (p.p.y - 1.9f) / 0.08f));
                var from = p.p - HeadMiddle;
                return (new Vector3(from.x / (HeadHalf.x * HeadHalf.x), from.y / (HeadHalf.y * HeadHalf.y), from.z / (HeadHalf.z * HeadHalf.z)), share);
            });
            return d.Save(OutDir + "/Pip Clean.asset");
        }

        // the ball that fits his head (Pip space, measured)
        static readonly Vector3 HeadMiddle = new Vector3(0, 1.44f, -0.07f), HeadHalf = new Vector3(0.6f, 0.53f, 0.5f);

        /// <summary>1 on the beak and in the mouth, fading out around them.</summary>
        static float BeakHold(Vector3 p)
        {
            if (p.z < 0.2f) return 0f;
            float off = new Vector2(p.x / 0.2f, (p.y - 1.29f) / 0.19f).magnitude;      // the open beak seen from the front
            return 1f - Mathf.SmoothStep(0, 1, (off - 1f) / 0.35f);
        }

        static Bounds Measure(SkinnedMeshRenderer smr)
        {
            var m = new Mesh();
            smr.BakeMesh(m, false);                      // renderer space without its own scale
            var v = m.vertices;
            var l2w = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            var b = new Bounds(l2w.MultiplyPoint3x4(v[0]), Vector3.zero);
            foreach (var p in v) b.Encapsulate(l2w.MultiplyPoint3x4(p));
            Object.DestroyImmediate(m);
            return b;
        }
    }
}
