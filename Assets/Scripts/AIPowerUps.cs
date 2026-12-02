using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AI power-ups — only on Hard (2 per AI per game) and Impossible (3 per AI per game).
/// Each AI gets a random stash at the start of the game and uses them at smart moments,
/// with the same limits as you: 1 per turn, and per game Shield x2, Skip x2, Reroll x2.
/// Every use is announced with a bubble by their seat + a line in the turn message.
///
///   Letter Shield — when they're on T or E
///   Extra Draw    — facing a trick they can't match
///   Hand Reroll   — facing a trick they can't match and no Wildcard to save them
///   Skip Turn     — sometimes, when you're doing better than them
///
/// Called by AIPlayer at the start of each AI action (TryUse).
/// </summary>
public static class AIPowerUps
{
    static readonly string[] Kinds = { "pu_shield", "pu_draw", "pu_reroll", "pu_skip" };
    static readonly Dictionary<string, int> GameCap = new Dictionary<string, int>
        { { "pu_shield", 2 }, { "pu_skip", 2 }, { "pu_reroll", 2 } };

    class Stash
    {
        public readonly List<string> items = new List<string>();
        public readonly Dictionary<string, int> used = new Dictionary<string, int>();
    }

    static readonly Dictionary<Player, Stash> stashes = new Dictionary<Player, Stash>();
    static GameManager forGame;

    static int StashSize()
    {
        switch (GameSettings.Difficulty)
        {
            case Difficulty.Hard:       return 2;
            case Difficulty.Impossible: return 3;
            default:                    return 0;   // Easy / Medium: no AI power-ups
        }
    }

    static Stash Get(Player ai)
    {
        var gm = GameManager.Instance;
        if (gm != forGame) { stashes.Clear(); forGame = gm; }   // new game -> new stashes
        if (!stashes.TryGetValue(ai, out var s))
        {
            s = new Stash();
            int n = StashSize();
            for (int i = 0; i < n; i++) s.items.Add(Kinds[Random.Range(0, Kinds.Length)]);
            stashes[ai] = s;
        }
        return s;
    }

    /// <summary>Lets the AI use one power-up if it makes sense right now. Returns true if it used one.</summary>
    public static bool TryUse(Player ai)
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.gameOver || ai == null || !ai.isAI || ai.isEliminated) return false;
        if (StashSize() == 0) return false;
        var s = Get(ai);
        if (s.items.Count == 0) return false;

        var tm = gm.turnManager;
        CardData trick = tm != null ? tm.GetLastTrickPlayed() : null;
        bool facingTrick = trick != null && tm.GetLastTrickOriginatorIndex() != gm.players.IndexOf(ai);
        bool canMatch = false, hasWild = false;
        foreach (var c in ai.hand.hand)
        {
            if (c == null || c.cardType != CardType.Trick) continue;
            if (c.cardName == "Wildcard") hasWild = true;
            if (facingTrick && TurnManager.TricksMatch(c.cardName, trick.cardName)) canMatch = true;
        }
        Player you = gm.players[0];

        // 1) Letter Shield when they're close to being out
        if (Has(s, "pu_shield") && ai.lettersObtained.Count >= 3 && ai.shieldCharges == 0)
        {
            ai.shieldCharges++;
            return Used(ai, s, "pu_shield", "SHIELD UP!", "put up a Letter Shield!");
        }
        // 2) Extra Draw when they can't match the trick
        if (Has(s, "pu_draw") && facingTrick && !canMatch && gm.DrawPileCount > 0 &&
            ai.hand.hand.Count < Mathf.Min(ai.hand.maxHandSize + 1, PowerUpManager.AbsoluteMaxCards))
        {
            gm.DrawCard(ai);
            return Used(ai, s, "pu_draw", "EXTRA DRAW!", "used an Extra Draw!");
        }
        // 3) Hand Reroll when they can't match and have no Wildcard
        if (Has(s, "pu_reroll") && facingTrick && !canMatch && !hasWild && gm.DrawPileCount > 0)
        {
            var old = new List<CardData>(ai.hand.hand);
            ai.hand.hand.Clear();
            for (int i = 0; i < ai.hand.maxHandSize && gm.DrawPileCount > 0; i++) gm.DrawCard(ai);
            gm.ReturnToDrawPile(old);
            return Used(ai, s, "pu_reroll", "HAND REROLL!", "rerolled their hand!");
        }
        // 4) Skip Turn sometimes, when you're doing better than them
        if (Has(s, "pu_skip") && !facingTrick && you.lettersObtained.Count < ai.lettersObtained.Count &&
            Random.value < 0.5f)
        {
            gm.AddSkip(1);
            return Used(ai, s, "pu_skip", "SKIP TURN!", "used Skip Turn — the next player loses their turn!");
        }
        return false;
    }

    static bool Has(Stash s, string id)
    {
        if (!s.items.Contains(id)) return false;
        return !(GameCap.TryGetValue(id, out int cap) && (s.used.TryGetValue(id, out int n) ? n : 0) >= cap);
    }

    static bool Used(Player ai, Stash s, string id, string bubble, string status)
    {
        s.items.Remove(id);
        s.used[id] = (s.used.TryGetValue(id, out int n) ? n : 0) + 1;
        var gm = GameManager.Instance;
        int idx = gm.players.IndexOf(ai);
        TableJuice.Instance?.PowerUpPop(idx, id, bubble);
        UIManager.Instance?.UpdateStatus(ai.playerName + " " + status);
        if (AIHandUI.Instance != null) AIHandUI.Instance.RefreshAIHands();
        SoundManager.Instance?.PlayButtonClick();
        Debug.Log("AI power-up: " + ai.playerName + " used " + id);
        return true;
    }
}
