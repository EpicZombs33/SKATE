using UnityEngine;

/// <summary>
/// The FEEDBACK button saved in the MainMenu and Game scenes (built by
/// Tools > Feedback Button - Add To This Scene). Tapping it opens the feedback email.
/// Hides itself when beta mode is off (BetaFeedbackButton.ShowButton = false).
/// </summary>
public class FeedbackButtonUI : MonoBehaviour
{
    void Awake()
    {
        if (!BetaFeedbackButton.ShowButton) gameObject.SetActive(false);
    }

    public void Open() => BetaFeedbackButton.OpenFeedback();
}
