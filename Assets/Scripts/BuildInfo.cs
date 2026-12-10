using UnityEngine;

/// <summary>
/// The exact build the player is running, as one short string.
///
/// Application.version only gives the bundle version ("0.2.0"), which is identical
/// across every upload — so it can't tell code 7 from code 8. This reads the real
/// Android versionCode out of the installed package, which is the number Play Console
/// actually tracks. Shown in Settings and in the feedback email so a tester can read
/// the number back instead of you guessing from their screenshot.
/// </summary>
public static class BuildInfo
{
    static string cached;

    /// <summary>e.g. "0.2.0 (8)". In the editor, "0.2.0 (editor)".</summary>
    public static string Full => Application.version + " (" + VersionCode + ")";

    /// <summary>The Android versionCode as text, or "editor" / "?" when unavailable.</summary>
    public static string VersionCode
    {
        get
        {
            if (cached == null) cached = ReadVersionCode();
            return cached;
        }
    }

    static string ReadVersionCode()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player   = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var manager  = activity.Call<AndroidJavaObject>("getPackageManager"))
            {
                string pkg = activity.Call<string>("getPackageName");
                using (var info = manager.Call<AndroidJavaObject>("getPackageInfo", pkg, 0))
                    return info.Get<int>("versionCode").ToString();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("BuildInfo: couldn't read the version code — " + e.Message);
            return "?";
        }
#else
        return "editor";
#endif
    }
}
