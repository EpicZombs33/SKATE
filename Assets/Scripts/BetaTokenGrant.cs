using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// One-time Skate Token grant for beta testers, so they can actually try the shop instead of
/// grinding for a week first.
///
/// Rides on BetaFeedbackButton.ShowButton — the same flag that shows the FEEDBACK button. Set that
/// to false for the public launch and this grant switches off with it, so it can never reach real
/// players. Granted once per install (PlayerPrefs), on the first MainMenu load.
/// </summary>
public class BetaTokenGrant : MonoBehaviour
{
    public const int  Amount = 300;   // was 1500 (testers who already got it keep it)
    const string Key = "beta_token_grant_v1";

    static BetaTokenGrant instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!BetaFeedbackButton.ShowButton) return;          // public launch: nothing to do
        if (PlayerPrefs.GetInt(Key, 0) == 1) return;         // already granted on this install
        if (instance != null) return;

        var go = new GameObject("BetaTokenGrant");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<BetaTokenGrant>();
        instance.TryGrant(SceneManager.GetActiveScene());
    }

    void OnEnable()  { SceneManager.sceneLoaded += OnScene; }
    void OnDisable() { SceneManager.sceneLoaded -= OnScene; }

    void OnScene(Scene s, LoadSceneMode m) => TryGrant(s);

    void TryGrant(Scene s)
    {
        if (s.name != "MainMenu") return;                    // show it on the menu, not mid-game
        if (PlayerPrefs.GetInt(Key, 0) == 1) { Destroy(gameObject); return; }
        StartCoroutine(Grant());
    }

    IEnumerator Grant()
    {
        // let the menu settle (and the toast canvas boot) before dropping the banner
        yield return new WaitForSecondsRealtime(1.2f);
        if (PlayerPrefs.GetInt(Key, 0) == 1) { Destroy(gameObject); yield break; }

        PlayerPrefs.SetInt(Key, 1);
        PlayerPrefs.Save();
        Economy.Add(Amount);

        AchievementToast.Show("BETA TESTER",
                              "Thanks for testing! Spend these in the SHOP.",
                              Amount,
                              "WELCOME!");

        Destroy(gameObject);
    }
}
