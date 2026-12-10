using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Moves the in-game corner buttons (PAUSE top-left, ACHIEVEMENTS top-right) further in from
/// the edges. They sat 16px from the corner, and phones with rounded screen corners or a
/// camera cut-out clipped them a little even inside the safe area. Sets itself up.
/// </summary>
public class CornerPadding : MonoBehaviour
{
    const float Margin = 40f;   // was 16

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        foreach (RectTransform rt in FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (rt.name == "InGameAchievementsButton") rt.anchoredPosition = new Vector2(-Margin, -Margin);
            else if (rt.name == "PauseButton" && rt.anchorMin == new Vector2(0f, 1f)) rt.anchoredPosition = new Vector2(Margin, -Margin);
        }
    }
}
