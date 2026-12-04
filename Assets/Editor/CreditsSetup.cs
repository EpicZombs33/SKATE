using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Tools > Credits - Update Text (MainMenu scene open).
/// Fills in the Credits panel: the real name, and the Freesound attributions that the
/// CC BY 4.0 sounds require. Safe to re-run.
/// </summary>
public static class CreditsSetup
{
    const string Body =
        "Design & Development\n\n" +
        "    Samantha Durfee\n" +
        "    Durfee's Naptime Games\n\n" +
        "    Full Sail University\n" +
        "    2026";
    // NOTE: when the Freesound recordings go into a build, the CC BY 4.0 sounds must be credited
    // here — "skateboarding tricks" by soundbitersfx, and "achievement synth" by packsmithy.

    [MenuItem("Tools/Credits - Update Text")]
    static void Run()
    {
        TMP_Text target = null;
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.gameObject.name == "CreditsText") { target = t; break; }

        if (target == null)
        {
            Debug.LogWarning("Credits: no GameObject called CreditsText — is the MainMenu scene open?");
            return;
        }

        Undo.RecordObject(target, "Credits text");
        target.text = Body;
        target.richText = false;                  // the quotes and names are plain text
        EditorUtility.SetDirty(target);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = target.gameObject;
        Debug.Log("Credits updated. Check it fits the panel, then press Ctrl+S.");
    }
}
