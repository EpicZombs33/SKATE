#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

/// <summary>
/// Tools > Tidy Main Menu
/// One-click cleanup for the MainMenu scene:
///   1. Moves LootBoxBtn into the Shop panel (top-right corner).
///   2. Moves MenuCoinLabel (token count) to the top-right corner.
///   3. Turns GetTokensButton into a small "+" button next to the token count.
/// Everything is recorded with Undo, so Ctrl+Z reverts it.
/// </summary>
public static class MainMenuTidy
{
    [MenuItem("Tools/Tidy Main Menu")]
    static void Tidy()
    {
        Undo.SetCurrentGroupName("Tidy Main Menu");
        int group = Undo.GetCurrentGroup();

        // ── 1. LOOT BOX into the Shop panel ───────────────────────
        GameObject lootBtn = FindInScene("LootBoxBtn");
        ShopUI shop = Object.FindObjectOfType<ShopUI>(true);
        if (lootBtn != null && shop != null && shop.panel != null)
        {
            Undo.SetTransformParent(lootBtn.transform, shop.panel.transform, "Move Loot Box");
            var rt = (RectTransform)lootBtn.transform;
            Undo.RecordObject(rt, "Place Loot Box");
            Place(rt, new Vector2(1, 1), new Vector2(-170, -60), new Vector2(260, 60), new Vector2(0.5f, 0.5f));
            lootBtn.transform.SetAsLastSibling();
            Debug.Log("Tidy: LOOT BOX moved into " + shop.panel.name);
        }
        else Debug.LogWarning("Tidy: couldn't find LootBoxBtn or the Shop panel — skipped.");

        // ── 2. Token count to the top-right ───────────────────────
        GameObject coin = FindInScene("MenuCoinLabel");
        if (coin != null)
        {
            var rt = (RectTransform)coin.transform;
            Undo.RecordObject(rt, "Move Token Count");
            Place(rt, new Vector2(1, 1), new Vector2(-110, -30), new Vector2(420, 56), new Vector2(1, 1));
            var txt = coin.GetComponent<TMP_Text>();
            if (txt != null)
            {
                Undo.RecordObject(txt, "Align Token Count");
                txt.alignment = TextAlignmentOptions.MidlineRight;
            }
        }
        else Debug.LogWarning("Tidy: couldn't find MenuCoinLabel — skipped.");

        // ── 3. GET TOKENS -> small "+" button ─────────────────────
        GameObject getBtn = FindInScene("GetTokensButton");
        if (getBtn != null)
        {
            var rt = (RectTransform)getBtn.transform;
            Undo.RecordObject(rt, "Move Get Tokens");
            Place(rt, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(56, 56), new Vector2(1, 1));
            var label = getBtn.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                Undo.RecordObject(label, "Plus Label");
                label.text = "+";
                label.enableAutoSizing = false;
                label.fontSize = 44;
                label.alignment = TextAlignmentOptions.Center;
            }
        }
        else Debug.LogWarning("Tidy: couldn't find GetTokensButton — skipped.");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Tidy Main Menu done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }

    // Finds an object by name in the open scene, including inactive ones.
    static GameObject FindInScene(string name)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (t.name != name) continue;
            if (EditorUtility.IsPersistent(t)) continue;          // skip prefabs/assets
            if (!t.gameObject.scene.IsValid()) continue;
            return t.gameObject;
        }
        return null;
    }
}
#endif
