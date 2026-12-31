using System.Collections;
using System.IO;
using NUnit.Framework;
using SkiSafe.EditorTools;
using UnityEngine;
using UnityEngine.TestTools;

namespace SkiSafe.Tests
{
    /// <summary>
    /// Quick look check of the instructor's own poses, without a lesson (a few seconds instead of a filmed run):
    /// <c>Tools/kid/film.sh &lt;out&gt; InstructorPoseSheet</c> -> instructor-poses.png, one column per pose (front, 3/4, side, back),
    /// and what his meshes cross in the log. Skipped without SKISAFE_FILM or a GPU.
    /// </summary>
    public class InstructorPoseSheetTests
    {
        const int W = 300, H = 380;

        /// <summary>Takes the pictures after the arms, legs and head are posed for the frame.</summary>
        [DefaultExecutionOrder(10001)]
        class LateTick : MonoBehaviour
        {
            public System.Action shoot;
            void LateUpdate() { var s = shoot; shoot = null; s?.Invoke(); }
        }

        [UnityTest]
        public IEnumerator InstructorPoseSheet()
        {
            if (string.IsNullOrEmpty(PoseFilm.Folder) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("only for tuning, needs SKISAFE_FILM and a GPU");
            QuickSpeech.Use();
            var spot = new GameObject("Spot");
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(45, 200, 0);
            ToonLook.ApplyTo(ToonScene.Outdoor, sun);
            var cam = new GameObject("Sheet Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.72f, 0.82f, 0.94f);
            cam.fieldOfView = 24f;
            cam.transform.position = new Vector3(0, 1.6f, 7f);
            var coach = Instructor.Spawn(Resources.Load<GameObject>(KidModels.Coach), spot.transform);
            var target = new GameObject("Target").transform;
            target.position = new Vector3(3f, 0.6f, 3f);
            var cross = new MeshCross("coach", coach.transform);
            var g = coach.Gestures;
            var late = new GameObject("Late").AddComponent<LateTick>();
            var steps = new (string name, float wait, System.Action start)[]
            {
                ("rest a", 2.5f, null), ("rest b", 4.5f, null), ("rest c", 4.5f, null),
                ("wave", 0.9f, () => g.Wave()), ("wave 2", 0.45f, null),
                ("talk", 3.4f, () => coach.SayText(new string('x', 400), "sheet")), ("talk 2", 2.2f, null), ("talk 3", 2f, null),
                ("cheer", 0.7f, () => { coach.StopTalking(); g.Cheer(); }),
                ("reach", 1.5f, () => { g.Stop(); g.ReachOut(true); }),
                ("point", 1.8f, () => { g.ReachOut(false); coach.Cue(target); }),
            };
            var sheet = new Texture2D(W * steps.Length, H * 4, TextureFormat.RGB24, false);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            float[] yaws = { 0, 40, 90, 180 };
            for (int i = 0; i < steps.Length; i++)
            {
                steps[i].start?.Invoke();
                for (float t = 0; t < steps[i].wait; t += GameClock.DeltaTime) yield return null;
                int col = i;
                late.shoot = () =>
                {
                    Vector3 home = cam.transform.position; Quaternion homeRot = cam.transform.rotation;
                    for (int v = 0; v < 4; v++)
                    {
                        Vector3 at = coach.transform.position + Vector3.up * (0.82f * coach.transform.lossyScale.y);
                        Vector3 dir = Quaternion.Euler(-5, 0, 0) * Vector3.forward;
                        dir = Quaternion.AngleAxis(yaws[v], Vector3.up) * dir;
                        cam.transform.SetPositionAndRotation(at + dir * 6.4f, Quaternion.LookRotation(-dir));
                        cam.targetTexture = rt;
                        cam.Render();
                        RenderTexture.active = rt;
                        sheet.ReadPixels(new Rect(0, 0, W, H), col * W, (3 - v) * H);
                        RenderTexture.active = null;
                        cam.targetTexture = null;
                    }
                    cam.transform.SetPositionAndRotation(home, homeRot);
                    Debug.Log("[SkiSafe] pose sheet: " + col + " " + steps[col].name + cross.Report());
                };
                while (late.shoot != null) yield return null;
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(PoseFilm.Folder, "instructor-poses.png"), sheet.EncodeToPNG());
            cross.Dispose();
            coach.ClearCue();
            foreach (var o in new Object[] { coach.gameObject, spot, sun.gameObject, cam.gameObject, target.gameObject, rt, sheet, late.gameObject }) Object.Destroy(o);
            QuickSpeech.Reset();
        }
    }
}
