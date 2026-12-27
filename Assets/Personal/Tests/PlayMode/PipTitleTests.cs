using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SkiSafe.Tests
{
    /// <summary>
    /// Lesson title screens: Pip stands to the right of the title card (PipOnCard.beside), sized to the room there, so his whole
    /// body is on screen and clear of the card whatever the screen shape (user: "fix ui scaling for different screen dims"). Starting the
    /// lesson hands him back to the world.
    /// </summary>
    public class PipTitleTests
    {
        string folder;
        static readonly FieldInfo StoreField = typeof(ProfileStore).GetField("defaultStore", BindingFlags.NonPublic | BindingFlags.Static);

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "skisafe-title-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var store = new ProfileStore(folder);
            store.Load();
            StoreField.SetValue(null, store);
        }

        [TearDown]
        public void TearDown()
        {
            StoreField.SetValue(null, null);
            Time.timeScale = 1f;
            try { Directory.Delete(folder, true); } catch { }
        }

        IEnumerator Title(string scene, string cardName)
        {
            ProfileStore.Default.Create(new ProfileAvatar(AvatarAnimal.Fox, 1), AgeTier.Big);
            SceneManager.LoadScene(scene);
            for (int i = 0; i < 30; i++) yield return null;
            var pip = Object.FindAnyObjectByType<PipMascot>();
            Assert.IsNotNull(pip, scene + ": Pip");
            var card = pip.GetComponent<PipOnCard>();
            Assert.IsNotNull(card, scene + ": Pip on the title card");
            var overlay = card.OverlayCamera;
            Assert.IsNotNull(overlay, scene + ": staged on the overlay camera");

            var cardGo = GameObject.Find(cardName);
            Assert.IsNotNull(cardGo, scene + ": " + cardName);
            var corners = new Vector3[4];
            ((RectTransform)cardGo.transform).GetWorldCorners(corners);
            float cardRight = corners[2].x, cardBottom = corners[0].y, cardTop = corners[1].y;

            // his real mesh as posed, not its bounds: a world-aligned box is wider than he is when the camera is turned
            var skin = pip.GetComponentInChildren<SkinnedMeshRenderer>();
            var posed = new Mesh();
            skin.BakeMesh(posed, true);
            float minY = float.MaxValue, maxY = float.MinValue, minX = float.MaxValue, maxX = float.MinValue;
            foreach (var v in posed.vertices)
            {
                var sp = overlay.WorldToScreenPoint(skin.transform.TransformPoint(v));
                minY = Mathf.Min(minY, sp.y); maxY = Mathf.Max(maxY, sp.y); minX = Mathf.Min(minX, sp.x); maxX = Mathf.Max(maxX, sp.x);
            }
            Object.Destroy(posed);
            // facing the lens head-on: he stands on its axis, and his front points back at it
            var toPip = overlay.transform.InverseTransformPoint(pip.transform.position);
            Assert.Less(Mathf.Abs(Mathf.Atan2(toPip.x, toPip.z) * Mathf.Rad2Deg), 0.5f, scene + ": Pip in the middle of his lens");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(pip.transform.eulerAngles.y, overlay.transform.eulerAngles.y + 180f)), 0.5f, scene + ": Pip faces the camera");
            string at = scene + " (" + Screen.width + "x" + Screen.height + ")";
            Assert.LessOrEqual(maxY, Screen.height + 1f, at + ": Pip's head is on screen (top " + maxY.ToString("F0") + ")");
            Assert.GreaterOrEqual(minX, -1f, at + ": left edge"); Assert.LessOrEqual(maxX, Screen.width + 1f, at + ": right edge");
            float h = maxY - minY;
            Debug.Log("[SkiSafe] pip title: " + at + " x " + minX.ToString("F0") + ".." + maxX.ToString("F0") + ", y " + minY.ToString("F0") + ".." + maxY.ToString("F0") + "; card right " + cardRight.ToString("F0") + ", y " + cardBottom.ToString("F0") + ".." + cardTop.ToString("F0"));
            Assert.GreaterOrEqual(minY, -1f, at + ": Pip's feet are on screen");
            Assert.GreaterOrEqual(minX, cardRight - 1f, at + ": Pip stands beside the card, not over it (left " + minX.ToString("F0") + ", card right " + cardRight.ToString("F0") + ")");
            float middle = (minY + maxY) * 0.5f;
            Assert.IsTrue(middle > cardBottom && middle < cardTop, at + ": Pip is level with the card (middle " + middle.ToString("F0") + ", card " + cardBottom.ToString("F0") + " to " + cardTop.ToString("F0") + ")");
            Assert.Greater(h, 0.08f * Screen.height, at + ": Pip is a readable size");

            // START: the card closes, Pip leaves the stage
            var lesson = Object.FindObjectsByType<LessonBase>(FindObjectsInactive.Exclude).First();
            var flow = (LessonFlow)typeof(LessonBase).GetProperty("Flow", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(lesson);
            flow.Go(LessonPhase.Play);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsNull(card.OverlayCamera, scene + ": off the stage once the lesson starts");
        }

        [UnityTest] public IEnumerator Falling() => Title(SceneFlow.Falling, "Title Card");
        [UnityTest] public IEnumerator Lift() => Title(SceneFlow.Lift, "Title Card");
        [UnityTest] public IEnumerator LiftOff() => Title(SceneFlow.LiftOff, "Title Card");

    }
}
