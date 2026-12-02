using System.Collections.Generic;

/// <summary>
/// Builds the full draw deck (all card copies) at the start of a game. GameManager
/// takes this list, shuffles it, and deals from it. Edit the counts in BuildDeck to
/// change how common each card is.
/// </summary>
public class DeckManager
{
    public List<CardData> deck = new List<CardData>();

    /// <summary>Fills <see cref="deck"/> with every card (name × count). Called once per game.</summary>
    public void BuildDeck()
    {
        deck.Clear();

        // --- TRICK CARDS (104 total — 10 per trick × 10 tricks, + 4 Wildcards) ---
        AddCards("Ollie",       CardType.Trick, "", 0, "", 10);
        AddCards("Kickflip",    CardType.Trick, "", 0, "", 10);
        AddCards("Heelflip",    CardType.Trick, "", 0, "", 10);
        AddCards("Pop-Shove-It",CardType.Trick, "", 0, "", 10);
        AddCards("Impossible",  CardType.Trick, "", 0, "", 10);
        AddCards("50-50 Grind", CardType.Trick, "", 0, "", 10);
        AddCards("5-0 Grind",   CardType.Trick, "", 0, "", 10);
        AddCards("Noseslide",   CardType.Trick, "", 0, "", 10);
        AddCards("Nosegrind",   CardType.Trick, "", 0, "", 10);
        AddCards("Tail Grab",   CardType.Trick, "", 0, "", 10);

        // Wildcard — rare trick that matches ANY active trick (and any trick matches it)
        AddCards("Wildcard",    CardType.Trick, "", 0, "", 6);

        // --- OBSTACLE CARDS (24 total) — each blocks the next player from playing a trick ---
        AddCards("Work Zone",       CardType.Obstacle, "Next player cannot play a Trick card", 0, "", 6);
        AddCards("Police",          CardType.Obstacle, "Next player cannot play a Trick card", 0, "", 6);
        AddCards("Granny Crossing", CardType.Obstacle, "Next player cannot play a Trick card", 0, "", 4);
        AddCards("Grocery Cart",    CardType.Obstacle, "Next player cannot play a Trick card", 0, "", 4);
        AddCards("Gravel",          CardType.Obstacle, "Next player cannot play a Trick card", 0, "", 4);

        // --- RECOVERY CARDS (18 total — one per trick group) ---
        AddCards("Bandage",       CardType.Recovery, "Recover 1 letter",  1, "Ollie",        3);
        AddCards("Duct Tape",     CardType.Recovery, "Recover 1 letter",  1, "Pop-Shove-It", 3);
        AddCards("Ice Pack",      CardType.Recovery, "Recover 1 letter",  1, "Noseslide",    3);
        AddCards("Super Glue",    CardType.Recovery, "Recover 1 letter",  1, "Tail Grab",    3);
        AddCards("Medic Spray",   CardType.Recovery, "Recover 2 letters", 2, "Impossible",   3);
        AddCards("First Aid Kit", CardType.Recovery, "Recover 2 letters", 2, "50-50 Grind",  3);

        // --- SPECIAL CARDS are NOT shuffled into the deck ---
        // They're dealt to players at the start of the game (see BuildSpecialPool +
        // GameManager.DealSpecialCards). Players never draw more during the game.
    }

    /// <summary>
    /// The special-card pool. Dealt out at game start (each player gets 2, or 3 in a
    /// 1v1) into their separate special hand — these never enter the draw deck.
    /// </summary>
    public List<CardData> BuildSpecialPool()
    {
        List<CardData> pool = new List<CardData>();
        AddTo(pool, "Recover 3",     CardType.Special, "Recover 3 letters", 3, "", 2);
        AddTo(pool, "Break the Law", CardType.Special, "Cancel a Police obstacle card", 0, "", 2);
        AddTo(pool, "Safe Card",     CardType.Special, "Save yourself from getting a letter", 0, "", 4);
        AddTo(pool, "Swap",          CardType.Special, "Trade hands with a random opponent", 0, "", 2);
        return pool;
    }

    // Adds 'count' identical copies of a card to the draw deck.
    void AddCards(string name, CardType type, string desc, int recovery, string required, int count)
    {
        AddTo(deck, name, type, desc, recovery, required, count);
    }

    // Adds 'count' identical copies of a card to any list.
    void AddTo(List<CardData> list, string name, CardType type, string desc, int recovery, string required, int count)
    {
        for (int i = 0; i < count; i++)
        {
            list.Add(new CardData
            {
                cardName           = name,
                cardType           = type,
                description        = desc,
                recoveryAmount     = recovery,
                requiredTrickCard  = required
            });
        }
    }
}
