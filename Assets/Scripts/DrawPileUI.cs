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

    bool drawQueued;
    Vector3 pileBaseScale = Vector3.one;
    bool pileBaseCaptured;

    System.Collections.IEnumerator DrawWhenReady()
    {
        drawQueued = true;
        float waited = 0f;
        while (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying && waited < 8f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }
        drawQueued = false;
        if (TrickAnimationUI.Instance == null || !TrickAnimationUI.Instance.IsPlaying)
            OnDrawPileClicked();
    }

    // Gentle pulse on the pile whenever it's your turn and your hand is under 5 —
    // testers kept forgetting to draw.
    void Update()
    {
        if (topCard == null) return;
        Transform t = topCard.transform;
        if (!pileBaseCaptured) { pileBaseScale = t.localScale; pileBaseCaptured = true; }

        bool pulse = false;
        GameManager gm = GameManager.Instance;
        if (gm != null && !gm.gameOver && gm.players != null && gm.players.Count > 0 &&
            gm.GetCurrentPlayer() == gm.players[0] && !gm.players[0].isEliminated)
        {
            var h = gm.players[0].hand;
            var hm = HandUIManager.Instance;
            // only pulse when drawing is the next step (not while there's still a choice to make)
            bool drawIsNext = hm == null || hm.DrawPhaseStarted ||
                              (hm.DrawBlockReason() == null && !hm.CanStillPlaySomething());
            pulse = h.hand.Count < h.maxHandSize && gm.DrawPileCount > 0 && drawIsNext;
        }
        float k = pulse ? 1f + 0.07f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f)) : 1f;
        t.localScale = Vector3.Lerp(t.localScale, pileBaseScale * k, 0.3f);
    }

    // Called when the player clicks the draw pile during their turn
    public void OnDrawPileClicked()
    {
        if (GameManager.Instance == null || GameManager.Instance.gameOver) return;
        Player human = GameManager.Instance.players[0];
        if (GameManager.Instance.GetCurrentPlayer() != human) return;

        // A trick animation is still on screen (right after you play a card). Used to swallow
        // the tap silently, so the pile needed several taps. Remember it and draw as soon
        // as the animation ends.
        if (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying)
        {
            if (!drawQueued) StartCoroutine(DrawWhenReady());
            return;
        }

        if (human.hand.hand.Count >= human.hand.maxHandSize)
        {
            // At the start of a turn your hand is full too, so say what to do first instead.
            var hmFull = HandUIManager.Instance;
            string first = hmFull != null && !hmFull.DrawPhaseStarted ? hmFull.DrawBlockReason() : null;
            SoundManager.Instance?.PlayCardDenied();
            UIManager.Instance.UpdateStatus(first ?? "Your hand is already full! Click End Turn.");
            return;
        }

        // Drawing ends your plays for the turn. You can keep any cards you like,
        // but you can't draw before you've done what the turn requires.
        HandUIManager hm = HandUIManager.Instance;
        if (hm != null && !hm.DrawPhaseStarted)
        {
            string why = hm.DrawBlockReason();
            if (why != null)
            {
                SoundManager.Instance?.PlayCardDenied();
                UIManager.Instance.UpdateStatus(why);
                return;
            }
            if (hm.CanStillPlaySomething() && !hm.ConsumeDrawArm())
            {
                UIManager.Instance.UpdateStatus("You can still play a card. Drawing ends your plays this turn. Tap the pile again to draw.");
                return;
            }
            hm.BeginDrawPhase();
        }

        GameManager.Instance.DrawCard(human);
        SoundManager.Instance?.PlayCardDraw();
        JuiceFX.CardDrawn();
        HandUIManager.Instance.RefreshHand();

        int stillNeeded = Mathf.Max(0, human.hand.maxHandSize - human.hand.hand.Count);
        if (stillNeeded > 0 && GameManager.Instance.DrawPileCount > 0)
            UIManager.Instance.UpdateStatus("Drew a card! Draw " + stillNeeded + " more before ending your turn.");
        else
            UIManager.Instance.UpdateStatus("Hand full! Click End Turn when ready.");
    }

    /// <summary>
    /// Reshuffle moment: card backs fly from the discard pile to the draw pile, with a
    /// gold "RESHUFFLE!" popping over the deck. Called by GameManager when the pile runs out.
    /// </summary>
    public void PlayReshuffle(Vector3 fromWorld)
    {
        if (isActiveAndEnabled) StartCoroutine(ReshuffleRoutine(fromWorld));
    }

    System.Collections.IEnumerator ReshuffleRoutine(Vector3 fromWorld)
    {
        // don't cover a trick popup — wait until it's done
        while (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying) yield return null;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) yield break;
        Transform layer = canvas.rootCanvas.transform;
        ShopItem item = ShopInventory.GetEquipped(ShopCategory.CardBack);
        Sprite back = item != null ? Resources.Load<Sprite>("ShopPreviews/" + item.id) : null;
        RectTransform pileRt = topCard != null ? topCard.GetComponent<RectTransform>() : (RectTransform)transform;
        Vector2 size = pileRt.rect.size;
        float scale = pileRt.lossyScale.x / Mathf.Max(0.0001f, layer.lossyScale.x);
        Vector3 toWorld = pileRt.position;

        // gold RESHUFFLE! over the deck
        Transform lbl = transform.parent != null ? transform.parent.Find("PlayZoneLabel") : null;
        var src = lbl != null ? lbl.GetComponent<TMPro.TMP_Text>() : null;
        var txtGo = new GameObject("ReshuffleText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        txtGo.transform.SetParent(layer, false);
        var txt = txtGo.GetComponent<TMPro.TextMeshProUGUI>();
        if (src != null) txt.font = src.font;
        txt.text = "RESHUFFLE!"; txt.fontSize = 44; txt.color = new Color(1f, 0.8f, 0.16f);
        txt.alignment = TMPro.TextAlignmentOptions.Center; txt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        txt.raycastTarget = false; txt.outlineWidth = 0.2f; txt.outlineColor = new Color32(20, 20, 30, 255);
        var trt = (RectTransform)txtGo.transform; trt.sizeDelta = new Vector2(500, 70);
        trt.position = toWorld;

        // 6 card backs fly over, one after another
        const int n = 6; const float fly = 0.35f, gap = 0.08f;
        var cards = new RectTransform[n];
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("ReshuffleCard", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(layer, false);
            var img = go.GetComponent<UnityEngine.UI.Image>(); img.sprite = back; img.preserveAspect = true; img.raycastTarget = false;
            if (back == null) img.color = new Color(0.23f, 0.24f, 0.32f);
            var rt = (RectTransform)go.transform; rt.sizeDelta = size; rt.localScale = Vector3.one * scale;
            rt.position = fromWorld; go.SetActive(false);
            cards[i] = rt;
        }
        trt.SetAsLastSibling();
        float total = fly + gap * (n - 1) + 0.5f, t = 0f;
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            for (int i = 0; i < n; i++)
            {
                float k = Mathf.Clamp01((t - i * gap) / fly);
                if (k <= 0f) continue;
                if (cards[i] == null) continue;
                cards[i].gameObject.SetActive(k < 1f);
                float e = k * k * (3f - 2f * k);
                Vector3 p = Vector3.Lerp(fromWorld, toWorld, e);
                p += Vector3.up * Mathf.Sin(e * Mathf.PI) * size.y * 0.4f * cards[i].lossyScale.y;   // little arc
                cards[i].position = p;
                cards[i].localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-20f, 0f, e));
            }
            float pop = Mathf.Clamp01(t / 0.15f);
            trt.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, pop);
            txt.alpha = t > total - 0.3f ? Mathf.Clamp01((total - t) / 0.3f) : 1f;
            yield return null;
        }
        foreach (var c in cards) if (c != null) Destroy(c.gameObject);
        Destroy(txtGo);
    }

    /// <summary>An AI drawing cards: card backs fly from the deck to their seat.</summary>
    public void PlayDealTo(Vector3 toWorld, int count)
    {
        if (isActiveAndEnabled) StartCoroutine(DealRoutine(toWorld, Mathf.Clamp(count, 1, 3)));
    }

    System.Collections.IEnumerator DealRoutine(Vector3 toWorld, int n)
    {
        while (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying) yield return null;
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) yield break;
        Transform layer = canvas.rootCanvas.transform;
        ShopItem item = ShopInventory.GetEquipped(ShopCategory.CardBack);
        Sprite back = item != null ? Resources.Load<Sprite>("ShopPreviews/" + item.id) : null;
        RectTransform pileRt = topCard != null ? topCard.GetComponent<RectTransform>() : (RectTransform)transform;
        Vector2 size = pileRt.rect.size;
        float scale = pileRt.lossyScale.x / Mathf.Max(0.0001f, layer.lossyScale.x);
        Vector3 fromWorld = pileRt.position;
        const float fly = 0.3f, gap = 0.12f;
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("DealCard", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(layer, false);
            var img = go.GetComponent<UnityEngine.UI.Image>(); img.sprite = back; img.preserveAspect = true; img.raycastTarget = false;
            if (back == null) img.color = new Color(0.23f, 0.24f, 0.32f);
            var rt = (RectTransform)go.transform; rt.sizeDelta = size; rt.position = fromWorld;
            StartCoroutine(FlyOne(rt, fromWorld, toWorld, scale, fly));
            yield return new WaitForSecondsRealtime(gap);
        }
    }

    System.Collections.IEnumerator FlyOne(RectTransform rt, Vector3 from, Vector3 to, float scale, float time)
    {
        float t = 0f;
        while (t < 1f && rt != null)
        {
            t += Time.unscaledDeltaTime / time;
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            rt.position = Vector3.Lerp(from, to, e);
            rt.localScale = Vector3.one * scale * Mathf.Lerp(1f, 0.45f, e);   // shrinks into the little fan
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(0f, 25f, e));
            yield return null;
        }
        if (rt != null) Destroy(rt.gameObject);
    }

    /// <summary>
    /// Call this after every DrawCard() call and once after SetupGame().
    /// </summary>
    public void UpdateDrawPile(int remaining)
    {
        // Update count label
        if (countText != null)
            countText.text = remaining.ToString();
        // and the DRAW label under the pile: "DRAW 52"
        Transform lbl = transform.parent != null ? transform.parent.Find("PlayZoneLabel") : null;
        var lt = lbl != null ? lbl.GetComponent<TMPro.TMP_Text>() : null;
        if (lt != null) { lt.textWrappingMode = TMPro.TextWrappingModes.NoWrap; lt.text = "DRAW  " + remaining; }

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
