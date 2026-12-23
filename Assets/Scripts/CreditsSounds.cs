using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Adds a SOUND EFFECTS section to the Credits card (needed: some sounds are CC BY, which
/// requires credit). Copies the card's own heading/name rows so it matches, makes the logo a
/// little smaller to make room, and moves "Thanks for playing!" down. Sets itself up.
///
/// To credit another sound author, add a line to Lines.
/// </summary>
public class CreditsSounds : MonoBehaviour
{
    // One line per author: name, where it's from, license.
    static readonly string[] Lines =
    {
        "SoundBiterSFX - freesound.org (CC BY 4.0)",
    };

    // Closed-test testers who asked to be credited (SPECIAL THANKS). One name per line.
    static readonly string[] Thanks =
    {
        "Evan Wilcher",
        "EnigmaDox",
        "Jesse Ball",
    };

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
            if (rt.name == "CreditsCard" && rt.Find("Head4") == null) { Build(rt); return; }
    }

    static void Build(RectTransform card)
    {
        RectTransform logo = card.Find("Logo") as RectTransform;
        RectTransform head3 = card.Find("Head3") as RectTransform;
        RectTransform name3 = card.Find("Name3") as RectTransform;
        RectTransform thanks = card.Find("Thanks") as RectTransform;
        if (head3 == null || name3 == null || thanks == null) return;

        // Logo 240 -> 120 tall (keeps its shape), everything below moves up 120 to make room.
        const float shrink = 120f;
        if (logo != null) logo.sizeDelta = new Vector2(logo.sizeDelta.x * 120f / 240f, 120f);
        foreach (string n in new[] { "Head1", "Name1", "Head2", "Name2", "Head3", "Name3" })
        {
            var r = card.Find(n) as RectTransform;
            if (r != null) r.anchoredPosition += new Vector2(0f, shrink);
        }

        // New heading + name rows under SCHOOL, copied from SCHOOL's rows.
        float step = head3.anchoredPosition.y - card.Find("Head2").GetComponent<RectTransform>().anchoredPosition.y;   // -104
        var head4 = Instantiate(head3.gameObject, card).GetComponent<RectTransform>();
        head4.name = "Head4";
        head4.anchoredPosition = head3.anchoredPosition + new Vector2(0f, step);
        var ht = head4.GetComponent<TMP_Text>();
        if (ht != null) ht.text = "SOUND EFFECTS";

        var name4 = Instantiate(name3.gameObject, card).GetComponent<RectTransform>();
        name4.name = "Name4";
        name4.anchoredPosition = name3.anchoredPosition + new Vector2(0f, step);
        var nt = name4.GetComponent<TMP_Text>();
        if (nt != null)
        {
            nt.text = string.Join("\n", Lines);
            nt.enableAutoSizing = true;
            nt.fontSizeMin = 18f;
            nt.fontSizeMax = nt.fontSize > 0 ? nt.fontSize : 36f;
        }

        // SPECIAL THANKS under it, same style
        RectTransform last = name4;
        if (Thanks.Length > 0)
        {
            var head5 = Instantiate(head3.gameObject, card).GetComponent<RectTransform>();
            head5.name = "Head5";
            head5.anchoredPosition = head4.anchoredPosition + new Vector2(0f, step);
            var h5 = head5.GetComponent<TMP_Text>();
            if (h5 != null) h5.text = "SPECIAL THANKS";
            var name5 = Instantiate(name3.gameObject, card).GetComponent<RectTransform>();
            name5.name = "Name5";
            name5.anchoredPosition = name4.anchoredPosition + new Vector2(0f, step);
            var n5 = name5.GetComponent<TMP_Text>();
            if (n5 != null)
            {
                n5.text = string.Join(", ", Thanks);
                n5.enableAutoSizing = true;
                n5.fontSizeMin = 18f;
                n5.fontSizeMax = n5.fontSize > 0 ? n5.fontSize : 36f;
            }
            last = name5;
        }

        // Thanks goes under it; the card grows a little to fit.
        thanks.anchoredPosition = new Vector2(thanks.anchoredPosition.x, last.anchoredPosition.y - 64f);
        float needed = -thanks.anchoredPosition.y + thanks.sizeDelta.y + 8f;
        if (card.sizeDelta.y < needed) card.sizeDelta = new Vector2(card.sizeDelta.x, needed);
        // center it between the CREDITS title and the Back button so the taller card touches neither
        card.anchoredPosition = new Vector2(card.anchoredPosition.x, 30f);
        thanks.SetAsLastSibling();
    }
}
