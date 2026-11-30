/// <summary>
/// The kind of a card — drives how it behaves when played (see TurnManager.PlayCard).
/// </summary>
public enum CardType
{
    Trick,     // a skate trick; the next players must match it or take a letter
    Obstacle,  // blocks the next player (Cone / Police)
    Recovery,  // removes a letter (needs the matching trick card in hand)
    Special,   // Safe Card / Break the Law / Recover 3
    Letter     // reserved — not used as a playable card
}

/// <summary>
/// Plain data for a single card. Marked [System.Serializable] so it shows in the
/// Inspector and can be created in bulk by DeckManager. Each copy in the deck is its
/// own instance, so cards are compared by reference (important for hand.Remove).
/// </summary>
[System.Serializable]
public class CardData
{
    public string   cardName;          // display name, e.g. "Kickflip", "Police", "Recovery 1"
    public CardType cardType;          // how this card behaves when played
    public string   description;       // short flavor / help text
    public int      recoveryAmount;    // how many letters it removes (Recovery / Recover 3 only)
    public string   requiredTrickCard; // trick a Recovery card needs in hand to be usable
}
