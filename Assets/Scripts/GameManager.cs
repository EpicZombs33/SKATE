using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The heart of a match. Owns the player list, the draw pile, whose turn it is, and
/// win/elimination logic. Sets up the game, deals cards, advances turns (including the
/// Skip power-up and 1v1 repeat-turn), tracks finishing order, and pays out Skate
/// Tokens by placement. Singleton — reachable anywhere via GameManager.Instance.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    private DeckManager deckManager = new DeckManager();
    public List<Player> players = new List<Player>();
    private List<CardData> drawPile = new List<CardData>();
    private List<CardData> discardPile = new List<CardData>();   // played cards (not specials) — reshuffled in when the draw pile runs out
    private int currentPlayerIndex = 0;
    public TurnManager turnManager;
    public AIPlayer aiPlayer;
    public bool gameOver = false;

    // When true, EndTurn goes back to the previous active player instead of advancing
    private bool repeatCurrentTurn = false;

    // Skip Turn power-up: how many upcoming players to skip on the next advance(s).
    private int skipNextCount = 0;
    public void AddSkip(int n = 1) { skipNextCount += n; }

    // Order players are eliminated in (first out = LAST place). Drives placement payouts.
    private List<Player> eliminationOrder = new List<Player>();
    public int LastPlace { get; private set; }
    public int LastCoinsEarned { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    float matchStartTime;

    void Start()
    {
        SetupGame();
        AchievementManager.Instance?.OnGameStart();
        PlayerProfile.OnMatchStart();
        matchStartTime = Time.time;
        GameAnalytics.Begin();
        GameAnalytics.MatchStart(GameSettings.Difficulty.ToString());
    }

    void SetupGame()
    {
        var you = new Player(PlayerProfile.DisplayName);   // your name from the Profile screen ("You" if none)
        players.Add(you);
        // 1-3 AIs (your pick on the main menu) with random skater nicknames and avatars,
        // plus your own avatar — all different.
        int aiCount = GameSettings.Opponents;
        // You play as the skater picked on the Profile screen; the AIs get different ones.
        int mine = PlayerProfile.Skater;
        var avatars = AINames.PickDifferent(AINames.Avatars.Length, AINames.Avatars.Length);
        avatars.Remove(mine);
        avatars = avatars.GetRange(0, aiCount);
        avatars.Add(mine);
        you.avatarIndex = avatars[aiCount];
        var usedNames = new List<string> { you.playerName };
        for (int i = 0; i < aiCount; i++)
        {
            string aiName = AINames.NameFor(avatars[i], usedNames);   // girls get girl/neutral names, guys guy/neutral
            usedNames.Add(aiName);
            var ai = new Player(aiName, true);
            ai.avatarIndex = avatars[i];
            players.Add(ai);
        }

        // AI behavior scales with the difficulty chosen on the main menu.
        // Within each difficulty the 3 AIs still differ slightly so matches feel varied.
        ApplyDifficulty();

        deckManager.BuildDeck();
        drawPile = deckManager.deck;
        ShuffleDeck();

        foreach (Player p in players)
            for (int i = 0; i < 5; i++)
                DrawCard(p);

        DealSpecialCards();

        // Tour twist: you start the match with letters already.
        if (TourData.IsActive)
            for (int i = 0; i < TourData.Active.startLetters; i++)
                you.lettersObtained.Add("SKATE".Substring(i, 1));
        tourStartLetters = you.lettersObtained.Count;

        SoundManager.Instance?.PlayGameStart();

        Debug.Log("Game Started! It is " + GetCurrentPlayer().playerName + "'s turn.");

        if (HandUIManager.Instance != null)  HandUIManager.Instance.RefreshHand();
        if (LetterTrackerUI.Instance != null) LetterTrackerUI.Instance.UpdateLetters();
        if (DrawPileUI.Instance != null)      DrawPileUI.Instance.UpdateDrawPile(drawPile.Count);
        if (AIHandUI.Instance != null)        AIHandUI.Instance.RefreshAIHands();
        if (UIManager.Instance != null)       UIManager.Instance.SetPlayerTurn(true);
    }

    // Maps the chosen difficulty onto the AI's two behavior knobs:
    //   aiAggression  (per AI)  — how often it blocks, hoards letters, hunts kills
    //   mistakeChance (global)  — how often an AI fumbles a trick it could have matched
    void ApplyDifficulty()
    {
        float[] aggression;
        float   mistakes;

        switch (GameSettings.Difficulty)
        {
            case Difficulty.Easy:
                aggression = new[] { 0.30f, 0.20f, 0.15f }; mistakes = 0.40f; break;  // fumbles a lot
            case Difficulty.Hard:
                aggression = new[] { 0.95f, 0.85f, 0.80f }; mistakes = 0.02f; break;  // almost never fumbles
            case Difficulty.Impossible:
                aggression = new[] { 1.00f, 1.00f, 1.00f }; mistakes = 0.00f; break;  // perfect play
            default: // Medium — the original balanced personalities
                aggression = new[] { 0.85f, 0.55f, 0.30f }; mistakes = 0.15f; break;
        }

        // Loops over however many AIs SetupGame actually made (1, 2 or 3), so picking
        // fewer opponents can never run off the end of the list.
        for (int i = 1; i < players.Count; i++)
            players[i].aiAggression = aggression[Mathf.Min(i - 1, aggression.Length - 1)];

        if (aiPlayer != null) aiPlayer.mistakeChance = mistakes;

        Debug.Log("Difficulty set to " + GameSettings.Difficulty +
                  (aiPlayer != null ? " (mistakeChance=" + aiPlayer.mistakeChance + ")" : ""));
    }

    // Deal each player their starting special cards into their separate special hand.
    // 2 each normally, 3 each in a 1v1. Specials are never drawn again after this.
    void DealSpecialCards()
    {
        List<CardData> pool = deckManager.BuildSpecialPool();

        // Shuffle the pool so each player's specials are random
        for (int i = 0; i < pool.Count; i++)
        {
            int r = Random.Range(i, pool.Count);
            CardData tmp = pool[i]; pool[i] = pool[r]; pool[r] = tmp;
        }

        int perPlayer = (players.Count == 2) ? 3 : 2;   // 1v1 gets an extra special
        int idx = 0;
        foreach (Player p in players)
            for (int i = 0; i < perPlayer && idx < pool.Count; i++)
                p.specialHand.AddCard(pool[idx++]);
    }

    public Player GetCurrentPlayer() => players[currentPlayerIndex];

    // The next non-eliminated player after the current one (who will act next).
    public Player GetNextActivePlayer()
    {
        for (int i = 1; i <= players.Count; i++)
        {
            Player c = players[(currentPlayerIndex + i) % players.Count];
            if (!c.isEliminated) return c;
        }
        return null;
    }

    public int DrawPileCount => drawPile.Count;

    public bool IsOneVOne() => GetActivePlayers().Count == 2;

    // Call this before EndTurn when a 1v1 trick is matched — the trick originator goes again
    public void SetRepeatTurn() { repeatCurrentTurn = true; }

    /// <summary>Puts cards back at the bottom of the draw pile (Hand Reroll), so they stay in the game.</summary>
    public void ReturnToDrawPile(List<CardData> cards)
    {
        drawPile.AddRange(cards);
        if (DrawPileUI.Instance != null) DrawPileUI.Instance.UpdateDrawPile(drawPile.Count);
    }

    public void DrawCard(Player player)
    {
        if (drawPile.Count == 0) return;

        CardData card = drawPile[0];
        drawPile.RemoveAt(0);
        player.hand.AddCard(card);
        if (drawPile.Count == 0) ReshuffleDiscard();   // never leave the draw pile empty if there are cards to reuse

        if (DrawPileUI.Instance != null)
            DrawPileUI.Instance.UpdateDrawPile(drawPile.Count);
        if (AIHandUI.Instance != null)
            AIHandUI.Instance.RefreshAIHands();
    }

    /// <summary>A played card goes on the discard pile (specials never come back into the deck).</summary>
    public void AddToDiscardPile(CardData card)
    {
        if (card == null || card.cardType == CardType.Special) return;
        discardPile.Add(card);
        if (drawPile.Count == 0) ReshuffleDiscard();
    }

    /// <summary>TEST ONLY (Tools > Test - Empty Draw Pile): moves all but 'leave' cards from the
    /// draw pile onto the discard pile, so the reshuffle can be tested quickly.</summary>
    public void DebugEmptyDrawPile(int leave = 3)
    {
        int move = Mathf.Max(0, drawPile.Count - leave);
        for (int i = 0; i < move; i++)
        {
            discardPile.Insert(0, drawPile[drawPile.Count - 1]);   // under the current top card
            drawPile.RemoveAt(drawPile.Count - 1);
        }
        if (DrawPileUI.Instance != null)    DrawPileUI.Instance.UpdateDrawPile(drawPile.Count);
        if (DiscardPileUI.Instance != null) DiscardPileUI.Instance.SetCount(discardPile.Count);
        Debug.Log("TEST: draw pile now has " + drawPile.Count + " cards, discard pile has " + discardPile.Count + ".");
    }

    // Draw pile ran out: shuffle the discard pile (all but its top card) into a new draw pile.
    void ReshuffleDiscard()
    {
        if (discardPile.Count < 2) return;
        CardData top = discardPile[discardPile.Count - 1];
        discardPile.RemoveAt(discardPile.Count - 1);
        drawPile.AddRange(discardPile);
        discardPile.Clear();
        discardPile.Add(top);
        ShuffleDeck();
        if (DiscardPileUI.Instance != null) DiscardPileUI.Instance.SetCount(1);
        if (DrawPileUI.Instance != null)    DrawPileUI.Instance.UpdateDrawPile(drawPile.Count);
        if (DrawPileUI.Instance != null && DiscardPileUI.Instance != null)
            DrawPileUI.Instance.PlayReshuffle(DiscardPileUI.Instance.transform.position);
        Debug.Log("Draw pile was empty — reshuffled " + drawPile.Count + " cards from the discard pile.");
    }

    void ShuffleDeck()
    {
        for (int i = 0; i < drawPile.Count; i++)
        {
            int r = Random.Range(i, drawPile.Count);
            CardData temp = drawPile[i];
            drawPile[i] = drawPile[r];
            drawPile[r] = temp;
        }
    }

    public List<Player> GetActivePlayers()
    {
        return players.FindAll(p => !p.isEliminated);
    }

    public void EndTurn()
    {
        // An AI ending its turn draws back up to its hand size (you draw by tapping the pile).
        Player ending = GetCurrentPlayer();
        if (ending != null && ending.isAI && !ending.isEliminated && !gameOver)
        {
            int drawn = 0;
            while (ending.hand.hand.Count < ending.hand.maxHandSize && drawPile.Count > 0)
            {
                DrawCard(ending);
                drawn++;
            }
            if (drawn > 0 && DrawPileUI.Instance != null && AIHandUI.Instance != null)
            {
                Transform seat = AIHandUI.Instance.AreaOf(players.IndexOf(ending));
                if (seat != null) DrawPileUI.Instance.PlayDealTo(seat.position, drawn);
            }
        }

        // Gravel played this turn lands on the next skater now
        if (!gameOver) turnManager.ApplyPendingGravel();

        if (LetterTrackerUI.Instance != null) LetterTrackerUI.Instance.UpdateLetters();
        if (AIHandUI.Instance != null)        AIHandUI.Instance.RefreshAIHands();

        RecordEliminations();

        if (gameOver) return;

        List<Player> active = GetActivePlayers();
        if (active.Count <= 1)
        {
            CheckWinCondition();
            return;
        }

        // 1v1 trick matched: go back to the player who threw the original trick
        if (repeatCurrentTurn)
        {
            repeatCurrentTurn = false;
            do
            {
                currentPlayerIndex = (currentPlayerIndex - 1 + players.Count) % players.Count;
            }
            while (players[currentPlayerIndex].isEliminated);

            // Trick has gone all the way around — clear it so the originator plays freely
            turnManager.ClearLastTrick();

            Player repeatPlayer = GetCurrentPlayer();
            Debug.Log(repeatPlayer.playerName + " goes again! (1v1 trick matched)");

            if (repeatPlayer.isAI)
            {
                if (UIManager.Instance != null) UIManager.Instance.SetPlayerTurn(false);
                aiPlayer.TakeTurn(repeatPlayer);
            }
            else
            {
                if (HandUIManager.Instance != null) HandUIManager.Instance.RefreshHand();
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.SetPlayerTurn(true);
                    UIManager.Instance.UpdateStatus("Your trick was matched! You go again — play a card.");
                }
            }

            CheckWinCondition();
            return;
        }

        // Normal turn advance — skip eliminated players
        int attempts = 0;
        do
        {
            currentPlayerIndex = (currentPlayerIndex + 1) % players.Count;
            attempts++;
            if (attempts > players.Count) break;
        }
        while (players[currentPlayerIndex].isEliminated);

        // Skip Turn power-up / Granny Crossing: jump past the next active player(s)
        string skippedName = null;
        while (skipNextCount > 0 && GetActivePlayers().Count > 1)
        {
            skipNextCount--;
            Debug.Log("Skip power-up: " + GetCurrentPlayer().playerName + " loses a turn.");
            skippedName = GetCurrentPlayer().playerName;
            if (TableJuice.Instance != null) TableJuice.Instance.ShowSkipped(currentPlayerIndex);   // SKIPPED! stamp on their plate
            int safety = 0;
            do
            {
                currentPlayerIndex = (currentPlayerIndex + 1) % players.Count;
                safety++;
                if (safety > players.Count) break;
            }
            while (players[currentPlayerIndex].isEliminated);
        }

        // If the trick has gone all the way around back to the originator, clear it
        if (turnManager.GetLastTrickPlayed() != null &&
            currentPlayerIndex == turnManager.GetLastTrickOriginatorIndex())
        {
            turnManager.ClearLastTrick();
            Debug.Log("Trick completed the full round — cleared!");
        }

        Player current = GetCurrentPlayer();
        Debug.Log("It is now " + current.playerName + "'s turn.");

        // A Peek reveal (TableJuice.SayUntilCleared) stays open for the rest of the turn
        // that used it -- the turn is now over, so close it out here.
        if (TableJuice.Instance != null) TableJuice.Instance.ClearAllHeldBubbles();

        if (LetterTrackerUI.Instance != null) LetterTrackerUI.Instance.UpdateLetters();
        // Refresh the hand right away so the "you can play this" glow turns off the instant
        // it's no longer your turn (it was staying lit through the whole AI turn before).
        if (HandUIManager.Instance != null) HandUIManager.Instance.RefreshHand();

        // Walking into an active obstacle — show this player hitting it
        if (turnManager.IsNextPlayerBlocked() && TrickAnimationUI.Instance != null)
        {
            TrickAnimationUI.Instance.PlayEvent("hit obstacle", current.playerName.ToUpper() + "\nBLOCKED!");
            SoundManager.Instance?.PlayPlayerBlocked();
        }

        if (current.isAI)
        {
            if (UIManager.Instance != null) UIManager.Instance.SetPlayerTurn(false);
            aiPlayer.TakeTurn(current);
        }
        else
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetPlayerTurn(true);
                if (skippedName != null)
                    UIManager.Instance.UpdateStatus(skippedName + " loses a turn! Your turn again.");
            }
        }

        CheckWinCondition();
    }

    // Append any newly-eliminated players to the order, and drop any that recovered
    // back from the brink before being out for good.
    void RecordEliminations()
    {
        foreach (Player p in players)
        {
            if (p.isEliminated && !eliminationOrder.Contains(p))
                eliminationOrder.Add(p);
            else if (!p.isEliminated && eliminationOrder.Contains(p))
                eliminationOrder.Remove(p);
        }
    }

    // The AI closest to winning: fewest letters, random pick between ties.
    Player FewestLetters(List<Player> list)
    {
        int best = int.MaxValue;
        var tied = new List<Player>();
        foreach (Player p in list)
        {
            int n = p.lettersObtained.Count;
            if (n < best) { best = n; tied.Clear(); }
            if (n == best) tied.Add(p);
        }
        return tied[Random.Range(0, tied.Count)];
    }

    // 1 = winner (last standing). First player eliminated = last place.
    int GetPlace(Player p)
    {
        if (!p.isEliminated) return 1;
        int i = eliminationOrder.IndexOf(p);
        if (i < 0) return players.Count;
        return players.Count - i;
    }

    // Placement payout — grindy curve with a small consolation so players always
    // inch forward (base: 1st 30, 2nd 12, 3rd 4, last 2). The base is then scaled
    // by difficulty so harder games pay out more (see DifficultyPayoutMultiplier).
    int CoinsForPlace(int place)
    {
        int baseCoins;
        switch (place)
        {
            case 1:  baseCoins = 30; break;
            case 2:  baseCoins = 12; break;
            case 3:  baseCoins = 4;  break;
            default: baseCoins = 2;  break;
        }
        return Mathf.RoundToInt(baseCoins * DifficultyPayoutMultiplier());
    }

    // Tougher AI = bigger reward. Easy < Medium < Hard, so picking a harder
    // difficulty on the menu means every placement pays more Skate Tokens.
    float DifficultyPayoutMultiplier()
    {
        switch (GameSettings.Difficulty)
        {
            case Difficulty.Easy:       return 1.0f;
            case Difficulty.Hard:       return 2.0f;
            case Difficulty.Impossible: return 3.0f;
            default:                    return 1.5f;  // Medium
        }
    }

    public void CheckWinCondition()
    {
        if (gameOver) return;

        RecordEliminations();

        List<Player> active = GetActivePlayers();

        // The last players standing can all go out on the same resolution (both spell SKATE at
        // once). Nobody is active then, so neither branch below fired and the match hung forever.
        // Whoever went out last survived longest, so they take the win.
        if (active.Count == 0 && eliminationOrder.Count > 0)
            active = new List<Player> { eliminationOrder[eliminationOrder.Count - 1] };

        // Once you're knocked out, skip straight to the results: the AI with the fewest
        // letters wins (random pick if tied). Your place is already decided by when you went out.
        bool humanOut = players[0].isEliminated && active.Count > 1;
        if (active.Count == 1 || humanOut)
        {
            gameOver = true;
            Player winnerP = active.Count == 1 ? active[0] : FewestLetters(active);
            active = new List<Player> { winnerP };
            string winner = winnerP.playerName;
            Debug.Log(winner + " wins!");

            // Placement payout for the human (players[0])
            int place = GetPlace(players[0]);
            int coins = CoinsForPlace(place);
            LastPlace = place;
            LastCoinsEarned = coins;
            GameAnalytics.MatchEnd(GameSettings.Difficulty.ToString(), place,
                                   Mathf.RoundToInt(Time.time - matchStartTime),
                                   players[0].lettersObtained.Count);
            Economy.Add(coins);
            Debug.Log("You finished place " + place + " — earned " + coins + " coins. Balance: " + Economy.Coins);

            StartCoroutine(RevealWinner(winnerP, winner, place, coins));
        }
    }

    // The winning card's own animation (the AI's trick, or yours) is kicked off by the
    // caller right after this method returns, so we wait a frame and let it actually
    // play before showing "victory" and cutting to the Game Over screen. Without this,
    // the Game Over panel slams over the screen in the same frame and you never see
    // what the final play even was.
    int tourStartLetters;

    /// <summary>True once the win/lose screen is actually up (after the final animations).
    /// AchievementToast waits for this before replaying this game's achievements.</summary>
    public bool ResultsShown { get; private set; }

    IEnumerator RevealWinner(Player winnerP, string winner, int place, int coins)
    {
        yield return null;

        float waited = 0f;
        while (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying && waited < 6f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if (TrickAnimationUI.Instance != null)
        {
            TrickAnimationUI.Instance.PlayEvent("victory", winner.ToUpper() + "\nWINS!");
            waited = 0f;
            while (TrickAnimationUI.Instance.IsPlaying && waited < 4f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            // you didn't win: your skater sits down, bummed
            if (winnerP != players[0] && PixelSkaterAnims.Has("lose"))
            {
                TrickAnimationUI.Instance.PlayEvent("lose", players[0].playerName.ToUpper() + "\nGAME OVER");
                waited = 0f;
                while (TrickAnimationUI.Instance.IsPlaying && waited < 4f)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
        }

        FeedbackManager.Instance?.Win();

        if (UIManager.Instance != null)
        {
            bool humanWon = winnerP == players[0];
            if (humanWon) SoundManager.Instance?.PlayWin();
            else          SoundManager.Instance?.PlayLose();
            JuiceFX.GameOver(humanWon);

            UIManager.Instance.UpdateStatus(winner + " WINS!");
            UIManager.Instance.SetPlayerTurn(false);

            if (MenuManager.Instance != null)
                MenuManager.Instance.ShowGameOver(humanWon, winner, place, coins);
            else
                UIManager.Instance.ShowRestartButton();
            ResultsShown = true;
        }

        if (LetterTrackerUI.Instance != null)
            LetterTrackerUI.Instance.UpdateLetters();

        // Achievements unlock AFTER the win/lose screen is opened (same frame, no wait), so
        // their banners land on top of it instead of playing over the table first. No delay on
        // purpose: leaving the screen quickly must not skip the win count / unlocks.
        if (AchievementManager.Instance != null)
        {
            AchievementManager.Instance.OnGameEnd(winnerP);
            AchievementManager.Instance.CheckVeteran();
        }

        // Tour: save stars, pay first-clear rewards, and show a banner over the results.
        int newTourStars = 0;
        if (TourData.IsActive)
        {
            TourData.Level lvl = TourData.Active;
            int num = TourData.ActiveIndex + 1;
            int taken = Mathf.Max(0, players[0].lettersObtained.Count - tourStartLetters);
            int starsBefore = TourData.GetStars(TourData.ActiveIndex);
            TourData.Result r = TourData.Finish(winnerP == players[0], taken);
            if (r.won) newTourStars = Mathf.Max(0, r.stars - starsBefore);
            if (r.won)
            {
                string desc = r.stars + " of 3 stars";
                if (r.firstClear)
                    desc += "\nReward: " + TourData.RewardText(lvl);
                if (r.firstThreeStar)
                    desc += "\n3-star bonus: +" + TourData.ThreeStarBonus + " " + Economy.TokenName;
                AchievementToast.Show("Level " + num + ": " + lvl.name, desc, r.tokensPaid, "TOUR LEVEL CLEARED!");
            }
            else
            {
                AchievementToast.Show("Level " + num + ": " + lvl.name,
                                      "Not this time. Win the match to earn stars.", 0, "TOUR");
            }
        }

        // Profile: XP for the match, level-up rewards and LEVEL UP! banners.
        PlayerProfile.MatchXp mx = PlayerProfile.OnMatchEnd(winnerP == players[0], newTourStars);
        DailyManager.Instance?.OnGamePlayed();
        XpResultsUI.Show(mx);
        ImpossibleUnlock.CheckEarned();   // banner the first time Level 15 + 10 Hard wins are reached       // "LEVEL 3   +125 XP" + filling bar under the token pill
    }
}
