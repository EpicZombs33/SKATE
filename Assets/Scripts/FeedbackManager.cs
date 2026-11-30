using UnityEngine;
using MoreMountains.Feedbacks;

/// <summary>
/// Fires FEEL MMF_Player feedbacks for key game moments — the *visual* juice
/// (scale punches, flashes, shakes, squash & stretch). Audio stays in SoundManager,
/// so leave the "Sound" feedback OFF on these players to avoid doubling sounds.
///
/// Any slot left empty is simply skipped, so wire only the moments you want.
///
/// SETUP (example: a "card played" punch):
///   1. Empty GameObject "Feedbacks" -> attach this script.
///   2. Add a child GameObject "CardPlayedFX" -> Add Component -> "MMF Player".
///   3. On that MMF Player click "Add new feedback" -> Transform -> Scale
///      (or Squash and Stretch). Set its target to your DiscardPile (drag it in),
///      keep the duration short (~0.15-0.25s). Use the MMF Player's "Play" button
///      in the Inspector to preview and tweak the punch.
///   4. Drag the "CardPlayedFX" object into the "Card Played" slot below.
/// </summary>
public class FeedbackManager : MonoBehaviour
{
    public static FeedbackManager Instance;

    [Header("MMF_Player objects (leave any empty to skip)")]
    [Tooltip("Fires whenever a card is played — e.g. a scale punch on the discard pile.")]
    public MMF_Player cardPlayed;
    [Tooltip("Fires when a player takes a letter.")]
    public MMF_Player letterTaken;
    [Tooltip("Fires when someone wins the game.")]
    public MMF_Player win;
    [Tooltip("Fires when the human activates a power-up.")]
    public MMF_Player powerUpUsed;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void CardPlayed()   { if (cardPlayed   != null) cardPlayed.PlayFeedbacks();   }
    public void LetterTaken()  { if (letterTaken  != null) letterTaken.PlayFeedbacks();  }
    public void Win()          { if (win          != null) win.PlayFeedbacks();          }
    public void PowerUpUsed()  { if (powerUpUsed  != null) powerUpUsed.PlayFeedbacks();  }
}
