using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// XP row on the win/lose screen, under the token pill: "LEVEL 3   +125 XP" and a gold bar that
/// fills up from where you were to where you are now (wrapping around on a level-up).
/// Built in code the first time it's needed — nothing to wire up in the scene.
/// </summary>
public class XpResultsUI : MonoBehaviour
{
    static readonly Color Gold = new Color(1f, 0.8f, 0.16f);
    static readonly Color Dark = new Color(0.09f, 0.1f, 0.14f);

    TMP_Text label;
    RectTransform fill;

    public static void Show(PlayerProfile.MatchXp mx)
    {
        var mm = MenuManager.Instance;
        if (mm == null || mm.rewardText == null) return;
        Transform pill = mm.rewardText.transform.parent;          // RewardPill
        if (pill == null || pill.parent == null) return;
        Transform safe = pill.parent;                              // GameOverPanel/Safe

        var ui = safe.GetComponentInChildren<XpResultsUI>(true);
        if (ui == null) ui = Build(safe, (RectTransform)pill, mm.rewardText.font);
        ui.gameObject.SetActive(true);
        ui.StopAllCoroutines();
        ui.StartCoroutine(ui.Animate(mx));
    }

    static XpResultsUI Build(Transform safe, RectTransform pill, TMP_FontAsset font)
    {
        var row = new GameObject("XpRow", typeof(RectTransform));
        row.transform.SetParent(safe, false);
        var rrt = (RectTransform)row.transform;
        rrt.anchorMin = rrt.anchorMax = pill.anchorMin;
        rrt.pivot = new Vector2(0.5f, 1f);
        rrt.anchoredPosition = new Vector2(pill.anchoredPosition.x, pill.anchoredPosition.y - pill.sizeDelta.y / 2f - 12f);
        rrt.sizeDelta = new Vector2(600f, 80f);
        var ui = row.AddComponent<XpResultsUI>();

        var tgo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        tgo.transform.SetParent(row.transform, false);
        var trt = (RectTransform)tgo.transform;
        trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f); trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = Vector2.zero; trt.sizeDelta = new Vector2(0f, 46f);
        var t = tgo.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = 36; t.fontStyle = FontStyles.Bold; t.color = Gold;
        t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
        t.outlineWidth = 0.18f; t.outlineColor = new Color32(0, 0, 0, 255);
        t.raycastTarget = false;
        ui.label = t;

        Sprite tile = Resources.Load<Sprite>("Tour/ui_tile_white");
        var bg = new GameObject("Bar", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(row.transform, false);
        var bgi = bg.GetComponent<Image>(); bgi.sprite = tile; bgi.color = Dark; bgi.raycastTarget = false;
        var brt = (RectTransform)bg.transform;
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 1f); brt.pivot = new Vector2(0.5f, 1f);
        brt.anchoredPosition = new Vector2(0f, -54f); brt.sizeDelta = new Vector2(560f, 22f);

        var f = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        f.transform.SetParent(bg.transform, false);
        var fi = f.GetComponent<Image>(); fi.sprite = tile; fi.color = Gold; fi.raycastTarget = false;
        var frt = (RectTransform)f.transform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0f, 1f); frt.pivot = new Vector2(0f, 0.5f);
        frt.offsetMin = frt.offsetMax = Vector2.zero;
        ui.fill = frt;
        return ui;
    }

    void SetBar(int level, float frac, int gained)
    {
        label.text = "LEVEL " + level + "   +" + gained + " XP";
        fill.anchorMax = new Vector2(Mathf.Clamp01(frac), 1f);
    }

    IEnumerator Animate(PlayerProfile.MatchXp mx)
    {
        int level = mx.levelBefore;
        float from = (float)mx.xpBefore / PlayerProfile.XpToNext(level);
        SetBar(level, from, mx.gained);
        yield return new WaitForSecondsRealtime(0.6f);

        while (true)
        {
            bool last = level >= mx.levelAfter;
            float to = last ? (float)mx.xpAfter / PlayerProfile.XpToNext(level) : 1f;
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                SetBar(level, Mathf.Lerp(from, to, t / 0.8f), mx.gained);
                yield return null;
            }
            SetBar(level, to, mx.gained);
            if (last) yield break;
            level++;
            from = 0f;
            SetBar(level, 0f, mx.gained);
            yield return new WaitForSecondsRealtime(0.2f);
        }
    }
}
