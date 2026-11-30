using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

/// <summary>
/// Run with the Game scene open: Tools > Add In-Game Achievements
///
/// Adds a single gold "ACHIEVEMENTS" button (top-right) that opens the same gallery
/// used on the main menu. It first DELETES any older achievement-gallery objects so
/// you never end up with duplicates. It does NOT touch AchievementManager (the
/// tracker) or AchievementPopUp (the unlock toast) — those are separate systems.
/// </summary>
public static class GameAchievementsBuilder
{
    [MenuItem("Tools/Add In-Game Achievements")]
    public static void Build()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas found. Open the Game scene first."); return; }

        // ── Delete any older gallery objects (old + duplicate). Keep the tracker
        //    (AchievementManager) and the toast (AchievementPopUp / popup) intact. ──
        string[] galleryNames =
        {
            "AchievementPanel",        // pre-existing old gallery panel
            "AchievementsButton",      // pre-existing old open button
            "InGameAchievementsButton" // recreated fresh below
            // "AchievementsPanel" + "AchievementsController" are removed by BuildPanel
        };
        foreach (string n in galleryNames) DestroyAllNamed(n);

        // ── Create the open button (gold pill, top-right) ──────────
        GameObject btn = new GameObject("InGameAchievementsButton", typeof(RectTransform));
        btn.transform.SetParent(canvas.transform, false);
        btn.AddComponent<Image>().color = new Color(1f, 0.84f, 0.3f, 0.95f); // gold
        btn.AddComponent<Button>();

        RectTransform rt = btn.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot     = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24, -24);     // 24px in from the top-right
        rt.sizeDelta = new Vector2(210, 56);

        GameObject lbl = new GameObject("Label", typeof(RectTransform));
        lbl.transform.SetParent(btn.transform, false);
        TextMeshProUGUI tmp = lbl.AddComponent<TextMeshProUGUI>();
        tmp.text = "ACHIEVEMENTS";                        // font-safe (no missing glyphs)
        tmp.fontSize = 22;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.black;
        tmp.rectTransform.anchorMin = Vector2.zero;
        tmp.rectTransform.anchorMax = Vector2.one;
        tmp.rectTransform.offsetMin = tmp.rectTransform.offsetMax = Vector2.zero;

        // ── Build the panel and wire this button to open it ────────
        AchievementsPanelBuilder.BuildPanel(canvas, btn);

        Debug.Log("In-game achievements cleaned up and rebuilt (single gold button, top-right).");
        Selection.activeGameObject = btn;
    }

    static void DestroyAllNamed(string name)
    {
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            if (go != null && go.name == name) Object.DestroyImmediate(go);
    }
}
