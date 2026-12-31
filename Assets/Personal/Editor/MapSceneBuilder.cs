using SkiSafe;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds "Assets/Personal/Scenes/Map.unity" (map hub stub): sky camera, light and a MapHub (lesson spots,
/// stars, player avatar, Pip). Runs once per Version; rebuild: Ski Safe > Rebuild Map Scene.
/// </summary>
[InitializeOnLoad]
public static class MapSceneBuilder
{
    const string Tag = "MAP_BUILDER ";
    const string Version = "1c-2";
    const string VersionKey = "SkiSafe.MapScene.Version";

    static MapSceneBuilder() => BuildScenes.AutoBuild(SceneFlow.Map, VersionKey, Version, () => Build());

    [MenuItem("Ski Safe/Rebuild Map Scene")]
    static void RebuildMenu()
    {
        if (EditorUtility.DisplayDialog("Rebuild Map scene?", "This overwrites " + BuildScenes.PathOf(SceneFlow.Map) + ".", "Rebuild", "Cancel"))
            Build();
    }

    public static bool Build() => BuildScenes.Run(SceneFlow.Map, Tag, VersionKey, Version, root =>
    {
        BuildScenes.SkyCamera(root, new Color(0.55f, 0.76f, 0.95f));
        var hub = new GameObject("Map Hub").AddComponent<MapHub>();
        hub.transform.SetParent(root, false);
        Sprite S(string f) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Imported/Icons/" + f + ".png");
        // KidColors.Slots order
        hub.gearIcons = new[] { S("helmet"), S("goggles"), S("jacket"), S("gloves"), S("snowpants"), S("boots"), S("skis") };
        hub.iconShade = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Personal/Shaders/UIShadeTint.shader");
    });
}
