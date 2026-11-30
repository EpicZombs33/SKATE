using System.Collections.Generic;

/// <summary>
/// One player's hand of cards — a thin wrapper around a List&lt;CardData&gt; with the
/// helpers the game logic needs (add/remove, look up by name, hand-full check).
/// </summary>
public class PlayerHand
{
    public List<CardData> hand = new List<CardData>();   // the cards currently held
    public int maxHandSize = 5;                          // cards you refill to each turn

    /// <summary>Add a drawn card to the hand.</summary>
    public void AddCard(CardData card)
    {
        hand.Add(card);
    }

    /// <summary>Remove a specific card instance (by reference) — used when a card is played.</summary>
    public void RemoveCard(CardData card)
    {
        hand.Remove(card);
    }

    /// <summary>True if the hand holds any card with this name.</summary>
    public bool HasCard(string cardName)
    {
        return hand.Exists(c => c.cardName == cardName);
    }

    /// <summary>The first card in hand with this name, or null if none.</summary>
    public CardData GetCard(string cardName)
    {
        return hand.Find(c => c.cardName == cardName);
    }

    /// <summary>True once the hand has reached its maximum size.</summary>
    public bool IsHandFull()
    {
        return hand.Count >= maxHandSize;
    }

    /// <summary>
    /// A trick card in hand that can answer the active trick — prefers an exact-name
    /// match, then a Wildcard. If the active trick itself is a Wildcard, any trick works.
    /// Returns null if nothing matches.
    /// </summary>
    public CardData GetMatchingTrick(string activeTrickName)
    {
        if (activeTrickName == "Wildcard")
        {
            // Active trick is a Wildcard — any trick matches; save real Wildcards if possible.
            CardData real = hand.Find(c => c.cardType == CardType.Trick && c.cardName != "Wildcard");
            return real != null ? real : hand.Find(c => c.cardType == CardType.Trick);
        }

        CardData exact = hand.Find(c => c.cardType == CardType.Trick && c.cardName == activeTrickName);
        return exact != null ? exact : hand.Find(c => c.cardType == CardType.Trick && c.cardName == "Wildcard");
    }

    /// <summary>True if the hand can answer the active trick (exact match or a Wildcard).</summary>
    public bool HasMatchingTrick(string activeTrickName)
    {
        return GetMatchingTrick(activeTrickName) != null;
    }
}
