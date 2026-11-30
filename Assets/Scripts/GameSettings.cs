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

    public static Difficulty Difficulty
    {
        get => (Difficulty)PlayerPrefs.GetInt(DifficultyKey, (int)Difficulty.Medium);
        set
        {
            PlayerPrefs.SetInt(DifficultyKey, (int)value);
            PlayerPrefs.Save();
        }
    }
}
