using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Gives every closed-test player the exclusive OG Tester card back, once per install.
/// Rides on BetaFeedbackButton.ShowButton like BetaTokenGrant: switch that off for the public
/// launch and nobody new can get it. Testers who already have it keep it.
/// </summary>
public class OGTesterGrant : MonoBehaviour
{
    public const string ItemId = "back_og_tester";
    const string Key = "og_tester_grant_v1";

    static OGTesterGrant instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!BetaFeedbackButton.ShowButton) return;
        if (PlayerPrefs.GetInt(Key, 0) == 1) return;
        if (instance != null) return;

        var go = new GameObject("OGTesterGrant");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<OGTesterGrant>();
        instance.TryGrant(SceneManager.GetActiveScene());
    }

    void OnEnable()  { SceneManager.sceneLoaded += OnScene; }
    void OnDisable() { SceneManager.sceneLoaded -= OnScene; }

    void OnScene(Scene s, LoadSceneMode m) => TryGrant(s);

    void TryGrant(Scene s)
    {
        if (s.name != "MainMenu") return;
        if (PlayerPrefs.GetInt(Key, 0) == 1) { Destroy(gameObject); return; }
        StartCoroutine(Grant());
    }

    IEnumerator Grant()
    {
        // after the beta token banner, so the two don't stack
        yield return new WaitForSecondsRealtime(3.5f);
        if (PlayerPrefs.GetInt(Key, 0) == 1) { Destroy(gameObject); yield break; }

        PlayerPrefs.SetInt(Key, 1);
        PlayerPrefs.Save();
        ShopInventory.Give(ItemId);

        AchievementToast.Show("OG TESTER",
                              "Thanks for testing! Your exclusive card back is in the Shop under Backs.",
                              0,
                              "EXCLUSIVE!");
        Destroy(gameObject);
    }
}
