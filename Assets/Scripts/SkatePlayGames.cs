using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

/// <summary>
/// Google Play Games: quiet sign-in at launch, Ollie Run Endless best distance on the
/// "Ollie Run Best Distance" leaderboard (ids in Assets/GPGSIds.cs, made by Android Setup).
/// Only runs on an Android phone; in the editor it does nothing (the button shows a note).
/// </summary>
public static class SkatePlayGames
{
    static bool signedIn;
    const string KeyPosted = "gpgs_best_posted";

    public static bool SignedIn => signedIn;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            PlayGamesPlatform.Activate();
            PlayGamesPlatform.Instance.Authenticate(OnSignIn);
        }
        catch (System.Exception e) { Debug.LogWarning("Play Games sign-in failed to start: " + e.Message); }
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static void OnSignIn(SignInStatus status)
    {
        signedIn = status == SignInStatus.Success;
        Debug.Log("Play Games sign-in: " + status);
        if (signedIn) PostSavedBest();
    }
#endif

    // best Endless distance already saved on the phone (before sign-in or before this update)
    static void PostSavedBest()
    {
        int best = PlayerPrefs.GetInt("or_best", 0);
        if (best > 0 && best > PlayerPrefs.GetInt(KeyPosted, 0)) ReportDistance(best);
    }

    /// <summary>Post an Endless distance in meters. Google keeps each player's best.</summary>
    public static void ReportDistance(int meters)
    {
        if (meters <= 0) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!signedIn) return;
        PlayGamesPlatform.Instance.ReportScore(meters, GPGSIds.leaderboard_ollie_run_best_distance, ok =>
        {
            if (ok && meters > PlayerPrefs.GetInt(KeyPosted, 0)) { PlayerPrefs.SetInt(KeyPosted, meters); PlayerPrefs.Save(); }
            if (ok) AchievementManager.Grant("on_the_board");
        });
#endif
    }

    /// <summary>Opens Google's leaderboard screen (signs in first if needed). Returns false in the editor.</summary>
    public static bool ShowLeaderboard()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (signedIn) { PlayGamesPlatform.Instance.ShowLeaderboardUI(GPGSIds.leaderboard_ollie_run_best_distance); return true; }
        PlayGamesPlatform.Instance.ManuallyAuthenticate(status =>
        {
            signedIn = status == SignInStatus.Success;
            if (signedIn) { PostSavedBest(); PlayGamesPlatform.Instance.ShowLeaderboardUI(GPGSIds.leaderboard_ollie_run_best_distance); }
        });
        return true;
#else
        return false;
#endif
    }
}
