using UnityEngine;

/// <summary>
/// Landing chance: every trick played rolls to see if it lands, whether you're setting it or matching it.
///
/// Every trick has its own chance, easiest to hardest (Medium):
///   Basic    Ollie 96, Pop-Shove-It 95, Tail Grab 94
///   Street   Kickflip 92, Heelflip 91, 50-50 Grind 90, 5-0 Grind 89
///   Pro      Noseslide 87, Nosegrind 86, Impossible 82
///
/// Difficulty: your tricks  Easy +5, Hard -5, Impossible -10
///             AI tricks    Easy -5, Hard +3, Impossible +6
/// Board Wax:  +15% on your next 3 tricks.
/// Safety net: bail a Pro trick and your next Pro trick gets +10% (Pro only).
/// Always kept between 50% and 99%.
/// </summary>
public static class LandingChance
{
    public enum Tier { Basic, Street, Pro }

    public const int WaxBonus = 15, SafetyNetBonus = 10, WaxTricks = 3;
    const int MinChance = 50, MaxChance = 99;

    public static Tier TierOf(string trick)
    {
        switch (trick)
        {
            case "Ollie": case "Pop-Shove-It": case "Tail Grab":
                return Tier.Basic;
            case "Kickflip": case "Heelflip": case "50-50 Grind": case "5-0 Grind":
                return Tier.Street;
            default:                                   // Noseslide, Nosegrind, Impossible
                return Tier.Pro;
        }
    }

    public static string TierName(Tier t) => t == Tier.Basic ? "BASIC" : t == Tier.Street ? "STREET" : "PRO";

    // Medium chance for each trick, easiest to hardest.
    static int BaseChance(string trick)
    {
        switch (trick)
        {
            case "Ollie":        return 96;
            case "Pop-Shove-It": return 95;
            case "Tail Grab":    return 94;
            case "Kickflip":     return 92;
            case "Heelflip":     return 91;
            case "50-50 Grind":  return 90;
            case "5-0 Grind":    return 89;
            case "Noseslide":    return 87;
            case "Nosegrind":    return 86;
            case "Impossible":   return 82;
            case "Boardslide":   return 86;
            case "Varial Flip":  return 85;
            case "Smith Grind":  return 83;
            case "Hardflip":     return 81;
            case "360 Flip":     return 80;
            default:             return 90;
        }
    }

    static int DifficultyMod(bool isAI)
    {
        switch (GameSettings.Difficulty)
        {
            case Difficulty.Easy:       return isAI ? -5 : 5;
            case Difficulty.Hard:       return isAI ?  3 : -5;
            case Difficulty.Impossible: return isAI ?  6 : -10;
            default:                    return 0;
        }
    }

    /// <summary>Chance (in %) that this player lands this trick right now. player null = you, no bonuses.</summary>
    public static int ChanceFor(Player player, string trick)
    {
        if (string.IsNullOrEmpty(trick) || trick == "Wildcard") return 0;
        Tier t = TierOf(trick);
        bool isAI = player != null && player.isAI;
        int c = BaseChance(trick) + DifficultyMod(isAI);
        if (player != null)
        {
            if (player.waxCharges > 0) c += WaxBonus;
            if (player.proSafetyNet && t == Tier.Pro) c += SafetyNetBonus;
        }
        return Mathf.Clamp(c, MinChance, MaxChance);
    }

    /// <summary>
    /// Rolls one attempt and updates Board Wax and the safety net. True = landed.
    /// </summary>
    public static bool Roll(Player player, string trick, out int chance)
    {
        chance = ChanceFor(player, trick);
        if (chance <= 0) return true;
        // The first-game tutorial waits for your trick to be set and matched — no bails while it runs.
        if (TutorialManager.IsOn) return true;
        bool landed = Random.Range(0, 100) < chance;

        Tier t = TierOf(trick);
        if (player.waxCharges > 0) player.waxCharges--;
        if (t == Tier.Pro) player.proSafetyNet = !landed;     // bail a Pro trick -> next Pro gets +10%
        return landed;
    }
}
