using UnityEditor;
using UnityEngine;

// Test helpers for the Tools menu.
public static class TutorialDebug
{
    // Tools > Reset Tutorial — makes the first-game tutorial and all one-time tips show again.
    [MenuItem("Tools/Reset Tutorial")]
    static void ResetTutorial()
    {
        TutorialManager.ResetTutorial();
        Debug.Log("Tutorial reset — it will play again in your next game.");
    }

    // Tools > Test - Empty Draw Pile — while playing, leaves only 3 cards in the draw pile
    // (the rest go on the discard pile). Draw 3 cards and the reshuffle should kick in.
    [MenuItem("Tools/Test - Empty Draw Pile")]
    static void EmptyDrawPile()
    {
        if (!Application.isPlaying || GameManager.Instance == null)
        {
            Debug.LogWarning("Test - Empty Draw Pile: press Play and start a game first.");
            return;
        }
        GameManager.Instance.DebugEmptyDrawPile(3);
    }
}
