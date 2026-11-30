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
    }

    void RefreshPanel(int cardCount, Transform area, List<GameObject> pool)
    {
        if (area == null || faceDownCardPrefab == null) return;

        foreach (GameObject obj in pool)
            if (obj != null) Destroy(obj);
        pool.Clear();

        for (int i = 0; i < cardCount; i++)
        {
            GameObject card = Instantiate(faceDownCardPrefab, area);
            pool.Add(card);
        }
    }
}
