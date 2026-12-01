#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Safe Area - All Menus
/// Keeps every button, text and frame inside the phone's safe area (SafeArea.cs).
///  - MainMenuPanel: background art stays full-screen; everything on it moves into "Safe".
///  - Corner icons / token count: move into a "MenuSafe" container.
///  - Every other menu panel: plain dark full-screen background; the orange frame and all
///    contents move into a "Safe" child that SafeArea.cs fits to the safe area.
/// Scripts keep working (they reference objects directly). Recorded with Undo (Ctrl+Z).
/// </summary>
public static class SafeAreaMenus
{
    static readonly string[] Panels = { "CreditsPanel", "DifficultyPanel", "AchievementsPanel", "ShopPanel",
        "TokenStorePanel", "HowToPlayPanel", "SettingsPanel", "LootBoxPanel", "DailyPanel" };
    static readonly string[] CornerItems = { "MenuCoinLabel", "GetTokensButton", "HowToPlayButton", "SettingsButton", "DailyBtn" };
    static readonly Color Dark = new Color(0.08f, 0.09f, 0.12f, 1f);

    [MenuItem("Tools/Safe Area - All Menus")]
    static void Apply()
    {
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null) { Debug.LogWarning("Safe Area: no Canvas"); return; }
        Transform root = canvas.transform;

        Undo.SetCurrentGroupName("Safe Area - All Menus");
        int group = Undo.GetCurrentGroup();

        // 1. Main menu: art stays full-screen, contents go into Safe
        Transform menu = root.Find("MainMenuPanel");
        if (menu != null) Wrap(menu, null);

        // 2. Corner icons: one safe container right after the main menu panel
        if (menu != null)
        {
            Transform ms = root.Find("MenuSafe");
            if (ms == null)
            {
                GameObject g = new GameObject("MenuSafe", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(g, "MenuSafe");
                g.transform.SetParent(root, false);
                ms = g.transform;
                Stretch(ms);
                Undo.AddComponent<SafeArea>(g);
            }
            Undo.SetSiblingIndex(ms, menu.GetSiblingIndex() + 1, "Order MenuSafe");
            foreach (string n in CornerItems)
            {
                Transform t = root.Find(n);
                if (t != null) Undo.SetTransformParent(t, ms, false, "Move " + n);
            }
        }

        // 3. Every other panel: dark full-screen backdrop + framed Safe child
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (EditorUtility.IsPersistent(t) || !t.gameObject.scene.IsValid()) continue;
            if (t.parent != root || System.Array.IndexOf(Panels, t.name) < 0) continue;
            Wrap(t, Dark);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Safe Area done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // Moves every child of the panel into a "Safe" child with SafeArea.cs.
    // If backdrop is given, the panel's frame moves onto Safe and the panel becomes plain dark.
    static void Wrap(Transform panel, Color? backdrop)
    {
        if (panel.Find("Safe") != null) { Debug.Log("Safe Area: " + panel.name + " already done"); return; }

        GameObject safe = new GameObject("Safe", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(safe, "Safe");
        safe.transform.SetParent(panel, false);
        Stretch(safe.transform);
        Undo.AddComponent<SafeArea>(safe);

        var kids = new System.Collections.Generic.List<Transform>();
        foreach (Transform c in panel) if (c != safe.transform) kids.Add(c);
        foreach (var c in kids) Undo.SetTransformParent(c, safe.transform, false, "Into Safe");

        if (backdrop.HasValue)
        {
            Image pImg = panel.GetComponent<Image>();
            if (pImg != null && pImg.sprite != null)
            {
                Image sImg = Undo.AddComponent<Image>(safe);
                sImg.sprite = pImg.sprite; sImg.type = pImg.type;
                sImg.pixelsPerUnitMultiplier = pImg.pixelsPerUnitMultiplier; sImg.color = pImg.color;
                sImg.raycastTarget = true;
                Undo.RecordObject(pImg, "Plain backdrop");
                pImg.sprite = null; pImg.color = backdrop.Value;
            }
        }
        Debug.Log("Safe Area: " + panel.name);
    }

    static void Stretch(Transform t)
    {
        var rt = (RectTransform)t;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }
}
#endif
