using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Animates a card flying from its played position to the center of the screen.
/// Fire-and-forget — game logic continues while the animation plays.
///
/// SCENE SETUP:
///   1. Add an empty GameObject to the scene called "CardAnimator".
///   2. Attach this script.
///   3. Assign cardPrefab (same prefab used for hand cards).
///   4. Assign destination — drag the PlayZone panel's RectTransform in.
///      If left empty, the card flies to the center of the screen.
/// </summary>
public class CardAnimator : MonoBehaviour
{
    public static CardAnimator Instance;

    [Header("References")]
    public GameObject     cardPrefab;
    public RectTransform  destination;  // Assign your DiscardPile RectTransform here

    [Header("Timing")]
    public float travelTime = 0.35f;
    public float holdTime   = 0.40f;
    public float fadeTime   = 0.25f;

    Canvas rootCanvas;

    void Awake()
    {
        Instance = this;

        // Find the root canvas — CardAnimator may not live inside the Canvas hierarchy
        Canvas[] all = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas c in all)
            if (c.isRootCanvas) { rootCanvas = c; break; }

        // Always target the DiscardPile by name so the Inspector assignment can't override it
        GameObject dp = GameObject.Find("DiscardPile");
        if (dp != null) destination = dp.GetComponent<RectTransform>();
    }

    // Call this right before processing a card play.
    // startWorldPos = the card's transform.position in world/screen space.
    public void PlayCard(CardData card, Vector3 startWorldPos)
    {
        if (cardPrefab == null || rootCanvas == null) return;
        StartCoroutine(Animate(card, startWorldPos));
    }

    // Returns an approximate screen position for each AI player's hand area.
    public Vector3 GetAIStartPosition(int playerIndex)
    {
        float w = Screen.width;
        float h = Screen.height;
        switch (playerIndex)
        {
            case 1: return new Vector3(w * 0.50f, h * 0.88f, 0f); // AI 1 — top center
            case 2: return new Vector3(w * 0.05f, h * 0.55f, 0f); // AI 2 — left
            case 3: return new Vector3(w * 0.95f, h * 0.55f, 0f); // AI 3 — right
            default: return new Vector3(w * 0.50f, h * 0.50f, 0f);
        }
    }

    IEnumerator Animate(CardData card, Vector3 startWorldPos)
    {
        // Spawn a visual copy at the canvas root so it renders above everything
        GameObject copy = Instantiate(cardPrefab, rootCanvas.transform);
        copy.name = "_CardAnimCopy";

        CardDisplay display = copy.GetComponent<CardDisplay>();
        if (display != null) display.SetCard(card);

        // Disable button so the flying copy can't be clicked
        Button btn = copy.GetComponent<Button>();
        if (btn != null) btn.interactable = false;

        // CanvasGroup lets us fade the copy out at the end
        CanvasGroup cg = copy.GetComponent<CanvasGroup>();
        if (cg == null) cg = copy.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.alpha = 1f;

        RectTransform rt = copy.GetComponent<RectTransform>();
        rt.position = startWorldPos;

        Vector3 endPos = destination != null
            ? destination.position
            : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);

        Vector3 scaleFrom = Vector3.one * 0.85f;
        Vector3 scaleTo   = Vector3.one * 1.30f;
        rt.localScale = scaleFrom;

        // Travel + scale up — ease-out cubic so it decelerates nicely
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / travelTime;
            float ease = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            rt.position   = Vector3.Lerp(startWorldPos, endPos, ease);
            rt.localScale = Vector3.Lerp(scaleFrom, scaleTo, ease);
            yield return null;
        }
        rt.position   = endPos;
        rt.localScale = scaleTo;

        // Hold so the player can see what was played
        yield return new WaitForSeconds(holdTime);

        // Fade out
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / fadeTime;
            cg.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(t));
            yield return null;
        }

        Destroy(copy);
    }
}
