using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SkiSafe.Tests
{
    /// <summary>
    /// Pictures of every Pip move, for looking at (needs a GPU): Tools/kid/film.sh &lt;out&gt; PipPoseSheet → &lt;out&gt;/pip-&lt;move&gt;.png,
    /// time left to right, rows = front, three-quarter, side. Skipped without SKISAFE_FILM.
    /// </summary>
    public class PipPoseSheetTests
    {
        const int W = 230, H = 330, Cols = 12;
        static readonly float[] Around = { 0f, 40f, 90f };

        /// <summary>Takes the pictures after PipRig has posed the bones.</summary>
        [DefaultExecutionOrder(10000)]
        class Shooter : MonoBehaviour
        {
            public Camera[] cams;
            public Texture2D sheet;
            public int col = -1;
            void LateUpdate()
            {
                if (col < 0) return;
                for (int r = 0; r < cams.Length; r++)
                {
                    cams[r].Render();
                    RenderTexture.active = cams[r].targetTexture;
                    sheet.ReadPixels(new Rect(0, 0, W, H), col * W, (cams.Length - 1 - r) * H);
                }
                RenderTexture.active = null;
                col = -1;
            }
        }

        [UnityTest]
        public IEnumerator PipPoseSheet()
        {
            string dir = Environment.GetEnvironmentVariable("SKISAFE_FILM");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("SKISAFE_FILM not set");
            var scene = SceneManager.CreateScene("Pip Sheet");
            SceneManager.SetActiveScene(scene);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(40, 150, 0);
            var pip = PipBuilder.Build(null);
            pip.gameObject.AddComponent<PipIdle>().Rebase();
            foreach (var s in pip.GetComponentsInChildren<SkinnedMeshRenderer>()) { s.updateWhenOffscreen = true; s.forceMatrixRecalculationPerRender = true; }
            var mascot = pip.GetComponent<PipMascot>();
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0, -0.05f, 0);
            floor.transform.localScale = new Vector3(6, 0.1f, 6);
            floor.GetComponent<Renderer>().sharedMaterial = PipBuilder.Flat(new Color(0.8f, 0.85f, 0.9f));

            var cams = new Camera[Around.Length];
            for (int i = 0; i < cams.Length; i++)
            {
                var c = cams[i] = new GameObject("Cam " + i).AddComponent<Camera>();
                if (i == 0) c.tag = "MainCamera";
                c.enabled = i == 0;
                c.clearFlags = CameraClearFlags.SolidColor;
                c.backgroundColor = new Color(0.55f, 0.75f, 0.95f);
                c.targetTexture = new RenderTexture(W, H, 24) { antiAliasing = 4 };
                c.fieldOfView = 26;
                c.transform.position = new Vector3(0, 2.1f, 0) + Quaternion.Euler(0, Around[i], 0) * new Vector3(0, 0, 9.6f);
                c.transform.LookAt(new Vector3(0, 1.85f, 0));
            }
            var shooter = new GameObject("Shooter").AddComponent<Shooter>();
            shooter.cams = cams;
            var moves = new (string name, float dur, Action go)[]
            {
                ("idle", 3f, () => { }), ("wave", 2.4f, mascot.Wave), ("cheer", 1.6f, mascot.Cheer), ("sad", 2f, mascot.Sad),
                ("popup", 1.3f, () => mascot.PopUp(0.4f)), ("celebrate-1", 1.68f, mascot.Celebrate), ("celebrate-2", 1.7f, null),
            };
            for (int i = 0; i < 10; i++) yield return null;
            foreach (var m in moves)
            {
                shooter.sheet = new Texture2D(W * Cols, H * cams.Length, TextureFormat.RGB24, false);
                float t0 = GameClock.Time;
                m.go?.Invoke();
                for (int c = 0; c < Cols; c++)
                {
                    float at = t0 + m.dur * (c + 0.3f) / Cols;
                    while (GameClock.Time < at) yield return null;
                    shooter.col = c;
                    yield return null;
                }
                while (GameClock.Time < t0 + m.dur) yield return null;
                if (m.name != "celebrate-1") while (mascot.Current != PipMascot.Mood.Idle) yield return null;
                File.WriteAllBytes(Path.Combine(dir, "pip-" + m.name + ".png"), shooter.sheet.EncodeToPNG());
            }
            Assert.IsTrue(File.Exists(Path.Combine(dir, "pip-celebrate-2.png")));
        }
    }
}
