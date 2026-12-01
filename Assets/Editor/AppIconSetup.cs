#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Tools > Set App Icon
/// Android adaptive icon (background + foreground layers, so the phone can shape it as a circle,
/// squircle or square without cutting anything off), plus the round and legacy icons for older phones.
/// Art: Assets/Sprites/Icon/app_icon_bg.png, app_icon_fg.png, app_icon_full.png (432 x 432 pixel art).
/// </summary>
public static class AppIconSetup
{
    const string Dir = "Assets/Sprites/Icon/";

    [MenuItem("Tools/Set App Icon")]
    static void Run()
    {
        Texture2D bg = Prep("app_icon_bg"), fg = Prep("app_icon_fg"), full = Prep("app_icon_full");
        if (bg == null || fg == null || full == null) { Debug.LogWarning("App Icon: missing pictures in " + Dir); return; }
        var target = NamedBuildTarget.Android;

        var adaptive = PlayerSettings.GetPlatformIcons(target, AndroidPlatformIconKind.Adaptive);
        foreach (var ic in adaptive) ic.SetTextures(bg, fg);           // layer 0 = background, 1 = foreground
        PlayerSettings.SetPlatformIcons(target, AndroidPlatformIconKind.Adaptive, adaptive);

        var round = PlayerSettings.GetPlatformIcons(target, AndroidPlatformIconKind.Round);
        foreach (var ic in round) ic.SetTexture(full);
        PlayerSettings.SetPlatformIcons(target, AndroidPlatformIconKind.Round, round);

        var legacy = PlayerSettings.GetPlatformIcons(target, AndroidPlatformIconKind.Legacy);
        foreach (var ic in legacy) ic.SetTexture(full);
        PlayerSettings.SetPlatformIcons(target, AndroidPlatformIconKind.Legacy, legacy);

        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);   // default icon
        AssetDatabase.SaveAssets();
        Debug.Log("App Icon set: adaptive " + adaptive.Length + ", round " + round.Length + ", legacy " + legacy.Length + " sizes. Build to see it on your phone.");
    }

    static Texture2D Prep(string name)
    {
        string path = Dir + name + ".png";
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Default;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
#endif
