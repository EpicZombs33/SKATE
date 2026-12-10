using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Displays a toast popup when an achievement is unlocked.
/// Notifications queue up so they never overlap.
///
/// SCENE SETUP:
///   1. Create a Panel in your Canvas called "AchievementPopup".
///      Suggested: anchor top-center, ~600x120px near the top of the screen.
///   2. Give the Panel a dark Image background.
///   3. Add a CanvasGroup component to the Panel.
///   4. Inside add three TMP texts:
///        titleText  — "Achievement Unlocked!"  small bold ~20pt
///        nameText   — achievement name          bold ~28pt gold color
///        descText   — description               normal ~18pt white
///   5. Attach this script to the Panel and wire up the fields.
///   6. Leave the Panel ACTIVE in the scene — visibility is controlled by
///      CanvasGroup alpha, NOT SetActive. SetActive(false) breaks coroutines.
/// </summary>
public class AchievementNotificationUI : MonoBehaviour
{
    public static AchievementNotificationUI Instance;

    [Header("Text Fields")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI descText;

    [Header("Visuals")]
    public CanvasGroup canvasGroup;

    [Tooltip("Seconds each notification stays fully visible")]
    public float displayTime = 3.0f;

    private Queue<(string name, string desc)> queue = new Queue<(string, string)>();
    private bool isShowing = false;

    void Awake()
    {
        Instance = this;
        // Hide visually via alpha — never deactivate the GameObject or coroutines break
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            // Invisible but still catching taps — it sat over the top half of the draw pile.
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
    }

    // The new pop-up (AchievementToast) handles everything now — this old panel just passes it on.
    public void Show(string achievementName, string description)
    {
        AchievementToast.Show(achievementName, description, 0);
    }

    IEnumerator ShowNext()
    {
        while (queue.Count > 0)
        {
            isShowing = true;
            var (aName, aDesc) = queue.Dequeue();

            if (titleText != null) titleText.text = "Achievement Unlocked!";
            if (nameText  != null) nameText.text  = aName;
            if (descText  != null) descText.text  = aDesc;

            yield return StartCoroutine(Fade(0f, 1f, 0.3f));
            yield return new WaitForSeconds(displayTime);
            yield return StartCoroutine(Fade(1f, 0f, 0.4f));

            yield return new WaitForSeconds(0.25f);
        }
        isShowing = false;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        if (canvasGroup == null) yield break;
        float elapsed = 0f;
        canvasGroup.alpha = from;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }
        canvasGroup.alpha = to;
    }
}
