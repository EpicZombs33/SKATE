using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class AIPlayer : MonoBehaviour
{
    [Header("Pacing — seconds an AI 'thinks' before acting")]
    public float thinkTimeMin = 0.8f;
    public float thinkTimeMax = 1.8f;

    [Header("Difficulty")]
    [Range(0f, 0.6f)]
    [Tooltip("Chance per decision that an AI fumbles — takes a letter it could have matched. " +
             "Higher = easier for the player. 0 = perfect play.")]
    public float mistakeChance = 0.15f;

    private GameManager gameManager;
    private TurnManager turnManager;

    void Start()
    {
        gameManager = GameManager.Instance;
        turnManager = gameManager.turnManager;
    }

    public void TakeTurn(Player aiPlayer)
    {
        StartCoroutine(TakeTurnRoutine(aiPlayer));
    }

    IEnumerator TakeTurnRoutine(Player aiPlayer)
    {
        // Wait for the last play's animation first, so the AI's thinking is actually seen
        while (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying)
            yield return null;
        if (gameManager.gameOver) yield break;

        // Whose turn + a "..." thinking bubble while the AI decides (feels like a real player)
        if (UIManager.Instance != null) UIManager.Instance.UpdateStatus(aiPlayer.playerName + "'s turn...");
        TableJuice.Instance?.Thinking(aiPlayer, true);
        // Slower on purpose (testers wanted to follow along): 1.5x the Inspector values.
        yield return new WaitForSeconds(Random.Range(thinkTimeMin, thinkTimeMax) * 1.5f);
        TableJuice.Instance?.Thinking(aiPlayer, false);

        if (gameManager.gameOver) yield break;

        // Don't act while the previous play's animation is still on screen — keeps turns
        // from overlapping and stacking animations on top of each other.
        while (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying)
            yield return null;

        if (gameManager.gameOver) yield break;

        // Hard / Impossible: the AI may use one power-up first (announced with a bubble)
        if (AIPowerUps.TryUse(aiPlayer))
        {
            yield return new WaitForSeconds(1.5f);   // let you see it before it plays
            if (gameManager.gameOver) yield break;
        }

        // --- Blocked by obstacle ---
        if (turnManager.IsNextPlayerBlocked())
        {
            string blocker = turnManager.GetLastObstacle();
            bool countered = false;

            if (blocker == "Police")
            {
                CardData breakLaw = GetCardByName(aiPlayer, "Break the Law");
                if (breakLaw != null)
                {
                    // Free counter — the block is lifted and the AI carries on with a
                    // normal turn instead of wasting it (matches the human's rules).
                    PlayAICard(aiPlayer, breakLaw);
                    turnManager.ClearBlock();
                    countered = true;
                    yield return new WaitForSeconds(0.9f);
                    if (gameManager.gameOver) yield break;
                    while (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying)
                        yield return null;
                    if (gameManager.gameOver) yield break;
                }
            }

            if (!countered)
            {
                CardData recovery = GetPlayableRecovery(aiPlayer);
                if (recovery != null)
                {
                    PlayAICard(aiPlayer, recovery);
                    gameManager.EndTurn();
                    yield break;
                }

                turnManager.ConsumeBlock();   // uses one charge (Grocery Cart blocks 2 players)
                Debug.Log(aiPlayer.playerName + " is blocked and skips!");
                gameManager.EndTurn();
                yield break;
            }
        }

        // --- Respond to an active trick ---
        CardData lastTrick = turnManager.GetLastTrickPlayed();
        if (lastTrick != null)
        {
            bool isOneVOne = gameManager.IsOneVOne();
            bool canMatch  = aiPlayer.hand.HasMatchingTrick(lastTrick.cardName);

            if (isOneVOne)
            {
                if (canMatch)
                {
                    Player opponent = GetNextActivePlayer(aiPlayer);
                    bool aiIsLosing = opponent != null &&
                                      aiPlayer.lettersObtained.Count > opponent.lettersObtained.Count;

                    // Matching gives the opponent another turn, so only match when not losing.
                    // A fumble (only when safe from elimination) makes the AI feel human.
                    bool fumble = ShouldFumble() && aiPlayer.lettersObtained.Count < 3;

                    if (!aiIsLosing && !fumble)
                    {
                        CardData match = aiPlayer.hand.GetMatchingTrick(lastTrick.cardName);
                        PlayAICard(aiPlayer, match);
                        if (!turnManager.LastTrickBailed) gameManager.SetRepeatTurn();   // a bailed match gives no repeat
                        gameManager.EndTurn();
                        yield break;
                    }
                }

                turnManager.TakeLetterInstead(aiPlayer);
                if (!aiPlayer.isEliminated)
                {
                    CardData anyCard = GetBestFreePlay(aiPlayer, null);
                    if (anyCard != null)
                    {
                        yield return StartCoroutine(BeatBeforeNewTrick(aiPlayer, "took a letter"));
                        PlayAICard(aiPlayer, anyCard);
                    }
                }
                gameManager.EndTurn();
                yield break;
            }

            // Normal (3+ active players): play Safe Card when cornered and can't match
            if (!canMatch)
            {
                CardData safeCard = GetCardByName(aiPlayer, "Safe Card");
                if (safeCard != null && aiPlayer.lettersObtained.Count >= SafeCardThreshold(aiPlayer))
                {
                    // Free action — cancels the trick without using up the AI's card for the
                    // turn, so it follows up with a real play too (matches the human's rules).
                    PlayAICard(aiPlayer, safeCard);
                    CardData anyCard = GetBestFreePlay(aiPlayer, GetNextActivePlayer(aiPlayer));
                    if (anyCard != null)
                    {
                        yield return StartCoroutine(BeatBeforeNewTrick(aiPlayer, "played a Safe Card"));
                        PlayAICard(aiPlayer, anyCard);
                    }
                    gameManager.EndTurn();
                    yield break;
                }
            }

            if (canMatch)
            {
                // Fumble: occasionally blow a trick it could have landed — but never when that
                // would put it at risk of elimination, so the mistakes stay believable.
                if (ShouldFumble() && aiPlayer.lettersObtained.Count < 3)
                {
                    Debug.Log(aiPlayer.playerName + " fumbles the trick and takes a letter!");
                    turnManager.TakeLetterInstead(aiPlayer);
                    gameManager.EndTurn();
                    yield break;
                }

                CardData match = aiPlayer.hand.GetMatchingTrick(lastTrick.cardName);
                PlayAICard(aiPlayer, match);
                gameManager.EndTurn();
                yield break;
            }

            // Can't match and no Safe Card — take the letter
            turnManager.TakeLetterInstead(aiPlayer);
            gameManager.EndTurn();
            yield break;
        }

        // --- Free play (no trick to respond to) ---
        Player nextPlayer = GetNextActivePlayer(aiPlayer);
        CardData freeCard = GetBestFreePlay(aiPlayer, nextPlayer);
        if (freeCard != null)
        {
            PlayAICard(aiPlayer, freeCard);
            gameManager.EndTurn();
            yield break;
        }

        turnManager.TakeLetterInstead(aiPlayer);
        gameManager.EndTurn();
    }

    // After the AI takes a letter or cancels the trick with a Safe Card, it gets to play again.
    // Doing both in the same instant hid the first action, so it looked like the AI dropped a
    // different trick on top of yours. Say what happened, let the animation finish, then pause.
    IEnumerator BeatBeforeNewTrick(Player aiPlayer, string what)
    {
        string line = aiPlayer.playerName + " " + what + ". Now they set a new trick!";
        if (UIManager.Instance != null) UIManager.Instance.UpdateStatus(line);
        yield return null;
        float waited = 0f;
        while (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying && waited < 4f)
        {
            waited += Time.deltaTime;
            yield return null;
        }
        // say it again once the MISSED! animation is gone, then give time to read it
        if (UIManager.Instance != null) UIManager.Instance.UpdateStatus(line);
        yield return new WaitForSeconds(2.8f);
    }

    // Triggers the fly-to-center animation then processes the card play
    void PlayAICard(Player aiPlayer, CardData card)
    {
        // Leading with a Wildcard? The AI has to call a trick too, same as you do.
        string wildChoice = null;
        if (card.cardType == CardType.Trick && card.cardName == "Wildcard" &&
            turnManager.GetLastTrickPlayed() == null)
            wildChoice = ChooseWildTrick(aiPlayer);

        CardDisplay.PlayOwner = GameManager.Instance.players.IndexOf(aiPlayer);   // their skater on the pile
        if (CardAnimator.Instance != null)
        {
            int idx = GameManager.Instance.players.IndexOf(aiPlayer);
            CardAnimator.Instance.PlayCard(card, CardAnimator.Instance.GetAIStartPosition(idx));
        }
        turnManager.PlayCard(aiPlayer, card, wildChoice);
        bool bailed = turnManager.LastTrickBailed;      // the BAILED! animation is already playing
        if (LastPlayedUI.Instance != null)
            LastPlayedUI.Instance.ShowCard(card, aiPlayer.playerName);
        TableJuice.Instance?.OnAICard(aiPlayer, card);   // trash talk bubble
        if (card.cardType == CardType.Trick && !bailed)
        {
            SoundManager.Instance?.QueueTrickSound(string.IsNullOrEmpty(turnManager.LastTrickName) ? card.cardName : turnManager.LastTrickName);
            if (TrickAnimationUI.Instance != null)      // a Wildcard match animates the trick it matched
                TrickAnimationUI.Instance.PlayTrickAnimation(
                    string.IsNullOrEmpty(turnManager.LastTrickName) ? card.cardName : turnManager.LastTrickName, aiPlayer.playerName);
        }
        else
        {
            SoundManager.Instance?.PlayCardPlayed();
        }
    }

    /// <summary>
    /// Which trick an AI calls when it leads a Wildcard. Hard and Impossible call something
    /// they are already holding, so they can match it when play comes back around; the
    /// easier AIs just call at random. Nobody looks at anyone else's hand.
    /// </summary>
    string ChooseWildTrick(Player self)
    {
        string[] tricks = DeckManager.TrickNames;

        if (GameSettings.Difficulty == Difficulty.Hard ||
            GameSettings.Difficulty == Difficulty.Impossible)
        {
            string best = null;
            int bestCount = 0;
            foreach (string t in tricks)
            {
                int n = 0;
                foreach (CardData c in self.hand.hand) if (c.cardName == t) n++;
                if (n > bestCount) { bestCount = n; best = t; }
            }
            if (best != null) return best;
        }

        return tricks[Random.Range(0, tricks.Length)];
    }

    CardData GetBestFreePlay(Player self, Player nextPlayer)
    {
        // Recover when cornered — aggressive AIs hoard longer (4), cautious recover early (3)
        if (self.lettersObtained.Count >= RecoverThreshold(self))
        {
            CardData recovery = GetPlayableRecovery(self);
            if (recovery != null) return recovery;

            CardData recover3 = GetCardByName(self, "Recover 3");
            if (recover3 != null) return recover3;
        }

        // Bad hand? Gamble with a Swap — trade for a random opponent's hand.
        CardData swap = GetCardByName(self, "Swap");
        if (swap != null && CountTricks(self) < 2)
            return swap;

        // Go for the kill if the next player is on their last letter
        if (nextPlayer != null && nextPlayer.lettersObtained.Count >= 4)
        {
            CardData killTrick = GetBestTrickCard(self);
            if (killTrick != null) return killTrick;
        }

        // Block — chance based on personality, so the AIs don't relentlessly gang the player
        if (nextPlayer != null && ShouldPlayObstacle(self, nextPlayer))
        {
            CardData obstacle = GetBestObstacleCard(self);
            if (obstacle != null) return obstacle;
        }

        // Normal trick play
        CardData trick = GetBestTrickCard(self);
        if (trick != null) return trick;

        // Obstacle as fallback
        CardData obs = GetBestObstacleCard(self);
        if (obs != null) return obs;

        return GetPlayableRecovery(self);
    }

    // ── Personality / difficulty knobs ───────────────────────────────────
    bool ShouldFumble() => Random.value < mistakeChance;

    // Aggressive AIs wait until 4 letters to recover; everyone else recovers at 3
    int RecoverThreshold(Player self) => self.aiAggression >= 0.75f ? 4 : 3;

    // Cautious AIs burn a Safe Card early (2); aggressive ones hold it until 4
    int SafeCardThreshold(Player self) =>
        self.aiAggression < 0.4f ? 2 : (self.aiAggression >= 0.75f ? 4 : 3);

    bool ShouldPlayObstacle(Player self, Player nextPlayer)
    {
        // Block the human only *sometimes* (scaled by aggression) instead of every single turn
        if (!nextPlayer.isAI) return Random.value < self.aiAggression;
        // Block a rival AI only once it's genuinely threatening, and still chance-based
        return nextPlayer.lettersObtained.Count >= 3 && Random.value < self.aiAggression;
    }

    // Prefer the trick we have the most copies of — harder for opponents to match
    CardData GetBestTrickCard(Player self)
    {
        Dictionary<string, CardData> bestByName = new Dictionary<string, CardData>();
        Dictionary<string, int> countByName = new Dictionary<string, int>();

        foreach (var card in self.hand.hand)
        {
            if (card.cardType != CardType.Trick) continue;
            if (!bestByName.ContainsKey(card.cardName))
            {
                bestByName[card.cardName] = card;
                countByName[card.cardName] = 0;
            }
            countByName[card.cardName]++;
        }

        string best = "";
        int bestCount = 0;
        foreach (var kvp in countByName)
        {
            if (kvp.Value > bestCount) { bestCount = kvp.Value; best = kvp.Key; }
        }

        return best != "" ? bestByName[best] : null;
    }

    // Prefer Police over Cone — forces opponents to spend a Break the Law card
    CardData GetBestObstacleCard(Player self)
    {
        CardData police = GetCardByName(self, "Police");
        if (police != null) return police;
        return GetCardOfType(self, CardType.Obstacle);
    }

    Player GetNextActivePlayer(Player self)
    {
        List<Player> all = gameManager.players;
        int selfIndex = all.IndexOf(self);
        for (int i = 1; i <= all.Count; i++)
        {
            Player candidate = all[(selfIndex + i) % all.Count];
            if (!candidate.isEliminated) return candidate;
        }
        return null;
    }

    CardData GetPlayableRecovery(Player player)
    {
        return player.hand.hand.Find(c =>
            c.cardType == CardType.Recovery &&
            player.hand.HasCard(c.requiredTrickCard));
    }

    CardData GetCardOfType(Player player, CardType type)
    {
        return player.hand.hand.Find(c => c.cardType == type);
    }

    // Searches both the regular hand and the special hand (so the AI can use the
    // Safe Card / Break the Law / Recover 3 specials it was dealt at game start).
    CardData GetCardByName(Player player, string name)
    {
        CardData c = player.hand.hand.Find(x => x.cardName == name);
        if (c == null) c = player.specialHand.hand.Find(x => x.cardName == name);
        return c;
    }

    // How many trick cards the player holds (used to detect a "weak" hand for Swap).
    int CountTricks(Player player)
    {
        int n = 0;
        foreach (CardData c in player.hand.hand)
            if (c.cardType == CardType.Trick) n++;
        return n;
    }
}
