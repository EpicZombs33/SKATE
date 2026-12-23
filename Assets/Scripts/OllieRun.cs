using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// OLLIE RUN — tap-to-ollie mini-game, opened from the OLLIE RUN button on the main menu.
/// Everything is built in code on its own overlay canvas; art is in Resources/OllieRun.
///
/// The game world is 135 "art pixels" tall (like the tables); the canvas scales by height so
/// 1 art pixel = 8 canvas units on every phone. Wider phones simply see more of the street.
///
/// Levels 1-5 (city): reach the FINISH. Stars: 1 = finish, 2 = 70%+ of the tokens, 3 = all
/// five S-K-A-T-E letters. Each new star pays 10 tokens + 15 XP once.
/// Endless: unlocks after Level 5; speeds up; best distance is saved.
/// Token pickups pay real tokens, up to 50 a day across all runs.
/// </summary>
public class OllieRun : MonoBehaviour
{
    const string MenuScene = "MainMenu";
    const float PX = 8f;                 // canvas units per art pixel
    const float WorldH = 135f;
    const float Ground = 104f;           // y (from the top) of the sidewalk surface
    const float SkaterX = 46f;           // skater's screen x (art px)
    const float Jump = 265f, Gravity = 800f;        // same height as before, quicker up and down
    const float AirJump = 185f;                     // the double jump (a smaller hop, stays on screen)
    float boardFloorY, boardSpin;
    int airJumps;
    public const int Levels = 20;
    const int EndlessAfter = 5;            // Endless unlocks after the last CITY level (kept at 5 so nobody loses it)
    const int DailyCap = 50, StarTokens = 10, StarXp = 15;

    static readonly string[] Zone = { "city", "city", "city", "city", "city", "beach", "beach", "beach", "beach", "beach",
                                       "snow", "snow", "snow", "snow", "snow", "desert", "desert", "desert", "desert", "desert" };
    static readonly Vector2[] Nodes =
    {
        new Vector2(17,118), new Vector2(43,98), new Vector2(17,78), new Vector2(43,58), new Vector2(20,36),
        new Vector2(80,36), new Vector2(103,58), new Vector2(77,78), new Vector2(103,98), new Vector2(77,118),
        new Vector2(137,118), new Vector2(163,98), new Vector2(137,78), new Vector2(163,58), new Vector2(140,36),
        new Vector2(200,36), new Vector2(223,58), new Vector2(197,78), new Vector2(223,98), new Vector2(197,118),
    };

    // ── boot: one per main menu ─────────────────────────────────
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
        if (FindAnyObjectByType<OllieRun>() != null) return;
        new GameObject("OllieRun").AddComponent<OllieRun>();
    }

    // ── saved progress ──────────────────────────────────────────
    public static int Stars(int level) => PlayerPrefs.GetInt("or_stars_" + level, 0);
    public static bool Cleared(int level) => Stars(level) > 0;
    // Testing in the Unity editor: every level + Endless open. Never true in a real build.
    static bool DevUnlockAll => Application.isEditor;
    public static bool Unlocked(int level) => DevUnlockAll || level == 1 || Cleared(level - 1);
    public static bool EndlessUnlocked => DevUnlockAll || Cleared(EndlessAfter);
    public static int BestMeters => PlayerPrefs.GetInt("or_best", 0);
    static string TodayKey => "or_tok_" + System.DateTime.Now.ToString("yyyyMMdd");
    static int TokensToday => PlayerPrefs.GetInt(TodayKey, 0);

    // ── art ─────────────────────────────────────────────────────
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    static Sprite S(string name)
    {
        if (sprites.TryGetValue(name, out Sprite s)) return s;
        Texture2D t = Resources.Load<Texture2D>("OllieRun/" + name);
        if (t != null)
        {
            t.filterMode = FilterMode.Point;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0f, 0f), 100f, 0, SpriteMeshType.FullRect);
        }
        sprites[name] = s;
        return s;
    }
    static Texture2D T(string name)
    {
        Texture2D t = Resources.Load<Texture2D>("OllieRun/" + name);
        if (t != null) { t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Repeat; }
        return t;
    }
    static Sprite[] Frames(string baseName, int n)
    {
        var a = new Sprite[n];
        for (int i = 0; i < n; i++) a[i] = S(baseName + "_" + i);
        return a;
    }

    static readonly Color Slate = new Color(0.15f, 0.16f, 0.22f);
    static readonly Color Gold  = new Color(1f, 0.80f, 0.20f);
    static readonly Color Dim   = new Color(1f, 1f, 1f, 0.3f);

    // ── UI ──────────────────────────────────────────────────────
    TMP_FontAsset font;
    RectTransform menuBtn, profileBtn;
    Canvas canvas;
    RectTransform root, mapScreen, runScreen, world, hud, results;

    void Start()
    {
        var play = GameObject.Find("PlayButton");
        if (play != null)
        {
            var label = play.GetComponentInChildren<TMP_Text>(true);
            if (label != null) font = label.font;
        }
        BuildCanvas();
        StartCoroutine(BuildMenuButtonLater());
    }

    // the Profile button is built in ProfileUI.Start: build the moment it exists (usually right away),
    // instead of always waiting 2 frames, so OLLIE RUN shows up together with it
    IEnumerator BuildMenuButtonLater()
    {
        for (int i = 0; i < 30 && GameObject.Find("ProfileButton") == null; i++) yield return null;
        var pb = GameObject.Find("ProfileButton");
        RectTransform parent;
        if (pb != null) { profileBtn = (RectTransform)pb.transform; parent = (RectTransform)profileBtn.parent; }
        else
        {
            var play = GameObject.Find("PlayButton");
            if (play == null) yield break;
            parent = (RectTransform)play.GetComponentInParent<Canvas>().rootCanvas.transform;
        }
        menuBtn = Panel(parent, "OllieRunButton", Gold, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(196f, 64f));
        var mInner = Panel(menuBtn, "Inner", Slate, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(mInner, 4f, 4f, 4f, 4f);
        mInner.GetComponent<Image>().raycastTarget = false;
        // same layout as the HOLIDAY EVENT banner: icon pinned to the middle-left, text filling the rest
        var icon = Img(mInner, S("skater_ollie_2"), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
        icon.preserveAspect = true; icon.raycastTarget = false;
        var irt = icon.rectTransform;
        irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f); irt.pivot = new Vector2(0f, 0.5f);
        irt.anchoredPosition = new Vector2(6f, 0f);
        var t = Label(mInner, "OLLIE RUN", 26, Gold, TextAlignmentOptions.MidlineLeft);
        var trt = t.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.pivot = new Vector2(0.5f, 0.5f);
        trt.offsetMin = new Vector2(58f, 0f); trt.offsetMax = new Vector2(-4f, 0f);
        t.enableAutoSizing = true; t.fontSizeMin = 18f; t.fontSizeMax = 26f;
        menuBtn.gameObject.AddComponent<Button>().onClick.AddListener(() => { Click(); OpenMap(); });
        if (profileBtn == null) menuBtn.anchoredPosition = new Vector2(32f, -120f);
        else LateUpdate();                                   // in place on its very first frame
    }

    void LateUpdate()
    {
        if (menuBtn != null && profileBtn != null)
            menuBtn.anchoredPosition = profileBtn.anchoredPosition + new Vector2(0f, -(profileBtn.rect.height + 12f));
    }

    void BuildCanvas()
    {
        var go = new GameObject("OllieRunCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;
        var cs = go.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 1f;                                   // height always = 1080 = 135 art px
        root = (RectTransform)go.transform;
        go.SetActive(false);
    }

    float CanvasW => root.rect.width > 0 ? root.rect.width : 1920f;
    float VisibleW => CanvasW / PX;
    float SafeL => Screen.width > 0 ? Screen.safeArea.xMin / Screen.width * CanvasW : 0f;
    float SafeR => Screen.width > 0 ? (Screen.width - Screen.safeArea.xMax) / Screen.width * CanvasW : 0f;

    // ═════════════════ LEVEL MAP ═════════════════
    void OpenMap()
    {
        StopRun();
        canvas.gameObject.SetActive(true);
        if (mapScreen != null) Destroy(mapScreen.gameObject);
        if (results != null) Destroy(results.gameObject);
        mapScreen = Panel(root, "Map", new Color(0.07f, 0.07f, 0.10f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(mapScreen);

        // the map art, full height, centered
        var map = Img(mapScreen, S("lvl_map"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f * PX, WorldH * PX));
        map.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        RectTransform mrt = map.rectTransform;
        // more city on the left, more desert on the right, so wide phones don't get black bars
        Img(mrt, S("lvl_map_left"), Vector2.zero, new Vector2(-60f * PX, 0f), new Vector2(60f * PX, WorldH * PX)).raycastTarget = false;
        Img(mrt, S("lvl_map_right"), new Vector2(1f, 0f), Vector2.zero, new Vector2(60f * PX, WorldH * PX)).raycastTarget = false;

        for (int i = 0; i < Nodes.Length; i++)
        {
            int level = i + 1;
            bool real = level <= Levels;
            bool open = real && Unlocked(level);
            Vector2 n = Nodes[i];
            Vector2 pos = new Vector2((n.x - 8f) * PX, (WorldH - n.y - 8f) * PX);
            var tile = Img(mrt, S(open ? "lvl_tile_" + (i < 5 ? "city" : i < 10 ? "beach" : i < 15 ? "snow" : "desert") : "lvl_tile_locked"),
                           new Vector2(0f, 0f), pos, new Vector2(16f * PX, 16f * PX));
            if (open)
            {
                var num = Label(tile.rectTransform, level.ToString(), 56, Color.white, TextAlignmentOptions.Center);
                Stretch(num.rectTransform, 0f, 16f, 0f, 0f);
                num.outlineWidth = 0.25f; num.outlineColor = new Color32(26, 28, 46, 255);
                int st = Stars(level);
                for (int k = 0; k < 3; k++)
                    Img(mrt, S(k < st ? "star_small_full" : "star_small_empty"), Vector2.zero,
                        new Vector2((n.x - 13.5f + k * 9f) * PX, (WorldH - n.y - 17f) * PX), new Vector2(9f * PX, 9f * PX));
                int lv = level;
                tile.gameObject.AddComponent<Button>().onClick.AddListener(() => { Click(); StartLevel(lv); });
                if (!Cleared(level))
                {
                    var ring = Img(mrt, S("lvl_select_ring_0"), Vector2.zero, pos - new Vector2(3f * PX, 3f * PX), new Vector2(22f * PX, 22f * PX));
                    ring.raycastTarget = false;
                    StartCoroutine(Pulse(ring));
                }
            }
            else
            {
                string msg = real ? "Finish Level " + (level - 1) + " first" : "New places coming soon!";
                tile.gameObject.AddComponent<Button>().onClick.AddListener(() => { Click(); Toast(msg); });
            }
        }

        // ENDLESS (bottom right) and BACK (top left)
        bool endless = EndlessUnlocked;
        var eb = Img(mapScreen, S(endless ? "btn_endless" : "btn_endless_locked"), new Vector2(1f, 0f), new Vector2(-24f - SafeR - 67f * 6f, 24f), new Vector2(67f * 6f, 22f * 6f));
        eb.gameObject.AddComponent<Button>().onClick.AddListener(() =>
        {
            Click();
            if (EndlessUnlocked) StartEndless(); else Toast("Finish Level " + EndlessAfter + " to unlock Endless");
        });
        // RANKS (Google Play Games leaderboard) sits on top of ENDLESS once Endless is open
        float bestY = 24f + 22f * 6f + 4f;
        if (endless)
        {
            var rk = CornerButton(mapScreen, "btn_ranks", new Vector2(1f, 0f), new Vector2(-24f - SafeR, 24f + 22f * 6f + 12f), 6f);
            rk.onClick.AddListener(() => { Click(); OpenRanks(); });
            bestY = 24f + 22f * 6f + 12f + 22f * 6f + 4f;
        }
        if (BestMeters > 0)
            Tag(mapScreen, "BEST " + BestMeters + " m", new Vector2(1f, 0f), new Vector2(-24f - SafeR, bestY), new Vector2(43f * 6f, 46f));
        // DAILY RUN (top right): one Endless layout for everyone today, with its own best
        if (endless)
        {
            var db = CornerButton(mapScreen, "btn_daily", new Vector2(1f, 1f), new Vector2(-24f - SafeR, -24f), 5f);   // same size as BACK
            db.onClick.AddListener(() => { Click(); StartDaily(); });
            int today = DailyBest;
            Tag(mapScreen, today > 0 ? "TODAY " + today + " m" : "DAILY RUN", new Vector2(1f, 1f), new Vector2(-24f - SafeR, -24f - 22f * 5f - 8f), new Vector2(260f, 46f));
        }
        var back = CornerButton(mapScreen, "btn_back", new Vector2(0f, 1f), new Vector2(24f + SafeL, -24f), 5f);
        back.onClick.AddListener(() => { Click(); CloseAll(); });
    }

    // small readable label on a dark strip; corner = the anchored corner (right/left, top/bottom)
    void Tag(RectTransform parent, string msg, Vector2 anchor, Vector2 corner, Vector2 size)
    {
        var strip = Panel(parent, "Tag", new Color(0.09f, 0.10f, 0.14f, 0.85f), anchor, anchor, anchor, corner, size);
        strip.GetComponent<Image>().raycastTarget = false;
        var t = Label(strip, msg, 30, Gold, TextAlignmentOptions.Center);
        Stretch(t.rectTransform);
        t.raycastTarget = false;
    }

    IEnumerator Pulse(Image ring)
    {
        Sprite a = S("lvl_select_ring_0"), b = S("lvl_select_ring_1");
        while (ring != null) { ring.sprite = ring.sprite == a ? b : a; yield return new WaitForSecondsRealtime(0.35f); }
    }

    void CloseAll()
    {
        StopRun();
        if (mapScreen != null) Destroy(mapScreen.gameObject);
        if (results != null) Destroy(results.gameObject);
        canvas.gameObject.SetActive(false);
    }

    // ═════════════════ RUN ═════════════════
    enum Kind { Obstacle, Token, Gold, Letter, Wax, Speed, Finish, Rail, Magnet }
    class Thing
    {
        public Kind kind; public string art; public float x, top, w, h; public int letter = -1;
        public Image img; public bool done; public Sprite[] anim;
        public float hitL = 3f, hitR = 3f, hitT = 4f;   // how far the hitbox sits inside the picture (art px)
    }
    // tall people are drawn in the middle of a wide picture: tighter hitboxes so empty air doesn't count
    static readonly Dictionary<string, Vector3> HitInset = new Dictionary<string, Vector3>
    {
        { "granny", new Vector3(8f, 7f, 6f) },     // left, right, top
        { "police", new Vector3(9f, 8f, 6f) },
    };

    readonly List<Thing> things = new List<Thing>();
    int level;                  // 0 = endless
    float dist, speed, baseSpeed, height, vy, finishX, landTimer, crashTimer, boostTimer, invuln;
    bool running, crashed, grounded = true, shield, finished;
    int tokens, tokensPlaced, tokensPaid, lettersMask;
    float nextSpawn;            // endless: x of the next chunk
    System.Random rng;
    Image skater, shieldFx, speedFx, boardLoose;
    RawImage sky, mid, street;
    TMP_Text tokenText, distText;
    Image[] letterIcons = new Image[5];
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
    float prevBottom = Ground;               // board bottom last frame (so a fast drop can't skip past a rail top)
    float magnetTimer;
    Image magnetFx;
    bool daily;
    static string DailyKey => "or_daily_" + System.DateTime.Now.ToString("yyyyMMdd");
    public static int DailyBest => PlayerPrefs.GetInt(DailyKey, 0);
    static int DailySeed => int.Parse(System.DateTime.Now.ToString("yyyyMMdd"));
    static readonly string Word = "SKATE";

    void StartLevel(int lv) { level = lv; daily = false; BeginRun(); }
    // Endless / Daily world: Daily rotates by date (same world for everyone today), Endless picks one each run
    static readonly string[] Worlds = { "city", "beach", "desert", "snow" };
    string endlessZone = "city";
    void StartEndless() { level = 0; daily = false; endlessZone = Worlds[UnityEngine.Random.Range(0, Worlds.Length)]; BeginRun(); }
    void StartDaily() { level = 0; daily = true; endlessZone = Worlds[DailySeed % Worlds.Length]; BeginRun(); }       // same layout for everyone today

    void BeginRun()
    {
        StopRun();
        if (mapScreen != null) Destroy(mapScreen.gameObject);
        if (results != null) Destroy(results.gameObject);
        canvas.gameObject.SetActive(true);

        runScreen = Panel(root, "Run", Color.black, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(runScreen);
        string z = level == 0 ? endlessZone : Zone[level - 1];
        sky = Raw(runScreen, T("bg_sky_" + z)); mid = Raw(runScreen, T("bg_mid_" + z)); street = Raw(runScreen, T("bg_street_" + z));
        world = Panel(runScreen, "World", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(world);
        world.GetComponent<Image>().raycastTarget = false;

        things.Clear();
        dist = 0f; height = 0f; vy = 0f; grounded = true; crashed = false; finished = false; shield = false;
        tokens = 0; tokensPlaced = 0; tokensPaid = 0; lettersMask = 0; boostTimer = 0f; invuln = 0f; landTimer = 0f;
        combo = 0; comboTimer = 0f; bonusTokens = 0; grindRail = null; prevBottom = Ground; magnetTimer = 0f; flipping = false; airT = 0f; airDur = 0f; fallT = 0f;
        rng = new System.Random(daily ? DailySeed : System.Environment.TickCount);   // new layout every run; Daily = today's layout
        baseSpeed = level == 0 ? 84f : 72f + Mathf.Min(level, 10) * 6f + Mathf.Max(0, level - 10) * 3f;   // slower climb after the beach
        speed = baseSpeed;

        if (level > 0) BuildLevel(level);
        else { nextSpawn = 220f; finishX = float.MaxValue; }

        // skater + effects
        speedFx = Img(world, S("fx_speed_0"), Vector2.zero, Vector2.zero, new Vector2(40f * PX, 40f * PX)); speedFx.raycastTarget = false; speedFx.gameObject.SetActive(false);
        boardLoose = Img(world, S("board_loose"), Vector2.zero, Vector2.zero, new Vector2(32f * PX, 12f * PX)); boardLoose.gameObject.SetActive(false);
        skater = Img(world, S("skater_roll_0"), Vector2.zero, Vector2.zero, new Vector2(40f * PX, 40f * PX)); skater.raycastTarget = false;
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

        BuildHud();

        // tap anywhere to ollie
        var tap = Panel(runScreen, "Tap", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(tap);
        tap.gameObject.AddComponent<TapArea>().onDown = TryJump;
        hud.SetAsLastSibling();

        running = true;
        if (savedFps == int.MinValue) savedFps = Application.targetFrameRate;
        Application.targetFrameRate = 60;                 // phones default to 30 fps, which looks choppy here
        PositionAll();
    }

    int savedFps = int.MinValue;

    void BuildLevel(int lv)
    {
        float length = 1500f + Mathf.Min(lv, 5) * 400f + Mathf.Max(0, lv - 5) * 150f;   // city 1900..3500, beach 3650..4250 art px
        finishX = length;
        List<string> kinds;
        if (Zone[lv - 1] == "snow")
        {
            kinds = new List<string> { "snowman" };                 // 11: snowmen
            if (lv >= 12) kinds.Add("sled");
            if (lv >= 13) kinds.Add("ice");
            if (lv >= 14) kinds.Add("cone");
            if (lv >= 15) kinds.Add("trash");
        }
        else if (Zone[lv - 1] == "desert")
        {
            kinds = new List<string> { "cactus" };                  // 16: cacti
            if (lv >= 17) kinds.Add("tumbleweed");
            if (lv >= 18) kinds.Add("rock");
            if (lv >= 19) kinds.Add("gravel");
            if (lv >= 20) { kinds.Add("cart"); kinds.Add("cone"); }
        }
        else if (Zone[lv - 1] == "beach")
        {
            kinds = new List<string> { "sandcastle" };              // 6: sandcastles
            if (lv >= 7) kinds.Add("cooler");
            if (lv >= 8) kinds.Add("crab");
            if (lv >= 9) kinds.Add("trash");
            if (lv >= 10) kinds.Add("cone");
        }
        else
        {
            kinds = new List<string> { "cone" };
            if (lv >= 2) kinds.Add("gravel");
            if (lv >= 3) kinds.Add("cart");
            if (lv >= 4) kinds.Add("trash");
            if (lv >= 5) { kinds.Add("granny"); kinds.Add("police"); }
        }

        float air = 2f * Jump / Gravity;                 // time in the air
        float x = 260f;
        var obstacleXs = new List<float>();
        while (x < length - 160f)
        {
            // sometimes a rail instead of an obstacle: ollie onto it and grind the coin line
            if (lv >= 2 && x > 400f && x < length - 300f && rng.NextDouble() < 0.18)
            {
                AddRail(x);
                x += 96f + air * baseSpeed + 70f + (float)rng.NextDouble() * 80f;
                continue;
            }
            string k = kinds[rng.Next(kinds.Count)];
            AddObstacle(k, x);
            obstacleXs.Add(x);
            float gap = air * baseSpeed + 70f + (float)rng.NextDouble() * 120f;
            // a row of 2-4 ground tokens somewhere in the gap (random each run)
            if (rng.NextDouble() < 0.55)
            {
                int n = 2 + rng.Next(3);
                float start = x + 40f + (float)rng.NextDouble() * Mathf.Max(0f, gap - 70f - n * 18f);
                for (int t = 0; t < n; t++) AddPickup(Kind.Token, start + t * 18f, Ground - 16f);
            }
            x += gap;
        }
        // tokens arcing over random obstacles (you have to ollie to get them)
        var used = new HashSet<int>();
        for (int i = 0; i < obstacleXs.Count; i++)
        {
            if (rng.NextDouble() > 0.45) continue;
            used.Add(i);
            for (int t = -1; t <= 1; t++)
                AddPickup(Kind.Token, obstacleXs[i] + 6f + t * 16f, Ground - 44f - (t == 0 ? 6f : 0f));
        }
        // S-K-A-T-E over five different obstacles, still in order, at random heights
        var pool = new List<int>();
        for (int i = 0; i < obstacleXs.Count; i++) if (!used.Contains(i)) pool.Add(i);
        if (pool.Count < 5) { pool.Clear(); for (int i = 0; i < obstacleXs.Count; i++) pool.Add(i); }
        var picks = new List<int>();
        while (picks.Count < 5 && pool.Count > 0) { int k = rng.Next(pool.Count); picks.Add(pool[k]); pool.RemoveAt(k); }
        picks.Sort();
        for (int l = 0; l < picks.Count; l++)
        {
            float h = 50f + (float)rng.NextDouble() * 16f;   // 50-66 up: a big ollie or a double jump
            var th = AddPickup(Kind.Letter, obstacleXs[picks[l]] + 2f + (float)rng.NextDouble() * 6f - 3f, Ground - h);
            th.letter = l;
        }
        if (lv >= 3 && obstacleXs.Count > 6) AddPickup(Kind.Magnet, obstacleXs[obstacleXs.Count / 4] + 60f, Ground - 20f);
        if (lv >= 4 && obstacleXs.Count > 4) AddPickup(Kind.Wax, obstacleXs[obstacleXs.Count / 2] - 60f, Ground - 20f);
        // finish line
        things.Add(new Thing { kind = Kind.Finish, art = "finish_banner", x = length, top = Ground - 58f, w = 64f, h = 60f });
        things.Add(new Thing { kind = Kind.Finish, art = "finish_ground", x = length + 28f, top = Ground, w = 8f, h = 12f, done = true });
    }

    Thing AddObstacle(string k, float x)
    {
        Sprite s = S("obstacle_" + k);
        float w = s != null ? s.rect.width : 16f, h = s != null ? s.rect.height : 16f;
        var th = new Thing { kind = Kind.Obstacle, art = "obstacle_" + k, x = x, top = Ground - h + 1f, w = w, h = h };
        if (HitInset.TryGetValue(k, out Vector3 hi)) { th.hitL = hi.x; th.hitR = hi.y; th.hitT = hi.z; }
        things.Add(th);
        return th;
    }

    Thing AddRail(float x)
    {
        var th = AddObstacle("rail", x);
        th.kind = Kind.Rail;
        float top = th.top + 1f;
        for (float cx = x + 14f; cx < x + th.w - 14f; cx += 18f) AddPickup(Kind.Token, cx, top - 18f);
        return th;
    }

    Thing AddPickup(Kind k, float x, float y)
    {
        var th = new Thing { kind = k, x = x, top = y };
        switch (k)
        {
            case Kind.Token:  th.anim = Frames("pickup_token", 6); th.w = th.h = 14f; tokensPlaced++; break;
            case Kind.Gold:   th.anim = Frames("pickup_gold", 6); th.w = th.h = 20f; break;
            case Kind.Wax:    th.anim = Frames("pickup_wax", 4); th.w = 18f; th.h = 16f; break;
            case Kind.Speed:  th.anim = Frames("pickup_speed", 4); th.w = th.h = 16f; break;
            case Kind.Magnet: th.anim = Frames("pickup_magnet", 4); th.w = th.h = 16f; break;
            case Kind.Letter: th.w = th.h = 16f; break;
        }
        things.Add(th);
        return th;
    }

    void BuildHud()
    {
        hud = Panel(runScreen, "Hud", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(hud);
        hud.GetComponent<Image>().raycastTarget = false;
        var quit = CornerButton(hud, "btn_x", new Vector2(0f, 1f), new Vector2(24f + SafeL, -24f), 6f);
        quit.onClick.AddListener(() => { Click(); OpenMap(); });

        var tok = Img(hud, S("pickup_token_0"), new Vector2(1f, 1f), new Vector2(-24f - SafeR - 260f, -24f - 84f), new Vector2(84f, 84f));
        tok.raycastTarget = false;
        tokenText = Label(hud, "0", 56, Gold, TextAlignmentOptions.MidlineLeft);
        Place(tokenText.rectTransform, new Vector2(1f, 1f), new Vector2(-24f - SafeR - 170f, -24f - 84f), new Vector2(170f, 84f));
        tokenText.outlineWidth = 0.25f; tokenText.outlineColor = new Color32(26, 28, 46, 255);
        comboText = Label(hud, "", 40, Gold, TextAlignmentOptions.Center);
        Place(comboText.rectTransform, new Vector2(1f, 1f), new Vector2(-24f - SafeR - 260f, -24f - 84f - 56f), new Vector2(260f, 56f));
        comboText.outlineWidth = 0.25f; comboText.outlineColor = new Color32(26, 28, 46, 255);

        distText = Label(hud, level == 0 ? (daily ? "DAILY 0 m" : "0 m") : "LEVEL " + level, 52, Color.white, TextAlignmentOptions.Center);
        Place(distText.rectTransform, new Vector2(0.5f, 1f), new Vector2(-300f, -24f - 70f), new Vector2(600f, 70f));
        distText.outlineWidth = 0.25f; distText.outlineColor = new Color32(26, 28, 46, 255);

        for (int i = 0; i < 5; i++)
        {
            letterIcons[i] = Img(hud, S("pickup_letter_" + Word[i] + "_0"), new Vector2(0.5f, 1f),
                                 new Vector2(-5 * 36f + i * 72f, -24f - 70f - 76f), new Vector2(64f, 64f));
            letterIcons[i].color = Dim;
            letterIcons[i].raycastTarget = false;
        }

        if (level > 0)
        {
            var help = Label(hud, "TAP TO OLLIE\n<size=70%>TAP AGAIN IN THE AIR TO KICKFLIP</size>", 48, Color.white, TextAlignmentOptions.Center);
            Place(help.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-600f, 60f), new Vector2(1200f, 130f));
            help.outlineWidth = 0.25f; help.outlineColor = new Color32(26, 28, 46, 255);
            Destroy(help.gameObject, 2.5f);
        }
    }

    void TryJump()
    {
        if (!running || crashed || finished) return;
        if (grounded)
        {
            if (grindRail != null) EndGrind(true);                 // ollie off the rail
            vy = Jump; grounded = false; airJumps = 1; flipping = false;
        }
        else if (airJumps > 0) { vy = AirJump; airJumps--; flipping = true; }   // tap again in the air = kickflip
        else return;
        airT = 0f; airDur = (vy + Mathf.Sqrt(vy * vy + 2f * Gravity * height)) / Gravity;
        SoundManager.Instance?.PlayTrickSound(flipping ? "Kickflip" : "Ollie");
    }

    void Update()
    {
        if (!running) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) TryJump();

        if (crashed)
        {
            crashTimer += dt;
            if (pxFall != null) { fallT += dt; skater.sprite = pxFall[Mathf.Min(pxFall.Length - 1, (int)(fallT * 20f))]; skaterLift = 0f; }
            else skater.sprite = S(crashTimer < 0.25f && height <= 0f ? "skater_bail_0" : (height > 0f ? "skater_bail_0" : "skater_bail_1"));
            // a crash in the air falls to the ground first (it used to freeze mid-air)
            if (height > 0f) { vy -= Gravity * dt; height = Mathf.Max(0f, height + vy * dt); }
            PlaceSkater();
            // board tumbles away, then lands on the sidewalk and stops
            var brt = boardLoose.rectTransform;
            Vector2 bp = brt.anchoredPosition;
            if (bp.y > boardFloorY || crashTimer < 0.3f)
            {
                bp += new Vector2(70f * PX * dt, (crashTimer < 0.3f ? 60f : -70f) * PX * dt);
                if (crashTimer >= 0.3f && bp.y <= boardFloorY) { bp.y = boardFloorY; boardSpin = Mathf.Round(boardSpin / 180f) * 180f; }
                else boardSpin = -540f * crashTimer;
                brt.anchoredPosition = bp;
            }
            brt.localEulerAngles = new Vector3(0f, 0f, boardSpin);
            if (crashTimer > 1.2f) { running = false; ShowResults(false); }
            return;
        }

        // speed
        if (level == 0) baseSpeed = Mathf.Min(190f, 84f + dist * 0.014f);
        boostTimer = Mathf.Max(0f, boostTimer - dt);
        invuln = Mathf.Max(0f, invuln - dt);
        speed = Mathf.MoveTowards(speed, boostTimer > 0f ? baseSpeed * 1.5f : baseSpeed, 200f * dt);
        if (finished) speed = Mathf.MoveTowards(speed, 0f, 80f * dt);
        dist += speed * dt;

        // grinding a rail: ride along the top, drop off the end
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

        if (level == 0) SpawnEndless();
        Collide();
        PositionAll();

        if (level > 0 && !finished && dist >= finishX + 32f)
        {
            finished = true;
            SoundManager.Instance?.PlayWin();
            StartCoroutine(FinishLater());
        }
        if (level == 0 && distText != null) distText.text = (daily ? "DAILY " : "") + Mathf.FloorToInt(dist / PX) + " m";
    }

    IEnumerator FinishLater()
    {
        yield return new WaitForSecondsRealtime(1.0f);
        running = false;
        ShowResults(true);
    }

    void SpawnEndless()
    {
        float ahead = dist + VisibleW + 60f;
        float air = 2f * Jump / Gravity;
        // easiest first: the run starts with the first 2 and adds one every 900 m
        string[] kinds = endlessZone == "beach"  ? new[] { "sandcastle", "cooler", "crab", "trash", "cone", "gravel" }
                       : endlessZone == "desert" ? new[] { "cactus", "tumbleweed", "rock", "gravel", "cart", "cone" }
                       : endlessZone == "snow"   ? new[] { "snowman", "sled", "ice", "cone", "trash", "gravel" }
                       :                           new[] { "cone", "gravel", "cart", "trash", "granny", "police" };
        while (nextSpawn < ahead)
        {
            float sp = Mathf.Min(190f, 84f + nextSpawn * 0.014f);       // speed when you get there
            if (nextSpawn > 600f && rng.NextDouble() < 0.14)
            {
                AddRail(nextSpawn);
                nextSpawn += 96f + air * sp + 70f + (float)rng.NextDouble() * 100f;
                continue;
            }
            int maxKind = Mathf.Min(kinds.Length, 2 + (int)(nextSpawn / 900f));
            AddObstacle(kinds[rng.Next(maxKind)], nextSpawn);
            double r = rng.NextDouble();
            if (r < 0.35) for (int t = 0; t < 3; t++) AddPickup(Kind.Token, nextSpawn + 50f + t * 18f, Ground - 16f);
            else if (r < 0.6) for (int t = -1; t <= 1; t++) AddPickup(Kind.Token, nextSpawn + 6f + t * 16f, Ground - 44f - (t == 0 ? 6f : 0f));
            else if (r < 0.64) AddPickup(Kind.Gold, nextSpawn + 2f, Ground - 58f);
            else if (r < 0.68) AddPickup(Kind.Wax, nextSpawn + 70f, Ground - 20f);
            else if (r < 0.72) AddPickup(Kind.Speed, nextSpawn + 70f, Ground - 20f);
            else if (r < 0.80)
            {
                int next = 0; while (next < 5 && (lettersMask & (1 << next)) != 0) next++;
                if (next < 5 && !LetterOnTrack(next)) AddPickup(Kind.Letter, nextSpawn + 2f, Ground - 60f).letter = next;
            }
            else if (r < 0.84) AddPickup(Kind.Magnet, nextSpawn + 70f, Ground - 20f);
            nextSpawn += air * sp + 70f + (float)rng.NextDouble() * 140f;
        }
        // forget what's far behind
        for (int i = things.Count - 1; i >= 0; i--)
            if (things[i].x + things[i].w < dist - 80f)
            {
                if (things[i].img != null) Destroy(things[i].img.gameObject);
                things.RemoveAt(i);
            }
    }

    bool LetterOnTrack(int l)
    {
        foreach (var t in things) if (t.kind == Kind.Letter && t.letter == l && !t.done) return true;
        return false;
    }

    // world x of the skater's left edge
    float SkaterWorldX => dist;

    void Collide()
    {
        float sx = SkaterWorldX;
        // board box (only the board can hit things) and body box (for pickups)
        float bL = sx + 8f, bR = sx + 32f, bBottom = Ground - height, bTop = bBottom - 6f;
        float pL = sx + 8f, pR = sx + 32f, pTop = Ground - height - 38f, pBottom = Ground - height;
        foreach (var t in things)
        {
            if (t.done) continue;
            if (t.kind == Kind.Rail)
            {
                if (t == grindRail) continue;
                float rL = t.x + 2f, rR = t.x + t.w - 2f, rTop = t.top + 1f;
                if (bR > rL && bL < rR)
                {
                    // coming down onto the top = grind
                    bool cameFromAbove = prevBottom <= rTop + 2f;
                    if (!grounded && vy <= 0f && bBottom >= rTop - 1f && cameFromAbove && bL < rR - 12f) { StartGrind(t, rTop); continue; }
                    // running into the side = bail, like an obstacle
                    if (bBottom > rTop + 8f && !cameFromAbove)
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
            {
                float oL = t.x + t.hitL, oR = t.x + t.w - t.hitR, oTop = t.top + t.hitT;
                if (bR > oL && bL < oR && bBottom > oTop)
                {
                    if (invuln > 0f) continue;
                    if (shield) { shield = false; invuln = 0.8f; t.done = true; SoundManager.Instance?.PlayPowerUp(); continue; }
                    Crash();
                    return;
                }
            }
            else if (t.kind != Kind.Finish && t.kind != Kind.Rail)
            {
                float cx = t.x + t.w / 2f, cy = t.top + t.h / 2f;
                if (cx > pL && cx < pR && cy > pTop && cy < pBottom) Collect(t);
            }
        }
        prevBottom = Ground - height;
    }

    void Collect(Thing t)
    {
        t.done = true;
        if (t.img != null) StartCoroutine(Pop(t.img));
        switch (t.kind)
        {
            case Kind.Token: tokens += 1; Coins(1); SoundManager.Instance?.PlayCardDraw(); break;
            case Kind.Gold:  tokens += 5; Coins(5); SoundManager.Instance?.PlayAchievement(); break;
            case Kind.Magnet: magnetTimer = 6f; SoundManager.Instance?.PlayPowerUp(); TrickPop("MAGNET!"); break;
            case Kind.Wax:   shield = true; SoundManager.Instance?.PlayPowerUp(); break;
            case Kind.Speed: boostTimer = 3f; SoundManager.Instance?.PlayPowerUp(); break;
            case Kind.Letter:
                lettersMask |= 1 << t.letter;
                letterIcons[t.letter].color = Color.white;
                SoundManager.Instance?.PlayTrickMatch();
                if (lettersMask == 31 && level == 0)
                {
                    tokens += 10; PayTokens(10);
                    Toast("S-K-A-T-E! +10");
                    lettersMask = 0;
                    StartCoroutine(ResetLetters());
                }
                break;
        }
        if (tokenText != null) tokenText.text = (tokens + bonusTokens).ToString();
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

    IEnumerator ResetLetters()
    {
        yield return new WaitForSecondsRealtime(1.2f);
        foreach (var li in letterIcons) if (li != null) li.color = Dim;
    }

    // real tokens, up to the daily cap
    void PayTokens(int n)
    {
        int room = Mathf.Max(0, DailyCap - TokensToday);
        int pay = Mathf.Min(room, n);
        if (pay <= 0) return;
        PlayerPrefs.SetInt(TodayKey, TokensToday + pay);
        Economy.Add(pay);
        tokensPaid += pay;
    }

    IEnumerator Pop(Image img)
    {
        Sprite[] fx = Frames("fx_collect", 4);
        img.rectTransform.sizeDelta = new Vector2(20f * PX, 20f * PX);
        img.rectTransform.anchoredPosition -= new Vector2(3f * PX, 3f * PX);
        foreach (var s in fx) { if (img == null) yield break; img.sprite = s; yield return new WaitForSecondsRealtime(0.05f); }
        if (img != null) img.gameObject.SetActive(false);
    }

    void Crash()
    {
        crashed = true; crashTimer = 0f; fallT = 0f; grindRail = null; flipping = false;
        combo = 0; comboTimer = 0f; UpdateComboHud();
        SoundManager.Instance?.PlayBailSound();
        boardLoose.gameObject.SetActive(true);
        boardFloorY = (WorldH - Ground + 2f) * PX;
        boardSpin = 0f;
        boardLoose.rectTransform.anchoredPosition = new Vector2((SkaterX + 4f) * PX, (WorldH - Ground + height + 2f) * PX);
        boardLoose.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        shieldFx.gameObject.SetActive(false);
        speedFx.gameObject.SetActive(false);
        if (pxFall != null) boardLoose.gameObject.SetActive(false);   // your board stays in the fall animation
    }

    void PositionAll()
    {
        float cam = dist - SkaterX;                       // world x at the left edge of the screen
        float vis = VisibleW;
        SetScroll(sky, cam * 0.05f); SetScroll(mid, cam * 0.35f); SetScroll(street, cam);

        foreach (var t in things)
        {
            float sxp = t.x - cam;
            bool on = sxp > -t.w - 10f && sxp < vis + 10f && !(t.done && t.kind != Kind.Finish && t.img != null && !t.img.gameObject.activeSelf);
            if (on && t.img == null)
            {
                Sprite s = t.anim != null ? t.anim[0] : (t.kind == Kind.Letter ? S("pickup_letter_" + Word[t.letter] + "_0") : S(t.art));
                t.img = Img(world, s, Vector2.zero, Vector2.zero, new Vector2(t.w * PX, t.h * PX));
                t.img.raycastTarget = false;
                t.img.transform.SetSiblingIndex(0);
            }
            if (t.img == null) continue;
            if (t.done && t.kind != Kind.Finish && t.kind != Kind.Obstacle) { MoveTo(t.img, sxp, t.top + t.h); continue; }
            t.img.gameObject.SetActive(on);
            if (!on) continue;
            MoveTo(t.img, sxp, t.top + t.h);
            if (t.anim != null) t.img.sprite = t.anim[(int)(Time.unscaledTime * 10f) % t.anim.Length];
            else if (t.kind == Kind.Letter) t.img.sprite = S("pickup_letter_" + Word[t.letter] + "_" + ((int)(Time.unscaledTime * 3f) % 2));
        }

        if (!crashed) PlaceSkater();
        if (magnetFx != null)
        {
            bool m = magnetTimer > 0f && !crashed && (magnetTimer > 1.5f || (int)(Time.unscaledTime * 8f) % 2 == 0);
            magnetFx.gameObject.SetActive(m);
            if (m) { MoveTo(magnetFx, SkaterX + 14f, Ground - height - 36f); magnetFx.sprite = S("pickup_magnet_" + ((int)(Time.unscaledTime * 8f) % 4)); }
        }
        if (shieldFx != null)
        {
            shieldFx.gameObject.SetActive(shield && !crashed);
            if (shield) { MoveTo(shieldFx, SkaterX - 4f, Ground - height + 5f); shieldFx.sprite = S("fx_shield_" + ((int)(Time.unscaledTime * 8f) % 4)); }
            if (invuln > 0f) skater.color = ((int)(Time.unscaledTime * 16f) % 2 == 0) ? Color.white : new Color(1f, 1f, 1f, 0.4f);
            else skater.color = Color.white;
        }
        if (speedFx != null)
        {
            speedFx.gameObject.SetActive(boostTimer > 0f && !crashed);
            if (boostTimer > 0f) { MoveTo(speedFx, SkaterX - 22f, Ground - height - 2f); speedFx.sprite = S("fx_speed_" + ((int)(Time.unscaledTime * 12f) % 3)); }
        }
    }

    // place an image whose bottom-left is at art (x, bottomY)
    void MoveTo(Image img, float x, float bottomY)
    {
        // smooth (no snapping to whole art pixels) so things glide with the street instead of jittering on it
        img.rectTransform.anchoredPosition = new Vector2(x * PX, (WorldH - bottomY) * PX);
    }

    void SetScroll(RawImage r, float px)
    {
        if (r == null || r.texture == null) return;
        float w = VisibleW / r.texture.width;
        r.uvRect = new Rect(px / r.texture.width, 0f, w, 1f);
    }

    void StopRun()
    {
        running = false;
        if (savedFps != int.MinValue) { Application.targetFrameRate = savedFps; savedFps = int.MinValue; }
        StopAllCoroutines();
        things.Clear();
        if (runScreen != null) Destroy(runScreen.gameObject);
        runScreen = null;
    }

    // ═════════════════ RESULTS ═════════════════
    void ShowResults(bool cleared)
    {
        if (results != null) Destroy(results.gameObject);
        results = Panel(root, "Results", new Color(0.03f, 0.03f, 0.06f, 0.78f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(results);
        var box = Panel(results, "Box", Slate, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 760f));
        var inner = Panel(box, "Inner", new Color(0.09f, 0.10f, 0.14f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(inner, 8f, 8f, 8f, 8f);

        float y = 262f;
        string summary;
        if (level > 0)
        {
            int stars = cleared ? 1 : 0;
            if (cleared && tokensPlaced > 0 && tokens >= Mathf.CeilToInt(tokensPlaced * 0.7f)) stars++;
            if (cleared && lettersMask == 31) stars++;
            if (cleared)
            {
                string zone = Zone[level - 1];
                if (zone == "beach") AchievementManager.Grant("beach_bum");
                if (zone == "snow")  AchievementManager.Grant("snow_day");
                if (level == Levels) AchievementManager.Grant("world_tour");
            }
            int before = Stars(level);
            int gained = Mathf.Max(0, stars - before);
            if (stars > before) PlayerPrefs.SetInt("or_stars_" + level, stars);
            PlayerPrefs.Save();

            var stamp = Img(inner, cleared ? S("stamp_clear") : null, new Vector2(0.5f, 0.5f), new Vector2(-43f * 4f, y - 17f * 4f), new Vector2(43f * 8f, 17f * 8f));
            if (!cleared)
            {
                var bs = Resources.Load<Sprite>("FX/stamp_bailed");
                if (bs != null) { stamp.sprite = bs; stamp.preserveAspect = true; }
                else { stamp.color = new Color(0, 0, 0, 0); var bt = Label(inner, "BAILED!", 90, new Color(1f, 0.35f, 0.35f), TextAlignmentOptions.Center); Place(bt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-300f, y - 120f), new Vector2(600f, 120f)); }
            }
            y -= 200f;
            for (int k = 0; k < 3; k++)
                Img(inner, S(k < stars ? "star_big_full" : "star_big_empty"), new Vector2(0.5f, 0.5f), new Vector2(-130f + k * 130f - 52f, y - 52f), new Vector2(104f, 104f));
            y -= 110f;
            string rows = "Tokens  " + tokens + " / " + tokensPlaced + (bonusTokens > 0 ? " +" + bonusTokens + " combo" : "") + "    Letters  " + LetterCount() + " / 5";
            if (gained > 0)
            {
                Economy.Add(gained * StarTokens);
                PlayerProfile.AddXp(gained * StarXp, "Ollie Run");
                rows += "\n<color=#F2C232>New stars: +" + (gained * StarTokens) + " tokens, +" + (gained * StarXp) + " XP</color>";
            }
            summary = rows;
        }
        else
        {
            int meters = Mathf.FloorToInt(dist / PX);
            SkatePlayGames.ReportDistance(meters);              // Google keeps the player's best
            bool best = meters > BestMeters;
            if (best) { PlayerPrefs.SetInt("or_best", meters); PlayerPrefs.Save(); }
            bool dayBest = daily && meters > DailyBest;
            if (dayBest) { PlayerPrefs.SetInt(DailyKey, meters); PlayerPrefs.Save(); }
            if (meters >= 500) AchievementManager.Grant("long_haul");
            var dt = Label(inner, meters + " m", 110, Color.white, TextAlignmentOptions.Center);
            Place(dt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-400f, y - 140f), new Vector2(800f, 140f));
            y -= 160f;
            if (daily ? dayBest : best) Img(inner, S("stamp_newbest"), new Vector2(0.5f, 0.5f), new Vector2(-59f * 3f, y - 17f * 6f), new Vector2(59f * 6f, 17f * 6f));
            else { var bt = Label(inner, (daily ? "TODAY'S BEST " + DailyBest : "BEST " + BestMeters) + " m", 44, Gold, TextAlignmentOptions.Center); Place(bt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-300f, y - 70f), new Vector2(600f, 70f)); }
            y -= 140f;
            summary = (daily ? "Daily Run   " : "") + "Tokens picked up  " + tokens + (bonusTokens > 0 ? "  +" + bonusTokens + " combo" : "");
        }
        string cap = TokensToday >= DailyCap ? "\n<size=80%><color=#BEC3D2>Daily Ollie Run token limit reached (" + DailyCap + ")</color></size>"
                                              : "\n<size=80%><color=#BEC3D2>+" + tokensPaid + " tokens added (" + (DailyCap - TokensToday) + " left today)</color></size>";
        var st = Label(inner, summary + cap, 36, Color.white, TextAlignmentOptions.Center);
        st.textWrappingMode = TextWrappingModes.Normal;
        Place(st.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-460f, y - 170f), new Vector2(920f, 170f));

        // buttons
        float by = -300f;
        bool hasNext = level > 0 && cleared && level < Levels;
        bool three = hasNext || level == 0;                   // Endless: RETRY  RANKS  MAP
        var retry = ImgButton(inner, "btn_retry", new Vector2(three ? -330f : -200f, by), 6f);
        if (level == 0)
        {
            var rk = ImgButton(inner, "btn_ranks", new Vector2(0f, by), 6f);
            rk.onClick.AddListener(() => { Click(); OpenRanks(); });
        }
        retry.onClick.AddListener(() => { Click(); if (level == 0) { if (daily) StartDaily(); else StartEndless(); } else StartLevel(level); });
        if (hasNext)
        {
            var next = ImgButton(inner, "btn_next", new Vector2(0f, by), 6f);
            int nl = level + 1;
            next.onClick.AddListener(() => { Click(); StartLevel(nl); });
        }
        var mapB = ImgButton(inner, "btn_map", new Vector2(three ? 330f : 200f, by), 6f);
        mapB.onClick.AddListener(() => { Click(); OpenMap(); });
        if (level == EndlessAfter && cleared && !PlayerPrefs.HasKey("or_endless_seen"))
        {
            PlayerPrefs.SetInt("or_endless_seen", 1);
            Toast("ENDLESS unlocked!");
        }
    }

    void OpenRanks()
    {
        if (!SkatePlayGames.ShowLeaderboard()) Toast("Leaderboards open on your phone");
    }

    int LetterCount() { int c = 0; for (int i = 0; i < 5; i++) if ((lettersMask & (1 << i)) != 0) c++; return c; }

    // ═════════════════ little UI builders ═════════════════
    static void Click() => SoundManager.Instance?.PlayButtonClick();

    void Toast(string msg)
    {
        var frame = Panel(root, "Toast", Gold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(1000f, 110f));
        var inner = Panel(frame, "Inner", Slate, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(inner, 6f, 6f, 6f, 6f);
        frame.GetComponent<Image>().raycastTarget = false; inner.GetComponent<Image>().raycastTarget = false;
        var t = Label(inner, msg, 44, Color.white, TextAlignmentOptions.Center);
        Stretch(t.rectTransform);
        Destroy(frame.gameObject, 1.8f);
    }

    RectTransform Panel(RectTransform parent, string name, Color c, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        go.GetComponent<Image>().color = c;
        return rt;
    }

    static void Stretch(RectTransform rt, float l = 0f, float b = 0f, float r = 0f, float t = 0f)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = Vector2.zero;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    Image Img(RectTransform parent, Sprite s, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(s != null ? s.name : "Img", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        Place(rt, anchor, pos, size);
        var img = go.GetComponent<Image>();
        img.sprite = s;
        return img;
    }

    RawImage Raw(RectTransform parent, Texture2D tex)
    {
        var go = new GameObject(tex != null ? tex.name : "Layer", typeof(RectTransform), typeof(RawImage));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        Stretch(rt);
        var r = go.GetComponent<RawImage>();
        r.texture = tex; r.raycastTarget = false;
        return r;
    }

    TMP_Text Label(RectTransform parent, string body, float size, Color c, TextAlignmentOptions align)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = body; t.fontSize = size; t.color = c; t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.fontStyle = FontStyles.Bold;
        return t;
    }

    Button MakeButton(RectTransform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var frame = Panel(parent, label + "Btn", Gold, anchor, anchor, Vector2.zero, pos, size);
        var inner = Panel(frame, "Inner", Slate, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(inner, 6f, 6f, 6f, 6f);
        inner.GetComponent<Image>().raycastTarget = false;
        var t = Label(inner, label, size.y * 0.42f, Color.white, TextAlignmentOptions.Center);
        Stretch(t.rectTransform);
        return frame.gameObject.AddComponent<Button>();
    }

    // pixel-art button hung from a corner: pos is where its top-left (or top-right) corner goes
    Button CornerButton(RectTransform parent, string art, Vector2 anchor, Vector2 corner, float scale)
    {
        Sprite s = S(art);
        Vector2 size = s != null ? new Vector2(s.rect.width * scale, s.rect.height * scale) : new Vector2(200f, 100f);
        Vector2 pos = new Vector2(anchor.x > 0.5f ? corner.x - size.x : corner.x, anchor.y > 0.5f ? corner.y - size.y : corner.y);
        var img = Img(parent, s, anchor, pos, size);
        return img.gameObject.AddComponent<Button>();
    }

    Button ImgButton(RectTransform parent, string art, Vector2 center, float scale)
    {
        Sprite s = S(art);
        Vector2 size = s != null ? new Vector2(s.rect.width * scale, s.rect.height * scale) : new Vector2(240f, 120f);
        var img = Img(parent, s, new Vector2(0.5f, 0.5f), center - size / 2f, size);
        return img.gameObject.AddComponent<Button>();
    }

    /// <summary>Full-screen invisible area that reports touches/clicks the moment they go down.</summary>
    class TapArea : MonoBehaviour, IPointerDownHandler
    {
        public System.Action onDown;
        public void OnPointerDown(PointerEventData e) => onDown?.Invoke();
    }
}
