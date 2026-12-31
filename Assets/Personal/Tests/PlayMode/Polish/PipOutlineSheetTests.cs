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
    /// Pip as the Map shows him (flat camera, wide screen, small) and as the title does, for looking at his outline
    /// (needs a GPU): Tools/kid/film.sh &lt;out&gt; PipOutlineSheet → &lt;out&gt;/outline-&lt;view&gt;.png. Skipped without SKISAFE_FILM.
    /// </summary>
    public class PipOutlineSheetTests
    {
        [UnityTest]
        public IEnumerator PipOutlineSheet()
        {
            string dir = Environment.GetEnvironmentVariable("SKISAFE_FILM");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("SKISAFE_FILM not set");
            SceneManager.SetActiveScene(SceneManager.CreateScene("Pip Outline"));
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(40, 150, 0);
            var pip = PipBuilder.Build(null);
            pip.gameObject.AddComponent<PipIdle>().Rebase();
            foreach (var s in pip.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender = true;
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.8f, 0.88f, 0.97f);
            cam.fieldOfView = 60;
            foreach (var (name, w, h, flat, scale) in new[] { ("map-1920", 1920, 1080, true, 0.6f), ("map-1280", 1280, 600, true, 0.6f), ("map-phone", 2340, 1080, true, 0.6f), ("title", 1920, 1080, false, PipBuilder.RootScale) })
            {
                cam.targetTexture = new RenderTexture(w, h, 24) { antiAliasing = 4 };
                cam.orthographic = flat;
                cam.orthographicSize = 7f * Mathf.Tan(30f * Mathf.Deg2Rad);
                pip.localScale = Vector3.one * scale;
                cam.transform.position = new Vector3(0, 1.05f * scale, 7f);
                cam.transform.rotation = Quaternion.Euler(0, 180, 0);
                for (int i = 0; i < 8; i++) yield return null;
                cam.Render();
                RenderTexture.active = cam.targetTexture;
                int side = Mathf.Min(h, Mathf.CeilToInt(h * 2.9f * scale / (2f * cam.orthographicSize)));
                var tex = new Texture2D(side, side, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect((w - side) / 2, (h - side) / 2, side, side), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, "outline-" + name + ".png"), tex.EncodeToPNG());
            }
        }
    }
}
