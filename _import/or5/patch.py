import sys
p=sys.argv[1]
s=open(p,encoding='utf-8').read()
def rep(old,new):
    global s
    n=s.count(old); assert n==1,(n,old[:80]); s=s.replace(old,new)

# ---- kinds + fields
rep("enum Kind { Obstacle, Token, Gold, Letter, Wax, Speed, Finish }",
    "enum Kind { Obstacle, Token, Gold, Letter, Wax, Speed, Finish, Rail, Magnet }")
rep("""    Image[] letterIcons = new Image[5];
""","""    Image[] letterIcons = new Image[5];
    // your own pixel skater (null = the old Ollie Run sprites)
    Sprite[] pxRoll, pxOllie, pxFlip, pxFall;
    bool flipping;                          // this jump is a kickflip (the double jump)
    float airT, airDur, fallT, skaterLift;
    const float LandTime = 0.22f;
    // how far the board rises inside each card-animation frame (source px), so the wheels follow the jump
    static readonly int[] OllieLift = { 0,0,0,0,0,0,0,0,0, 6,12,15,19,19,19,15,11,6, 0,0,0,0,0,0,0 };
    static readonly int[] FlipLift  = { 0,0,0,0,0,0,0, 6,12,13,17,17,16,15,15,15,16,16,16,17,17,14,11,6, 0,0,0,0,0 };
    // tricks + combo
    int combo, bonusTokens; float comboTimer;
    const float ComboTime = 4f;
    int Mult => 1 + combo;
    TMP_Text comboText;
    // rails, magnet, daily run
    Thing grindRail;
    float magnetTimer;
    Image magnetFx;
    bool daily;
    static string DailyKey => "or_daily_" + System.DateTime.Now.ToString("yyyyMMdd");
    public static int DailyBest => PlayerPrefs.GetInt(DailyKey, 0);
    static int DailySeed => int.Parse(System.DateTime.Now.ToString("yyyyMMdd"));
""")
rep("""    void StartLevel(int lv) { level = lv; BeginRun(); }
    void StartEndless() { level = 0; BeginRun(); }""",
"""    void StartLevel(int lv) { level = lv; daily = false; BeginRun(); }
    void StartEndless() { level = 0; daily = false; BeginRun(); }
    void StartDaily() { level = 0; daily = true; BeginRun(); }       // same layout for everyone today""")

# ---- BeginRun
rep("""        tokens = 0; tokensPlaced = 0; tokensPaid = 0; lettersMask = 0; boostTimer = 0f; invuln = 0f; landTimer = 0f;
        rng = new System.Random(System.Environment.TickCount);   // new layout every run (levels too)""",
"""        tokens = 0; tokensPlaced = 0; tokensPaid = 0; lettersMask = 0; boostTimer = 0f; invuln = 0f; landTimer = 0f;
        combo = 0; comboTimer = 0f; bonusTokens = 0; grindRail = null; magnetTimer = 0f; flipping = false; airT = 0f; airDur = 0f; fallT = 0f;
        rng = new System.Random(daily ? DailySeed : System.Environment.TickCount);   // new layout every run; Daily = today's layout""")
rep("""        skater = Img(world, S("skater_roll_0"), Vector2.zero, Vector2.zero, new Vector2(40f * PX, 40f * PX)); skater.raycastTarget = false;
        shieldFx = Img(world, S("fx_shield_0"), Vector2.zero, Vector2.zero, new Vector2(48f * PX, 48f * PX)); shieldFx.raycastTarget = false; shieldFx.gameObject.SetActive(false);
""","""        skater = Img(world, S("skater_roll_0"), Vector2.zero, Vector2.zero, new Vector2(40f * PX, 40f * PX)); skater.raycastTarget = false;
        // your own skater, outfit, hat, deck, wheels and trucks (falls back to the old sprites if anything is missing)
        pxRoll  = PixelSkaterAnims.Get(PlayerProfile.Skater, "roll", true);
        pxOllie = PixelSkaterAnims.Get(PlayerProfile.Skater, "Ollie", true);
        pxFlip  = PixelSkaterAnims.Get(PlayerProfile.Skater, "Kickflip", true);
        pxFall  = PixelSkaterAnims.Get(PlayerProfile.Skater, "fall back", true);
        if (pxFlip != null && pxFlip.Length < 24) pxFlip = null;
        if (pxFall != null && pxFall.Length == 0) pxFall = null;
        if (pxRoll == null || pxRoll.Length == 0 || pxOllie == null || pxOllie.Length < 25) { pxRoll = pxOllie = pxFlip = pxFall = null; }
        else skater.rectTransform.sizeDelta = new Vector2(40f * PX, 44f * PX);
        if (pxRoll != null) skater.sprite = pxRoll[0];
        shieldFx = Img(world, S("fx_shield_0"), Vector2.zero, Vector2.zero, new Vector2(48f * PX, 48f * PX)); shieldFx.raycastTarget = false; shieldFx.gameObject.SetActive(false);
        magnetFx = Img(world, S("pickup_magnet_0"), Vector2.zero, Vector2.zero, new Vector2(12f * PX, 12f * PX)); magnetFx.raycastTarget = false; magnetFx.gameObject.SetActive(false);
""")

# ---- BuildLevel: rails + magnet
rep("""        while (x < length - 160f)
        {
            string k = kinds[rng.Next(kinds.Count)];""",
"""        while (x < length - 160f)
        {
            // sometimes a rail instead of an obstacle: ollie onto it and grind the coin line
            if (lv >= 2 && x > 400f && x < length - 300f && rng.NextDouble() < 0.18)
            {
                AddRail(x);
                x += 96f + air * baseSpeed + 70f + (float)rng.NextDouble() * 80f;
                continue;
            }
            string k = kinds[rng.Next(kinds.Count)];""")
rep("""        if (lv >= 4 && obstacleXs.Count > 4) AddPickup(Kind.Wax""",
"""        if (lv >= 3 && obstacleXs.Count > 6) AddPickup(Kind.Magnet, obstacleXs[obstacleXs.Count / 4] + 60f, Ground - 20f);
        if (lv >= 4 && obstacleXs.Count > 4) AddPickup(Kind.Wax""")
rep("""    Thing AddPickup(Kind k, float x, float y)""",
"""    Thing AddRail(float x)
    {
        var th = AddObstacle("rail", x);
        th.kind = Kind.Rail;
        float top = th.top + 1f;
        for (float cx = x + 14f; cx < x + th.w - 14f; cx += 18f) AddPickup(Kind.Token, cx, top - 18f);
        return th;
    }

    Thing AddPickup(Kind k, float x, float y)""")
rep("""            case Kind.Speed:  th.anim = Frames("pickup_speed", 4); th.w = th.h = 16f; break;""",
"""            case Kind.Speed:  th.anim = Frames("pickup_speed", 4); th.w = th.h = 16f; break;
            case Kind.Magnet: th.anim = Frames("pickup_magnet", 4); th.w = th.h = 16f; break;""")

# ---- HUD
rep("""        tokenText.outlineWidth = 0.25f; tokenText.outlineColor = new Color32(26, 28, 46, 255);
""","""        tokenText.outlineWidth = 0.25f; tokenText.outlineColor = new Color32(26, 28, 46, 255);
        comboText = Label(hud, "", 40, Gold, TextAlignmentOptions.Center);
        Place(comboText.rectTransform, new Vector2(1f, 1f), new Vector2(-24f - SafeR - 260f, -24f - 84f - 56f), new Vector2(260f, 56f));
        comboText.outlineWidth = 0.25f; comboText.outlineColor = new Color32(26, 28, 46, 255);
""")
rep("""        distText = Label(hud, level == 0 ? "0 m" : "LEVEL " + level""",
    """        distText = Label(hud, level == 0 ? (daily ? "DAILY 0 m" : "0 m") : "LEVEL " + level""")
rep("TAP AGAIN IN THE AIR TO DOUBLE JUMP", "TAP AGAIN IN THE AIR TO KICKFLIP")

# ---- TryJump
rep("""        if (grounded) { vy = Jump; grounded = false; airJumps = 1; }
        else if (airJumps > 0) { vy = AirJump; airJumps--; }      // tap again in the air = double jump
        else return;
        SoundManager.Instance?.PlayTrickSound("Ollie");""",
"""        if (grounded)
        {
            if (grindRail != null) EndGrind(true);                 // ollie off the rail
            vy = Jump; grounded = false; airJumps = 1; flipping = false;
        }
        else if (airJumps > 0) { vy = AirJump; airJumps--; flipping = true; }   // tap again in the air = kickflip
        else return;
        airT = 0f; airDur = (vy + Mathf.Sqrt(vy * vy + 2f * Gravity * height)) / Gravity;
        SoundManager.Instance?.PlayTrickSound(flipping ? "Kickflip" : "Ollie");""")

# ---- crash frames
rep("""            skater.sprite = S(crashTimer < 0.25f && height <= 0f ? "skater_bail_0" : (height > 0f ? "skater_bail_0" : "skater_bail_1"));""",
"""            if (pxFall != null) { fallT += dt; skater.sprite = pxFall[Mathf.Min(pxFall.Length - 1, (int)(fallT * 20f))]; skaterLift = 0f; }
            else skater.sprite = S(crashTimer < 0.25f && height <= 0f ? "skater_bail_0" : (height > 0f ? "skater_bail_0" : "skater_bail_1"));""")
rep("""            MoveTo(skater, SkaterX, Ground - height + 1f);
            // board tumbles away""","""            PlaceSkater();
            // board tumbles away""")

# ---- Update physics / frames / combo / magnet
rep("""        // jump physics
        if (!grounded)
        {
            vy -= Gravity * dt;
            height += vy * dt;
            if (height <= 0f)
            {
                height = 0f; vy = 0f; grounded = true; landTimer = 0.12f;
                SoundManager.Instance?.PlayLandSound();
            }
        }
        landTimer = Mathf.Max(0f, landTimer - dt);

        // skater frame
        string f;
        if (!grounded) f = vy > 90f ? "skater_ollie_1" : (vy > -90f ? "skater_ollie_2" : "skater_ollie_2");
        else if (landTimer > 0f) f = "skater_ollie_3";
        else f = ((int)(Time.unscaledTime * 8f) % 2 == 0) ? "skater_roll_0" : "skater_roll_1";
        skater.sprite = S(f);
""","""        // grinding a rail: ride along the top, drop off the end
        if (grindRail != null)
        {
            height = Ground - (grindRail.top + 1f);
            if (SkaterWorldX + 12f > grindRail.x + grindRail.w - 2f) EndGrind(false);
        }
        // jump physics
        if (!grounded)
        {
            airT += dt;
            vy -= Gravity * dt;
            height += vy * dt;
            if (height <= 0f)
            {
                height = 0f; vy = 0f; grounded = true; landTimer = pxRoll != null ? LandTime : 0.12f;
                SoundManager.Instance?.PlayLandSound();
                if (flipping) { flipping = false; AddCombo("KICKFLIP"); }
            }
        }
        landTimer = Mathf.Max(0f, landTimer - dt);
        if (comboTimer > 0f) { comboTimer -= dt; if (comboTimer <= 0f) { combo = 0; UpdateComboHud(); } }

        SetSkaterFrame();

        // magnet pulls nearby coins in
        if (magnetTimer > 0f)
        {
            magnetTimer -= dt;
            float mx = SkaterWorldX + 20f, my = Ground - height - 18f;
            float k = Mathf.Min(1f, 9f * dt);
            foreach (var t in things)
            {
                if (t.done || (t.kind != Kind.Token && t.kind != Kind.Gold)) continue;
                float dx = t.x + t.w / 2f - mx;
                if (dx < -20f || dx > 110f) continue;
                t.x += (mx - t.w / 2f - t.x) * k;
                t.top += (my - t.h / 2f - t.top) * k;
            }
        }
""")
rep("""        if (level == 0 && distText != null) distText.text = Mathf.FloorToInt(dist / PX) + " m";""",
    """        if (level == 0 && distText != null) distText.text = (daily ? "DAILY " : "") + Mathf.FloorToInt(dist / PX) + " m";""")

# ---- endless spawner: rails, magnet, layout that doesn't depend on screen width (Daily is the same for everyone)
rep("""        while (nextSpawn < ahead)
        {
            int maxKind = Mathf.Min(kinds.Length, 2 + (int)(dist / 900f));""",
"""        while (nextSpawn < ahead)
        {
            float sp = Mathf.Min(190f, 84f + nextSpawn * 0.014f);       // speed when you get there
            if (nextSpawn > 600f && rng.NextDouble() < 0.14)
            {
                AddRail(nextSpawn);
                nextSpawn += 96f + air * sp + 70f + (float)rng.NextDouble() * 100f;
                continue;
            }
            int maxKind = Mathf.Min(kinds.Length, 2 + (int)(nextSpawn / 900f));""")
rep("""                if (next < 5 && !LetterOnTrack(next)) AddPickup(Kind.Letter, nextSpawn + 2f, Ground - 60f).letter = next;
            }
            nextSpawn += air * baseSpeed + 70f + (float)rng.NextDouble() * 140f;""",
"""                if (next < 5 && !LetterOnTrack(next)) AddPickup(Kind.Letter, nextSpawn + 2f, Ground - 60f).letter = next;
            }
            else if (r < 0.84) AddPickup(Kind.Magnet, nextSpawn + 70f, Ground - 20f);
            nextSpawn += air * sp + 70f + (float)rng.NextDouble() * 140f;""")

# ---- collide
rep("""            if (t.done) continue;
            if (t.kind == Kind.Obstacle)
            {""","""            if (t.done) continue;
            if (t.kind == Kind.Rail)
            {
                if (t == grindRail) continue;
                float rL = t.x + 2f, rR = t.x + t.w - 2f, rTop = t.top + 1f;
                if (bR > rL && bL < rR)
                {
                    // coming down onto the top = grind
                    if (!grounded && vy <= 0f && bBottom >= rTop - 1f && bBottom <= rTop + 8f && bL < rR - 12f) { StartGrind(t, rTop); continue; }
                    // running into the side = bail, like an obstacle
                    if (bBottom > rTop + 8f)
                    {
                        if (invuln > 0f) continue;
                        if (shield) { shield = false; invuln = 0.8f; t.done = true; SoundManager.Instance?.PlayPowerUp(); continue; }
                        Crash();
                        return;
                    }
                }
                continue;
            }
            if (t.kind == Kind.Obstacle)
            {""")
rep("""            else if (t.kind != Kind.Finish)
            {""","""            else if (t.kind != Kind.Finish && t.kind != Kind.Rail)
            {""")

# ---- collect
rep("""            case Kind.Token: tokens += 1; PayTokens(1); SoundManager.Instance?.PlayCardDraw(); break;
            case Kind.Gold:  tokens += 5; PayTokens(5); SoundManager.Instance?.PlayAchievement(); break;""",
"""            case Kind.Token: tokens += 1; Coins(1); SoundManager.Instance?.PlayCardDraw(); break;
            case Kind.Gold:  tokens += 5; Coins(5); SoundManager.Instance?.PlayAchievement(); break;
            case Kind.Magnet: magnetTimer = 6f; SoundManager.Instance?.PlayPowerUp(); TrickPop("MAGNET!"); break;""")
rep("""        if (tokenText != null) tokenText.text = tokens.ToString();
    }
""","""        if (tokenText != null) tokenText.text = (tokens + bonusTokens).ToString();
    }

    // coins times the combo multiplier (the extra is the combo bonus)
    void Coins(int n)
    {
        int extra = n * (Mult - 1);
        bonusTokens += extra;
        PayTokens(n + extra);
    }

    // ── tricks, combo, rails ────────────────────────────────────
    void AddCombo(string trick)
    {
        combo = Mathf.Min(combo + 1, 3);          // x2, x3, x4
        comboTimer = ComboTime;
        SoundManager.Instance?.PlayTrickLand();
        TrickPop(trick + "  x" + Mult);
        UpdateComboHud();
    }

    void UpdateComboHud()
    {
        if (comboText != null) comboText.text = combo > 0 ? "COMBO x" + Mult : "";
    }

    void TrickPop(string msg)
    {
        if (hud == null) return;
        var t = Label(hud, msg, 44, Gold, TextAlignmentOptions.Center);
        t.outlineWidth = 0.25f; t.outlineColor = new Color32(26, 28, 46, 255);
        t.raycastTarget = false;
        Place(t.rectTransform, Vector2.zero, new Vector2(SkaterX * PX - 220f, (WorldH - Ground + 50f) * PX), new Vector2(600f, 64f));
        StartCoroutine(FloatUp(t));
    }

    IEnumerator FloatUp(TMP_Text t)
    {
        float a = 0f;
        Vector2 p0 = t.rectTransform.anchoredPosition;
        while (t != null && a < 0.9f)
        {
            a += Time.unscaledDeltaTime;
            t.rectTransform.anchoredPosition = p0 + new Vector2(0f, a * 120f);
            t.alpha = 1f - Mathf.Max(0f, a - 0.5f) / 0.4f;
            yield return null;
        }
        if (t != null) Destroy(t.gameObject);
    }

    void StartGrind(Thing t, float rTop)
    {
        grindRail = t; grounded = true; vy = 0f; height = Ground - rTop; airJumps = 0;
        if (flipping) { flipping = false; AddCombo("KICKFLIP"); }
        SoundManager.Instance?.PlayLandSound();
    }

    void EndGrind(bool jumped)
    {
        grindRail = null;
        AddCombo("50-50 GRIND");
        if (jumped) return;
        grounded = false; vy = 0f; flipping = false; airJumps = 1;
        float fall = Mathf.Sqrt(2f * Mathf.Max(0f, height) / Gravity);
        airDur = fall / 0.4f; airT = airDur * 0.6f;      // falling half of the ollie frames
    }

    // ── your skater's frame ─────────────────────────────────────
    void SetSkaterFrame()
    {
        skaterLift = 0f;
        if (pxRoll == null)
        {
            string f;
            if (!grounded) f = vy > 90f ? "skater_ollie_1" : "skater_ollie_2";
            else if (landTimer > 0f) f = "skater_ollie_3";
            else f = ((int)(Time.unscaledTime * 8f) % 2 == 0) ? "skater_roll_0" : "skater_roll_1";
            skater.sprite = S(f);
            return;
        }
        int i;
        if (grindRail != null) { skater.sprite = pxRoll[0]; return; }
        if (!grounded)
        {
            float ph = airDur > 0f ? Mathf.Clamp01(airT / airDur) : 1f;
            if (flipping && pxFlip != null)
            {
                i = Mathf.Min(Mathf.Clamp(7 + (int)(ph * 17f), 7, 23), pxFlip.Length - 1);
                skater.sprite = pxFlip[i]; skaterLift = i < FlipLift.Length ? FlipLift[i] : 0;
            }
            else
            {
                i = Mathf.Min(Mathf.Clamp(9 + (int)(ph * 9f), 9, 17), pxOllie.Length - 1);
                skater.sprite = pxOllie[i]; skaterLift = i < OllieLift.Length ? OllieLift[i] : 0;
            }
            return;
        }
        if (landTimer > 0f)
        {
            i = Mathf.Min(18 + (int)((1f - landTimer / LandTime) * 7f), pxOllie.Length - 1);
            skater.sprite = pxOllie[i];
            return;
        }
        skater.sprite = pxRoll[(int)(Time.unscaledTime * 12f) % pxRoll.Length];
    }

    // wheels sit on the ground/rail at the current height
    void PlaceSkater()
    {
        if (pxRoll == null) { MoveTo(skater, SkaterX, Ground - height + 1f); return; }
        MoveTo(skater, SkaterX, Ground - height + (3f + skaterLift) / 2f);
    }
""")

# ---- crash
rep("""        crashed = true; crashTimer = 0f;""","""        crashed = true; crashTimer = 0f; fallT = 0f; grindRail = null; flipping = false;
        combo = 0; comboTimer = 0f; UpdateComboHud();""")
rep("""        shieldFx.gameObject.SetActive(false);
        speedFx.gameObject.SetActive(false);
    }""","""        shieldFx.gameObject.SetActive(false);
        speedFx.gameObject.SetActive(false);
        if (pxFall != null) boardLoose.gameObject.SetActive(false);   // your board stays in the fall animation
    }""")

# ---- position
rep("""        if (!crashed) MoveTo(skater, SkaterX, Ground - height + 1f);""","""        if (!crashed) PlaceSkater();
        if (magnetFx != null)
        {
            bool m = magnetTimer > 0f && !crashed && (magnetTimer > 1.5f || (int)(Time.unscaledTime * 8f) % 2 == 0);
            magnetFx.gameObject.SetActive(m);
            if (m) { MoveTo(magnetFx, SkaterX + 14f, Ground - height - 36f); magnetFx.sprite = S("pickup_magnet_" + ((int)(Time.unscaledTime * 8f) % 4)); }
        }""")

# ---- results
rep("""            string rows = "Tokens  " + tokens + " / " + tokensPlaced + "      Letters  " + LetterCount() + " / 5";""",
    """            string rows = "Tokens  " + tokens + " / " + tokensPlaced + (bonusTokens > 0 ? " +" + bonusTokens + " combo" : "") + "    Letters  " + LetterCount() + " / 5";""")
rep("""            bool best = meters > BestMeters;
            if (best) { PlayerPrefs.SetInt("or_best", meters); PlayerPrefs.Save(); }""",
"""            bool best = meters > BestMeters;
            if (best) { PlayerPrefs.SetInt("or_best", meters); PlayerPrefs.Save(); }
            bool dayBest = daily && meters > DailyBest;
            if (dayBest) { PlayerPrefs.SetInt(DailyKey, meters); PlayerPrefs.Save(); }""")
rep("""            if (best) Img(inner, S("stamp_newbest"), new Vector2(0.5f, 0.5f), new Vector2(-59f * 3f, y - 17f * 6f), new Vector2(59f * 6f, 17f * 6f));
            else { var bt = Label(inner, "BEST " + BestMeters + " m", 44""",
"""            if (daily ? dayBest : best) Img(inner, S("stamp_newbest"), new Vector2(0.5f, 0.5f), new Vector2(-59f * 3f, y - 17f * 6f), new Vector2(59f * 6f, 17f * 6f));
            else { var bt = Label(inner, (daily ? "TODAY'S BEST " + DailyBest : "BEST " + BestMeters) + " m", 44""")
rep("""            summary = "Tokens picked up  " + tokens;""",
    """            summary = (daily ? "Daily Run   " : "") + "Tokens picked up  " + tokens + (bonusTokens > 0 ? "  +" + bonusTokens + " combo" : "");""")
rep("""if (level == 0) StartEndless(); else StartLevel(level); });""",
    """if (level == 0) { if (daily) StartDaily(); else StartEndless(); } else StartLevel(level); });""")

# ---- map: DAILY button top right
rep("""        var back = CornerButton(mapScreen, "btn_back", new Vector2(0f, 1f), new Vector2(24f + SafeL, -24f), 5f);""",
"""        // DAILY RUN (top right): one Endless layout for everyone today, with its own best
        if (endless)
        {
            var db = CornerButton(mapScreen, "btn_daily", new Vector2(1f, 1f), new Vector2(-24f - SafeR, -24f), 6f);
            db.onClick.AddListener(() => { Click(); StartDaily(); });
            int today = DailyBest;
            var dl = Label(mapScreen, today > 0 ? "TODAY " + today + " m" : "DAILY RUN", 30, Gold, TextAlignmentOptions.Center);
            Place(dl.rectTransform, new Vector2(1f, 1f), new Vector2(-24f - SafeR - 43f * 6f, -24f - 22f * 6f - 48f), new Vector2(43f * 6f, 44f));
            dl.outlineWidth = 0.25f; dl.outlineColor = new Color32(26, 28, 46, 255);
        }
        var back = CornerButton(mapScreen, "btn_back", new Vector2(0f, 1f), new Vector2(24f + SafeL, -24f), 5f);""")

open(p,'w',encoding='utf-8').write(s)
def bal(t):
    import re
    t=re.sub(r'"(\\.|[^"\\])*"','""',t); t=re.sub(r'//[^\n]*','',t)
    return t.count('{')-t.count('}'), t.count('(')-t.count(')')
print("balance",bal(s))
