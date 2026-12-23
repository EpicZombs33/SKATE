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
    const float Jump = 200f, Gravity = 460f;
    public const int Levels = 5;
    const int DailyCap = 50, StarTokens = 10, StarXp = 15;

    static readonly string[] Zone = { "city", "city", "city", "city", "city" };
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
    public static bool Unlocked(int level) => level == 1 || Cleared(level - 1);
    public static bool EndlessUnlocked => Cleared(Levels);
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
        StartCoroutine(BuildMenuButtonLater());
        BuildCanvas();
    }

    // the Profile button is built in ProfileUI.Start, so wait a frame and sit right under it
    IEnumerator BuildMenuButtonLater()
    {
        yield return null;
        yield return null;
        var pb = GameObject.Find("ProfileButton");
        RectTransform parent;
        if (pb != null) { profileBtn = (RectTransform)pb.transform; parent = (RectTransform)profileBtn.parent; }
        else
        {
            var play = GameObject.Find("PlayButton");
            if (play == null) yield break;
            parent = (RectTransform)play.GetComponentInParent<Canvas>().rootCanvas.transform;
        }
        menuBtn = Panel(parent, "OllieRunButton", Slate, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(196f, 64f));
        var icon = Img(menuBtn, S("skater_ollie_2"), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(56f, 56f));
        icon.preserveAspect = true;
        var t = Text(menuBtn, "OLLIE RUN", 26, Gold, TextAlignmentOptions.MidlineLeft);
        Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(64f, 0f), new Vector2(128f, 56f));
        menuBtn.gameObject.AddComponent<Button>().onClick.AddListener(() => { Click(); OpenMap(); });
        if (profileBtn == null) menuBtn.anchoredPosition = new Vector2(32f, -120f);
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
                var num = Text(tile.rectTransform, level.ToString(), 56, Color.white, TextAlignmentOptions.Center);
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
        var eb = Img(mapScreen, S(endless ? "btn_endless" : "btn_endless_locked"), new Vector2(1f, 0f), new Vector2(-24f - 67f * 6f, 24f), new Vector2(67f * 6f, 22f * 6f));
        eb.gameObject.AddComponent<Button>().onClick.AddListener(() =>
        {
            Click();
            if (EndlessUnlocked) StartEndless(); else Toast("Finish Level " + Levels + " to unlock Endless");
        });
        if (BestMeters > 0)
        {
            var best = Text(mapScreen, "BEST " + BestMeters + " m", 34, Gold, TextAlignmentOptions.Center);
            Place(best.rectTransform, new Vector2(1f, 0f), new Vector2(-24f - 67f * 3f - 160f, 24f + 22f * 6f + 4f), new Vector2(320f, 44f));
        }
        var back = Button(mapScreen, "BACK", new Vector2(0f, 1f), new Vector2(24f, -24f - 72f), new Vector2(200f, 72f));
        back.onClick.AddListener(() => { Click(); CloseAll(); });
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
    enum Kind { Obstacle, Token, Gold, Letter, Wax, Speed, Finish }
    class Thing
    {
        public Kind kind; public string art; public float x, top, w, h; public int letter = -1;
        public Image img; public bool done; public Sprite[] anim;
    }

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
    static readonly string Word = "SKATE";

    void StartLevel(int lv) { level = lv; BeginRun(); }
    void StartEndless() { level = 0; BeginRun(); }

    void BeginRun()
    {
        StopRun();
        if (mapScreen != null) Destroy(mapScreen.gameObject);
        if (results != null) Destroy(results.gameObject);
        canvas.gameObject.SetActive(true);

        runScreen = Panel(root, "Run", Color.black, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(runScreen);
        string z = level == 0 ? "city" : Zone[level - 1];
        sky = Raw(runScreen, T("bg_sky_" + z)); mid = Raw(runScreen, T("bg_mid_" + z)); street = Raw(runScreen, T("bg_street_" + z));
        world = Panel(runScreen, "World", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(world);
        world.GetComponent<Image>().raycastTarget = false;

        things.Clear();
        dist = 0f; height = 0f; vy = 0f; grounded = true; crashed = false; finished = false; shield = false;
        tokens = 0; tokensPlaced = 0; tokensPaid = 0; lettersMask = 0; boostTimer = 0f; invuln = 0f; landTimer = 0f;
        rng = new System.Random(level == 0 ? System.Environment.TickCount : level * 7919);
        baseSpeed = level == 0 ? 62f : 54f + level * 5f;
        speed = baseSpeed;

        if (level > 0) BuildLevel(level);
        else { nextSpawn = 220f; finishX = float.MaxValue; }

        // skater + effects
        speedFx = Img(world, S("fx_speed_0"), Vector2.zero, Vector2.zero, new Vector2(40f * PX, 40f * PX)); speedFx.raycastTarget = false; speedFx.gameObject.SetActive(false);
        boardLoose = Img(world, S("board_loose"), Vector2.zero, Vector2.zero, new Vector2(32f * PX, 12f * PX)); boardLoose.gameObject.SetActive(false);
        skater = Img(world, S("skater_roll_0"), Vector2.zero, Vector2.zero, new Vector2(40f * PX, 40f * PX)); skater.raycastTarget = false;
        shieldFx = Img(world, S("fx_shield_0"), Vector2.zero, Vector2.zero, new Vector2(48f * PX, 48f * PX)); shieldFx.raycastTarget = false; shieldFx.gameObject.SetActive(false);

        BuildHud();

        // tap anywhere to ollie
        var tap = Panel(runScreen, "Tap", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(tap);
        tap.gameObject.AddComponent<TapArea>().onDown = TryJump;
        hud.SetAsLastSibling();

        running = true;
        PositionAll();
    }

    void BuildLevel(int lv)
    {
        float length = 1500f + lv * 400f;                // 1900 .. 3500 art px
        finishX = length;
        var kinds = new List<string> { "cone" };
        if (lv >= 2) kinds.Add("gravel");
        if (lv >= 3) kinds.Add("cart");
        if (lv >= 4) kinds.Add("trash");
        if (lv >= 5) { kinds.Add("granny"); kinds.Add("police"); }

        float air = 2f * Jump / Gravity;                 // time in the air
        float x = 260f;
        var obstacleXs = new List<float>();
        while (x < length - 160f)
        {
            string k = kinds[rng.Next(kinds.Count)];
            AddObstacle(k, x);
            obstacleXs.Add(x);
            float gap = air * baseSpeed + 70f + (float)rng.NextDouble() * 120f;
            // a row of ground tokens in the gap, or an arc over the next obstacle
            if (rng.NextDouble() < 0.55)
                for (int t = 0; t < 3; t++) AddPickup(Kind.Token, x + 50f + t * 18f, Ground - 16f);
            x += gap;
        }
        // tokens arcing over some obstacles (you have to ollie to get them)
        for (int i = 1; i < obstacleXs.Count; i += 2)
            for (int t = -1; t <= 1; t++)
                AddPickup(Kind.Token, obstacleXs[i] + 6f + t * 16f, Ground - 44f - (t == 0 ? 6f : 0f));
        // S-K-A-T-E high over five obstacles
        for (int l = 0; l < 5 && obstacleXs.Count > 0; l++)
        {
            int idx = Mathf.Clamp(Mathf.RoundToInt((l + 0.5f) / 5f * obstacleXs.Count), 0, obstacleXs.Count - 1);
            var th = AddPickup(Kind.Letter, obstacleXs[idx] + 2f, Ground - 60f);
            th.letter = l;
        }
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
        things.Add(th);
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
        var quit = Button(hud, "X", new Vector2(0f, 1f), new Vector2(24f, -24f - 80f), new Vector2(80f, 80f));
        quit.onClick.AddListener(() => { Click(); OpenMap(); });

        var tok = Img(hud, S("pickup_token_0"), new Vector2(1f, 1f), new Vector2(-24f - 260f, -24f - 84f), new Vector2(84f, 84f));
        tok.raycastTarget = false;
        tokenText = Text(hud, "0", 56, Gold, TextAlignmentOptions.MidlineLeft);
        Place(tokenText.rectTransform, new Vector2(1f, 1f), new Vector2(-24f - 170f, -24f - 84f), new Vector2(170f, 84f));
        tokenText.outlineWidth = 0.25f; tokenText.outlineColor = new Color32(26, 28, 46, 255);

        distText = Text(hud, level == 0 ? "0 m" : "LEVEL " + level, 52, Color.white, TextAlignmentOptions.Center);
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
            var help = Text(hud, "TAP TO OLLIE", 48, Color.white, TextAlignmentOptions.Center);
            Place(help.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-400f, 60f), new Vector2(800f, 70f));
            help.outlineWidth = 0.25f; help.outlineColor = new Color32(26, 28, 46, 255);
            Destroy(help.gameObject, 2.5f);
        }
    }

    void TryJump()
    {
        if (!running || crashed || finished || !grounded) return;
        vy = Jump; grounded = false;
        SoundManager.Instance?.PlayTrickSound("Ollie");
    }

    void Update()
    {
        if (!running) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) TryJump();

        if (crashed)
        {
            crashTimer += dt;
            skater.sprite = S(crashTimer < 0.25f ? "skater_bail_0" : "skater_bail_1");
            // board tumbles away
            var brt = boardLoose.rectTransform;
            brt.anchoredPosition += new Vector2(70f * PX * dt, (crashTimer < 0.3f ? 60f : -60f) * PX * dt);
            brt.localEulerAngles = new Vector3(0f, 0f, -540f * crashTimer);
            if (crashTimer > 1.2f) { running = false; ShowResults(false); }
            return;
        }

        // speed
        if (level == 0) baseSpeed = Mathf.Min(150f, 62f + dist * 0.012f);
        boostTimer = Mathf.Max(0f, boostTimer - dt);
        invuln = Mathf.Max(0f, invuln - dt);
        speed = Mathf.MoveTowards(speed, boostTimer > 0f ? baseSpeed * 1.5f : baseSpeed, 200f * dt);
        if (finished) speed = Mathf.MoveTowards(speed, 0f, 80f * dt);
        dist += speed * dt;

        // jump physics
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

        if (level == 0) SpawnEndless();
        Collide();
        PositionAll();

        if (level > 0 && !finished && dist >= finishX + 32f)
        {
            finished = true;
            SoundManager.Instance?.PlayWin();
            StartCoroutine(FinishLater());
        }
        if (level == 0 && distText != null) distText.text = Mathf.FloorToInt(dist / PX) + " m";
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
        string[] kinds = { "cone", "gravel", "cart", "trash", "granny", "police" };
        while (nextSpawn < ahead)
        {
            int maxKind = Mathf.Min(kinds.Length, 2 + (int)(dist / 900f));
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
            nextSpawn += air * baseSpeed + 70f + (float)rng.NextDouble() * 140f;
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
            if (t.kind == Kind.Obstacle)
            {
                float oL = t.x + 3f, oR = t.x + t.w - 3f, oTop = t.top + 4f;
                if (bR > oL && bL < oR && bBottom > oTop)
                {
                    if (invuln > 0f) continue;
                    if (shield) { shield = false; invuln = 0.8f; t.done = true; SoundManager.Instance?.PlayPowerUp(); continue; }
                    Crash();
                    return;
                }
            }
            else if (t.kind != Kind.Finish)
            {
                float cx = t.x + t.w / 2f, cy = t.top + t.h / 2f;
                if (cx > pL && cx < pR && cy > pTop && cy < pBottom) Collect(t);
            }
        }
    }

    void Collect(Thing t)
    {
        t.done = true;
        if (t.img != null) StartCoroutine(Pop(t.img));
        switch (t.kind)
        {
            case Kind.Token: tokens += 1; PayTokens(1); SoundManager.Instance?.PlayCardDraw(); break;
            case Kind.Gold:  tokens += 5; PayTokens(5); SoundManager.Instance?.PlayAchievement(); break;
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
        if (tokenText != null) tokenText.text = tokens.ToString();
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
        crashed = true; crashTimer = 0f;
        SoundManager.Instance?.PlayBailSound();
        boardLoose.gameObject.SetActive(true);
        boardLoose.rectTransform.anchoredPosition = new Vector2((SkaterX + 4f) * PX, (WorldH - Ground) * PX);
        boardLoose.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        shieldFx.gameObject.SetActive(false);
        speedFx.gameObject.SetActive(false);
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

        if (!crashed) MoveTo(skater, SkaterX, Ground - height + 1f);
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
        img.rectTransform.anchoredPosition = new Vector2(Mathf.Round(x) * PX, Mathf.Round(WorldH - bottomY) * PX);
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

        float y = 300f;
        string summary;
        if (level > 0)
        {
            int stars = cleared ? 1 : 0;
            if (cleared && tokensPlaced > 0 && tokens >= Mathf.CeilToInt(tokensPlaced * 0.7f)) stars++;
            if (cleared && lettersMask == 31) stars++;
            int before = Stars(level);
            int gained = Mathf.Max(0, stars - before);
            if (stars > before) PlayerPrefs.SetInt("or_stars_" + level, stars);
            PlayerPrefs.Save();

            var stamp = Img(inner, cleared ? S("stamp_clear") : null, new Vector2(0.5f, 0.5f), new Vector2(-43f * 4f, y - 17f * 4f), new Vector2(43f * 8f, 17f * 8f));
            if (!cleared)
            {
                var bs = Resources.Load<Sprite>("FX/stamp_bailed");
                if (bs != null) { stamp.sprite = bs; stamp.preserveAspect = true; }
                else { stamp.color = new Color(0, 0, 0, 0); var bt = Text(inner, "BAILED!", 90, new Color(1f, 0.35f, 0.35f), TextAlignmentOptions.Center); Place(bt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-300f, y - 120f), new Vector2(600f, 120f)); }
            }
            y -= 200f;
            for (int k = 0; k < 3; k++)
                Img(inner, S(k < stars ? "star_big_full" : "star_big_empty"), new Vector2(0.5f, 0.5f), new Vector2(-130f + k * 130f - 52f, y - 52f), new Vector2(104f, 104f));
            y -= 110f;
            string rows = "Tokens  " + tokens + " / " + tokensPlaced + "      Letters  " + LetterCount() + " / 5";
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
            bool best = meters > BestMeters;
            if (best) { PlayerPrefs.SetInt("or_best", meters); PlayerPrefs.Save(); }
            var dt = Text(inner, meters + " m", 110, Color.white, TextAlignmentOptions.Center);
            Place(dt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-400f, y - 140f), new Vector2(800f, 140f));
            y -= 160f;
            if (best) Img(inner, S("stamp_newbest"), new Vector2(0.5f, 0.5f), new Vector2(-59f * 3f, y - 17f * 6f), new Vector2(59f * 6f, 17f * 6f));
            else { var bt = Text(inner, "BEST " + BestMeters + " m", 44, Gold, TextAlignmentOptions.Center); Place(bt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-300f, y - 70f), new Vector2(600f, 70f)); }
            y -= 140f;
            summary = "Tokens picked up  " + tokens;
        }
        string cap = TokensToday >= DailyCap ? "\n<size=80%><color=#BEC3D2>Daily Ollie Run token limit reached (" + DailyCap + ")</color></size>"
                                              : "\n<size=80%><color=#BEC3D2>+" + tokensPaid + " tokens added (" + (DailyCap - TokensToday) + " left today)</color></size>";
        var st = Text(inner, summary + cap, 36, Color.white, TextAlignmentOptions.Center);
        st.textWrappingMode = TextWrappingModes.Normal;
        Place(st.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-460f, y - 170f), new Vector2(920f, 170f));

        // buttons
        float by = -300f;
        bool hasNext = level > 0 && cleared && level < Levels;
        var retry = ImgButton(inner, "btn_retry", new Vector2(hasNext ? -330f : -200f, by), 6f);
        retry.onClick.AddListener(() => { Click(); if (level == 0) StartEndless(); else StartLevel(level); });
        if (hasNext)
        {
            var next = ImgButton(inner, "btn_next", new Vector2(0f, by), 6f);
            int nl = level + 1;
            next.onClick.AddListener(() => { Click(); StartLevel(nl); });
        }
        var mapB = Button(inner, "MAP", new Vector2(0.5f, 0.5f), new Vector2(hasNext ? 230f : 100f, by - 66f), new Vector2(220f, 132f));
        mapB.onClick.AddListener(() => { Click(); OpenMap(); });
        if (level == Levels && cleared && !PlayerPrefs.HasKey("or_endless_seen"))
        {
            PlayerPrefs.SetInt("or_endless_seen", 1);
            Toast("ENDLESS unlocked!");
        }
    }

    int LetterCount() { int c = 0; for (int i = 0; i < 5; i++) if ((lettersMask & (1 << i)) != 0) c++; return c; }

    // ═════════════════ little UI builders ═════════════════
    static void Click() => SoundManager.Instance?.PlayButtonClick();

    void Toast(string msg)
    {
        var t = Text(root, msg, 48, Color.white, TextAlignmentOptions.Center);
        Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-600f, -300f), new Vector2(1200f, 80f));
        t.outlineWidth = 0.25f; t.outlineColor = new Color32(26, 28, 46, 255);
        Destroy(t.gameObject, 1.8f);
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

    TMP_Text Text(RectTransform parent, string body, float size, Color c, TextAlignmentOptions align)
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

    Button Button(RectTransform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var frame = Panel(parent, label + "Btn", Gold, anchor, anchor, Vector2.zero, pos, size);
        var inner = Panel(frame, "Inner", Slate, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(inner, 6f, 6f, 6f, 6f);
        inner.GetComponent<Image>().raycastTarget = false;
        var t = Text(inner, label, size.y * 0.42f, Color.white, TextAlignmentOptions.Center);
        Stretch(t.rectTransform);
        return frame.gameObject.AddComponent<Button>();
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
