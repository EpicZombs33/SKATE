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
///   Big Hand     — hold 1 more card for the rest of the game (up to 7)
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

    public const int MaxHand = 7;

    bool expanded = false;

    void Start()
    {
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

        if (alive.Count == 0) { UIManager.Instance.UpdateStatus("No opponents left to peek at."); return; }
        int ti = alive[Random.Range(0, alive.Count)];
        Player target = players[ti];

        ShopInventory.UseConsumable("pu_peek");
        string cards = "";
        foreach (CardData c in target.hand.hand)
            cards += (cards.Length > 0 ? ", " : "") + c.cardName;
        if (cards.Length == 0) cards = "no cards!";
        UIManager.Instance.UpdateStatus("PEEK! Look at " + target.playerName + "'s hand");
        // show their hand in a bubble next to them, long enough to read
        if (TableJuice.Instance != null) TableJuice.Instance.SayFor(ti, cards, 5f);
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
    void OnActivated()
    {
        FeedbackManager.Instance?.PowerUpUsed();
        AchievementManager.Instance?.OnPowerUpUsed();
        DailyManager.Instance?.OnPowerUpUsed();
    }

    // ── Helpers ───────────────────────────────────────────────────
    bool Ready(string id)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.gameOver) return false;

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
    }

    void SetLabel(TMP_Text label, string name, string id)
    {
        if (label != null)
        {
            int n = ShopInventory.GetCount(id);
            // none left = dimmed tile text, so it's clear at a glance what you can use
            string c = n > 0 ? "#FFFFFF" : "#8A8FA0";
            label.text = "<color=" + c + ">" + name + "\n<size=80%>x" + n + "</size></color>";
        }
    }
}
