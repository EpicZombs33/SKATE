using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Displays the draw pile as a stacked visual with a card-count label.
/// During the player's turn, clicking the pile draws one card.
///
/// SCENE SETUP:
///   1. In your center play area, create a "DrawPile" GameObject.
///   2. Add a Button component to it (so the player can click it).
///   3. Add a child Image for the top card (topCard).
///   4. Optionally add 1–2 more Images behind/offset for a stack effect (stackLayers).
///      Tip: offset each layer by ~3–4px left and down in its RectTransform.
///   5. Add a TextMeshProUGUI for the card count (countText).
///   6. Attach this script to the DrawPile GameObject.
///   7. Assign topCard, stackLayers, and countText in the Inspector.
///   8. Wire the Button's OnClick → this.OnDrawPileClicked (or use the Start() auto-wire).
/// </summary>
public class DrawPileUI : MonoBehaviour
{
    public static DrawPileUI Instance;

    [Header("Card Visuals")]
    [Tooltip("The top face-down card image — always shown while pile > 0")]
    public GameObject topCard;

    [Tooltip("Offset cards behind the top for a physical stack feel (2–3 is plenty)")]
    public GameObject[] stackLayers;

    [Header("Count Label")]
    [Tooltip("TextMeshPro that shows the number of cards remaining")]
    public TextMeshProUGUI countText;

    // Stack layers appear when the pile is large enough to look like a real stack:
    // layer 0 at 5+ cards, layer 1 at 20+, layer 2 at 50+
    private static readonly int[] LAYER_THRESHOLDS = { 5, 20, 50 };

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // Auto-wire the Button if one is on this GameObject
        Button btn = GetComponent<Button>();
        if (btn != null)
            btn.onClick.AddListener(OnDrawPileClicked);
    }

    // Called when the player clicks the draw pile during their turn
    public void OnDrawPileClicked()
    {
        if (GameManager.Instance == null || GameManager.Instance.gameOver) return;
        if (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying) return;

        Player human = GameManager.Instance.players[0];
        if (GameManager.Instance.GetCurrentPlayer() != human) return;

        if (human.hand.hand.Count >= human.hand.maxHandSize)
        {
            UIManager.Instance.UpdateStatus("Your hand is already full! Click End Turn.");
            return;
        }

        GameManager.Instance.DrawCard(human);
        SoundManager.Instance?.PlayCardDraw();
        HandUIManager.Instance.RefreshHand();

        int stillNeeded = Mathf.Max(0, human.hand.maxHandSize - human.hand.hand.Count);
        if (stillNeeded > 0 && GameManager.Instance.DrawPileCount > 0)
            UIManager.Instance.UpdateStatus("Drew a card! Draw " + stillNeeded + " more, then click End Turn.");
        else
            UIManager.Instance.UpdateStatus("Hand full! Click End Turn when ready.");
    }

    /// <summary>
    /// Call this after every DrawCard() call and once after SetupGame().
    /// </summary>
    public void UpdateDrawPile(int remaining)
    {
        // Update count label
        if (countText != null)
            countText.text = remaining.ToString();

        // Hide the whole pile when it runs out
        if (topCard != null)
            topCard.SetActive(remaining > 0);

        // Progressive stack depth
        if (stackLayers != null)
        {
            for (int i = 0; i < stackLayers.Length; i++)
            {
                if (stackLayers[i] == null) continue;
                int threshold = (i < LAYER_THRESHOLDS.Length) ? LAYER_THRESHOLDS[i] : int.MaxValue;
                stackLayers[i].SetActive(remaining >= threshold);
            }
        }
    }
}
