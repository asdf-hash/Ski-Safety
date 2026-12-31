using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SkiSafe
{
    /// <summary>
    /// The kid in the wardrobe: a real kid model far below the map, drawn by its own camera into a picture. It sways so
    /// every side shows, and the camera moves in on the piece being painted.
    /// </summary>
    public class WardrobePreview : MonoBehaviour
    {
        static readonly Vector3 Stage = new Vector3(0, -3000, 0);
        const float Fov = 30f, Turn = 35f, Sway = 25f;

        public RenderTexture Picture { get; private set; }
        public KidDress Kid { get; private set; }

        Camera cam;
        Transform kid;
        Vector2 aim, goal;   // (height looked at, distance)

        public static WardrobePreview Create(int width, int height)
        {
            var v = new GameObject("Wardrobe Preview").AddComponent<WardrobePreview>();
            v.Build(width, height);
            return v;
        }

        void Build(int width, int height)
        {
            var prefab = KidModels.Player();
            if (prefab != null)
            {
                var go = Instantiate(prefab, Stage, Quaternion.identity, transform);
                kid = go.transform;
                Kid = go.GetComponent<KidDress>();
                var life = go.GetComponent<KidLife>();
                if (life != null) life.Play("Idle");
            }
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;   // batch tests: no picture
            Picture = new RenderTexture(width, height, 24) { name = "Wardrobe", antiAliasing = 4 };
            var c = new GameObject("Camera");
            c.transform.SetParent(transform, false);
            cam = c.AddComponent<Camera>();
            cam.targetTexture = Picture;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.80f, 0.90f, 0.98f);
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30f;
            c.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            aim = goal = Shot(null);
            Place();
        }

        static Vector2 Shot(string slot)
        {
            switch (slot)
            {
                case KidColors.Helmet:
                case KidColors.Goggles: return new Vector2(1.35f, 2.6f);
                case KidColors.Jacket:
                case KidColors.Gloves: return new Vector2(0.95f, 3.3f);
                case KidColors.Pants: return new Vector2(0.6f, 3.2f);
                case KidColors.Boots: return new Vector2(0.3f, 2.8f);
                case KidColors.Skis: return new Vector2(0.45f, 6f);
                default: return new Vector2(0.8f, 5.7f);
            }
        }

        public void LookAt(string slot) => goal = Shot(slot);

        void Update()
        {
            if (cam == null) return;
            aim = Vector2.Lerp(aim, goal, 1f - Mathf.Exp(-6f * GameClock.DeltaTime));
            if (kid != null) kid.rotation = Quaternion.Euler(0, Turn + Sway * Mathf.Sin(GameClock.Time * 0.7f), 0);
            Place();
        }

        void Place()
        {
            var at = Stage + Vector3.up * aim.x;
            var from = Quaternion.Euler(10f, 180f, 0) * Vector3.forward;
            cam.transform.SetPositionAndRotation(at - from * aim.y, Quaternion.LookRotation(from));
        }

        void OnDestroy()
        {
            if (Picture != null) { cam.targetTexture = null; Picture.Release(); Destroy(Picture); }
        }
    }
}
