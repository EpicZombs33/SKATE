using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Displays face-down card visuals for all 3 AI players.
///
/// SCENE SETUP:
///   1. Create an empty GameObject called "AIHandUI" and attach this script.
///   2. In each AI panel, create a child GameObject to hold the cards
///      (e.g. "AI1Panel/CardArea", "AI2Panel/CardArea", "AI3Panel/CardArea").
///      - AI1Panel (top)   → use Horizontal Layout Group on CardArea
///      - AI2Panel (left)  → use Vertical Layout Group on CardArea
///      - AI3Panel (right) → use Vertical Layout Group on CardArea
///   3. Create a FaceDownCard prefab: UI Image with the card-back sprite.
///      Do NOT add CardDisplay or a click handler to this prefab.
///   4. Assign ai1/2/3CardArea and faceDownCardPrefab in the Inspector.
/// </summary>
public class AIHandUI : MonoBehaviour
{
    public static AIHandUI Instance;

    [Header("Card Area Transforms (assign the layout group parent in each AI panel)")]
    [Tooltip("AI 1 top panel — Horizontal Layout Group recommended")]
    public Transform ai1CardArea;

    [Tooltip("AI 2 left panel — Vertical Layout Group recommended")]
    public Transform ai2CardArea;

    [Tooltip("AI 3 right panel — Vertical Layout Group recommended")]
    public Transform ai3CardArea;

    [Header("Prefab")]
    [Tooltip("A simple face-down card UI prefab (Image only, no click handler)")]
    public GameObject faceDownCardPrefab;

    [Header("Seat look (set up by Tools > Game Screen - 4 AI Seats)")]
    public bool fanMode = false;                          // fan the cards out behind the avatar
    public Vector2 fanCardSize = new Vector2(96, 136);    // 12 x 17 art pixels
    public TMPro.TMP_Text[] countTexts = new TMPro.TMP_Text[3];   // red bubble numbers (AI 1, 2, 3)

    // Internal pools — we reuse these to avoid constant Destroy/Instantiate churn
    private List<GameObject> ai1Pool = new List<GameObject>();
    private List<GameObject> ai2Pool = new List<GameObject>();
    private List<GameObject> ai3Pool = new List<GameObject>();

    void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// Call this whenever any AI hand changes:
    /// after SetupGame, after DrawCard, and at the end of EndTurn.
    /// </summary>
    public void RefreshAIHands()
    {
        var players = GameManager.Instance.players;

        if (players.Count > 1)
            RefreshPanel(players[1].hand.hand.Count, ai1CardArea, ai1Pool);
        if (players.Count > 2)
            RefreshPanel(players[2].hand.hand.Count, ai2CardArea, ai2Pool);
        if (players.Count > 3)
            RefreshPanel(players[3].hand.hand.Count, ai3CardArea, ai3Pool);

        // the red bubble shows every card they hold (regular hand + special cards)
        if (countTexts != null)
            for (int i = 0; i < countTexts.Length; i++)
                if (countTexts[i] != null && players.Count > i + 1)
                    countTexts[i].text = (players[i + 1].hand.hand.Count + players[i + 1].specialHand.hand.Count).ToString();
    }

    /// <summary>The fanned-card area for a player index (1-3), or null.</summary>
    public Transform AreaOf(int playerIndex)
    {
        switch (playerIndex) { case 1: return ai1CardArea; case 2: return ai2CardArea; case 3: return ai3CardArea; }
        return null;
    }

    void RefreshPanel(int cardCount, Transform area, List<GameObject> pool)
    {
        if (area == null || faceDownCardPrefab == null) return;

        foreach (GameObject obj in pool)
            if (obj != null) Destroy(obj);
        pool.Clear();

        Sprite back = fanMode ? CardBackArt() : null;
        for (int i = 0; i < cardCount; i++)
        {
            GameObject card = Instantiate(faceDownCardPrefab, area);
            pool.Add(card);
            if (fanMode) FanCard(card, i, cardCount, back);
        }
    }

    // Places one face-down card in a small fan behind the avatar (like holding cards).
    void FanCard(GameObject card, int i, int count, Sprite back)
    {
        var rt = (RectTransform)card.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = fanCardSize;
        float j = i - (count - 1) / 2f;
        rt.anchoredPosition = new Vector2(j * 32f, 16f - Mathf.Abs(j) * 8f);   // 4 px apart, edges dip 1 px
        rt.localRotation = Quaternion.Euler(0, 0, -j * 18f);
        var img = card.GetComponent<UnityEngine.UI.Image>();
        if (img != null && back != null) { img.sprite = back; img.color = Color.white; img.preserveAspect = true; }
        var le = card.GetComponent<UnityEngine.UI.LayoutElement>();
        if (le != null) le.ignoreLayout = true;
    }

    // The player's equipped card back art (Resources/ShopPreviews/<card back id>).
    Sprite CardBackArt()
    {
        ShopItem item = ShopInventory.GetEquipped(ShopCategory.CardBack);
        return item != null ? Resources.Load<Sprite>("ShopPreviews/" + item.id) : null;
    }
}
