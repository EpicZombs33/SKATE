using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// How To Play tabs: shows one page at a time. Opens on the first page every time.
/// Built and wired by Tools > Restyle How To Play.
///
/// Each tab's Button also has Unity's own built-in ColorTint transition (Normal/
/// Highlighted/Pressed/Selected), which directly fights this script for control of the
/// same Image.color. On a touchscreen a tapped tab can stay the EventSystem's
/// "selected" object (nothing ever clicks away to clear it), so Unity keeps re-tinting
/// it toward its own Selected color on top of whatever this script just set -- that's
/// the stray highlight edge that can linger on a tab you've tapped, and why the very
/// first tab shown (selected the moment the panel opens) could get stuck looking
/// active no matter which tab you actually pick afterwards. Reasserting our colors
/// every frame means our highlight always wins, no matter what Unity's own transition
/// is doing.
/// </summary>
public class HowToPlayTabs : MonoBehaviour
{
    public Button[]     tabs;
    public GameObject[] pages;
    public Color activeColor = new Color(0.95f, 0.45f, 0.10f);   // orange
    public Color idleColor   = new Color(0.17f, 0.19f, 0.25f);   // slate

    int currentIndex;

    void OnEnable()
    {
        HideStaleCopy();
        UpdateRuleText();

        // Fully hand color control to this script -- Unity's own Button ColorTint
        // transition (Normal/Highlighted/Pressed/Selected) was still winning a race
        // against our per-frame reassertion on at least one tab (whichever opens as
        // the default/first tab). Turning transitions off here means there is no
        // other system left that can ever touch these buttons' color.
        if (tabs != null)
            foreach (var b in tabs)
                if (b != null) b.transition = Selectable.Transition.None;

        Show(0);
    }

    public void Show(int index)
    {
        currentIndex = index;
        ApplyColors();

        if (pages != null)
            for (int i = 0; i < pages.Length; i++)
                if (pages[i] != null) pages[i].SetActive(i == index);
    }

    void ApplyColors()
    {
        if (tabs == null) return;
        for (int i = 0; i < tabs.Length; i++)
        {
            if (tabs[i] == null) continue;
            Image img = tabs[i].targetGraphic as Image ?? tabs[i].GetComponent<Image>();
            if (img != null) img.color = i == currentIndex ? activeColor : idleColor;
        }
    }

    // The panel has an old leftover copy of the tabs + pages (Safe/HtpBody, only 6 tabs, no
    // POWER-UPS) sitting behind the real ones. The screen-edge padding nudges it sideways, so
    // its orange GOAL tab peeked out as a "piece" that never moved, and on phones with a notch
    // (e.g. Pixel 9a) it showed as duplicate buttons. Hide it; the real set is the one wired here.
    void HideStaleCopy()
    {
        if (tabs == null || tabs.Length == 0 || tabs[0] == null) return;
        Transform real = tabs[0].transform.parent;
        Transform stale = transform.Find("Safe/HtpBody");
        if (stale != null && stale != real) stale.gameObject.SetActive(false);
    }

    // Build 11 rules, set here instead of in the scene: landing chance on the TRICKS page and
    // "cards that glow green" on YOUR TURN. Autosize keeps the longer TRICKS text in its box.
    void UpdateRuleText()
    {
        if (pages == null) return;
        TMPro.TMP_Text turn   = pages.Length > 1 ? FindBody(pages[1]) : null;
        TMPro.TMP_Text tricks = pages.Length > 2 ? FindBody(pages[2]) : null;

        if (turn != null)
            turn.text = turn.text.Replace("If a trick is active, match it (or play a Wildcard). Otherwise take a letter.",
                                          "If a trick is active, match it with a card that glows <color=#7CFC7C>green</color>. Otherwise take a letter.");

        if (tricks != null)
        {
            tricks.text =
                "Play a trick and the next players must play the <b>SAME</b> trick or take a letter. " +
                "<b><color=#F2C232>Wildcard</color></b>: lead it and YOU call the trick. Against a trick, it matches anything.\n" +
                "<b><color=#F2C232>Every trick can bail!</color></b> Each card shows its tier " +
                "(<color=#5FD068>BASIC</color>, <color=#4A90E2>STREET</color>, <color=#E5404E>PRO</color>) and your % to land. " +
                "Bail while setting: no letter, but the trick doesn't count. Bail while matching: you take a letter.\n" +
                "Draw pile empty? The discard pile gets shuffled back in.";
            tricks.enableAutoSizing = true;
            tricks.fontSizeMax = 42f;
            tricks.fontSizeMin = 28f;
        }
    }

    static TMPro.TMP_Text FindBody(GameObject page)
    {
        if (page == null) return null;
        Transform b = page.transform.Find("Body");
        return b != null ? b.GetComponent<TMPro.TMP_Text>() : null;
    }

    // Re-applied every frame so Unity's own Button transition can never leave a tab
    // looking selected/highlighted when it isn't the active one.
    void LateUpdate() => ApplyColors();
}
