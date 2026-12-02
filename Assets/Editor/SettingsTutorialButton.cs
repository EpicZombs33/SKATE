using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Tools > Settings - Replay Tutorial Button (MainMenu scene open).
/// Copies the DELETE DATA button, puts it in the CREDITS / DELETE DATA row, labels it TUTORIAL and
/// wires it to SettingsUI.OnReplayTutorialClicked. Safe to re-run.
/// </summary>
public static class SettingsTutorialButton
{
    [MenuItem("Tools/Settings - Replay Tutorial Button")]
    static void Add()
    {
        SettingsUI ui = Object.FindObjectOfType<SettingsUI>(true);
        if (ui == null || ui.panel == null) { Debug.LogWarning("Replay Tutorial: no SettingsUI — is the MainMenu scene open?"); return; }
        Transform reset = FindDeep(ui.panel.transform, "ResetButton");
        if (reset == null) { Debug.LogWarning("Replay Tutorial: couldn't find ResetButton in the Settings panel"); return; }

        Undo.SetCurrentGroupName("Settings - Replay Tutorial Button");
        int group = Undo.GetCurrentGroup();

        Transform existing = reset.parent.Find("ReplayTutorialButton");
        GameObject b;
        if (existing != null) b = existing.gameObject;
        else
        {
            b = Object.Instantiate(reset.gameObject, reset.parent);
            b.name = "ReplayTutorialButton";
            Undo.RegisterCreatedObjectUndo(b, "Replay Tutorial button");
        }

        // same row as CREDITS and DELETE DATA: CREDITS · TUTORIAL · DELETE DATA, evenly spaced
        var rrt = (RectTransform)reset; var brt = (RectTransform)b.transform;
        Undo.RecordObject(brt, "Place");
        brt.anchorMin = rrt.anchorMin; brt.anchorMax = rrt.anchorMax; brt.pivot = rrt.pivot;
        brt.sizeDelta = rrt.sizeDelta;
        RectTransform other = null;   // the other button in the row (CREDITS)
        foreach (Transform c in reset.parent)
        {
            if (c == reset || c == b.transform || !(c is RectTransform crt) || c.GetComponent<Button>() == null) continue;
            if (Mathf.Abs(crt.anchoredPosition.y - rrt.anchoredPosition.y) < 4f && crt.anchorMin == rrt.anchorMin) { other = crt; break; }
        }
        float y = rrt.anchoredPosition.y;
        if (other != null)
        {
            float left = Mathf.Min(other.anchoredPosition.x, rrt.anchoredPosition.x);
            float right = Mathf.Max(other.anchoredPosition.x, rrt.anchoredPosition.x);
            float spacing = right - left, mid = (left + right) / 2f;
            Undo.RecordObject(other, "Row"); Undo.RecordObject(rrt, "Row");
            other.anchoredPosition = new Vector2(mid - spacing, y);   // CREDITS on the left
            brt.anchoredPosition   = new Vector2(mid, y);             // TUTORIAL in the middle
            rrt.anchoredPosition   = new Vector2(mid + spacing, y);   // DELETE DATA on the right
        }
        else brt.anchoredPosition = rrt.anchoredPosition - new Vector2(rrt.rect.width + 24f, 0f);

        // calm slate color (DELETE DATA stays red)
        var img = b.GetComponent<Image>();
        if (img != null) { Undo.RecordObject(img, "Color"); img.color = new Color(0.23f, 0.24f, 0.31f); }

        var btn = b.GetComponent<Button>();
        if (btn != null)
        {
            Undo.RecordObject(btn, "Click");
            for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEditor.Events.UnityEventTools.RemovePersistentListener(btn.onClick, i);
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(btn.onClick, ui.OnReplayTutorialClicked);
        }
        var label = b.GetComponentInChildren<TMP_Text>(true);
        if (label != null) { Undo.RecordObject(label, "Label"); label.text = "TUTORIAL"; label.textWrappingMode = TextWrappingModes.NoWrap; }
        Undo.RecordObject(ui, "Replay label");
        ui.replayLabel = label;

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Replay Tutorial button added. Press Ctrl+S to save.");
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { var f = FindDeep(c, name); if (f != null) return f; }
        return null;
    }
}
