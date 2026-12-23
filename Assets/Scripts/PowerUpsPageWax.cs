using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// How To Play > POWER-UPS: the page was built for 6 power-ups in 3 columns. This re-lays it out
/// as 4 + 3 and adds Board Wax as the 7th (cloned from Big Hand, with the wax art).
/// </summary>
public static class PowerUpsPageWax
{
    static readonly string[] Order = { "Extra Draw", "Hand Reroll", "Peek", "Skip Turn", "Letter Shield", "Big Hand", "Board Wax" };
    static readonly string[] ArtNames = { "ExtraDrawArt", "HandRerollArt", "PeekArt", "SkipTurnArt", "LetterShieldArt", "BigHandArt", "BoardWaxArt" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
        OnScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnScene(Scene s, LoadSceneMode m)
    {
        if (s.name != "MainMenu") return;
        foreach (RectTransform page in Resources.FindObjectsOfTypeAll<RectTransform>())
        {
            if (page == null || page.name != "Page6" || !page.gameObject.scene.IsValid()) continue;
            if (page.Find("Board WaxName") != null) continue;     // already done
            Fix(page);
        }
    }

    static void Fix(RectTransform page)
    {
        Transform art = page.Find("BigHandArt"), nm = page.Find("Big HandName"), ds = page.Find("Big HandDesc");
        if (art == null || nm == null || ds == null) return;

        // clone Big Hand -> Board Wax
        var wArt = Object.Instantiate(art.gameObject, page).transform; wArt.name = "BoardWaxArt";
        var wNm  = Object.Instantiate(nm.gameObject, page).transform;  wNm.name  = "Board WaxName";
        var wDs  = Object.Instantiate(ds.gameObject, page).transform;  wDs.name  = "Board WaxDesc";
        var t1 = wNm.GetComponent<TMP_Text>(); if (t1 != null) t1.text = "Board Wax";
        var t2 = wDs.GetComponent<TMP_Text>(); if (t2 != null) t2.text = "+15% to land 3 tricks (2/game)";
        var img = wArt.GetComponent<Image>();
        Sprite wax = Resources.Load<Sprite>("ShopPreviews/pu_wax");
        if (img != null && wax != null) { img.sprite = wax; img.preserveAspect = true; }

        // 4 columns on the top row, 3 centered on the bottom row
        float pageW = page.rect.width > 0 ? page.rect.width : 1280f;
        float col = pageW / 4f;
        float artTop0 = ((RectTransform)art).anchoredPosition.y + 240f;          // row 1 y (Big Hand is row 2)
        float nameTop0 = ((RectTransform)nm).anchoredPosition.y + 240f;
        float descTop0 = ((RectTransform)ds).anchoredPosition.y + 240f;
        for (int i = 0; i < Order.Length; i++)
        {
            int row = i < 4 ? 0 : 1;
            int c = row == 0 ? i : i - 4;
            float left = row == 0 ? c * col : col * 0.5f + c * col;
            float dy = row * -240f;
            Place(page.Find(ArtNames[i]), left, col, artTop0 + dy, false);
            Place(page.Find(Order[i] + "Name"), left, col, nameTop0 + dy, true);
            Place(page.Find(Order[i] + "Desc"), left, col, descTop0 + dy, true);
        }
    }

    static void Place(Transform t, float left, float col, float y, bool stretch)
    {
        var rt = t as RectTransform;
        if (rt == null) return;
        float w = stretch ? col - 16f : rt.sizeDelta.x;
        if (stretch) rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
        float x = left + (col - w) * 0.5f + rt.pivot.x * w;
        rt.anchoredPosition = new Vector2(x, y);
        var tmp = t.GetComponent<TMP_Text>();
        if (tmp != null && stretch)
        {
            float size = tmp.fontSize;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = Mathf.Max(18f, size - 10f);
        }
    }
}
