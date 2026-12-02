using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Tools > Settings - Privacy Button (MainMenu scene open).
/// Copies the TUTORIAL button, labels it PRIVACY, wires it to SettingsUI.OnPrivacyClicked and puts it
/// in the bottom row next to CLOSE:  PRIVACY · CLOSE, centered as a pair. Safe to re-run.
/// </summary>
public static class SettingsPrivacyButton
{
    [MenuItem("Tools/Settings - Privacy Button")]
    static void Add()
    {
        SettingsUI ui = Object.FindObjectOfType<SettingsUI>(true);
        if (ui == null || ui.panel == null) { Debug.LogWarning("Privacy Button: no SettingsUI — is the MainMenu scene open?"); return; }
        Transform close = FindDeep(ui.panel.transform, "SettingsCloseButton");
        Transform src = FindDeep(ui.panel.transform, "ReplayTutorialButton") ?? FindDeep(ui.panel.transform, "CreditsButton");
        if (close == null || src == null) { Debug.LogWarning("Privacy Button: couldn't find SettingsCloseButton / ReplayTutorialButton"); return; }

        Undo.SetCurrentGroupName("Settings - Privacy Button");
        int group = Undo.GetCurrentGroup();

        Transform existing = close.parent.Find("PrivacyButton");
        GameObject b;
        if (existing != null) b = existing.gameObject;
        else
        {
            b = Object.Instantiate(src.gameObject, close.parent);
            b.name = "PrivacyButton";
            Undo.RegisterCreatedObjectUndo(b, "Privacy button");
        }

        // bottom row: PRIVACY on the left, CLOSE on the right, the pair centered (same gap as the row above)
        var crt = (RectTransform)close; var brt = (RectTransform)b.transform;
        Undo.RecordObject(brt, "Place"); Undo.RecordObject(crt, "Place");
        brt.anchorMin = crt.anchorMin; brt.anchorMax = crt.anchorMax; brt.pivot = crt.pivot;
        brt.sizeDelta = crt.sizeDelta; brt.localScale = Vector3.one;
        float half = (crt.rect.width + 48f) / 2f;   // 48 = same gap as CREDITS / TUTORIAL / DELETE DATA
        float y = crt.anchoredPosition.y;
        brt.anchoredPosition = new Vector2(-half, y);
        crt.anchoredPosition = new Vector2(half, y);
        Undo.SetSiblingIndex(b.transform, close.GetSiblingIndex(), "Order");

        var btn = b.GetComponent<Button>();
        if (btn != null)
        {
            Undo.RecordObject(btn, "Click");
            for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEditor.Events.UnityEventTools.RemovePersistentListener(btn.onClick, i);
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(btn.onClick, ui.OnPrivacyClicked);
        }
        var label = b.GetComponentInChildren<TMP_Text>(true);
        if (label != null) { Undo.RecordObject(label, "Label"); label.text = "PRIVACY"; label.textWrappingMode = TextWrappingModes.NoWrap; }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeObject = ui;   // so the Privacy Url field is right there in the Inspector
        Debug.Log("Privacy button added. Paste your policy link into SettingsUI > Privacy Url, then Ctrl+S.");
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { var f = FindDeep(c, name); if (f != null) return f; }
        return null;
    }
}
