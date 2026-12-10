using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Main-menu side of the Tour. Sets itself up automatically, no scene work needed.
///  - PLAY swaps the menu buttons in place for QUICK MATCH / TOUR / BACK
///    (copies of the menu's own PLAY / SHOP / QUIT buttons, so they match exactly)
///  - TOUR opens a sideways-scrolling map of level cards with a dotted path between them
///  - after a Tour match, going back to the menu reopens the map
/// Sprites come from Resources/Tour (copies of the Sprites/ art) and Resources/Tables.
/// </summary>
public class TourUI : MonoBehaviour
{
    const string MenuScene = "MainMenu";

    // colours
    static readonly Color Gold   = new Color(1f, 0.8f, 0.16f);
    static readonly Color Slate  = new Color(0.17f, 0.19f, 0.25f);
    static readonly Color Dim    = new Color(0.45f, 0.47f, 0.53f);

    GameObject playButton;
    TMP_FontAsset font;

    // PLAY picker
    readonly List<GameObject> hiddenMenuButtons = new List<GameObject>();
    readonly List<GameObject> pickerButtons = new List<GameObject>();

    // Tour map
    GameObject panel;
    Image background;
    TMP_Text totalText;
    Transform content;
    ScrollRect scroll;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != MenuScene) return;
        TourData.ActiveIndex = -1;                       // back on the menu: no Tour level running
        if (FindAnyObjectByType<TourUI>() != null) return;
        new GameObject("TourUI").AddComponent<TourUI>();
    }

    void Start()
    {
        playButton = GameObject.Find("PlayButton");
        if (playButton == null) { Debug.LogWarning("TourUI: PlayButton not found — Tour not added."); return; }
        var label = playButton.GetComponentInChildren<TMP_Text>(true);
        if (label != null) font = label.font;

        BuildPicker();
        BuildPanel();
        panel.SetActive(false);

        if (TourData.ReturnToTour)
        {
            TourData.ReturnToTour = false;
            OpenPanel();
        }
    }

    // ═════════════════ PLAY → QUICK MATCH / TOUR / BACK ═════════════════
    void BuildPicker()
    {
        Transform group = playButton.transform.parent;
        GameObject shop = FindSibling(group, "ShopButton") ?? playButton;
        GameObject slate = FindSibling(group, "AchievementsButton") ?? playButton;   // skateboard-style, like the rest

        pickerButtons.Add(CloneInto(group, playButton, "QuickMatchButton", "QUICK MATCH", () =>
        {
            ShowPicker(false);
            if (MenuManager.Instance != null) MenuManager.Instance.PlayGame();   // difficulty + opponents
        }));
        pickerButtons.Add(CloneInto(group, shop, "TourButton", "TOUR", () => { ShowPicker(false); OpenPanel(); }));
        pickerButtons.Add(CloneInto(group, slate, "PlayBackButton", "BACK", () => ShowPicker(false)));
        foreach (var b in pickerButtons) b.SetActive(false);

        var playBtn = playButton.GetComponent<Button>();
        if (playBtn != null)
        {
            playBtn.onClick = new Button.ButtonClickedEvent();
            playBtn.onClick.AddListener(() => { Click(); ShowPicker(true); });
        }
    }

    void ShowPicker(bool on)
    {
        Transform group = playButton.transform.parent;
        if (on)
        {
            hiddenMenuButtons.Clear();
            foreach (Transform c in group)
                if (c.gameObject.activeSelf && !pickerButtons.Contains(c.gameObject))
                {
                    hiddenMenuButtons.Add(c.gameObject);
                    c.gameObject.SetActive(false);
                }
            foreach (var b in pickerButtons) b.SetActive(true);
        }
        else
        {
            foreach (var b in pickerButtons) b.SetActive(false);
            foreach (var g in hiddenMenuButtons) if (g != null) g.SetActive(true);
            hiddenMenuButtons.Clear();
        }
    }

    static GameObject FindSibling(Transform group, string name)
    {
        Transform t = group.Find(name);
        return t != null ? t.gameObject : null;
    }

    // A copy of an existing menu button, placed in the same layout group, with a new click + label.
    static GameObject CloneInto(Transform parent, GameObject source, string name, string text, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = Instantiate(source, parent);
        go.name = name;
        SetupButton(go, text, onClick);
        return go;
    }

    static void SetupButton(GameObject go, string text, UnityEngine.Events.UnityAction onClick)
    {
        var b = go.GetComponent<Button>();
        if (b != null)
        {
            b.onClick = new Button.ButtonClickedEvent();
            b.onClick.AddListener(() => { Click(); onClick(); });
        }
        var t = go.GetComponentInChildren<TMP_Text>(true);
        if (t != null) t.text = text;
    }

    static void Click()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayButtonClick();
    }

    // ═════════════════ TOUR MAP ═════════════════
    void BuildPanel()
    {
        panel = new GameObject("TourPanel", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
        Canvas root = playButton.GetComponentInParent<Canvas>().rootCanvas;
        panel.transform.SetParent(root.transform, false);
        var canvas = panel.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 300;                       // above the menu, below achievement banners (450)
        Stretch(panel.transform, 0, 0, 1, 1);
        panel.GetComponent<Image>().color = Color.black;

        // spot picture behind everything, darkened
        background = NewImage(panel.transform, "Background", null, new Color(0.42f, 0.42f, 0.48f));
        Stretch(background.transform, 0, 0, 1, 1);
        background.raycastTarget = false;
        var shade = NewImage(panel.transform, "Shade", Load("Tour/ui_tile_white"), new Color(0f, 0f, 0f, 0.35f));
        Stretch(shade.transform, 0, 0, 1, 1);
        shade.raycastTarget = false;

        // header
        var title = Label(panel.transform, "TOUR", 84, Gold, TextAlignmentOptions.Left);
        Stretch(title.transform, 0.04f, 0.86f, 0.5f, 0.98f);

        var pill = Framed(panel.transform, "StarsPill", Slate);
        Anchor(pill.transform, new Vector2(0.96f, 0.92f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(300, 84));
        var medal = NewImage(pill.transform, "Medal", Load("Tour/icon_medal_gold"), Color.white);
        Anchor(medal.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26, 0), new Vector2(44, 52));
        totalText = Label(pill.transform, "", 40, Color.white, TextAlignmentOptions.Center);
        Stretch(totalText.transform, 0.3f, 0f, 0.95f, 1f);

        // scrolling strip of level cards
        var view = NewImage(panel.transform, "Viewport", null, new Color(0, 0, 0, 0));   // catches drags
        Stretch(view.transform, 0f, 0.15f, 1f, 0.85f);
        view.gameObject.AddComponent<RectMask2D>();

        var c = new GameObject("Content", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        c.transform.SetParent(view.transform, false);
        var crt = (RectTransform)c.transform;
        crt.anchorMin = new Vector2(0, 0); crt.anchorMax = new Vector2(0, 1); crt.pivot = new Vector2(0, 0.5f);
        crt.offsetMin = crt.offsetMax = Vector2.zero;
        var hlg = c.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(120, 120, 0, 0);
        hlg.spacing = 0;
        hlg.childControlWidth = hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = true;
        c.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        content = c.transform;

        scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = (RectTransform)view.transform;
        scroll.content = crt;
        scroll.horizontal = true; scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 30f;

        // BACK: copy of the menu's QUIT button, same size, bottom centre
        GameObject src = FindSibling(playButton.transform.parent, "AchievementsButton") ?? playButton;
        Vector2 size = ((RectTransform)src.transform).rect.size;
        GameObject back = Instantiate(src, panel.transform);
        back.name = "TourBack";
        back.SetActive(true);
        var le = back.GetComponent<LayoutElement>(); if (le != null) le.ignoreLayout = true;
        Anchor(back.transform, new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.5f), Vector2.zero,
               size.x > 10 ? size : new Vector2(400, 152));
        SetupButton(back, "BACK", () => panel.SetActive(false));
    }

    void OpenPanel()
    {
        Refresh();
        panel.SetActive(true);
    }

    // The level the player should play next (first unlocked one without stars).
    static int CurrentLevel()
    {
        for (int i = 0; i < TourData.Levels.Length; i++)
            if (TourData.IsUnlocked(i) && TourData.GetStars(i) == 0) return i;
        return TourData.Levels.Length - 1;
    }

    void Refresh()
    {
        for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
        totalText.text = TourData.TotalStars() + " / " + (TourData.Levels.Length * 3);

        int current = CurrentLevel();
        background.sprite = Resources.Load<Sprite>("Tables/" + TourData.Venues[current]);

        for (int i = 0; i < TourData.Levels.Length; i++) BuildSlot(i, i == current);

        // scroll so the current level is in view
        Canvas.ForceUpdateCanvases();
        scroll.horizontalNormalizedPosition = TourData.Levels.Length > 1
            ? Mathf.Clamp01((current - 1f) / (TourData.Levels.Length - 3f)) : 0f;
    }

    const float SlotWidth = 440f, CardW = 330f, CardH = 540f;
    static float CardY(int i) => (i % 2 == 0) ? 18f : -18f;    // zig-zag path

    void BuildSlot(int i, bool isCurrent)
    {
        TourData.Level l = TourData.Levels[i];
        bool unlocked = TourData.IsUnlocked(i);
        int stars = TourData.GetStars(i);

        var slot = new GameObject("Slot" + (i + 1), typeof(RectTransform), typeof(LayoutElement));
        slot.transform.SetParent(content, false);
        slot.GetComponent<LayoutElement>().preferredWidth = SlotWidth;

        // dotted path from the previous card
        if (i > 0)
        {
            bool walked = unlocked;
            float y0 = CardY(i - 1), y1 = CardY(i);
            float x0 = -SlotWidth + CardW * 0.5f + 8f, x1 = -CardW * 0.5f - 8f;
            for (int d = 0; d < 5; d++)
            {
                float t = (d + 0.5f) / 5f;
                var dot = NewImage(slot.transform, "Dot", Load("Tour/ui_tile_white"), walked ? Gold : new Color(0.35f, 0.37f, 0.42f));
                dot.raycastTarget = false;
                Anchor(dot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                       new Vector2(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t)), new Vector2(14, 14));
            }
        }

        // ── the card ──
        Color frameCol = !unlocked ? new Color(0.35f, 0.36f, 0.4f) : (isCurrent ? Gold : new Color(0.85f, 0.87f, 0.92f));
        var card = Framed(slot.transform, "Card", frameCol);
        Anchor(card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, CardY(i)), new Vector2(CardW, CardH));
        var inner = NewImage(card.transform, "Inner", Load("Tour/ui_tile_white"), new Color(0.09f, 0.1f, 0.14f));
        Stretch(inner.transform, 0, 0, 1, 1, 14);
        inner.raycastTarget = false;

        float w = CardW - 40f;

        // spot picture
        var pic = NewImage(card.transform, "Spot", Resources.Load<Sprite>("Tables/" + TourData.Venues[i]), Color.white);
        pic.raycastTarget = false;
        Anchor(pic.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(w, w * 135f / 240f));

        // level number badge
        var badge = NewImage(card.transform, "Badge", Load("Tour/seat_disc"), unlocked ? Gold : Dim);
        badge.raycastTarget = false;
        Anchor(badge.transform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(26, -26), new Vector2(76, 76));
        var num = Label(badge.transform, (i + 1).ToString(), 40, new Color(0.1f, 0.1f, 0.12f), TextAlignmentOptions.Center);
        Stretch(num.transform, 0, 0, 1, 1);
        num.outlineWidth = 0f;

        // Everything below the picture is laid out top-down on fixed rows so nothing overlaps:
        //   name | faces | difficulty | twist | stars | reward (pinned to the bottom)
        float y = -24 - w * 135f / 240f - 10;

        // name
        var nameT = Label(card.transform, l.name.ToUpper(), 32, unlocked ? Color.white : Dim, TextAlignmentOptions.Center);
        Anchor(nameT.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(w, 42));
        y -= 48;

        // opponents' faces
        for (int k = 0; k < l.opponents; k++)
        {
            string av = AINames.Avatars[(i * 2 + k) % AINames.Avatars.Length];
            var face = NewImage(card.transform, "Face", Load("Tour/avatar_" + av), unlocked ? Color.white : new Color(0.3f, 0.3f, 0.35f));
            face.raycastTarget = false;
            float fx = (k - (l.opponents - 1) * 0.5f) * 70f;
            Anchor(face.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(fx, y), new Vector2(60, 60));
        }
        y -= 68;

        if (unlocked)
        {
            // difficulty tag
            Color dc = l.difficulty == Difficulty.Easy ? new Color(0.2f, 0.65f, 0.3f)
                     : l.difficulty == Difficulty.Medium ? new Color(0.95f, 0.55f, 0.1f)
                     : new Color(0.85f, 0.2f, 0.2f);
            var tag = Framed(card.transform, "Difficulty", dc);
            Anchor(tag.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(170, 40));
            var dl = Label(tag.transform, l.difficulty.ToString().ToUpper(), 24, Color.white, TextAlignmentOptions.Center);
            Stretch(dl.transform, 0, 0, 1, 1);
            y -= 46;

            // twist (its row is kept even when empty, so the stars line up across cards)
            string twist = "";
            if (l.startLetters > 0) twist = "Start with " + "SKATE".Substring(0, l.startLetters);
            if (l.noPowerUps) twist += (twist.Length > 0 ? " · " : "") + "No power-ups";
            if (twist.Length > 0)
            {
                var tw = Label(card.transform, twist, 20, new Color(1f, 0.6f, 0.4f), TextAlignmentOptions.Center);
                Anchor(tw.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(w, 26));
            }
            y -= 32;

            // stars (medals)
            for (int k = 0; k < 3; k++)
            {
                bool earned = k < stars;
                // not earned yet = the same gold medal, darkened (the "locked" medal looked like a padlock)
                var m = NewImage(card.transform, "Star" + k, Load("Tour/icon_medal_gold"),
                                 earned ? Color.white : new Color(0.25f, 0.26f, 0.3f, 0.9f));
                m.raycastTarget = false;
                Anchor(m.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((k - 1) * 60f, y), new Vector2(44, 52));
            }
        }

        // reward line, pinned to the bottom of the card
        string rewardTxt = stars == 0 ? "+" + l.tokens
                         : stars < 3 ? "3 stars: +" + TourData.ThreeStarBonus
                         : "COMPLETE";
        var coin = NewImage(card.transform, "Coin", Load("Tour/icon_skatecoin"), Color.white);
        coin.raycastTarget = false;
        var rw = Label(card.transform, rewardTxt + ExtraReward(l, stars), 22, Gold, TextAlignmentOptions.Left);
        Anchor(rw.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(22, 40), new Vector2(w - 50, 32));
        Anchor(coin.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-w * 0.5f + 20, 40), new Vector2(30, 30));
        coin.gameObject.SetActive(stars < 3);

        // locked cover / tap to play
        var btn = card.gameObject.AddComponent<Button>();
        btn.targetGraphic = card;
        if (!unlocked)
        {
            var cover = NewImage(card.transform, "LockedCover", Load("Tour/ui_tile_white"), new Color(0f, 0f, 0f, 0.55f));
            Stretch(cover.transform, 0, 0, 1, 1, 6);
            cover.raycastTarget = false;
            // lock + LOCKED sit in the empty space where the difficulty / twist / stars would be
            var lockIcon = NewImage(card.transform, "Lock", Load("Tour/icon_medal_locked"), Color.white);
            lockIcon.raycastTarget = false;
            Anchor(lockIcon.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y - 4), new Vector2(60, 71));
            var lt = Label(card.transform, "LOCKED", 30, Color.white, TextAlignmentOptions.Center);
            Anchor(lt.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y - 80), new Vector2(w, 40));
            btn.interactable = false;
        }
        else
        {
            int idx = i;
            btn.onClick.AddListener(() => { Click(); StartLevel(idx); });
            if (isCurrent)
            {
                // NEXT sits on the card's top edge, so the scroll area never cuts it off
                // solid gold fill (the frame sprite is hollow, which hid the dark text)
                var next = NewImage(card.transform, "NextTag", Load("Tour/ui_tile_white"), Gold);
                Anchor(next.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, 16), new Vector2(118, 42));   // raised a bit, clear of the number badge
                var nt = Label(next.transform, "NEXT", 26, new Color(0.1f, 0.1f, 0.12f), TextAlignmentOptions.Center);
                Stretch(nt.transform, 0, 0, 1, 1);
                nt.outlineWidth = 0f;
                next.gameObject.AddComponent<TourBob>();
            }
        }
    }

    static string ExtraReward(TourData.Level l, int stars)
    {
        if (stars > 0) return "";
        string s = "";
        if (!string.IsNullOrEmpty(l.powerUpId))
            foreach (ShopItem it in ShopCatalog.All) if (it.id == l.powerUpId) s += " + " + it.displayName;
        if (l.lootBox) s += " + Loot Box";
        return s;
    }

    void StartLevel(int i)
    {
        if (!TourData.IsUnlocked(i)) return;
        TourData.ActiveIndex = i;
        TourData.ReturnToTour = false;
        string game = MenuManager.Instance != null ? MenuManager.Instance.gameSceneName : "Game";
        SceneManager.LoadScene(game);
    }

    // ═════════════════ helpers ═════════════════
    static Sprite Load(string path) => Resources.Load<Sprite>(path);

    static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        return img;
    }

    // 9-sliced pixel frame (panel_frame_a), borders scaled up so the pixels stay chunky.
    static Image Framed(Transform parent, string name, Color color)
    {
        var img = NewImage(parent, name, Load("Tour/panel_frame_a"), color);
        if (img.sprite != null) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.25f; }
        return img;
    }

    TMP_Text Label(Transform parent, string s, float size, Color c, TextAlignmentOptions align)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = s;
        t.fontSize = size;
        t.enableAutoSizing = true;
        t.fontSizeMin = Mathf.Max(10, size * 0.5f);
        t.fontSizeMax = size;
        t.fontStyle = FontStyles.Bold;
        t.color = c;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.outlineWidth = 0.18f;
        t.outlineColor = new Color32(0, 0, 0, 255);
        t.raycastTarget = false;
        return t;
    }

    static void Stretch(Transform t, float x0, float y0, float x1, float y1, float inset = 0f)
    {
        var rt = (RectTransform)t;
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static void Anchor(Transform t, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rt = (RectTransform)t;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}

/// <summary>Gentle up-and-down bob for the NEXT tag on the Tour map.</summary>
public class TourBob : MonoBehaviour
{
    Vector2 basePos;
    RectTransform rt;
    void Start() { rt = (RectTransform)transform; basePos = rt.anchoredPosition; }
    void Update()
    {
        if (rt != null) rt.anchoredPosition = basePos + Vector2.up * Mathf.Sin(Time.unscaledTime * 3f) * 6f;
    }
}
