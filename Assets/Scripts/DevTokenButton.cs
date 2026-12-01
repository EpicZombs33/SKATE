using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// "+1000" token button for testing on YOUR phone only.
/// It only exists in Development Builds installed on a phone (Build Settings ->
/// Development Build checked). It is not in the editor, and it's completely left out
/// of real builds, so beta testers and players can never see it.
/// Shows in the top left corner of the main menu.
/// </summary>
public class DevTokenButton : MonoBehaviour
{
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
    static DevTokenButton instance;
    GameObject holder;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("DevTokenButton");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DevTokenButton>();
        SceneManager.sceneLoaded += (s, m) => instance.Refresh();
        instance.Refresh();
    }

    void Refresh()
    {
        if (holder == null)
        {
            // ride on the feedback button's canvas + safe area if it's there
            var fb = FindAnyObjectByType<BetaFeedbackButton>();
            RectTransform safe = fb != null ? (RectTransform)fb.transform.Find("Safe") : null;
            if (safe == null) return;
            var rt = BetaFeedbackButton.MakeButton(safe, "+1000 DEV", new Color32(0xC0, 0x39, 0x2B, 235),
                                                    () => Economy.Add(1000));
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(16, -16);
            BetaFeedbackButton.CopyGameFont(fb.gameObject);
            BetaFeedbackButton.CopyTileArt(fb.gameObject);
            holder = rt.gameObject;
        }
        holder.SetActive(SceneManager.GetActiveScene().name == "MainMenu");
    }

    void Start() { Refresh(); }
#endif
}
