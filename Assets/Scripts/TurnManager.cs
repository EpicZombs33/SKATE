using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// The rules engine for a single card play. PlayCard() decides what a card does:
/// starting/matching tricks, applying obstacle blocks, recovering letters, special
/// cards, and the "didn't match the trick → take a letter" penalty. Also tracks the
/// active trick + obstacle so GameManager and the UI know the board state.
/// </summary>
public class TurnManager : MonoBehaviour
{
    private GameManager gameManager;
    private CardData lastTrickPlayed = null;
    private int blockCharges = 0;          // how many upcoming players are still blocked (Grocery Cart sets 2)
    private string lastObstaclePlayed = "";
    private bool usedRecoveryTrick = false;
    private int lastTrickOriginatorIndex = -1;

    void Start()
    {
        gameManager = GameManager.Instance;
    }

    /// <param name="wildChoice">
    /// When a Wildcard is LED (no active trick), the trick its owner called. Ignored otherwise.
    /// </param>
    /// <summary>True when the last card played was a trick that bailed (didn't land).</summary>
    public bool LastTrickBailed { get; private set; }
    /// <summary>The landing chance (%) of the last trick played, 0 if none.</summary>
    public int LastTrickChance { get; private set; }
    /// <summary>The trick that was attempted (a called Wildcard counts as the called trick).</summary>
    public string LastTrickName { get; private set; }

    public void PlayCard(Player player, CardData card, string wildChoice = null)
    {
        usedRecoveryTrick = false;
        LastTrickBailed = false;
        LastTrickChance = 0;

        // Any card that isn't a matching Trick or Safe Card (which cancels the trick)
        // still costs a letter when an active trick is waiting to be matched.
        // EXCEPTION: heal cards (Recovery / Recover 3) are bonus actions, not "failed
        // matches" — without this, the penalty letter cancels out the letter they recover.
        if (lastTrickPlayed != null &&
            card.cardType != CardType.Trick &&
            card.cardName != "Safe Card" &&
            card.recoveryAmount == 0)
        {
            player.GiveLetter();
            PlayFall(player);
            Debug.Log(player.playerName + " played " + card.cardName + " without matching trick — gets a letter!");
            if (UIManager.Instance != null)
                UIManager.Instance.UpdateStatus(player.playerName + " didn't match the trick and gets a letter!");
            lastTrickPlayed = null;
            lastTrickOriginatorIndex = -1;
            if (PlayZoneUI.Instance != null)
                PlayZoneUI.Instance.ClearPlayZone();
        }

        // A blocked player's card uses up one block charge (Grocery Cart blocks 2 players).
        if (blockCharges > 0)
            ConsumeBlock();

        switch (card.cardType)
        {
            case CardType.Trick:    PlayTrickCard(player, card, wildChoice); break;
            case CardType.Obstacle: PlayObstacleCard(player, card); break;
            case CardType.Recovery: PlayRecoveryCard(player, card); break;
            case CardType.Special:  PlaySpecialCard(player, card);  break;
        }

        if (AchievementManager.Instance != null)
            AchievementManager.Instance.OnCardPlayed(player, card);

        // Specials come from the separate special hand (and are never refilled);
        // everything else comes from the regular 5-card hand.
        if (card.cardType == CardType.Special)
            player.specialHand.RemoveCard(card);
        else
            player.hand.RemoveCard(card);
        gameManager.AddToDiscardPile(card);   // so it can be reshuffled back in when the draw pile runs out

        // Count discarded cards (Recovery also discards the required trick card)
        int discarded = usedRecoveryTrick ? 2 : 1;
        if (DiscardPileUI.Instance != null)
            DiscardPileUI.Instance.AddToDiscard(card, discarded);

        FeedbackManager.Instance?.CardPlayed();
        if (!player.isAI) JuiceFX.CardPlayedByYou();

        // AIs draw back up at the END of their turn (GameManager.EndTurn), like you do,
        // so their card count visibly drops when they play and refills when they draw.

        // A play can eliminate someone mid-turn (e.g. Gravel hands the next player a letter),
        // so check for a winner right now — a 1v1 ends the instant the opponent is out,
        // without the player having to press End Turn.
        gameManager.CheckWinCondition();
    }

    // Two trick names "match" if they're identical OR either side is a Wildcard.
    // The single source of truth used by the human, the AI, and this rules engine.
    public static bool TricksMatch(string a, string b)
    {
        return a == b || a == "Wildcard" || b == "Wildcard";
    }

    void PlayTrickCard(Player player, CardData card, string wildChoice = null)
    {
        // A Wildcard that LEADS becomes whatever trick its owner called, so the table has
        // something real to match. Answering an existing trick with a Wildcard still just
        // matches — no choice needed, and wildChoice is ignored there.
        bool calledWild = card.cardName == "Wildcard" &&
                          !string.IsNullOrEmpty(wildChoice) &&
                          lastTrickPlayed == null;

        // Detect a successful trick match before updating lastTrickPlayed
        bool wasMatch = lastTrickPlayed != null && TricksMatch(card.cardName, lastTrickPlayed.cardName);

        // ── Landing chance: every trick rolls, setting or matching ──
        string attempt = calledWild ? wildChoice : (wasMatch ? lastTrickPlayed.cardName : card.cardName);
        bool landed = LandingChance.Roll(player, attempt, out int chance);
        LastTrickChance = chance;
        LastTrickName = attempt;
        if (!landed)
        {
            Bail(player, attempt, wasMatch);
            return;
        }

        if (wasMatch)
        {
            if (AchievementManager.Instance != null)
                AchievementManager.Instance.OnTrickMatched(player);
            JuiceFX.TrickMatched(!player.isAI);
        }

        // Only update the originator when a brand-new trick starts (not a match)
        if (!wasMatch)
            lastTrickOriginatorIndex = GameManager.Instance.players.IndexOf(player);

        // NEVER rename the real card — it goes back into the deck and would stay renamed
        // forever. The called trick lives on a stand-in CardData instead.
        //
        // A Wildcard ANSWERING an active trick (wasMatch, not calledWild) must NOT become
        // the new lastTrickPlayed — its own cardName is literally "Wildcard", and
        // TricksMatch treats "Wildcard" as matching anything, so the next player could
        // then play any trick card at all for a free match. The trick on the table is
        // still whatever it was before the Wildcard answered it, so leave it alone.
        if (calledWild)
            lastTrickPlayed = new CardData { cardName = wildChoice, cardType = CardType.Trick,
                                              description = "Called with a Wildcard" };
        else if (!(wasMatch && card.cardName == "Wildcard"))
            lastTrickPlayed = card;

        Debug.Log(player.playerName + " played trick: " + lastTrickPlayed.cardName +
                  (calledWild ? " (called with a Wildcard)" : ""));

        if (UIManager.Instance != null)
            UIManager.Instance.UpdateStatus((calledWild
                ? player.playerName + " played a Wildcard and called " + wildChoice + "!"
                : player.playerName + " landed the " + attempt + "!")
                + (chance > 0 ? " (" + chance + "%)" : ""));

        if (PlayZoneUI.Instance != null)
            PlayZoneUI.Instance.UpdateLastPlayed(lastTrickPlayed);
    }

    // A trick that didn't land. Setting it: no letter, the trick just doesn't count.
    // Matching it: you take a letter and the trick is cleared, same as taking a letter.
    void Bail(Player player, string trick, bool wasMatch)
    {
        LastTrickBailed = true;
        string who = player.playerName;
        if (TrickAnimationUI.Instance != null)
            TrickAnimationUI.Instance.PlayEvent(Random.value < 0.5f ? "fall back" : "fall front", who.ToUpper() + "\nBAILED!");

        if (wasMatch)
        {
            int setter = lastTrickOriginatorIndex;
            SoundManager.Instance?.PlayBailSound();
            SoundManager.Instance?.PlayLetterReceived();
            if (!player.isAI) FeedbackManager.Instance?.LetterTaken();
            player.GiveLetter();
            lastTrickPlayed = null;
            lastTrickOriginatorIndex = -1;
            if (PlayZoneUI.Instance != null) PlayZoneUI.Instance.ClearPlayZone();
            if (UIManager.Instance != null)
                UIManager.Instance.UpdateStatus(who + " bailed the " + trick + " (" + LastTrickChance + "%) and takes a letter!");
            if (player.isAI && setter == 0) AchievementManager.Instance?.OnOpponentBailedYourTrick();
        }
        else
        {
            SoundManager.Instance?.PlayBailSound();
            if (UIManager.Instance != null)
                UIManager.Instance.UpdateStatus(who + " bailed the " + trick + " (" + LastTrickChance + "%)! No trick set.");
        }
        if (LetterTrackerUI.Instance != null) LetterTrackerUI.Instance.UpdateLetters();
        Debug.Log(who + " bailed " + trick + " at " + LastTrickChance + "%");
    }

    void PlayObstacleCard(Player player, CardData card)
    {
        switch (card.cardName)
        {
            case "Gravel":
                // Wipeout — the next player takes a letter (no block). It lands when this turn
                // ENDS (GameManager.EndTurn -> ApplyPendingGravel), not the moment it's played.
                gravelPending = true;
                Announce(player, card, "the next skater hits the gravel when this turn ends!");
                return;

            case "Granny Crossing":
                // The next player loses their whole turn.
                if (gameManager.GetNextActivePlayer() == gameManager.players[0] && player != gameManager.players[0])
                    JuiceFX.BlockedYou();
                gameManager.AddSkip(1);
                Announce(player, card, "the next skater has to wait — they lose their turn!");
                return;

            case "Grocery Cart":
                // blocks the NEXT TWO players, but never more than the opponents still in
                // (in 1v1 a second charge used to land back on whoever played it)
                int others = 0;
                foreach (Player p in gameManager.players) if (p != player && !p.isEliminated) others++;
                blockCharges = Mathf.Clamp(others, 1, 2);
                break;

            default:                // Work Zone, Police
                blockCharges = 1;
                break;
        }

        lastObstaclePlayed = card.cardName;
        if (gameManager.GetNextActivePlayer() == gameManager.players[0] && player != gameManager.players[0])
            JuiceFX.BlockedYou();
        Debug.Log(player.playerName + " played obstacle: " + card.cardName + " (blockCharges=" + blockCharges + ")");

        if (UIManager.Instance != null)
            UIManager.Instance.UpdateStatus(player.playerName + " played " + card.cardName + "! " +
                (blockCharges > 1 ? "The next two players are blocked!" : "Next player is blocked!"));

        if (PlayZoneUI.Instance != null)
            PlayZoneUI.Instance.ShowObstacle(card.cardName, player.playerName);
    }

    // Shared status/log line for the immediate-effect obstacles (Gravel, Granny Crossing).
    void Announce(Player player, CardData card, string what)
    {
        Debug.Log(player.playerName + " played " + card.cardName + " — " + what);
        if (UIManager.Instance != null)
            UIManager.Instance.UpdateStatus(player.playerName + " played " + card.cardName + " — " + what);
    }

    void PlayRecoveryCard(Player player, CardData card)
    {
        if (player.hand.HasCard(card.requiredTrickCard))
        {
            CardData trickCard = player.hand.GetCard(card.requiredTrickCard);
            player.hand.RemoveCard(trickCard);
            gameManager.AddToDiscardPile(trickCard);
            player.RecoverLetters(card.recoveryAmount);
            usedRecoveryTrick = true;
            Debug.Log(player.playerName + " recovered " + card.recoveryAmount + " letter(s)!");

            if (UIManager.Instance != null)
                UIManager.Instance.UpdateStatus(player.playerName + " recovered " + card.recoveryAmount + " letter(s)!");
        }
        else
        {
            Debug.Log(player.playerName + " doesn't have the required trick card!");
            if (UIManager.Instance != null)
                UIManager.Instance.UpdateStatus(player.playerName + " can't use that Recovery card!");
        }
    }

    void PlaySpecialCard(Player player, CardData card)
    {
        if (card.cardName == "Recover 3")
        {
            player.RecoverLetters(3);
            Debug.Log(player.playerName + " used Recover 3!");
            if (UIManager.Instance != null)
                UIManager.Instance.UpdateStatus(player.playerName + " recovered 3 letters!");
        }
        else if (card.cardName == "Safe Card")
        {
            // Cancels the active trick — the player who used Safe Card avoids getting a letter
            lastTrickPlayed = null;
            Debug.Log(player.playerName + " used Safe Card! Trick cancelled!");
            if (UIManager.Instance != null)
                UIManager.Instance.UpdateStatus(player.playerName + " played Safe Card! Trick cancelled!");
            if (PlayZoneUI.Instance != null)
                PlayZoneUI.Instance.ClearPlayZone();
        }
        else if (card.cardName == "Break the Law")
        {
            // Validation (Police-only) is enforced before PlayCard is called (in AIPlayer/HandUIManager).
            // Fully lift the block — Break the Law is a FREE counter, so the player still
            // gets to play a real card this turn (see HandUIManager / AIPlayer).
            ClearBlock();
            Debug.Log(player.playerName + " used Break the Law! Police countered!");
            if (UIManager.Instance != null)
                UIManager.Instance.UpdateStatus(player.playerName + " used Break the Law! Police cancelled!");
        }
        else if (card.cardName == "Swap")
        {
            DoSwap(player);
        }
    }

    // Swap card — trade the player's regular hand with a random active opponent's.
    // Special hands and letters are NOT swapped.
    /// <summary>Set by the human's Swap picker right before the Swap card is played.
    /// Used once, then cleared. AIs (and a 1v1) leave it empty and get a random target.</summary>
    public Player PendingSwapTarget;

    void DoSwap(Player player)
    {
        Player chosen = PendingSwapTarget;
        PendingSwapTarget = null;
        List<Player> opponents = gameManager.players.FindAll(p => p != player && !p.isEliminated);
        if (opponents.Count == 0)
        {
            if (UIManager.Instance != null)
                UIManager.Instance.UpdateStatus(player.playerName + " played Swap, but there's no one to swap with!");
            return;
        }

        Player target = (chosen != null && opponents.Contains(chosen))
            ? chosen
            : opponents[Random.Range(0, opponents.Count)];

        // Swap the regular-hand card lists (specials stay with their owner)
        List<CardData> tmp = player.hand.hand;
        player.hand.hand = target.hand.hand;
        target.hand.hand = tmp;

        Debug.Log(player.playerName + " swapped hands with " + target.playerName + "!");
        if (UIManager.Instance != null)
            UIManager.Instance.UpdateStatus(player.playerName + " swapped hands with " + target.playerName + "!");

        // Refresh both sides' hand UI
        if (HandUIManager.Instance != null) HandUIManager.Instance.RefreshHand();
        if (AIHandUI.Instance != null)      AIHandUI.Instance.RefreshAIHands();
    }

    /// <summary>True if the last TakeLetterInstead dealt the player a fresh hand.</summary>
    public bool LastTakeRedealt { get; private set; }

    // A "dead" hand: nothing in the regular hand can be played on a free turn
    // (no tricks, no obstacles), e.g. a hand of only Recovery cards.
    static bool HandIsDead(Player player)
    {
        foreach (CardData c in player.hand.hand)
            if (c.cardType == CardType.Trick || c.cardType == CardType.Obstacle) return false;
        return true;
    }

    public void TakeLetterInstead(Player player)
    {
        LastTakeRedealt = false;
        SoundManager.Instance?.PlayLetterReceived();
        player.GiveLetter();
        PlayFall(player);
        lastTrickPlayed = null;
        Debug.Log(player.playerName + " got letter: " + player.GetLetterProgress());

        if (player.isEliminated)
        {
            Debug.Log(player.playerName + " has been eliminated!");
        }
        else if (HandIsDead(player))
        {
            // Only when the hand has nothing playable in it: reshuffle it back into
            // the deck and deal a fresh one so the player isn't stuck. The letter still counts.
            LastTakeRedealt = true;
            var oldHand = new List<CardData>(player.hand.hand);
            player.hand.hand.Clear();
            for (int i = 0; i < player.hand.maxHandSize && GameManager.Instance.DrawPileCount > 0; i++)
                GameManager.Instance.DrawCard(player);
            GameManager.Instance.ReturnToDrawPile(oldHand);
        }

        if (PlayZoneUI.Instance != null)
            PlayZoneUI.Instance.ClearPlayZone();
    }

    // A skater "falls" whenever they take a letter (a missed trick)
    void PlayFall(Player player)
    {
        // Only shake the on-screen letter tracker for the human — it's the human's tracker,
        // so it shouldn't jolt when an AI misses (especially after the human is already out).
        if (!player.isAI)
            FeedbackManager.Instance?.LetterTaken();

        if (TrickAnimationUI.Instance == null) return;
        string clip = (Random.value < 0.5f) ? "fall back" : "fall front";
        TrickAnimationUI.Instance.PlayEvent(clip, player.playerName.ToUpper() + "\nMISSED!");
    }

    public bool IsNextPlayerBlocked() => blockCharges > 0;

    bool gravelPending;

    /// <summary>Gravel played this turn: the next skater wipes out and takes a letter now that the turn is over.</summary>
    public void ApplyPendingGravel()
    {
        if (!gravelPending) return;
        gravelPending = false;
        Player victim = gameManager.GetNextActivePlayer();
        if (victim == null) return;
        victim.GiveLetter();
        PlayFall(victim);
        if (UIManager.Instance != null) UIManager.Instance.UpdateStatus(victim.playerName + " hit the gravel and takes a letter!");
        if (LetterTrackerUI.Instance != null) LetterTrackerUI.Instance.UpdateLetters();
    }
    public string GetLastObstacle() => lastObstaclePlayed;

    /// <summary>Fully clear the block (used when a block is countered/cancelled).</summary>
    public void ClearBlock()
    {
        blockCharges = 0;
        lastObstaclePlayed = "";
        if (PlayZoneUI.Instance != null)
            PlayZoneUI.Instance.ClearObstacle();
    }

    /// <summary>Use up one block charge. Grocery Cart sets 2, so it takes two turns to clear.</summary>
    public void ConsumeBlock()
    {
        if (blockCharges > 0) blockCharges--;
        if (blockCharges <= 0) ClearBlock();
    }

    public CardData GetLastTrickPlayed() => lastTrickPlayed;
    public int GetLastTrickOriginatorIndex() => lastTrickOriginatorIndex;
    public void ClearLastTrick() { lastTrickPlayed = null; lastTrickOriginatorIndex = -1; }
}
