using UnityEngine;
using TMPro;

/// <summary>
/// In-game power-up bar logic. Each button calls one of the Use* methods, which
/// checks it's the human's turn, consumes one from the shop stash, and applies it.
/// The bar labels show live counts.
///
///   Extra Draw   — draw one bonus card now
///   Hand Reroll  — discard your hand and draw a fresh 5
///   Peek         — reveal a random opponent's hand
///   Skip Turn    — the next player loses their turn
///   Letter Shield— blocks the next letter you'd receive
///   Big Hand     — hold 1 more card for the rest of the game
///
/// LIMITS: only 1 power-up per turn. Per game: Big Hand x1, Shield x2, Skip x2, Reroll x2
/// (Extra Draw and Peek: no game cap). Extra Draw can only take you 1 card past your hand
/// limit, and a hand never goes over 7 cards.
/// </summary>
public class PowerUpManager : MonoBehaviour
{
    [Header("Fold / unfold (assigned by the builder)")]
    public GameObject powerUpsPanel;   // the grid of 5 buttons — shown/hidden by the toggle
    public TMP_Text   toggleLabel;     // text on the toggle button

    [Header("Button count labels (assigned by the builder)")]
    public TMP_Text drawLabel;
    public TMP_Text rerollLabel;
    public TMP_Text peekLabel;
    public TMP_Text skipLabel;
    public TMP_Text shieldLabel;
    public TMP_Text bigHandLabel;

    public const int MaxHand = 6;          // Big Hand can raise the hand limit to this
    public const int AbsoluteMaxCards = 7; // nothing can put more than this in your hand

    // uses allowed per game (missing = no game cap)
    static readonly System.Collections.Generic.Dictionary<string, int> GameCap =
        new System.Collections.Generic.Dictionary<string, int>
        { { "pu_hand", 1 }, { "pu_shield", 2 }, { "pu_skip", 2 }, { "pu_reroll", 2 }, { "pu_wax", 2 } };
    readonly System.Collections.Generic.Dictionary<string, int> usedThisGame =
        new System.Collections.Generic.Dictionary<string, int>();
    bool usedThisTurn;
    bool wasMyTurn;
    string pendingId;   // the power-up that passed Ready() and is being used right now

    // reset "1 per turn" each time your turn starts
    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.players == null || gm.players.Count == 0) return;
        bool mine = !gm.gameOver && gm.GetCurrentPlayer() == gm.players[0];
        if (mine && !wasMyTurn) { usedThisTurn = false; RefreshBar(); }
        if (!mine && wasMyTurn) RefreshBar();
        wasMyTurn = mine;
    }

    int Used(string id) => usedThisGame.TryGetValue(id, out int n) ? n : 0;
    bool CapReached(string id) => GameCap.TryGetValue(id, out int cap) && Used(id) >= cap;

    bool expanded = false;

    void Start()
    {
        BuildWaxButton();
        if (powerUpsPanel != null) powerUpsPanel.SetActive(false); // start folded
        UpdateToggleLabel();
        RefreshBar();
    }

    void OnEnable()    { ShopInventory.OnChanged += RefreshBar; }
    void OnDisable()   { ShopInventory.OnChanged -= RefreshBar; }

    // ── Fold / unfold ─────────────────────────────────────────────
    public void Toggle()
    {
        expanded = !expanded;
        if (powerUpsPanel != null) powerUpsPanel.SetActive(expanded);
        UpdateToggleLabel();
        if (expanded) RefreshBar();
    }

    void UpdateToggleLabel()
    {
        if (toggleLabel != null)
            toggleLabel.text = expanded ? "POWER-UPS  -" : "POWER-UPS  +";
    }

    // ── Button handlers ───────────────────────────────────────────
    public void UseExtraDraw()
    {
        if (!Ready("pu_draw")) return;
        if (GameManager.Instance.DrawPileCount == 0) { UIManager.Instance.UpdateStatus("The draw pile is empty — no cards to draw."); return; }
        Player me = GameManager.Instance.players[0];
        int limit = Mathf.Min(me.hand.maxHandSize + 1, AbsoluteMaxCards);
        if (me.hand.hand.Count >= limit) { UIManager.Instance.UpdateStatus("Your hand is too full for an Extra Draw — play a card first."); return; }
        ShopInventory.UseConsumable("pu_draw");
        Player human = GameManager.Instance.players[0];
        GameManager.Instance.DrawCard(human);
        HandUIManager.Instance.RefreshHand();
        UIManager.Instance.UpdateStatus("Extra Draw! Drew a bonus card.");
        RefreshBar();
        OnActivated();
    }

    public void UseReroll()
    {
        if (!Ready("pu_reroll")) return;
        Player human = GameManager.Instance.players[0];
        if (GameManager.Instance.DrawPileCount == 0) { UIManager.Instance.UpdateStatus("The draw pile is empty — nothing to reroll into."); return; }
        ShopInventory.UseConsumable("pu_reroll");
        // old cards go back to the bottom of the pile (they stay in the game), then draw a fresh hand
        var old = new System.Collections.Generic.List<CardData>(human.hand.hand);
        human.hand.hand.Clear();
        for (int i = 0; i < human.hand.maxHandSize && GameManager.Instance.DrawPileCount > 0; i++)
            GameManager.Instance.DrawCard(human);
        GameManager.Instance.ReturnToDrawPile(old);
        HandUIManager.Instance.RefreshHand();
        UIManager.Instance.UpdateStatus("Hand Reroll! Fresh cards.");
        RefreshBar();
        OnActivated();
    }

    public void UsePeek()
    {
        if (!Ready("pu_peek")) return;

        // a random opponent who's still in
        var players = GameManager.Instance.players;
        var alive = new System.Collections.Generic.List<int>();
        for (int i = 1; i < players.Count; i++)
            if (!players[i].isEliminated) alive.Add(i);

        if (alive.Count == 0) { pendingId = null; UIManager.Instance.UpdateStatus("No opponents left to peek at."); return; }
        if (alive.Count > 1)
        {
            var choices = new System.Collections.Generic.List<Player>();
            foreach (int a in alive) choices.Add(players[a]);
            string id = pendingId;
            Transform anchor = UIManager.Instance != null && UIManager.Instance.statusText != null
                             ? UIManager.Instance.statusText.transform : transform;   // the game's main canvas
            bool shown = SwapPicker.Show(anchor, choices,
                p => { pendingId = id; DoPeek(players.IndexOf(p)); },
                () => { pendingId = null; },
                "WHO DO YOU PEEK AT?", "See every card in their hand.");
            if (shown) return;
        }
        DoPeek(alive[Random.Range(0, alive.Count)]);
    }

    void DoPeek(int ti)
    {
        var players = GameManager.Instance.players;
        if (ti < 0 || ti >= players.Count) { pendingId = null; return; }
        Player target = players[ti];

        ShopInventory.UseConsumable("pu_peek");
        string cards = "";
        foreach (CardData c in target.hand.hand)
            cards += (cards.Length > 0 ? ", " : "") + c.cardName;
        if (cards.Length == 0) cards = "no cards!";
        UIManager.Instance.UpdateStatus("PEEK! Look at " + target.playerName + "'s hand");
        // show their hand in a bubble next to them -- stays up for the rest of this
        // turn (GameManager.EndTurn clears it) instead of a timer, so it can't vanish
        // before the player's had a chance to read it.
        if (TableJuice.Instance != null) TableJuice.Instance.SayUntilCleared(ti, cards);
        else UIManager.Instance.UpdateStatus(target.playerName + ": " + cards);
        RefreshBar();
        OnActivated();
    }

    public void UseSkip()
    {
        if (!Ready("pu_skip")) return;
        ShopInventory.UseConsumable("pu_skip");
        GameManager.Instance.AddSkip(1);
        UIManager.Instance.UpdateStatus("Skip Turn armed — the next player loses their turn!");
        RefreshBar();
        OnActivated();
    }

    // ── Board Wax: +15% landing chance on your next 3 tricks ─────
    TMP_Text waxLabel;

    // A copy of the SHIELD button added as a 7th tile; the panel grows by one row (it grows upward).
    void BuildWaxButton()
    {
        if (powerUpsPanel == null || shieldLabel == null || waxLabel != null) return;
        Transform src = shieldLabel.transform.parent;
        if (src == null) return;
        GameObject go = Instantiate(src.gameObject, powerUpsPanel.transform);
        go.name = "WaxButton";
        var b = go.GetComponent<UnityEngine.UI.Button>();
        if (b != null)
        {
            b.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            b.onClick.AddListener(UseWax);
        }
        waxLabel = go.GetComponentInChildren<TMP_Text>(true);
        var grid = powerUpsPanel.GetComponent<UnityEngine.UI.GridLayoutGroup>();
        var rt = (RectTransform)powerUpsPanel.transform;
        if (grid != null) rt.sizeDelta += new Vector2(0f, grid.cellSize.y + grid.spacing.y);
    }

    public void UseWax()
    {
        if (!Ready("pu_wax")) return;
        ShopInventory.UseConsumable("pu_wax");
        Player you = GameManager.Instance.players[0];
        you.waxCharges += LandingChance.WaxTricks;
        UIManager.Instance.UpdateStatus("Board Wax! +" + LandingChance.WaxBonus + "% to land your next " + LandingChance.WaxTricks + " tricks.");
        AchievementManager.Instance?.OnWaxUsed();
        DailyManager.Instance?.OnWaxUsed();
        if (HandUIManager.Instance != null) HandUIManager.Instance.RefreshHand();   // cards show the new %
        RefreshBar();
        OnActivated();
    }

    public void UseShield()
    {
        if (!Ready("pu_shield")) return;
        ShopInventory.UseConsumable("pu_shield");
        GameManager.Instance.players[0].shieldCharges++;
        UIManager.Instance.UpdateStatus("Letter Shield up — your next letter is blocked!");
        RefreshBar();
        OnActivated();
    }

    public void UseBigHand()
    {
        if (!Ready("pu_hand")) return;
        Player human = GameManager.Instance.players[0];
        if (human.hand.maxHandSize >= MaxHand)
        {
            UIManager.Instance.UpdateStatus("Your hand is already as big as it gets (" + MaxHand + " cards)!");
            return;
        }
        ShopInventory.UseConsumable("pu_hand");
        human.hand.maxHandSize++;
        UIManager.Instance.UpdateStatus("Big Hand! You can hold " + human.hand.maxHandSize + " cards now — tap the draw pile.");
        HandUIManager.Instance.RefreshHand();
        RefreshBar();
        OnActivated();
    }

    // ── Shared hook after any power-up activates ─────────────────
    static string PopLabel(string id)
    {
        switch (id)
        {
            case "pu_draw":   return "EXTRA DRAW!";
            case "pu_reroll": return "HAND REROLL!";
            case "pu_peek":   return "PEEK!";
            case "pu_skip":   return "SKIP TURN!";
            case "pu_shield": return "SHIELD UP!";
            case "pu_hand":   return "BIG HAND!";
            case "pu_wax":    return "BOARD WAX!";
        }
        return "POWER-UP!";
    }

    string lastUsedId;

    void OnActivated()
    {
        lastUsedId = pendingId;
        if (pendingId != null && TableJuice.Instance != null) TableJuice.Instance.PowerUpPop(0, pendingId, PopLabel(pendingId));
        if (pendingId != null) { usedThisGame[pendingId] = Used(pendingId) + 1; pendingId = null; }
        usedThisTurn = true;
        if (lastUsedId != null) GameAnalytics.PowerUpUsed(lastUsedId);
        SoundManager.Instance?.PlayPowerUp();
        JuiceFX.PowerUp();
        RefreshBar();
        FeedbackManager.Instance?.PowerUpUsed();
        AchievementManager.Instance?.OnPowerUpUsed();
        DailyManager.Instance?.OnPowerUpUsed();
    }

    // ── Helpers ───────────────────────────────────────────────────
    bool Ready(string id)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.gameOver) return false;
        if (TourData.IsActive && TourData.Active.noPowerUps)
        {
            UIManager.Instance?.UpdateStatus("No power-ups allowed on this Tour level!");
            return false;
        }

        if (gm.GetCurrentPlayer() != gm.players[0])
        {
            UIManager.Instance?.UpdateStatus("Power-ups can only be used on your turn.");
            return false;
        }
        if (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying)
            return false;

        if (ShopInventory.GetCount(id) <= 0)
        {
            UIManager.Instance?.UpdateStatus("You don't have that power-up — buy it in the shop.");
            return false;
        }
        if (usedThisTurn)
        {
            UIManager.Instance?.UpdateStatus("Only 1 power-up per turn!");
            return false;
        }
        if (CapReached(id))
        {
            int cap = GameCap[id];
            UIManager.Instance?.UpdateStatus("You can only use that " + (cap == 1 ? "once" : cap + " times") + " per game.");
            return false;
        }
        pendingId = id;
        return true;
    }

    public void RefreshBar()
    {
        SetLabel(drawLabel,   "DRAW",   "pu_draw");
        SetLabel(rerollLabel, "REROLL", "pu_reroll");
        SetLabel(peekLabel,   "PEEK",   "pu_peek");
        SetLabel(skipLabel,   "SKIP",   "pu_skip");
        SetLabel(shieldLabel, "SHIELD", "pu_shield");
        SetLabel(bigHandLabel, "BIG HAND", "pu_hand");
        SetLabel(waxLabel, "WAX", "pu_wax");
    }

    void SetLabel(TMP_Text label, string name, string id)
    {
        if (label != null)
        {
            int n = ShopInventory.GetCount(id);
            bool blocked = usedThisTurn || CapReached(id);
            // none left or can't use right now = dimmed tile text, so it's clear at a glance what you can use
            string c = n > 0 && !blocked ? "#FFFFFF" : "#8A8FA0";
            string count = CapReached(id) ? "used" : "x" + n;
            label.text = "<color=" + c + ">" + name + "\n<size=80%>" + count + "</size></color>";
        }
    }
}
