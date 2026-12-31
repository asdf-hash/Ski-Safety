using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Sets the app's name (the one on the menu logo), the company, its Android / iOS id and its icon in the player settings: the default icon for every platform and Android's adaptive icon (background +
/// picture; this Unity offers no round, legacy or themed slots). The pictures are made by docs/icon-drafts/make_app_icon.py; after a
/// new export copy them to <see cref="Folder"/> and run the menu again.
/// </summary>
static class AppIconSetup
{
    const string Company = "Yuhao";
    const string GameName = "Ski Safety Adventure";
    /// <summary>The id both apps have in Firebase. Can never change once the app is in a store.</summary>
    const string AppId = "com.yuhao.skisafe";
    const string Folder = "Assets/Personal/Textures/Icon/";
    const string Tag = "[SkiSafe] icon: ";

    [MenuItem("Ski Safe/Set App Name and Icon")]
    public static void Apply()
    {
        var main = Load("icon-1024");
        var adaptive = new[] { Load("android-background-432"), Load("android-foreground-432") };
        if (main == null || adaptive.Any(t => t == null)) return;   // Load said which

        // these two also name the save folder on desktop / in the editor: copy the old one over when they change
        PlayerSettings.companyName = Company;
        PlayerSettings.productName = GameName;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AppId);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { main }, IconKind.Any);
        // kinds by name: no compile-time need for the Android module
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
        {
            string name = kind.ToString();
            if (!name.StartsWith("Adaptive")) continue;
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var icon in icons) icon.SetTextures(adaptive);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            Debug.Log(Tag + "Android " + name + ": " + icons.Length + " sizes");
        }
        AssetDatabase.SaveAssets();
        Debug.Log(Tag + "ok");
    }

    static Texture2D Load(string name)
    {
        string path = Folder + name + ".png";
        if (AssetImporter.GetAtPath(path) is TextureImporter ti &&
            (ti.mipmapEnabled || ti.npotScale != TextureImporterNPOTScale.None || ti.textureCompression != TextureImporterCompression.Uncompressed))
        {
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t == null) Debug.LogError(Tag + "missing " + path);
        return t;
    }
}
