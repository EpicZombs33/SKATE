#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Cleanup - Remove Duplicate Panels  (MainMenu scene)
/// Old copies of the Shop, Settings and How to Play panels are hidden in the scene and never used.
/// This keeps the real one of each (the one the game actually opens) and deletes the copies.
/// Recorded with Undo (Ctrl+Z) — commit in GitHub Desktop first anyway.
/// </summary>
public static class CleanupDuplicates
{
    [MenuItem("Tools/Cleanup - Remove Duplicate Panels")]
    static void Run()
    {
        Canvas canvas = Object.FindObjectOfType<Canvas>(true);
        if (canvas == null) { Debug.LogWarning("Cleanup: no Canvas — is the MainMenu scene open?"); return; }

        // the real panels = the ones the game's scripts / buttons point at
        GameObject realShop = null, realSettings = null, realHowTo = null;
        ShopUI shop = Object.FindObjectOfType<ShopUI>(true);
        if (shop != null) realShop = shop.panel;
        SettingsUI settings = Object.FindObjectOfType<SettingsUI>(true);
        if (settings != null) realSettings = settings.panel;
        GameObject htpButton = Find("HowToPlayButton");
        if (htpButton != null)
        {
            var b = htpButton.GetComponent<Button>();
            for (int i = 0; b != null && i < b.onClick.GetPersistentEventCount(); i++)
                if (b.onClick.GetPersistentTarget(i) is GameObject g && g.name == "HowToPlayPanel") realHowTo = g;
        }
        if (realShop == null || realSettings == null || realHowTo == null)
        {
            Debug.LogWarning("Cleanup: couldn't tell which panels are the real ones — nothing deleted. " +
                             "Shop: " + (realShop != null) + ", Settings: " + (realSettings != null) + ", How to Play: " + (realHowTo != null));
            return;
        }

        Undo.SetCurrentGroupName("Cleanup - Remove Duplicate Panels");
        int group = Undo.GetCurrentGroup();
        int removed = 0;
        foreach (var pair in new (string name, GameObject real)[] { ("ShopPanel", realShop), ("SettingsPanel", realSettings), ("HowToPlayPanel", realHowTo) })
        {
            var copies = new System.Collections.Generic.List<GameObject>();
            foreach (Transform t in canvas.transform)
                if (t.name == pair.name && t.gameObject != pair.real) copies.Add(t.gameObject);
            foreach (var c in copies)
            {
                Undo.DestroyObjectImmediate(c);
                removed++;
                Debug.Log("Cleanup: removed an unused copy of " + pair.name);
            }
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Cleanup done: removed " + removed + " unused panel(s). Press Play to test, then Ctrl+S to save (or Ctrl+Z to undo).");
    }

    static GameObject Find(string name)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            if (t.name == name && !EditorUtility.IsPersistent(t) && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }
}
#endif
