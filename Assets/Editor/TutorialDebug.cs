using UnityEditor;
using UnityEngine;

// Tools > Reset Tutorial — makes the first-game tutorial and all one-time tips show again.
public static class TutorialDebug
{
    [MenuItem("Tools/Reset Tutorial")]
    static void ResetTutorial()
    {
        TutorialManager.ResetTutorial();
        Debug.Log("Tutorial reset — it will play again in your next game.");
    }
}
