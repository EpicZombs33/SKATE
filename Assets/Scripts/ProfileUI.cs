using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Main-menu profile. Sets itself up automatically, no scene work needed.
///  - a small button in the top-left corner: your skater, your level, and an XP bar
///    (if the screen is too narrow and it would cover the S card of the menu art, it drops
///    to just below the S, the same way the token row does on the right)
///  - tapping it opens the Profile screen: pick your skater, see your level and your stats
/// Sprites come from Resources/Tour.
/// </summary>
public class ProfileUI : MonoBehaviour
{
    const string MenuScene = "MainMenu";

    static readonly Color Gold  = new Color(1f, 0.8f, 0.16f);
    static readonly Color Slate = new Color(0.17f, 0.19f, 0.25f);
    static readonly Color Dim   = new Color(0.67f, 0.68f, 0.75f);
    static readonly Color Dark  = new Color(0.09f, 0.1f, 0.14f);

    TMP_FontAsset font;
    GameObject playButton;

    // corner button
    RectTransform cornerBtn, cornerParent, decor;
    Image cornerAvatar, cornerFill;
    TMP_Text cornerLevel;
    Vector2 lastParent, lastDecor;
    const float BtnW = 196f, BtnH = 96f;
    static readonly Vector2 Corner = new Vector2(40f, -24f);
    const float SLeftPx = 32f, SBottomPx = 58f, ArtW = 240f, ArtH = 135f, Gap = 16f;

    // profile screen
    GameObject panel;
    Image bigAvatar;
    readonly List<Image> pickRings = new List<Image>();
    TMP_Text levelText, xpText;
    Image xpFill;
    readonly List<TMP_Text> statValues = new List<TMP_Text>();
    TMP_InputField nameField;
    TMP_Text nameMsg;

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
        if (FindAnyObjectByType<ProfileUI>() != null) return;
        new GameObject("ProfileUI").AddComponent<ProfileUI>();
    }

    void Start()
    {
        playButton = GameObject.Find("PlayButton");
        if (playButton == null) { Debug.LogWarning("ProfileUI: PlayButton not found — Profile not added."); return; }
        var label = playButton.GetComponentInChildren<TMP_Text>(true);
        if (label != null) font = label.font;

        BuildCornerButton();
        BuildPanel();
        panel.SetActive(false);
        PlayerProfile.OnChanged += RefreshAll;
        RefreshAll();
    }

    void OnDestroy() { PlayerProfile.OnChanged -= RefreshAll; }

    // ═════════════════ corner button ═════════════════
    void BuildCornerButton()
    {
        var tokenRow = FindAnyObjectByType<TokenRowPlacer>();
        if (tokenRow != null)
        {
            cornerParent = (RectTransform)tokenRow.transform.parent;   // the main menu's Safe area
            decor = tokenRow.decor;
        }
        else
            cornerParent = (RectTransform)playButton.GetComponentInParent<Canvas>().rootCanvas.transform;

        var frame = Framed(cornerParent, "ProfileButton", Slate);
        cornerBtn = (RectTransform)frame.transform;
        Anchor(cornerBtn, new Vector2(0f, 1f), new Vector2(0f, 1f), Corner, new Vector2(BtnW, BtnH));
        var btn = frame.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(() => { Click(); OpenPanel(); });

        var disc = NewImage(cornerBtn, "Disc", Load("Tour/seat_disc"), Gold);
        disc.raycastTarget = false;
        Anchor(disc.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(76f, 76f));
        cornerAvatar = NewImage(disc.transform, "Avatar", null, Color.white);
        cornerAvatar.raycastTarget = false;
        cornerAvatar.preserveAspect = true;
        Stretch(cornerAvatar.transform, 0, 0, 1, 1, 6f);

        cornerLevel = Label(cornerBtn, "LV 1", 36, Gold, TextAlignmentOptions.Center);
        Anchor(cornerLevel.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(92f, 12f), new Vector2(94f, 44f));

        // XP bar under the level
        var barBg = NewImage(cornerBtn, "XpBar", Load("Tour/ui_tile_white"), Dark);
        barBg.raycastTarget = false;
        Anchor(barBg.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(94f, -22f), new Vector2(88f, 14f));
        cornerFill = NewImage(barBg.transform, "Fill", Load("Tour/ui_tile_white"), Gold);
        cornerFill.raycastTarget = false;
        var frt = (RectTransform)cornerFill.transform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0f, 1f);
        frt.pivot = new Vector2(0f, 0.5f);
        frt.offsetMin = frt.offsetMax = Vector2.zero;
    }

    // Same idea as TokenRowPlacer, mirrored for the left side: stay in the top-left corner
    // unless that would cover the S card, then sit just under the S.
    void LateUpdate()
    {
        if (cornerBtn == null || decor == null || cornerParent == null) return;
        if (cornerParent.rect.size == lastParent && decor.rect.size == lastDecor) return;
        lastParent = cornerParent.rect.size; lastDecor = decor.rect.size;

        Rect d = decor.rect;
        float s = Mathf.Min(d.width / ArtW, d.height / ArtH);
        Vector3 sLocal = new Vector3(d.center.x - ArtW * s / 2f + SLeftPx * s,
                                     d.center.y + ArtH * s / 2f - SBottomPx * s, 0f);
        Vector3 sPos = cornerParent.InverseTransformPoint(decor.TransformPoint(sLocal));

        float btnRight = cornerParent.rect.xMin + Corner.x + BtnW;
        if (btnRight <= sPos.x - Gap)
            cornerBtn.anchoredPosition = Corner;                                                     // fits: top left
        else
            cornerBtn.anchoredPosition = new Vector2(Corner.x, sPos.y - cornerParent.rect.yMax - Gap); // narrow: under the S
    }

    // ═════════════════ profile screen ═════════════════
    void BuildPanel()
    {
        panel = new GameObject("ProfilePanel", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
        Canvas root = playButton.GetComponentInParent<Canvas>().rootCanvas;
        panel.transform.SetParent(root.transform, false);
        var canvas = panel.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 300;                       // above the menu, below achievement banners (450)
        Stretch(panel.transform, 0, 0, 1, 1);
        panel.GetComponent<Image>().color = new Color(0.05f, 0.055f, 0.08f, 1f);   // solid: the menu buttons showed through

        var title = Label(panel.transform, "PROFILE", 84, Gold, TextAlignmentOptions.Left);
        Stretch(title.transform, 0.04f, 0.86f, 0.5f, 0.98f);

        BuildNameField();

        // two cards side by side, placed from the centre so they fit narrow screens too
        const float leftW = 620f, rightW = 860f, cardH = 640f, gap = 40f;
        float total = leftW + gap + rightW;
        float leftX = -total / 2f + leftW / 2f, rightX = -total / 2f + leftW + gap + rightW / 2f;

        // ── left: your skater ──
        var left = Card(panel.transform, "SkaterCard", new Vector2(leftX, 20f), new Vector2(leftW, cardH));
        var lt = Label(left, "YOUR SKATER", 40, Gold, TextAlignmentOptions.Center);
        Anchor(lt.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -24f), new Vector2(leftW - 60f, 52f));

        var bigDisc = NewImage(left, "BigDisc", Load("Tour/seat_disc"), Gold);
        bigDisc.raycastTarget = false;
        Anchor(bigDisc.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -88f), new Vector2(220f, 220f));
        bigAvatar = NewImage(bigDisc.transform, "Avatar", null, Color.white);
        bigAvatar.raycastTarget = false;
        bigAvatar.preserveAspect = true;
        Stretch(bigAvatar.transform, 0, 0, 1, 1, 16f);

        var pick = Label(left, "TAP TO CHOOSE", 28, Dim, TextAlignmentOptions.Center);
        Anchor(pick.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -320f), new Vector2(leftW - 60f, 40f));

        // girls on the top row (beanie, helmet, afro, bandana girl), guys on the bottom
        // (mohawk, snapback, bandana, headphones)
        // (Juicy Jesse joins the guys' row, so that row has 5)
        int[] order = { 0, 1, 4, 6, 2, 3, 5, 7, 8 };
        const int topCount = 4;
        for (int i = 0; i < AINames.Avatars.Length; i++) pickRings.Add(null);
        for (int slot = 0; slot < order.Length && slot < AINames.Avatars.Length; slot++)
        {
            int i = order[slot];
            int idx = i;
            int row = slot < topCount ? 0 : 1;
            int col = row == 0 ? slot : slot - topCount;
            int inRow = row == 0 ? topCount : Mathf.Min(order.Length, AINames.Avatars.Length) - topCount;
            var ring = NewImage(left, "Pick" + i, Load("Tour/seat_disc"), Slate);
            Anchor(ring.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                   new Vector2((col - (inRow - 1) * 0.5f) * 116f, -372f - row * 120f), new Vector2(104f, 104f));
            var av = NewImage(ring.transform, "Avatar", PlayerProfile.AvatarSprite(i), Color.white);
            av.raycastTarget = false;
            av.preserveAspect = true;
            Stretch(av.transform, 0, 0, 1, 1, 10f);
            var b = ring.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => { Click(); PlayerProfile.Skater = idx; });
            pickRings[i] = ring;
        }

        // ── right: level + stats ──
        var right = Card(panel.transform, "StatsCard", new Vector2(rightX, 20f), new Vector2(rightW, cardH));
        levelText = Label(right, "LEVEL 1", 64, Gold, TextAlignmentOptions.Center);
        Anchor(levelText.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -22f), new Vector2(rightW - 60f, 76f));

        var bar = NewImage(right, "XpBar", Load("Tour/ui_tile_white"), Dark);
        bar.raycastTarget = false;
        Anchor(bar.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -112f), new Vector2(rightW - 120f, 34f));
        xpFill = NewImage(bar.transform, "Fill", Load("Tour/ui_tile_white"), Gold);
        xpFill.raycastTarget = false;
        var xrt = (RectTransform)xpFill.transform;
        xrt.anchorMin = Vector2.zero; xrt.anchorMax = new Vector2(0f, 1f);
        xrt.pivot = new Vector2(0f, 0.5f);
        xrt.offsetMin = xrt.offsetMax = Vector2.zero;

        xpText = Label(right, "", 30, Dim, TextAlignmentOptions.Center);
        Anchor(xpText.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -154f), new Vector2(rightW - 60f, 40f));

        string[] names = { "GAMES PLAYED", "WINS", "LOSSES", "WIN RATE",
                           "TRICKS PLAYED", "LETTERS TAKEN", "BEST LOGIN STREAK", "TOUR STARS" };
        for (int i = 0; i < names.Length; i++)
        {
            int col = i % 2, row = i / 2;
            float x = col == 0 ? -rightW / 4f : rightW / 4f;
            float y = -222f - row * 100f;
            var n = Label(right, names[i], 26, Dim, TextAlignmentOptions.Center);
            Anchor(n.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(rightW / 2f - 40f, 34f));
            var v = Label(right, "0", 48, Color.white, TextAlignmentOptions.Center);
            Anchor(v.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, y - 34f), new Vector2(rightW / 2f - 40f, 56f));
            statValues.Add(v);
        }

        // BACK: copy of the menu's skateboard button, same size, bottom centre (same as the Tour map)
        Transform group = playButton.transform.parent;
        Transform srcT = group.Find("AchievementsButton");
        GameObject src = srcT != null ? srcT.gameObject : playButton;
        Vector2 size = ((RectTransform)src.transform).rect.size;
        GameObject back = Instantiate(src, panel.transform);
        back.name = "ProfileBack";
        back.SetActive(true);
        var le = back.GetComponent<LayoutElement>(); if (le != null) le.ignoreLayout = true;
        Anchor(back.transform, new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.5f), Vector2.zero,
               size.x > 10 ? size : new Vector2(400, 152));
        var bb = back.GetComponent<Button>();
        if (bb != null)
        {
            bb.onClick = new Button.ButtonClickedEvent();
            bb.onClick.AddListener(() => { Click(); panel.SetActive(false); });
        }
        var bt = back.GetComponentInChildren<TMP_Text>(true);
        if (bt != null) bt.text = "BACK";
    }

    // ── your name: tap to type, checked for bad words when you're done ──
    void BuildNameField()
    {
        GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
        go.name = "NameField";
        go.transform.SetParent(panel.transform, false);
        Anchor(go.transform, new Vector2(0.5f, 0.92f), new Vector2(0.5f, 0.5f), new Vector2(120f, 0f), new Vector2(560f, 84f));

        var bg = go.GetComponent<Image>();
        bg.sprite = Load("Tour/panel_frame_a");
        if (bg.sprite != null) { bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 0.25f; }
        bg.color = Slate;

        nameField = go.GetComponent<TMP_InputField>();
        nameField.characterLimit = NameFilter.MaxLength;
        nameField.lineType = TMP_InputField.LineType.SingleLine;
        nameField.onValidateInput = (text, index, ch) => (char.IsLetterOrDigit(ch) || ch == ' ') ? ch : '\0';

        foreach (var t in new[] { nameField.textComponent, nameField.placeholder as TMP_Text })
        {
            if (t == null) continue;
            if (font != null) t.font = font;
            t.fontSize = 40;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }
        nameField.textComponent.color = Color.white;
        var ph = nameField.placeholder as TMP_Text;
        if (ph != null) { ph.text = "TAP TO ENTER YOUR NAME"; ph.color = Dim; ph.fontStyle = FontStyles.Bold; ph.enableAutoSizing = true; ph.fontSizeMin = 20; ph.fontSizeMax = 32; }
        var area = nameField.textViewport;
        if (area != null) { area.offsetMin = new Vector2(24, 10); area.offsetMax = new Vector2(-24, -10); }

        // to the RIGHT of the box (under it, the skater/stats cards covered it)
        nameMsg = Label(panel.transform, "", 28, Dim, TextAlignmentOptions.Left);
        Anchor(nameMsg.transform, new Vector2(0.5f, 0.92f), new Vector2(0f, 0.5f), new Vector2(120f + 280f + 24f, 0f), new Vector2(420f, 40f));
        nameMsg.textWrappingMode = TextWrappingModes.Normal;

        nameField.onEndEdit.AddListener(OnNameDone);
    }

    void OnNameDone(string typed)
    {
        string clean = NameFilter.Clean(typed);
        if (clean == PlayerProfile.Name) { nameField.SetTextWithoutNotify(clean); return; }
        if (PlayerProfile.TrySetName(clean))
        {
            nameField.SetTextWithoutNotify(clean);
            nameMsg.color = Gold;
            nameMsg.text = string.IsNullOrEmpty(clean) ? "Name cleared" : "Name saved!";
        }
        else
        {
            nameField.SetTextWithoutNotify(PlayerProfile.Name);
            nameMsg.color = new Color(1f, 0.42f, 0.42f);
            nameMsg.text = "That name isn't allowed. Try another one.";
            SoundManager.Instance?.PlayCardDenied();
        }
    }

    void OpenPanel()
    {
        if (nameMsg != null) nameMsg.text = "";
        if (nameField != null) nameField.SetTextWithoutNotify(PlayerProfile.Name);
        RefreshAll();
        panel.SetActive(true);
    }

    void RefreshAll()
    {
        int skater = PlayerProfile.Skater;
        Sprite av = PlayerProfile.AvatarSprite(skater);
        int level = PlayerProfile.Level, xp = PlayerProfile.Xp, need = PlayerProfile.XpToNext(level);
        float frac = need > 0 ? Mathf.Clamp01((float)xp / need) : 0f;

        if (cornerAvatar != null) cornerAvatar.sprite = av;
        if (cornerLevel != null) cornerLevel.text = "LV " + level;
        if (cornerFill != null) ((RectTransform)cornerFill.transform).anchorMax = new Vector2(frac, 1f);

        if (panel == null) return;
        bigAvatar.sprite = av;
        for (int i = 0; i < pickRings.Count; i++) if (pickRings[i] != null) pickRings[i].color = i == skater ? Gold : Slate;

        levelText.text = "LEVEL " + level;
        ((RectTransform)xpFill.transform).anchorMax = new Vector2(frac, 1f);
        xpText.text = xp + " / " + need + " XP";

        int[] vals = { PlayerProfile.Games, PlayerProfile.Wins, PlayerProfile.Losses, -1,
                       PlayerProfile.Tricks, PlayerProfile.LettersTaken, PlayerProfile.BestStreak, TourData.TotalStars() };
        for (int i = 0; i < statValues.Count && i < vals.Length; i++)
            statValues[i].text = i == 3 ? PlayerProfile.WinRate + "%" : vals[i].ToString();
        if (statValues.Count > 7) statValues[7].text = TourData.TotalStars() + " / " + (TourData.Levels.Length * 3);
        if (statValues.Count > 6) statValues[6].text = PlayerProfile.BestStreak + (PlayerProfile.BestStreak == 1 ? " day" : " days");
    }

    // ═════════════════ helpers (same style as TourUI) ═════════════════
    static void Click()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayButtonClick();
    }

    static Sprite Load(string path) => Resources.Load<Sprite>(path);

    Transform Card(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        var frame = Framed(parent, name, new Color(0.85f, 0.87f, 0.92f));
        frame.raycastTarget = false;
        Anchor(frame.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        var inner = NewImage(frame.transform, "Inner", Load("Tour/ui_tile_white"), Dark);
        inner.raycastTarget = false;
        Stretch(inner.transform, 0, 0, 1, 1, 14f);
        return frame.transform;
    }

    static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        return img;
    }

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
