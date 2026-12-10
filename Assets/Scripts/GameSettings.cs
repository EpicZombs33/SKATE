using UnityEngine;

public enum Difficulty { Easy = 0, Medium = 1, Hard = 2, Impossible = 3 }

/// <summary>
/// Global, persistent game settings.
///
/// Difficulty is picked on the MainMenu and read by GameManager when the Game
/// scene loads. It's stored in PlayerPrefs, so it survives the scene change
/// (MainMenu → Game) AND app restarts — the player's last choice is remembered.
///
/// No GameObject needed; this is a plain static class you call from anywhere:
///   GameSettings.Difficulty = Difficulty.Hard;
///   if (GameSettings.Difficulty == Difficulty.Easy) ...
/// </summary>
public static class GameSettings
{
    const string DifficultyKey = "skate_difficulty";

    const string OpponentsKey = "skate_opponents";

    public static Difficulty Difficulty
    {
        // During a Tour match the level decides; your own menu pick stays saved.
        get => TourData.IsActive ? TourData.Active.difficulty
                                 : (Difficulty)PlayerPrefs.GetInt(DifficultyKey, (int)Difficulty.Medium);
        set
        {
            PlayerPrefs.SetInt(DifficultyKey, (int)value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// How many AI skaters you play against: 1, 2 or 3 (default 3). Picked on the
    /// MainMenu, read by GameManager when the Game scene loads. Choosing 1 gives you
    /// a straight 1v1, which has its own repeat-turn rule.
    /// </summary>
    public static int Opponents
    {
        get => TourData.IsActive ? Mathf.Clamp(TourData.Active.opponents, 1, 3)
                                 : Mathf.Clamp(PlayerPrefs.GetInt(OpponentsKey, 3), 1, 3);
        set
        {
            PlayerPrefs.SetInt(OpponentsKey, Mathf.Clamp(value, 1, 3));
            PlayerPrefs.Save();
        }
    }
}
