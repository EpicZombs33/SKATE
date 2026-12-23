using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Adds the "Hats" tab to the shop at runtime: clones the Outfits tab into the same row
/// (the row has a HorizontalLayoutGroup, so it lines up on its own) and points it at ShopCategory.Hat.
/// </summary>
public static class ShopHatsTab
{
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
        var shop = Object.FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include);
        if (shop == null || shop.tabs == null) return;
        AddTab(shop, ShopCategory.Hat, "Hats");
        // Card Themes are out of the shop for now (with full-art cards they barely showed). The row
        // has a HorizontalLayoutGroup, so hiding the tab closes the gap.
        int ct = (int)ShopCategory.CardTheme;
        if (ct < shop.tabs.Length && shop.tabs[ct] != null) shop.tabs[ct].gameObject.SetActive(false);
        // the tab was just "Power" (cut off in the old 5-wide row)
        int pu = (int)ShopCategory.PowerUp;
        if (pu < shop.tabs.Length && shop.tabs[pu] != null)
        {
            var l = shop.tabs[pu].GetComponentInChildren<TMP_Text>(true);
            if (l != null) { l.text = "Power Ups"; l.enableAutoSizing = true; l.fontSizeMin = 12f; l.fontSizeMax = Mathf.Max(l.fontSize, 12f); }
        }
        Button lim = AddTab(shop, ShopCategory.Bundle, "LIMITED");
        if (lim != null)
        {
            lim.gameObject.SetActive(ShopCatalog.AnyLimitedNow());       // no empty tab after an event ends
            // red dot until the LIMITED tab has been opened once this event
            const string seenKey = "limited_seen_xmas26";
            if (PlayerPrefs.GetInt(seenKey, 0) == 0)
            {
                var dot = new GameObject("NewDot", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)dot.transform; rt.SetParent(lim.transform, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-6f, -6f); rt.sizeDelta = new Vector2(22f, 22f);
                var img = dot.GetComponent<Image>(); img.color = new Color(0.92f, 0.20f, 0.24f); img.raycastTarget = false;
                lim.onClick.AddListener(() => { PlayerPrefs.SetInt(seenKey, 1); PlayerPrefs.Save(); if (dot != null) Object.Destroy(dot); });
            }
        }
    }

    // clones the Outfits tab into the same row for this category (tabs[] is indexed by category)
    static Button AddTab(ShopUI shop, ShopCategory cat, string text)
    {
        int hat = (int)cat, outfit = (int)ShopCategory.Skater;
        if (shop.tabs.Length != hat || shop.tabs.Length <= outfit || shop.tabs[outfit] == null) return null;

        Button src = shop.tabs[outfit];
        Button tab = Object.Instantiate(src, src.transform.parent, false);
        tab.name = "Tab" + hat;
        tab.transform.SetAsLastSibling();
        tab.onClick = new Button.ButtonClickedEvent();          // drop the copied "ShowCategory(5)"
        tab.onClick.AddListener(() => shop.ShowCategory(hat));
        var label = tab.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.text = text;

        var arr = new Button[hat + 1];
        for (int i = 0; i < shop.tabs.Length; i++) arr[i] = shop.tabs[i];
        arr[hat] = tab;
        shop.tabs = arr;
        return tab;
    }
}
