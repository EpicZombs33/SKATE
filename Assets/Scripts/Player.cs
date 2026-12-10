using System.Collections.Generic;

/// <summary>
/// A single player (the human or an AI). Holds their hand, their S-K-A-T-E letters,
/// and elimination state. Pure data + simple logic — no Unity or UI code here.
/// </summary>
public class Player
{
    public string playerName;
    public PlayerHand hand = new PlayerHand();                 // the 5-card playing hand (refilled each turn)
    public PlayerHand specialHand = new PlayerHand();          // special cards dealt at game start — NOT refilled, don't count toward the 5
    public List<string> lettersObtained = new List<string>();  // letters earned (S,K,A,T,E)
    public bool isEliminated = false;                          // true once all 5 letters spelled
    public bool isAI = false;                                  // human = players[0]; rest are AI
    public int avatarIndex = -1;                               // index into AINames.Avatars (-1 = none yet)

    // AI personality: 0 = cautious/defensive, 1 = aggressive.
    // Drives how often this AI blocks, when it recovers, and when it uses a Safe Card.
    public float aiAggression = 0.6f;

    // Letter Shield power-up: each charge blocks one letter that would be given.
    public int shieldCharges = 0;

    // Landing chance: Board Wax charges (+15% each trick) and the Pro-trick safety net (+10% after a Pro bail).
    public int waxCharges = 0;
    public bool proSafetyNet = false;

    private string[] skateLetters = { "S", "K", "A", "T", "E" };

    public Player(string name, bool ai = false)
    {
        playerName = name;
        isAI = ai;
    }

    /// <summary>
    /// Give this player their next S-K-A-T-E letter (a Letter Shield charge can block it).
    /// Sets isEliminated once all five letters are collected.
    /// </summary>
    public void GiveLetter()
    {
        // Letter Shield power-up — consume a charge and block this letter entirely.
        if (shieldCharges > 0)
        {
            shieldCharges--;
            if (!isAI && UIManager.Instance != null)
                UIManager.Instance.UpdateStatus("Letter Shield blocked a letter!");
            return;
        }

        if (lettersObtained.Count < skateLetters.Length)
        {
            lettersObtained.Add(skateLetters[lettersObtained.Count]);
            if (!isAI) PlayerProfile.OnLetterTaken();
        }

        if (AchievementManager.Instance != null)
            AchievementManager.Instance.OnLetterGiven(this);

        bool goingOut = lettersObtained.Count >= skateLetters.Length && !isEliminated;
        if (goingOut) { JuiceFX.Eliminated(!isAI); SoundManager.Instance?.PlayEliminated(); }
        else          JuiceFX.LetterTaken(!isAI);

        if (lettersObtained.Count >= skateLetters.Length)
        {
            isEliminated = true;
            if (LetterTrackerUI.Instance != null)
                LetterTrackerUI.Instance.UpdateLetters();
        }
    }

    /// <summary>Remove up to <paramref name="amount"/> letters (Recovery cards). Un-eliminates if needed.</summary>
    public void RecoverLetters(int amount)
    {
        // Notify before removing so achievement manager sees the pre-recovery count
        if (AchievementManager.Instance != null)
            AchievementManager.Instance.OnBeforeRecoverLetters(this);

        for (int i = 0; i < amount; i++)
        {
            if (lettersObtained.Count > 0)
                lettersObtained.RemoveAt(lettersObtained.Count - 1);
        }
        isEliminated = false;
    }

    /// <summary>The earned letters as a string, e.g. "SKA".</summary>
    public string GetLetterProgress()
    {
        return string.Join("", lettersObtained);
    }
}
