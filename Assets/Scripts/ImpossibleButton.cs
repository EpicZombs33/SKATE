using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Adds the IMPOSSIBLE choice to the difficulty screen (it only had Easy / Medium / Hard).
/// A copy of the HARD button, recolored purple. While locked it shows a LOCKED tag, and
/// tapping it opens the unlock popup (Level 15 + 10 Hard wins, or 7,500 tokens).
/// The 4 buttons are scaled down together so they fit side by side. Sets itself up.
/// </summary>
public class ImpossibleButton : MonoBehaviour
{
    static readonly Color Purple = new Color(0.42f, 0.16f, 0.62f);

    RectTransform row;
    HorizontalLayoutGroup layout;
    float baseWidth = 495f;
    GameObject lockTag;
    float lastRowWidth = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name != "MainMenu") return;
        foreach (RectTransform rt in FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (rt.name != "HardButton" || rt.parent == null || rt.parent.Find("ImpossibleButton") != null) continue;
            var helper = rt.parent.gameObject.AddComponent<ImpossibleButton>();
            helper.Build(rt);
            return;
        }
    }

    void Build(RectTransform hard)
    {
        row = (RectTransform)hard.parent;
        layout = row.GetComponent<HorizontalLayoutGroup>();
        baseWidth = Mathf.Max(100f, hard.rect.width > 10f ? hard.rect.width : 495f);

        GameObject go = Instantiate(hard.gameObject, row);
        go.name = "ImpossibleButton";
        go.transform.SetAsLastSibling();

        var b = go.GetComponent<Button>();
        if (b != null)
        {
            b.onClick = new Button.ButtonClickedEvent();      // drop the copied PlayHard
            b.onClick.AddListener(() => { if (MenuManager.Instance != null) MenuManager.Instance.PlayImpossible(); });
        }

        SetText(go.transform, "Label", "IMPOSSIBLE");
        SetText(go.transform, "Desc", "The toughest AI. Your lowest landing odds.");
        var tile = go.transform.Find("NameTile");
        if (tile != null) { var img = tile.GetComponent<Image>(); if (img != null) img.color = Purple; }
        var avatar = go.transform.Find("Avatar");
        if (avatar != null)
        {
            // its own skater: the masked Bandana guy, tinted a little purple to match the tile
            var img = avatar.GetComponent<Image>();
            Sprite bandana = Resources.Load<Sprite>("Tour/avatar_bandana");
            if (img != null)
            {
                if (bandana != null) { img.sprite = bandana; img.color = new Color(0.9f, 0.8f, 1f); }
                else img.color = new Color(0.78f, 0.6f, 1f);
            }
        }

        // LOCKED tag over the picture while it's locked
        lockTag = new GameObject("LockedTag", typeof(RectTransform), typeof(Image));
        lockTag.transform.SetParent(avatar != null ? avatar : go.transform, false);
        var lrt = (RectTransform)lockTag.transform;
        lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(220f, 64f);
        lockTag.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.12f, 0.9f);
        lockTag.GetComponent<Image>().raycastTarget = false;
        var label = go.transform.Find("Label");
        var src = label != null ? label.GetComponent<TMP_Text>() : null;
        var tgo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        tgo.transform.SetParent(lockTag.transform, false);
        var trt = (RectTransform)tgo.transform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
        var t = tgo.GetComponent<TextMeshProUGUI>();
        if (src != null) { t.font = src.font; t.fontSharedMaterial = src.fontSharedMaterial; }
        t.text = "LOCKED"; t.fontSize = 40; t.fontStyle = FontStyles.Bold;
        t.color = new Color(1f, 0.8f, 0.16f); t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
    }

    static void SetText(Transform root, string child, string text)
    {
        var c = root.Find(child);
        var t = c != null ? c.GetComponent<TMP_Text>() : null;
        if (t != null) t.text = text;
    }

    // Shrink all four buttons together so they fit the row (the layout gives each 1/4 of it).
    void LateUpdate()
    {
        if (lockTag != null) lockTag.SetActive(!ImpossibleUnlock.IsUnlocked);
        if (row == null) return;
        float w = row.rect.width;
        if (Mathf.Approximately(w, lastRowWidth) || w <= 0f) return;
        lastRowWidth = w;
        int n = row.childCount;
        float spacing = layout != null ? layout.spacing : 0f;
        float each = (w - spacing * (n - 1)) / Mathf.Max(1, n);
        float s = Mathf.Min(1f, each / baseWidth);
        foreach (Transform c in row) c.localScale = new Vector3(s, s, 1f);
    }
}
