using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Shows the discard pile — last played card face-up on top, offset stack layers behind it,
/// and a running count label.
///
/// SCENE SETUP:
///   1. Duplicate your DrawPile GameObject and rename it exactly "DiscardPile".
///   2. Remove DrawPileUI from it, attach this script instead.
///   3. Keep the stackLayers[] Images (the offset face-down cards behind the top).
///      Remove or repurpose the old "topCard" Image — the face-up card is spawned from cardPrefab.
///   4. Keep the countText TMP label.
///   5. Assign cardPrefab (same prefab as HandUIManager), stackLayers, and countText in Inspector.
///   6. Position it next to the draw pile. Add a "DISCARD" label above if you like.
/// </summary>
public class DiscardPileUI : MonoBehaviour
{
    public static DiscardPileUI Instance;

    [Header("Card Prefab (shows last played card face-up)")]
    public GameObject cardPrefab;
    public float topCardScale = 0.88f;   // how big the face-up card shows on the pile

    [Header("Stack Depth Visuals (face-down Images behind the top card)")]
    public GameObject[] stackLayers;

    [Header("Count Label")]
    public TMP_Text countText;

    private int discardCount = 0;
    private GameObject topCardInstance;

    // Stack layers appear progressively as more cards pile up
    private static readonly int[] LAYER_THRESHOLDS = { 2, 10, 30 };

    void Awake()
    {
        Instance = this;

        if (stackLayers != null)
            foreach (GameObject layer in stackLayers)
                if (layer != null) layer.SetActive(false);

        if (countText != null)
        {
            countText.text = "0";
            countText.transform.SetAsLastSibling();
        }
    }

    /// <summary>Call once per card discarded. Passing the CardData shows it face-up on top.</summary>
    /// <summary>After a reshuffle only the top card is left on the discard pile.</summary>
    public void SetCount(int count)
    {
        discardCount = Mathf.Max(0, count);
        if (countText != null) countText.text = discardCount.ToString();
        UpdateStackLayers();
    }

    public void AddToDiscard(CardData card, int amount = 1)
    {
        discardCount += amount;
        if (countText != null) countText.text = discardCount.ToString();
        ShowTopCard(card);
        UpdateStackLayers();
    }

    void ShowTopCard(CardData card)
    {
        if (cardPrefab == null) return;

        // Create the face-up card once, reuse it after
        if (topCardInstance == null)
        {
            topCardInstance = Instantiate(cardPrefab, transform);

            // Disable click — this is just a display
            Button btn = topCardInstance.GetComponent<Button>();
            if (btn != null) btn.enabled = false;

            // Center it on the pile
            RectTransform rt = topCardInstance.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin        = new Vector2(0.5f, 0.5f);
                rt.anchorMax        = new Vector2(0.5f, 0.5f);
                rt.pivot            = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;

                // Keep the prefab's real 148x220 layout so the bottom-anchored footer and
                // the top-anchored description don't collide — then scale down to fit the pile.
                // (Force-resizing to a shorter frame pulled the footer up into the description
                // and clipped the text.)
                rt.sizeDelta        = new Vector2(148f, 220f);
                rt.localScale       = new Vector3(topCardScale, topCardScale, 1f);
            }
        }

        CardDisplay display = topCardInstance.GetComponent<CardDisplay>();
        if (display != null) display.SetCard(card);

        // Keep count label rendered on top of the card
        if (countText != null)
            countText.transform.SetAsLastSibling();
    }

    void UpdateStackLayers()
    {
        // DISCARD label under the pile: "DISCARD 12"
        Transform lbl = transform.parent != null ? transform.parent.Find("PlayZoneLabel") : null;
        var lt = lbl != null ? lbl.GetComponent<TMPro.TMP_Text>() : null;
        if (lt != null) { lt.textWrappingMode = TMPro.TextWrappingModes.NoWrap; lt.text = "DISCARD  " + discardCount; }

        if (stackLayers == null) return;
        for (int i = 0; i < stackLayers.Length; i++)
        {
            if (stackLayers[i] == null) continue;
            int threshold = i < LAYER_THRESHOLDS.Length ? LAYER_THRESHOLDS[i] : int.MaxValue;
            stackLayers[i].SetActive(discardCount >= threshold);
        }
    }
}
