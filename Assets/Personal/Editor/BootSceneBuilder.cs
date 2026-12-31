using SkiSafe;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds "Assets/Personal/Scenes/Boot.unity" (first build scene): sky camera, light and a BootScreen
/// (profile picker, language switch, start). Runs once per Version; rebuild: Ski Safe > Rebuild Boot Scene.
/// </summary>
[InitializeOnLoad]
public static class BootSceneBuilder
{
    const string Tag = "BOOT_BUILDER ";
    const string Version = "1c-2";
    const string VersionKey = "SkiSafe.BootScene.Version";

    static BootSceneBuilder() => BuildScenes.AutoBuild(SceneFlow.Boot, VersionKey, Version, () => Build());

    [MenuItem("Ski Safe/Rebuild Boot Scene")]
    static void RebuildMenu()
    {
        if (EditorUtility.DisplayDialog("Rebuild Boot scene?", "This overwrites " + BuildScenes.PathOf(SceneFlow.Boot) + ".", "Rebuild", "Cancel"))
            Build();
    }

    public static bool Build() => BuildScenes.Run(SceneFlow.Boot, Tag, VersionKey, Version, root =>
    {
        BuildScenes.SkyCamera(root, new Color(0.62f, 0.8f, 0.96f));
        var screen = new GameObject("Boot Screen").AddComponent<BootScreen>();
        screen.transform.SetParent(root, false);
        // the same pictures as the map (MapSceneBuilder), KidColors.Slots order
        Sprite S(string f) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Imported/Icons/" + f + ".png");
        screen.gearIcons = new[] { S("helmet"), S("goggles"), S("jacket"), S("gloves"), S("snowpants"), S("boots"), S("skis") };
        screen.iconShade = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Personal/Shaders/UIShadeTint.shader");
    });
}
