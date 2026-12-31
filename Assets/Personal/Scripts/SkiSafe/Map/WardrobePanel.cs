using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkiSafe
{
    /// <summary>
    /// "My gear": the kid picks a colour for each piece of equipment, with themselves on show. Opened by tapping the
    /// player's picture on the map; every pick is saved to the profile at once.
    /// </summary>
    public class WardrobePanel : MonoBehaviour
    {
        const string Area = "wardrobe";

        Sprite[] icons;          // in KidColors.Slots order
        Shader shade;
        Material[] iconMats;
        Canvas canvas;
        WardrobePreview preview;
        RectTransform card;
        Action closed;
        string slot = KidColors.Slots[0];
        bool picked;

        public static WardrobePanel Open(Sprite[] icons, Shader shade, Action closed)
        {
            var p = new GameObject("Wardrobe Panel").AddComponent<WardrobePanel>();
            p.icons = icons;
            p.shade = shade;
            p.closed = closed;
            p.Build();
            Log.State("wardrobe", "closed", "open");
            return p;
        }

        void Build()
        {
            preview = WardrobePreview.Create(960, 1140);
            canvas = UiKit.Canvas("Wardrobe UI", 12);
            UiKit.Blocker(canvas.transform);
            card = UiKit.Box(canvas.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 980));
            UiKit.Fit(card);
            UiKit.Panel(card);
            UiKit.TitleTab(card, Loc.Get("wardrobe.title"), UiKit.Blue, 640, 120);
            var close = UiKit.Box(card, "Close", new Vector2(1, 1), new Vector2(-84, -84), new Vector2(100, 100));
            UiKit.IconButton(close, UiKit.Green, UiIcon.Check, Close);

            var view = UiKit.Box(card, "Preview", new Vector2(0, 0), new Vector2(360, 440), new Vector2(640, 760));
            var raw = view.gameObject.AddComponent<RawImage>();
            raw.texture = preview.Picture;
            raw.raycastTarget = false;
            Draw();
        }

        RectTransform choices;

        /// <summary>The piece tabs and the colours, redrawn after every tap.</summary>
        void Draw()
        {
            if (choices != null) Destroy(choices.gameObject);
            choices = UiKit.Fill(card, "Choices");
            var profile = ProfileStore.Default.Active;

            for (int i = 0; i < KidColors.Slots.Length; i++)
            {
                string s = KidColors.Slots[i];
                int row = i / 4, inRow = row == 0 ? 4 : KidColors.Slots.Length - 4;
                var at = new Vector2(1140 + (i % 4 - (inRow - 1) * 0.5f) * 208f, 750 - row * 190);
                var b = UiKit.Box(choices, "Tab " + s, Vector2.zero, at, new Vector2(196, 178));
                UiKit.Button(b, s == slot ? UiKit.Blue : UiKit.Neutral, null, 24, () => Choose(s));
                Icon(b, i, KidColors.TryGet(profile, s, out var c) ? c : new Color(0.75f, 0.78f, 0.85f));
                var label = UiKit.Box(b, "Name", new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(180, 36));
                UiKit.Text(label, Loc.Get(GearUpRules.NameKey(KidColors.ItemId(s))), 26, s == slot ? Color.white : UiTheme.Ink);
            }

            int chosen = KidColors.Index(profile, slot);
            for (int i = 0; i <= KidColors.Count; i++)
            {
                int color = i == 0 ? KidColors.Original : i - 1;
                var at = new Vector2(1140 + (i % 6 - 2.5f) * 138f, 300 - (i / 6) * 142);
                var b = UiKit.Box(choices, "Colour " + color, Vector2.zero, at, new Vector2(116, 116));
                if (color == chosen)
                {
                    var ring = UiKit.Fill(b, "Ring");
                    ring.offsetMin = new Vector2(-12, -12);
                    ring.offsetMax = new Vector2(12, 12);
                    UiKit.Image(ring, Color.white, UiSprites.Disc(UiTheme.Gold));
                }
                var disc = UiKit.Image(UiKit.Fill(b, "Disc"), Color.white,
                    UiSprites.Disc(color == KidColors.Original ? UiKit.Neutral : KidColors.Get(color)), true);
                var button = b.gameObject.AddComponent<Button>();
                button.targetGraphic = disc;
                button.onClick.AddListener(() => Pick(color));
                UiPress.Add(b.gameObject);
                if (color == KidColors.Original)   // back to the colour the kid came in
                {
                    var r = UiKit.Box(b, "Icon", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
                    UiKit.Image(r, UiTheme.Ink, UiIcons.Get(UiIcon.Retry));
                }
            }
        }

        void Icon(RectTransform tab, int index, Color tint)
        {
            if (icons == null || index >= icons.Length || icons[index] == null) return;
            var rt = UiKit.Box(tab, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(110, 110));
            var img = UiKit.Image(rt, tint, icons[index]);
            if (shade == null) return;
            // the art is grey shading only: the shader gains it up so the tint shows true
            if (iconMats == null) iconMats = new Material[icons.Length];
            if (iconMats[index] == null)
            {
                iconMats[index] = new Material(shade) { hideFlags = HideFlags.DontSave };
                iconMats[index].SetFloat("_Gain", 3f);
                iconMats[index].SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            }
            img.material = iconMats[index];
        }

        public void Choose(string s)
        {
            slot = s;
            preview.LookAt(s);
            Speech.ReadTapped(Loc.Get(GearUpRules.NameKey(KidColors.ItemId(s))));
            Draw();
        }

        public void Pick(int color)
        {
            var profile = ProfileStore.Default.Active;
            if (profile == null) return;
            KidColors.Set(profile, slot, color);
            picked = true;
            preview.LookAt(slot);
            if (preview.Kid != null) preview.Kid.Apply(profile);
            Log.Info(Area, slot + " colour " + color);
            Draw();
        }

        public void Close()
        {
            if (picked) ProfileStore.Default.Save();
            Log.State("wardrobe", "open", "closed");
            Destroy(canvas.gameObject);
            Destroy(preview.gameObject);
            Destroy(gameObject);
            closed?.Invoke();
        }

        void OnDestroy()
        {
            if (iconMats != null) foreach (var m in iconMats) if (m != null) Destroy(m);
        }
    }
}
