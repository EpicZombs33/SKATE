
    // ══════════════════ FULL ART LAYOUT (build 14) ══════════════════
    // Uno-style: the name sits in corner tabs (top-left, and upside down bottom-right) so it reads
    // even in a fanned hand; the art fills the middle on top of the table you're playing on.
    // Trick cards show the card owner's skater doing the trick (your skater in your hand, an
    // opponent's skater on cards they play). The old header / art box / description / footer are
    // hidden — holding a card shows the description next to the big copy instead.
    public static bool FullArtLayout = true;

    /// <summary>Who is playing the next card. HandUIManager / AIPlayer set this right before a play
    /// so the discard pile, last-played card and flying copy show that player's skater.</summary>
    public static int PlayOwner = 0;

    /// <summary>Index of the player whose skater this card shows (0 = you).</summary>
    public int OwnerIndex { get; private set; }

    static readonly Color FaOutline = new Color32(26, 28, 46, 255);
    static readonly Color FaGold    = new Color32(232, 180, 50, 255);
    static readonly Color FaGoldHi  = new Color32(255, 210, 70, 255);
    static readonly Color FaStreet  = new Color32(110, 230, 255, 255);
    static readonly Color FaPct     = new Color32(255, 230, 120, 255);
    static readonly Color FaPlus    = new Color32(170, 255, 170, 255);
    static readonly Color FaTrick   = new Color32(56, 100, 232, 255);
    static readonly Color FaObs     = new Color32(240, 130, 40, 255);
    static readonly Color FaRec     = new Color32(46, 170, 80, 255);
    static readonly Color FaSpe     = new Color32(150, 70, 210, 255);

    // trick -> (frame of its animation to show, top row, bottom row of what's drawn in that frame).
    // Rows are measured across all 8 skaters + hats (grinds/slides include the rail).
    static readonly System.Collections.Generic.Dictionary<string, Vector3> TrickPose =
        new System.Collections.Generic.Dictionary<string, Vector3>
    {
        { "Ollie",        new Vector3(13f, 3f, 66f) },
        { "Kickflip",     new Vector3(12f, 3f, 69f) },
        { "Heelflip",     new Vector3(12f, 3f, 69f) },
        { "Pop-Shove-It", new Vector3(12f, 3f, 70f) },
        { "Impossible",   new Vector3(10f, 3f, 84f) },
        { "50-50 Grind",  new Vector3(18f, 7f, 85f) },
        { "5-0 Grind",    new Vector3(18f, 5f, 85f) },
        { "Noseslide",    new Vector3(18f, 10f, 85f) },
        { "Nosegrind",    new Vector3(18f, 6f, 85f) },
        { "Tail Grab",    new Vector3(14f, 7f, 65f) },
        { "Varial Flip",  new Vector3(13f, 3f, 70f) },
        { "360 Flip",     new Vector3(14f, 3f, 67f) },
        { "Hardflip",     new Vector3(14f, 3f, 80f) },
        { "Boardslide",   new Vector3(18f, 9f, 85f) },
        { "Smith Grind",  new Vector3(18f, 10f, 85f) },
    };

    RectTransform fa, faClip, faTopTab, faBotTab;
    Image faFrame, faArt, faTopFill, faBotFill;
    RawImage faTable;
    TMP_Text faTopText, faBotText, faInfo;
    Image[] faStars, faEdges, faSparks;

    int GuessOwner()
    {
        HandUIManager hm = HandUIManager.Instance;
        if (hm != null && hm.handPanel != null && transform.parent == hm.handPanel) return 0;   // your hand
        return PlayOwner;
    }

    Player OwnerPlayer()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.players == null || gm.players.Count == 0) return null;
        return gm.players[Mathf.Clamp(OwnerIndex, 0, gm.players.Count - 1)];
    }

    static Color FaRim(CardData d)
    {
        switch (d.cardType)
        {
            case CardType.Obstacle: return FaObs;
            case CardType.Recovery: return FaRec;
            case CardType.Special:  return FaSpe;
            default:                return FaTrick;
        }
    }

    // ── the table behind the art: whatever the match is drawn on (falls back to your equipped table)
    static Sprite faTableSprite;
    static int faTableScene = -1;
    static bool faTableDark;
    static Sprite TableSprite(out bool dark)
    {
        int scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
        if (faTableScene != scene || faTableSprite == null)
        {
            faTableScene = scene;
            faTableSprite = null;
            GameObject bg = GameObject.Find("Background");
            Image img = bg != null ? bg.GetComponent<Image>() : null;
            if (img != null && img.sprite != null) faTableSprite = img.sprite;
            if (faTableSprite == null)
            {
                ShopItem t = ShopInventory.GetEquipped(ShopCategory.TableTheme);
                if (t != null) faTableSprite = Resources.Load<Sprite>("Tables/" + t.id);
            }
            faTableDark = false;
            if (faTableSprite != null)
                foreach (ShopItem it in ShopCatalog.All)
                    if (it.category == ShopCategory.TableTheme && it.id == faTableSprite.name)
                    {
                        Color c = it.previewColor;
                        faTableDark = c.r * 0.30f + c.g * 0.59f + c.b * 0.11f < 0.22f;   // dark tables aren't dimmed
                        break;
                    }
        }
        dark = faTableDark;
        return faTableSprite;
    }

    static Sprite faStarSprite;
    static Sprite StarSprite()
    {
        if (faStarSprite != null) return faStarSprite;
        Texture2D t = Resources.Load<Texture2D>("OllieRun/star_small_full");
        if (t == null) return null;
        t.filterMode = FilterMode.Point;
        faStarSprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
        return faStarSprite;
    }

    // "50-50 GRIND" -> "50-50\nGRIND", "POP-SHOVE-IT" -> "POP-\nSHOVE-IT"; short names stay on one line
    static string FaLabel(string name)
    {
        string n = (name ?? "").ToUpperInvariant();
        if (n.Length <= 8) return n;
        int best = -1, mid = n.Length / 2;
        for (int i = 1; i < n.Length - 1; i++)
            if ((n[i] == ' ' || n[i] == '-') && (best < 0 || Mathf.Abs(i - mid) < Mathf.Abs(best - mid))) best = i;
        if (best < 0) return n;
        return n[best] == '-' ? n.Substring(0, best + 1) + "\n" + n.Substring(best + 1)
                              : n.Substring(0, best) + "\n" + n.Substring(best + 1);
    }

    RectTransform FaRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void FaStretch(RectTransform rt, float l, float b, float r, float t)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
    }

    Image FaImage(string name, Transform parent, Color c)
    {
        Image im = FaRect(name, parent).gameObject.AddComponent<Image>();
        im.color = c;
        im.raycastTarget = false;
        return im;
    }

    TMP_Text FaText(string name, Transform parent)
    {
        TextMeshProUGUI t = FaRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset f = bodyFont != null ? bodyFont : (cardNameText != null ? cardNameText.font : null);
        if (f != null) t.font = f;
        t.fontStyle = FontStyles.Bold;
        t.color = Color.white;
        t.raycastTarget = false;
        t.enableAutoSizing = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.lineSpacing = -12f;
        return t;
    }

    void BuildFullArt()
    {
        fa = FaRect("FullArt", transform);
        FaStretch(fa, 0f, 0f, 0f, 0f);
        faFrame = FaImage("Frame", fa, Color.white);
        faTable = FaRect("Table", fa).gameObject.AddComponent<RawImage>();
        faTable.raycastTarget = false;
        faClip = FaRect("ArtClip", fa);
        faClip.gameObject.AddComponent<RectMask2D>();
        faArt = FaImage("Art", faClip, Color.white);
        faEdges = new Image[4];
        for (int i = 0; i < 4; i++) faEdges[i] = FaImage("Edge" + i, fa, FaStreet);
        faSparks = new Image[5];
        for (int i = 0; i < 5; i++) { faSparks[i] = FaImage("Spark" + i, fa, Color.white); faSparks[i].sprite = StarSprite(); }
        faTopTab = BuildTab("TopTab", out faTopFill, out faTopText);
        faBotTab = BuildTab("BottomTab", out faBotFill, out faBotText);
        faStars = new Image[3];
        for (int i = 0; i < 3; i++) { faStars[i] = FaImage("Star" + i, fa, Color.white); faStars[i].sprite = StarSprite(); faStars[i].preserveAspect = true; }
        faInfo = FaText("Info", fa);
        faInfo.alignment = TextAlignmentOptions.BottomLeft;
    }

    RectTransform BuildTab(string name, out Image fill, out TMP_Text text)
    {
        Image edge = FaImage(name, fa, FaOutline);
        fill = FaImage("Fill", edge.transform, Color.white);
        text = FaText("Name", fill.transform);
        text.alignment = TextAlignmentOptions.Left;
        return edge.rectTransform;
    }

    void SetupTab(RectTransform tab, Image fill, TMP_Text text, string label, float fs, Color rim, float u, float w, bool top)
    {
        text.text = label;
        text.fontSize = fs;
        Vector2 pref = text.GetPreferredValues(label);
        float maxW = w * 0.62f;                                  // long single words shrink instead of covering the art
        if (pref.x > maxW) { text.fontSize = fs * maxW / pref.x; pref = text.GetPreferredValues(label); }
        Vector2 size = new Vector2(pref.x + 3f * u, pref.y + 2f * u);
        tab.anchorMin = tab.anchorMax = top ? new Vector2(0f, 1f) : new Vector2(1f, 0f);
        tab.pivot = new Vector2(0.5f, 0.5f);
        tab.sizeDelta = size;
        tab.anchoredPosition = top ? new Vector2(2f * u + size.x / 2f, -2f * u - size.y / 2f)
                                   : new Vector2(-2f * u - size.x / 2f, 2f * u + size.y / 2f);
        tab.localEulerAngles = new Vector3(0f, 0f, top ? 0f : 180f);   // bottom-right copy is upside down, like real cards
        RectTransform frt = fill.rectTransform;                // dark 1-pixel edge on the inner sides
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(0f, u); frt.offsetMax = new Vector2(-u, 0f);
        fill.color = rim;
        RectTransform trt = text.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(1.5f * u, 0f); trt.offsetMax = new Vector2(0f, -0.5f * u);
    }

    void ApplyFullArt(CardData d)
    {
        if (header != null)       header.gameObject.SetActive(false);
        if (artArea != null)      artArea.gameObject.SetActive(false);
        if (cardNameText != null) cardNameText.gameObject.SetActive(false);
        if (descText != null)     descText.gameObject.SetActive(false);
        if (footer != null)       footer.gameObject.SetActive(false);
        if (fa == null) BuildFullArt();
        fa.SetAsLastSibling();                                   // the glow halo stays behind (it sits at index 0)

        Rect r = ((RectTransform)transform).rect;
        float w = r.width > 1f ? r.width : 148f, h = r.height > 1f ? r.height : 220f;
        float u = w / 72f;                                       // one "art pixel" of the card design

        bool isTrick = d.cardType == CardType.Trick && d.cardName != "Wildcard";
        LandingChance.Tier tier = isTrick ? LandingChance.TierOf(d.cardName) : LandingChance.Tier.Basic;
        bool street = isTrick && tier == LandingChance.Tier.Street;
        bool pro    = isTrick && tier == LandingChance.Tier.Pro;
        Color rim = pro ? FaGold : FaRim(d);

        // outer edge (your card theme from the shop, or dark), then the colored frame
        Image root = GetComponent<Image>();
        if (root != null)
        {
            ShopItem theme = ShopInventory.GetEquipped(ShopCategory.CardTheme);
            root.color = theme != null ? theme.previewColor : FaOutline;
        }
        FaStretch(faFrame.rectTransform, 2f * u, 2f * u, 2f * u, 2f * u);
        faFrame.color = rim;

        // the table, cropped to the card
        FaStretch(faTable.rectTransform, 5f * u, 5f * u, 5f * u, 5f * u);
        Sprite tbl = TableSprite(out bool dark);
        if (tbl != null && tbl.texture != null)
        {
            Texture2D tex = tbl.texture;
            Rect tr = tbl.textureRect;
            float areaAspect = (w - 10f * u) / Mathf.Max(1f, h - 10f * u);
            float fracW = Mathf.Clamp01(areaAspect / Mathf.Max(0.01f, tr.width / tr.height));
            float start = Mathf.Min(0.375f, 1f - fracW);
            faTable.texture = tex;
            faTable.uvRect = new Rect((tr.x + tr.width * start) / tex.width, tr.y / tex.height,
                                      tr.width * fracW / tex.width, tr.height / tex.height);
            faTable.color = dark ? Color.white : new Color(0.8f, 0.8f, 0.8f, 1f);
        }
        else
        {
            faTable.texture = null;
            faTable.color = new Color32(22, 24, 40, 255);
        }

        // name tabs
        string label = FaLabel(d.cardName);
        SetupTab(faTopTab, faTopFill, faTopText, label, 6.2f * u, rim, u, w, true);
        SetupTab(faBotTab, faBotFill, faBotText, label, 6.2f * u, rim, u, w, false);
        float tabH = faTopTab.sizeDelta.y;

        // the art, between the tabs
        FaStretch(faClip, 5f * u, 5f * u, 5f * u, 5f * u);
        float zoneTop = 2f * u + tabH + u;
        float zoneH = Mathf.Max(10f, h - 2f * zoneTop);
        Sprite art = null;
        bool skater = false;
        Vector3 pose = Vector3.zero;
        if (isTrick && TrickPose.TryGetValue(d.cardName, out pose))
        {
            Player p = OwnerPlayer();
            if (p != null && p.avatarIndex >= 0)
            {
                Sprite[] frames = PixelSkaterAnims.Get(p.avatarIndex, d.cardName, !p.isAI);
                if (frames != null && frames.Length > 0) { art = frames[Mathf.Clamp((int)pose.x, 0, frames.Length - 1)]; skater = true; }
            }
        }
        if (art == null && CardArtLibrary.Instance != null) art = CardArtLibrary.Instance.GetArt(d.cardName);
        faArt.sprite = art;
        faArt.enabled = art != null;
        RectTransform ar = faArt.rectTransform;
        ar.anchorMin = ar.anchorMax = new Vector2(0.5f, 1f);
        if (skater)
        {
            float T = pose.y, B = pose.z;
            float s = Mathf.Min(1f, zoneH / ((B - T + 2f) * u));          // shrink only if it wouldn't fit
            ar.pivot = new Vector2(0.5f, 1f);
            ar.sizeDelta = new Vector2(80f * s * u, 88f * s * u);
            float top = zoneTop + zoneH / 2f - (T + B) / 2f * s * u;      // centre the drawn part in the zone
            ar.anchoredPosition = new Vector2(0f, -(top - 5f * u));
            faArt.preserveAspect = false;
        }
        else
        {
            float side = Mathf.Min(w - 12f * u, zoneH);
            ar.pivot = new Vector2(0.5f, 0.5f);
            ar.sizeDelta = new Vector2(side, side);
            ar.anchoredPosition = new Vector2(0f, -(zoneTop + zoneH / 2f - 5f * u));
            faArt.preserveAspect = true;
        }

        // Street = cyan inner edge, Pro = gold frame + edge + sparkles
        float e = Mathf.Max(1f, 0.6f * u), ins = 4f * u;
        Color edgeCol = pro ? FaGoldHi : FaStreet;
        SetEdge(faEdges[0], new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(ins, -ins - e), new Vector2(-ins, -ins), street || pro, edgeCol);
        SetEdge(faEdges[1], new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(ins, ins), new Vector2(-ins, ins + e), street || pro, edgeCol);
        SetEdge(faEdges[2], new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(ins, ins), new Vector2(ins + e, -ins), street || pro, edgeCol);
        SetEdge(faEdges[3], new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-ins - e, ins), new Vector2(-ins, -ins), street || pro, edgeCol);
        Vector2[] sp = { new Vector2(0.14f, 0.70f), new Vector2(0.86f, 0.73f), new Vector2(0.12f, 0.45f), new Vector2(0.88f, 0.40f), new Vector2(0.78f, 0.58f) };
        for (int i = 0; i < faSparks.Length; i++)
        {
            bool on = pro && faSparks[i].sprite != null;
            faSparks[i].gameObject.SetActive(on);
            if (!on) continue;
            RectTransform srt = faSparks[i].rectTransform;
            srt.anchorMin = srt.anchorMax = sp[i];
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(3.5f * u, 3.5f * u);
            srt.anchoredPosition = Vector2.zero;
            faSparks[i].color = new Color(1f, 0.95f, 0.6f, 0.9f);
        }

        // bottom-left: difficulty stars + landing chance (tricks), ANY (Wildcard), +N (recovery)
        int nStars = isTrick ? (tier == LandingChance.Tier.Basic ? 1 : street ? 2 : 3) : 0;
        string info = "";
        if (isTrick)
        {
            GameManager gm = GameManager.Instance;
            Player you = (gm != null && gm.players != null && gm.players.Count > 0) ? gm.players[0] : null;
            info = LandingChance.ChanceFor(you, d.cardName) + "%";
        }
        else if (d.cardType == CardType.Trick) info = "ANY";
        else if (d.cardType == CardType.Recovery) info = "+" + d.recoveryAmount;
        faInfo.text = info;
        faInfo.fontSize = 6.5f * u;
        faInfo.color = d.cardType == CardType.Recovery ? FaPlus : FaPct;
        faInfo.gameObject.SetActive(info.Length > 0);
        Vector2 ip = info.Length > 0 ? faInfo.GetPreferredValues(info) : Vector2.zero;
        float starSz = 4.2f * u;
        float infoW = Mathf.Max(ip.x, nStars * (starSz + 0.5f * u));
        float botTabLeft = w - 2f * u - faBotTab.sizeDelta.x;
        float baseY = (4f * u + infoW + u > botTabLeft) ? 2f * u + faBotTab.sizeDelta.y + u : 3.5f * u;   // never under the bottom tab
        RectTransform irt = faInfo.rectTransform;
        irt.anchorMin = irt.anchorMax = Vector2.zero;
        irt.pivot = Vector2.zero;
        irt.sizeDelta = new Vector2(ip.x + 2f, ip.y);
        irt.anchoredPosition = new Vector2(4f * u, baseY);
        for (int i = 0; i < faStars.Length; i++)
        {
            bool on = i < nStars && faStars[i].sprite != null;
            faStars[i].gameObject.SetActive(on);
            if (!on) continue;
            RectTransform srt = faStars[i].rectTransform;
            srt.anchorMin = srt.anchorMax = Vector2.zero;
            srt.pivot = Vector2.zero;
            srt.sizeDelta = new Vector2(starSz, starSz);
            srt.anchoredPosition = new Vector2(4f * u + i * (starSz + 0.5f * u), baseY + ip.y + 0.5f * u);
        }
    }

    static void SetEdge(Image img, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool on, Color c)
    {
        img.gameObject.SetActive(on);
        if (!on) return;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = oMin; rt.offsetMax = oMax;
        img.color = c;
    }

    /// <summary>Name, rules and landing chance — shown next to the big copy when you hold a card.</summary>
    public string DescriptionText()
    {
        if (cardData == null) return "";
        string foot = FooterText(cardData);
        return "<b>" + cardData.cardName + "</b>\n" + FullDesc(cardData) +
               (string.IsNullOrEmpty(foot) ? "" : "\n<color=#F2C232>" + foot + "</color>");
    }

