using UnityEngine;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Run with a scene open: Tools > Fix EventSystem Input Module
///
/// Swaps the old StandaloneInputModule (which throws
/// "You are trying to read Input using UnityEngine.Input" under the new Input
/// System) for the new InputSystemUIInputModule, so UI clicks work again.
/// </summary>
public static class InputModuleFixer
{
    [MenuItem("Tools/Fix EventSystem Input Module")]
    public static void Fix()
    {
        EventSystem es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            EditorUtility.DisplayDialog("Fix Input Module",
                "No EventSystem found in the open scene.", "OK");
            return;
        }

        // Remove the old module if present
        StandaloneInputModule old = es.GetComponent<StandaloneInputModule>();
        if (old != null) Object.DestroyImmediate(old);

        // Add the new Input System module if it isn't already there
        if (es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
            es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        Debug.Log("EventSystem now uses InputSystemUIInputModule. UI clicks fixed.");
        Selection.activeGameObject = es.gameObject;
    }
}
