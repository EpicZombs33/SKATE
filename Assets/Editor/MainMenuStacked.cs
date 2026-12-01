#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Main Menu - Stacked Layout
/// Matches the new decor (SKATE cards across the top):
///   1. THE CARD GAME title sits centered right under the SKATE cards.
///   2. PLAY / ACHIEVEMENTS / SHOP sit centered under the title, a bit wider,
///      all with the same fixed font size so every word fits on its board.
///   3. Token count + "+" button move from the top right to the bottom left, next to "?".
/// Positions are a fraction of the safe area's height, so they line up with the decor on every phone.
/// Everything is recorded with Undo (Ctrl+Z).
/// </summary>
public static class MainMenuStacked
{
    const float ButtonWidth = 400f;   // original size
    const float ButtonHeight = 152f;  // 19 art pixels
    const float ButtonGap = 0f;       // touching
    const float LabelSize = 34f;      // same size on all three boards

    [MenuItem("Tools/Main Menu - Stacked Layout")]
    static void Apply()
    {
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        Transform safe = canvas != null ? canvas.transform.Find("MainMenuPanel/Safe") : null;
        if (safe == null) { Debug.LogWarning("Stacked Layout: couldn't find MainMenuPanel/Safe"); return; }

        Undo.SetCurrentGroupName("Main Menu - Stacked Layout");
        int group = Undo.GetCurrentGroup();

        // 1. Title: centered, just under the cards (decor y = 57 of 135)
        Transform title = safe.Find("TitleLogo");
        if (title != null)
        {
            var rt = (RectTransform)title;
            Undo.RecordObject(rt, "Title");
            Mid(rt, 1f - 62f / 135f, new Vector2(848, 112));
            var img = title.GetComponent<Image>();
            if (img != null) { Undo.RecordObject(img, "Title aspect"); img.preserveAspect = true; }
            Debug.Log("Stacked Layout: title placed");
        }
        else Debug.LogWarning("Stacked Layout: couldn't find TitleLogo");

        // 2. Buttons: centered under the title (decor y = 97.5 of 135)
        Transform groupT = safe.Find("ButtonGroup");
        if (groupT != null)
        {
            var rt = (RectTransform)groupT;
            Undo.RecordObject(rt, "Buttons");
            Mid(rt, 1f - 101.5f / 135f, new Vector2(ButtonWidth, ButtonHeight * 3 + ButtonGap * 2));
            var vlg = groupT.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                Undo.RecordObject(vlg, "Button spacing");
                vlg.spacing = ButtonGap;
                vlg.childAlignment = TextAnchor.MiddleCenter;
            }
            Debug.Log("Stacked Layout: buttons placed");
        }
        else Debug.LogWarning("Stacked Layout: couldn't find ButtonGroup");

        foreach (string n in new[] { "PlayButton", "AchievementsButton", "ShopButton" })
        {
            GameObject go = Find(n);
            if (go == null) { Debug.LogWarning("Stacked Layout: couldn't find " + n); continue; }
            var rt = (RectTransform)go.transform;
            Undo.RecordObject(rt, "Width " + n);
            rt.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
            var le = go.GetComponent<LayoutElement>();
            if (le != null) { Undo.RecordObject(le, "Width " + n); le.preferredWidth = ButtonWidth; le.minWidth = ButtonWidth; }

            foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.gameObject == go) continue;
                Undo.RecordObject(t, "Label " + n);
                t.enableAutoSizing = false;
                t.fontSize = LabelSize;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.alignment = TextAlignmentOptions.Center;
                var trt = (RectTransform)t.transform;
                Undo.RecordObject(trt, "Label area " + n);
                trt.anchorMin = new Vector2(0, 0.36f); trt.anchorMax = new Vector2(1, 0.80f);
                trt.offsetMin = new Vector2(50, 0); trt.offsetMax = new Vector2(-50, 0);
            }
        }

        // (tokens now live in the top-right TokenRow: Tools > Main Menu - Token Row)

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Stacked Layout done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // centered left-right, height given as a fraction of the safe area (0 = bottom, 1 = top)
    static void Mid(RectTransform rt, float y, Vector2 size)
    {
        rt.anchorMin = new Vector2(0.5f, y); rt.anchorMax = new Vector2(0.5f, y);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
    }

    // bottom-left corner
    static void Corner(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }

    static GameObject Find(string name)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            if (t.name == name && !EditorUtility.IsPersistent(t) && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }
}
#endif
