using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Manages the human player's hand UI: spawns a card object per held card (with hover
/// + drag handlers), and validates/resolves what happens when the player plays one
/// (OnCardSelected). Enforces the turn rules from the player's side — one main card +
/// an optional Recovery per turn, matching active tricks, drawing back to 5, etc.
/// </summary>
public class HandUIManager : MonoBehaviour
{
    public static HandUIManager Instance;
    public GameObject cardPrefab;
    public Transform handPanel;

    private Player humanPlayer;
    private List<GameObject> cardObjects = new List<GameObject>();

    // Track what the player has done this turn so we allow Recovery + one main card
    bool recoveryPlayedThisTurn = false;
    bool mainCardPlayedThisTurn = false;
    bool letterTakenThisTurn    = false;
    // Break the Law is a free counter: it lifts a Police block without using up your
    // card for the turn. Tracked separately so End Turn still works if you counter
    // and then have nothing playable left.
    bool counterPlayedThisTurn  = false;

    // True from the instant a play is accepted until the hand UI rebuilds.
    // Blocks a second play from firing on a stale card during that window
    // (rapid drag/tap before RefreshHand runs) — the bug that let the same
    // card be "played" twice and reappear in hand.
    bool isResolvingPlay = false;

    // Drawing ends your plays for the turn (you can still keep any cards you want —
    // just draw when you're done). drawArmed = first tap on the pile while something
    // was still playable showed a warning; the second tap draws.
    bool drawPhaseStarted = false;
    bool drawArmed        = false;
    public bool DrawPhaseStarted => drawPhaseStarted;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        Invoke("InitHand", 0.1f);
    }

    void InitHand()
    {
        humanPlayer = GameManager.Instance.players[0];
        RefreshHand();
    }

    // Called by UIManager when the player's turn begins
    public void StartPlayerTurn()
    {
        recoveryPlayedThisTurn = false;
        mainCardPlayedThisTurn = false;
        letterTakenThisTurn    = false;
        counterPlayedThisTurn  = false;
        drawPhaseStarted       = false;
        drawArmed              = false;
        RefreshHand();
    }

    // ── Drawing rules (used by DrawPileUI) ───────────────────────────────

    /// <summary>Why the player may not draw yet, or null if drawing is allowed.
    /// Mirrors End Turn's rules, so drawing can never leave the turn stuck.</summary>
    public string DrawBlockReason()
    {
        if (humanPlayer == null) humanPlayer = GameManager.Instance.players[0];
        TurnManager tm = GameManager.Instance.turnManager;
        CardData lastTrick = tm.GetLastTrickPlayed();
        if (lastTrick != null && !mainCardPlayedThisTurn && !letterTakenThisTurn)
            return "Match the " + lastTrick.cardName + " or take a letter before you draw.";
        bool blocked = tm.IsNextPlayerBlocked();
        if (!blocked && !mainCardPlayedThisTurn && !letterTakenThisTurn &&
            !recoveryPlayedThisTurn && !counterPlayedThisTurn && CanStillPlaySomething())
            return "Play a card before you draw.";
        return null;
    }

    /// <summary>True if any card in either hand could still be played right now.</summary>
    public bool CanStillPlaySomething()
    {
        if (humanPlayer == null) humanPlayer = GameManager.Instance.players[0];
        if (drawPhaseStarted) return false;
        foreach (CardData c in humanPlayer.hand.hand)        if (IsCardUsable(c)) return true;
        foreach (CardData c in humanPlayer.specialHand.hand) if (IsCardUsable(c)) return true;
        return false;
    }

    /// <summary>First call arms the warning and returns false; the next call returns true.</summary>
    public bool ConsumeDrawArm()
    {
        if (drawArmed) return true;
        drawArmed = true;
        return false;
    }

    /// <summary>The player started drawing: no more plays this turn.</summary>
    public void BeginDrawPhase()
    {
        drawPhaseStarted = true;
        drawArmed = false;
    }

    // Called by UIManager when the human takes a letter, so ending the turn is allowed.
    public void NotifyLetterTaken()
    {
        letterTakenThisTurn = true;
    }

    // Called by the End Turn button in UIManager
    public void OnEndTurnClicked()
    {
        if (humanPlayer == null)
            humanPlayer = GameManager.Instance.players[0];

        // Don't accept End Turn while an animation is still on screen.
        if (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying)
            return;

        // Must answer an active trick (match it or take a letter) before ending the turn —
        // you can't skip a trick for free and dump it on the next player.
        CardData lastTrick = GameManager.Instance.turnManager.GetLastTrickPlayed();
        if (lastTrick != null && !mainCardPlayedThisTurn && !letterTakenThisTurn)
        {
            SoundManager.Instance?.PlayCardDenied();
            UIManager.Instance.UpdateStatus(
                "Match the " + lastTrick.cardName + " or take a letter before ending your turn!");
            return;
        }
        // Taking the letter IS answering the trick. Without that exemption a player who couldn't
        // match and had already taken their letter was stuck: End Turn refused here, and Take
        // Letter was already greyed out, so the turn could never be finished.

        // Can't pass a free turn doing nothing — you must play a card (or take a letter).
        // Exception: if an obstacle is blocking you, passing is allowed.
        bool blocked = GameManager.Instance.turnManager.IsNextPlayerBlocked();
        // ...unless nothing in your hand can be played at all (e.g. only Recovery cards and no
        // letters to recover) — that used to leave the turn stuck forever.
        if (!blocked && !mainCardPlayedThisTurn && !letterTakenThisTurn &&
            !recoveryPlayedThisTurn && !counterPlayedThisTurn && CanStillPlaySomething())
        {
            SoundManager.Instance?.PlayCardDenied();
            UIManager.Instance.UpdateStatus("Play a card before ending your turn!");
            return;
        }

        // Block ending turn if the player still needs to draw replacement cards
        int needed = Mathf.Max(0, humanPlayer.hand.maxHandSize - humanPlayer.hand.hand.Count);
        if (needed > 0 && GameManager.Instance.DrawPileCount > 0)
        {
            UIManager.Instance.UpdateStatus(
                "Draw " + needed + " card" + (needed > 1 ? "s" : "") + " from the pile before ending your turn!");
            return;
        }

        // If we were blocked and ended the turn without playing anything, use up one
        // block charge so it doesn't wrongly carry over (and to advance Grocery Cart's
        // 2-player block to the next player).
        if (blocked && !mainCardPlayedThisTurn && !recoveryPlayedThisTurn)
            GameManager.Instance.turnManager.ConsumeBlock();

        recoveryPlayedThisTurn = false;
        mainCardPlayedThisTurn = false;
        letterTakenThisTurn    = false;
        counterPlayedThisTurn  = false;
        drawPhaseStarted       = false;
        drawArmed              = false;
        UIManager.Instance.SetPlayerTurn(false);
        GameManager.Instance.EndTurn();
    }

    public void RefreshHand()
    {
        // The hand UI is now in sync with the data — safe to accept plays again.
        isResolvingPlay = false;
        CardHoverEffect.ClearTouchHovers();   // a played card's twin shouldn't stay popped up
        drawArmed = false;   // a play (or swap) happened since the warning — warn again next time

        if (humanPlayer == null)
            humanPlayer = GameManager.Instance.players[0];
        if (handPanel == null || cardPrefab == null) return;

        TurnManager tm = GameManager.Instance.turnManager;
        CardData lastTrick = tm.GetLastTrickPlayed();

        // Only glow playable cards on the human's own turn
        bool myTurn = !GameManager.Instance.gameOver &&
                      GameManager.Instance.GetCurrentPlayer() == humanPlayer;

        // Keep the card objects that are still in the hand (so the hand doesn't "blink"),
        // remove the ones that left, and deal new ones in from the draw pile.
        var unused = new List<GameObject>();
        foreach (GameObject obj in cardObjects) if (obj != null) unused.Add(obj);
        var next = new List<GameObject>();

        var all = new List<CardData>(humanPlayer.hand.hand);
        int regularCount = all.Count;
        all.AddRange(humanPlayer.specialHand.hand);   // specials (dealt at game start) show after the regular hand

        for (int i = 0; i < all.Count; i++)
        {
            CardData card = all[i];
            GameObject cardObj = TakeExisting(unused, card);
            bool isNew = cardObj == null;
            if (isNew)
            {
                cardObj = Instantiate(cardPrefab, handPanel);
                CardDisplay d = cardObj.GetComponent<CardDisplay>();
                if (d != null) d.SetCard(card);
                // Hover/press juice + drag-and-drop + hold-to-enlarge
                cardObj.AddComponent<CardHoverEffect>();
                cardObj.AddComponent<CardDragHandler>();
                cardObj.AddComponent<CardLongPress>();
                // start on the draw pile — the fan layout slides it into its spot
                if (DrawPileUI.Instance != null)
                {
                    var crt = (RectTransform)cardObj.transform;
                    crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);   // same anchors the fan uses
                    cardObj.transform.position = DrawPileUI.Instance.transform.position;
                    cardObj.transform.localRotation = Quaternion.Euler(0, 0, 12f);
                }
            }

            // Highlight cards that can answer the active trick (incl. Wildcards) — regular hand only
            // ...and only while you can actually still play it. Without this, after you played
            // one of two matching cards the twin stayed enlarged and looked "clicked".
            bool usable  = myTurn && IsCardUsable(card);
            bool matches = usable && i < regularCount && lastTrick != null &&
                           card.cardType == CardType.Trick &&
                           TurnManager.TricksMatch(card.cardName, lastTrick.cardName);
            Vector3 scale = matches ? new Vector3(1.1f, 1.1f, 1f) : Vector3.one;
            cardObj.transform.localScale = scale;
            CardHoverEffect hover = cardObj.GetComponent<CardHoverEffect>();
            if (hover != null) hover.baseScale = scale;

            SetGlow(cardObj, usable);
            next.Add(cardObj);
        }

        // cards that are no longer in the hand (played, swapped away...)
        foreach (GameObject obj in unused) if (obj != null) Destroy(obj);
        cardObjects.Clear();
        cardObjects.AddRange(next);

        // keep the fan in the same left-to-right order as the hand
        var fan = handPanel.GetComponent<HandFanLayout>();
        if (fan != null)
        {
            var order = new List<RectTransform>();
            foreach (GameObject obj in next) order.Add((RectTransform)obj.transform);
            fan.SetOrder(order);
        }
    }

    // Finds (and claims) an existing card object showing this card. Works with duplicate cards.
    static GameObject TakeExisting(List<GameObject> pool, CardData card)
    {
        for (int i = 0; i < pool.Count; i++)
        {
            GameObject o = pool[i];
            CardDisplay d = o != null ? o.GetComponent<CardDisplay>() : null;
            if (d != null && d.GetCardData() == card) { pool.RemoveAt(i); return o; }
        }
        return null;
    }

    // Turns the green "you can play this" glow on or off on a card that's already in the hand.
    static void SetGlow(GameObject cardObj, bool on)
    {
        // Switched on/off instead of added/destroyed: Destroy only happens at the end of the
        // frame, so an off-then-on (or on-then-off) in one frame could leave the wrong state.
        CardGlow glow = cardObj.GetComponent<CardGlow>();
        if (glow == null)
        {
            if (!on) return;
            glow = cardObj.AddComponent<CardGlow>();
        }
        glow.enabled = on;
    }

    // Whether the human can legally play this card right now — drives the glow.
    bool IsCardUsable(CardData card)
    {
        if (drawPhaseStarted) return false;   // drawing ended your plays for this turn

        TurnManager tm = GameManager.Instance.turnManager;
        CardData lastTrick = tm.GetLastTrickPlayed();
        bool blocked = tm.IsNextPlayerBlocked();

        // Already used your main card? Only an unused, valid Recovery is still playable.
        if (mainCardPlayedThisTurn)
            return !recoveryPlayedThisTurn && card.cardType == CardType.Recovery &&
                   humanPlayer.lettersObtained.Count > 0 && humanPlayer.hand.HasCard(card.requiredTrickCard);

        // Specials with conditions
        if (card.cardName == "Break the Law") return blocked && tm.GetLastObstacle() == "Police";
        if (card.cardName == "Safe Card")     return lastTrick != null;
        // Recover 3 and Swap are "main" cards: OnCardSelected rejects them while a trick is
        // active (unless you're blocked), so they must not glow in that case either.
        bool specialAllowedNow = blocked || lastTrick == null;
        if (card.cardName == "Recover 3")     return specialAllowedNow && humanPlayer.lettersObtained.Count > 0;
        if (card.cardName == "Swap")          return specialAllowedNow &&
                                                     GameManager.Instance.players.Exists(p => p != humanPlayer && !p.isEliminated);

        // Recovery needs a letter to recover + the required trick in hand
        if (card.cardType == CardType.Recovery)
            return !recoveryPlayedThisTurn && humanPlayer.lettersObtained.Count > 0 &&
                   humanPlayer.hand.HasCard(card.requiredTrickCard);

        // Blocked by an obstacle: only specials work
        if (blocked) return card.cardType == CardType.Special;

        // Answering an active trick: only a matching trick (or Wildcard)
        if (lastTrick != null)
            return card.cardType == CardType.Trick && TurnManager.TricksMatch(card.cardName, lastTrick.cardName);

        // Free turn: tricks and obstacles are fair game
        return card.cardType == CardType.Trick || card.cardType == CardType.Obstacle;
    }

    // One status line that always says what you can still do this turn, including drawing.
    string NextStep(bool mainAvailable, bool recoveryAvailable)
    {
        int need = Mathf.Max(0, humanPlayer.hand.maxHandSize - humanPlayer.hand.hand.Count);
        bool mustDraw = need > 0 && GameManager.Instance.DrawPileCount > 0;
        string drawLine = "draw " + need + ".";

        // Still have to answer an active trick?
        CardData lastTrick = GameManager.Instance.turnManager.GetLastTrickPlayed();
        if (lastTrick != null && !mainCardPlayedThisTurn && !letterTakenThisTurn)
            return "Match the " + lastTrick.cardName + " or take a letter" + (mustDraw ? ", then " + drawLine : ".");

        var opts = new List<string>();
        if (mainAvailable)     opts.Add("a card");
        if (recoveryAvailable) opts.Add("a Recovery");
        string optional = opts.Count > 0 ? "Play " + string.Join(" or ", opts) : null;

        if (mustDraw)
            return optional != null ? optional + ", then " + drawLine
                                    : char.ToUpper(drawLine[0]) + drawLine.Substring(1);
        return optional != null ? optional + ", or tap End Turn." : "Tap End Turn when ready.";
    }

    // True if any Recovery card in hand could be played right now.
    bool AnyRecoveryUsable()
    {
        if (recoveryPlayedThisTurn || humanPlayer.lettersObtained.Count == 0) return false;
        foreach (CardData c in humanPlayer.hand.hand)
            if (c.cardType == CardType.Recovery && humanPlayer.hand.HasCard(c.requiredTrickCard)) return true;
        return false;
    }

    // Returns true if the card was actually played/accepted, false if rejected.
    // CardDragHandler uses this to decide whether to snap the card back to the hand.
    public bool OnCardSelected(CardData card, Vector3 cardWorldPos = default)
    {
        if (humanPlayer == null)
            humanPlayer = GameManager.Instance.players[0];

        // A play is already settling — ignore this one. Without this, a fast
        // second drag/tap could play a card that the data hand no longer holds.
        if (isResolvingPlay) return false;

        // Guard against acting on a stale card object. Accept cards from the regular
        // hand OR the special-card hand.
        if (card == null ||
            (!humanPlayer.hand.hand.Contains(card) && !humanPlayer.specialHand.hand.Contains(card)))
            return false;

        // Only react on the human's own turn — ignore clicks during AI turns or after game over.
        if (GameManager.Instance.gameOver ||
            GameManager.Instance.GetCurrentPlayer() != humanPlayer)
            return false;

        // Wait for the current animation to finish before accepting any play.
        if (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying)
            return false;

        // Eliminated players are out — no more cards, even before the turn passes.
        if (humanPlayer.isEliminated)
        {
            SoundManager.Instance?.PlayCardDenied();
            UIManager.Instance.UpdateStatus("You're out — you can't play any more cards.");
            return false;
        }

        // You started drawing — that ends your plays for this turn.
        if (drawPhaseStarted)
        {
            SoundManager.Instance?.PlayCardDenied();
            UIManager.Instance.UpdateStatus("You're drawing now. Finish, then tap End Turn.");
            return false;
        }

        TurnManager tm = GameManager.Instance.turnManager;
        CardData lastTrick = tm.GetLastTrickPlayed();
        bool isBlocked = tm.IsNextPlayerBlocked();
        bool isOneVOne = GameManager.Instance.IsOneVOne();

        // ── Recovery card ─────────────────────────────────────────────────
        // Recovery is a separate action — does NOT use the main card slot
        if (card.cardType == CardType.Recovery)
        {
            if (recoveryPlayedThisTurn)
            {
                SoundManager.Instance?.PlayCardDenied();
                UIManager.Instance.UpdateStatus("You already played a Recovery card this turn!");
                return false;
            }
            if (humanPlayer.lettersObtained.Count == 0)
            {
                SoundManager.Instance?.PlayCardDenied();
                UIManager.Instance.UpdateStatus("You have no letters to recover!");
                return false;
            }
            if (!humanPlayer.hand.HasCard(card.requiredTrickCard))
            {
                SoundManager.Instance?.PlayCardDenied();
                string trick = card.requiredTrickCard ?? "";
                string an = trick.Length > 0 && "AEIOUaeiou".IndexOf(trick[0]) >= 0 ? "an " : "a ";
                UIManager.Instance.UpdateStatus("Needs " + an + trick + " in your hand (not a Wildcard).");
                return false;
            }

            CardDisplay.PlayOwner = 0;                     // your card: show your skater on the pile
            if (CardAnimator.Instance != null)
                CardAnimator.Instance.PlayCard(card, cardWorldPos);

            SoundManager.Instance?.PlayLetterRecovered();
            tm.PlayCard(humanPlayer, card);
            LetterTrackerUI.Instance.UpdateLetters();
            recoveryPlayedThisTurn = true;
            if (LastPlayedUI.Instance != null)
                LastPlayedUI.Instance.ShowCard(card, humanPlayer.playerName);

            UIManager.Instance.UpdateStatus("Recovery played! " + NextStep(!mainCardPlayedThisTurn, false));

            isResolvingPlay = true;
            StartCoroutine(DelayedRefresh());
            return true;
        }

        // ── Main card (Trick / Obstacle / Special) ─────────────────────────
        if (mainCardPlayedThisTurn)
        {
            SoundManager.Instance?.PlayCardDenied();
            UIManager.Instance.UpdateStatus("You already played a card this turn!");
            return false;
        }

        // Blocked by obstacle: only Special cards are allowed
        if (isBlocked)
        {
            if (AchievementManager.Instance != null)
                AchievementManager.Instance.OnHumanBlocked();

            if (card.cardType == CardType.Trick)
            {
                SoundManager.Instance?.PlayPlayerBlocked();
                UIManager.Instance.UpdateStatus("You're blocked! Play a card that glows green, or click End Turn.");
                return false;
            }
        }

        // Break the Law is only useful against an active Police block — can't waste it.
        if (card.cardName == "Break the Law" && !(isBlocked && tm.GetLastObstacle() == "Police"))
        {
            SoundManager.Instance?.PlayCardDenied();
            UIManager.Instance.UpdateStatus("Break the Law only works against a Police block!");
            return false;
        }

        // Safe Card only does something when there's an active trick to cancel — can't waste it.
        if (card.cardName == "Safe Card" && lastTrick == null)
        {
            SoundManager.Instance?.PlayCardDenied();
            UIManager.Instance.UpdateStatus("No trick to cancel — hold onto your Safe Card!");
            return false;
        }

        // Facing an active trick: you must match it, cancel it with Safe Card, or take a
        // letter — you can't dodge it by playing something unrelated (an Obstacle, another
        // Special, etc.). Applies in 1v1 too — you can't dodge by playing a different trick for free.
        if (!isBlocked && lastTrick != null && card.cardName != "Safe Card")
        {
            bool matchesTrick = card.cardType == CardType.Trick && TurnManager.TricksMatch(card.cardName, lastTrick.cardName);
            if (!matchesTrick)
            {
                SoundManager.Instance?.PlayCardDenied();
                UIManager.Instance.UpdateStatus("Only green cards can be played, or take a letter.");
                return false;
            }
        }

        // ── Leading with a Wildcard: you name the trick ────────────────────
        // Answering someone else's trick with a Wildcard still just matches — no panel.
        if (card.cardType == CardType.Trick && card.cardName == "Wildcard" &&
            lastTrick == null && !isBlocked)
        {
            isResolvingPlay = true;                 // nothing else can be played while it's up
            CardData pending = card;
            Vector3 pos      = cardWorldPos;
            bool oneVOne     = isOneVOne;

            bool shown = WildcardPicker.Show(
                handPanel,
                chosen => DoMainPlay(pending, pos, null, oneVOne, chosen),
                ()     => { isResolvingPlay = false; RefreshHand(); });

            if (shown) return true;
            isResolvingPlay = false;                // no canvas — play it the old way instead
        }

        // ── Swap: with 2+ opponents left, you pick who to swap with ─────────
        if (card.cardName == "Swap")
        {
            var opponents = GameManager.Instance.players.FindAll(p => p != humanPlayer && !p.isEliminated);
            if (opponents.Count > 1)
            {
                isResolvingPlay = true;               // nothing else can be played while it's up
                CardData pending = card;
                Vector3 pos      = cardWorldPos;
                CardData trickNow = lastTrick;
                bool oneVOne     = isOneVOne;
                bool shown = SwapPicker.Show(handPanel, opponents,
                    target =>
                    {
                        GameManager.Instance.turnManager.PendingSwapTarget = target;
                        DoMainPlay(pending, pos, trickNow, oneVOne, null);
                    },
                    () => { isResolvingPlay = false; RefreshHand(); });
                if (shown) return true;
                isResolvingPlay = false;              // no canvas — fall back to a random swap
            }
        }

        return DoMainPlay(card, cardWorldPos, lastTrick, isOneVOne, null);
    }

    /// <summary>
    /// The actual play of a main card. Split out from OnCardSelected so the Wildcard
    /// picker can call it once the player has named their trick.
    /// </summary>
    bool DoMainPlay(CardData card, Vector3 cardWorldPos, CardData lastTrick, bool isOneVOne, string wildChoice)
    {
        TurnManager tm = GameManager.Instance.turnManager;

        // 1v1: matching the trick gives the trick originator another turn
        bool triggerRepeat = isOneVOne &&
                             lastTrick != null &&
                             card.cardType == CardType.Trick &&
                             TurnManager.TricksMatch(card.cardName, lastTrick.cardName);

        CardDisplay.PlayOwner = 0;                         // your card: show your skater on the pile
        if (CardAnimator.Instance != null)
            CardAnimator.Instance.PlayCard(card, cardWorldPos);

        if (card.cardType == CardType.Trick)
        {
            string trickName = !string.IsNullOrEmpty(wildChoice) ? wildChoice
                             : (card.cardName == "Wildcard" && lastTrick != null ? lastTrick.cardName : card.cardName);
            SoundManager.Instance?.QueueTrickSound(trickName);   // plays when the board pops in the animation
            if (TrickAnimationUI.Instance != null)      // a Wildcard match animates the trick it matched
                TrickAnimationUI.Instance.PlayTrickAnimation(trickName, humanPlayer.playerName);
        }
        else
        {
            SoundManager.Instance?.PlayCardPlayed();
        }

        // Break the Law and Safe Card only cancel a block/trick — neither is your card
        // for the turn, so you still get to play a real card (or Recovery) afterward.
        bool isCounter = card.cardName == "Break the Law" || card.cardName == "Safe Card";

        tm.PlayCard(humanPlayer, card, wildChoice);
        bool bailed = tm.LastTrickBailed;
        if (bailed) triggerRepeat = false;          // a bailed match doesn't give the setter another turn
        if (LetterTrackerUI.Instance != null) LetterTrackerUI.Instance.UpdateLetters();
        if (isCounter)
        {
            counterPlayedThisTurn = true;
        }
        else
        {
            mainCardPlayedThisTurn = true;
            if (UIManager.Instance != null) UIManager.Instance.DisableTakeLetter();
        }
        if (LastPlayedUI.Instance != null)
            LastPlayedUI.Instance.ShowCard(card, humanPlayer.playerName);

        // Playing that card may have cost us our final letter (e.g. an unmatched
        // card while a trick was active) — if so, the turn ends right away.
        if (humanPlayer.isEliminated)
        {
            UIManager.Instance.UpdateStatus("You're out — you spelled S-K-A-T-E!");
            UIManager.Instance.SetPlayerTurn(false);
            GameManager.Instance.EndTurn();
            return true;
        }

        if (triggerRepeat)
            GameManager.Instance.SetRepeatTurn();

        if (bailed)
            UIManager.Instance.UpdateStatus((lastTrick != null
                ? "You bailed (" + tm.LastTrickChance + "%) and took a letter! "
                : "You bailed (" + tm.LastTrickChance + "%)! No trick set. ") + NextStep(false, AnyRecoveryUsable()));
        else if (isCounter)
            UIManager.Instance.UpdateStatus(card.cardName == "Safe Card"
                ? "Trick cancelled! Now play a card."
                : "Police cancelled! Now play a card.");
        else if (!string.IsNullOrEmpty(wildChoice))
            UIManager.Instance.UpdateStatus("You called " + wildChoice + "! " + NextStep(false, AnyRecoveryUsable()));
        else
            UIManager.Instance.UpdateStatus("Card played! " + NextStep(false, AnyRecoveryUsable()));

        isResolvingPlay = true;
        StartCoroutine(DelayedRefresh());
        return true;
    }

    // Unscaled on purpose. Invoke and WaitForSeconds don't run at all while
    // Time.timeScale is 0 — and the pause menu, the achievement toast and the tutorial
    // all set it to 0. A scaled wait here used to leave isResolvingPlay stuck on, which
    // meant cards could be dragged but never played, with no error shown.
    IEnumerator DelayedRefresh()
    {
        yield return new WaitForSecondsRealtime(0.1f);
        RefreshHand();
    }
}
