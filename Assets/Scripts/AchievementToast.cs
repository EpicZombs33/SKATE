using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Achievement pop-ups, on every screen. Builds itself (no scene setup).
///
///   DURING A GAME  — a compact banner slides down under the top seat. The game PAUSES while
///                    it shows (about 2 seconds) so you don't miss anything.
///   RESULTS SCREEN — the big celebration: every achievement you earned this game gets its own
///                    moment (dimmed screen, big banner, spinning rays, confetti), one by one.
///   MENUS          — the big banner (nothing important underneath).
///
/// Banner: gold pixel frame, bouncing gold medal with rays, "ACHIEVEMENT UNLOCKED!", the name,
/// what you did, "+10 TOKENS", a shine sweep and pixel confetti. Tap to skip.
/// AchievementManager calls Show(...). Old AchievementNotificationUI.Show forwards here too.
/// </summary>
public class AchievementToast : MonoBehaviour
{
    static AchievementToast instance;

    struct Item { public string title, name, desc; public int reward; }
    readonly Queue<Item> queue = new Queue<Item>();
    readonly List<Item> earnedThisGame = new List<Item>();
    GameManager trackedGame;
    bool recapDone, recapCopied, showing, skip, pausedByMe, skipAllRequested;
    float prevScale = 1f;

    RectTransform root, safe;
    RectTransform curDim, curFrame;      // live banner pieces, so strays can be cleaned up
    float bannerStarted;                 // when the current banner began, for the stuck-banner watchdog
    TMP_FontAsset font;
    Sprite tile, medal, rays;

    // ── public API ──────────────────────────────────────────────
    public static void Show(string name, string desc, int reward, string title = "ACHIEVEMENT UNLOCKED!")
    {
        Ensure();
        var it = new Item { title = title, name = name, desc = desc, reward = reward };
        bool isAchievement = title == "ACHIEVEMENT UNLOCKED!";
        var gm = GameManager.Instance;
        if (isAchievement) instance.earnedThisGame.Add(it);
        // earned as the game ends (wins etc.): the results celebration will show it — don't show it twice
        if (isAchievement && gm != null && gm.gameOver && !instance.recapCopied) return;
        instance.queue.Enqueue(it);
        if (!instance.showing) instance.StartCoroutine(instance.Run());
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("AchievementToast");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AchievementToast>();
        instance.Build();
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 450;                         // above the tutorial, below FEEDBACK
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        root = (RectTransform)transform;
        safe = NewUI("Safe", root);
        medal = MakeMedal();
        rays = MakeRays();
    }

    void ApplySafeArea()
    {
        Rect s = Screen.safeArea;
        safe.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
        safe.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
        safe.offsetMin = safe.offsetMax = Vector2.zero;
    }

    // ── watch for new games and the results screen ──────────────
    void Update()
    {
        var gm = GameManager.Instance;
        if (gm != trackedGame)
        {
            trackedGame = gm;
            if (gm != null) { earnedThisGame.Clear(); recapDone = false; recapCopied = false; }
        }
        // results screen: replay everything earned this game as the big celebration
        if (gm != null && gm.gameOver && !recapDone)
        {
            recapDone = true;
            StartCoroutine(Recap());
        }
    }

    IEnumerator Recap()
    {
        // gameOver flips the moment the last letter lands, but the win screen only appears after
        // the final trick + victory animations (several seconds). Wait for the screen itself.
        float waited = 0f;
        while (GameManager.Instance != null && !GameManager.Instance.ResultsShown && waited < 20f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }
        yield return new WaitForSecondsRealtime(1.2f);          // let the results screen appear first
        while (showing) yield return null;
        if (earnedThisGame.Count == 0) { recapCopied = true; yield break; }
        queue.Clear();                                          // the recap covers them all
        foreach (var it in earnedThisGame) queue.Enqueue(it);
        earnedThisGame.Clear();
        recapCopied = true;
        if (!showing) StartCoroutine(Run());
    }

    bool InGame()
    {
        var gm = GameManager.Instance;
        return SceneManager.GetActiveScene().name == "Game" && gm != null && !gm.gameOver;
    }

    // ── the show ────────────────────────────────────────────────
    IEnumerator Run()
    {
        showing = true;
        while (queue.Count > 0)
        {
            var it = queue.Dequeue();
            EnsureStyle();
            ApplySafeArea();
            bool compact = InGame();
            bool celebrate = !compact && GameManager.Instance != null && GameManager.Instance.gameOver;

            // pause the game while it shows (only if nothing else already paused it)
            if (compact && Time.timeScale > 0f) { prevScale = Time.timeScale; Time.timeScale = 0f; pausedByMe = true; }

            yield return ShowOne(it, compact, celebrate, queue.Count > 0);

            if (pausedByMe) { Time.timeScale = prevScale; pausedByMe = false; }

            // "Skip all" was tapped on this banner -- don't play the rest of the queue
            // one by one, just clear it out (the achievements themselves are already
            // unlocked regardless of whether their banner ever plays).
            if (skipAllRequested) { queue.Clear(); skipAllRequested = false; }

            yield return new WaitForSecondsRealtime(0.15f);
        }
        showing = false;
    }

    void OnDestroy() { if (pausedByMe) Time.timeScale = prevScale; }

    void LateUpdate()
    {
        if (curDim == null && curFrame == null) return;

        // A banner coroutine can die partway through (an exception while building it, a scene
        // unload). Then its half-built pieces sit on screen forever and `showing` stays true, so
        // no further banner ever runs either. Clear up both cases: the run is over, or it has
        // plainly hung. No banner legitimately lasts anywhere near this long.
        bool runEnded = !showing;
        bool hung     = Time.unscaledTime - bannerStarted > 12f;
        if (!runEnded && !hung) return;

        if (curDim   != null) Destroy(curDim.gameObject);
        if (curFrame != null) Destroy(curFrame.gameObject);
        curDim = null; curFrame = null;
        if (pausedByMe) { Time.timeScale = prevScale; pausedByMe = false; }
        if (hung)
        {
            showing = false;          // let later achievements show again
            Debug.LogWarning("AchievementToast: banner hung and was cleared.");
        }
    }

    IEnumerator ShowOne(Item it, bool compact, bool celebrate, bool hasMore)
    {
        skip = false;
        bannerStarted = Time.unscaledTime;
        float w = compact ? 780f : 1060f, h = compact ? 118f : 190f;
        float scale = compact ? 0.62f : 1f;    // text/medal size factor

        // dim backdrop + tap-to-skip catcher (dim only for the results celebration)
        var dim = NewUI("Dim", root); Stretch(dim);
        var di = dim.gameObject.AddComponent<Image>(); di.color = new Color(0f, 0f, 0.03f, celebrate ? 0.55f : 0f);
        // Only the VISIBLE celebration dim may swallow taps. An invisible full-screen catcher that
        // outlives a crashed coroutine looks exactly like a frozen game, so it never blocks here.
        di.raycastTarget = celebrate;
        if (celebrate) dim.gameObject.AddComponent<Button>().onClick.AddListener(() => skip = true);
        curDim = dim;

        // banner: gold frame + dark inside, clipped so rays/shine stay inside
        var frame = NewUI("Banner", safe);
        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 1f); frame.pivot = new Vector2(0.5f, 1f);
        frame.sizeDelta = new Vector2(w + 16f, h + 16f);
        var fi = frame.gameObject.AddComponent<Image>(); SetTile(fi, new Color(0.94f, 0.72f, 0.16f));
        curFrame = frame;
        frame.gameObject.AddComponent<Button>().onClick.AddListener(() => skip = true);   // tap the banner to skip

        // Several achievements can unlock at once (e.g. a loot box with multiple firsts) and
        // queue up one banner after another -- give a way to blow through all of them at once
        // instead of having to tap through each one.
        if (hasMore)
        {
            var skipAll = NewUI("SkipAll", frame);
            skipAll.anchorMin = skipAll.anchorMax = new Vector2(1f, 1f); skipAll.pivot = new Vector2(1f, 1f);
            skipAll.anchoredPosition = new Vector2(-10f, -8f); skipAll.sizeDelta = new Vector2(140f, 32f);
            var saImg = skipAll.gameObject.AddComponent<Image>(); saImg.color = new Color(0f, 0f, 0f, 0.35f);
            skipAll.gameObject.AddComponent<Button>().onClick.AddListener(() => { skip = true; skipAllRequested = true; });
            Text3(skipAll, "SKIP ALL >>", 20f * scale + 2f, new Color(0.85f, 0.85f, 0.85f), new Vector2(-65f, 0f), 130f);
        }
        float restY = celebrate ? -(safe.rect.height / 2f - h / 2f - 8f) : (compact ? -205f : -30f);   // compact sits under the top seat
        frame.anchoredPosition = new Vector2(0f, h + 60f);

        var inner = NewUI("Inner", frame);
        inner.anchorMin = inner.anchorMax = inner.pivot = new Vector2(0.5f, 0.5f);
        inner.sizeDelta = new Vector2(w, h);
        var ii = inner.gameObject.AddComponent<Image>(); SetTile(ii, new Color(0.086f, 0.094f, 0.14f)); ii.raycastTarget = false;
        inner.gameObject.AddComponent<RectMask2D>();

        // spinning rays + bouncing medal on the left
        float mx = -w / 2f + 120f * scale + 10f;
        var rayRt = NewUI("Rays", inner);
        rayRt.anchorMin = rayRt.anchorMax = new Vector2(0.5f, 0.5f);
        rayRt.anchoredPosition = new Vector2(mx, 0f); rayRt.sizeDelta = new Vector2(340f, 340f) * scale;
        var rimg = rayRt.gameObject.AddComponent<Image>(); rimg.sprite = rays; rimg.raycastTarget = false;
        var med = NewUI("Medal", inner);
        med.anchorMin = med.anchorMax = new Vector2(0.5f, 0.5f);
        med.anchoredPosition = new Vector2(mx, 0f); med.sizeDelta = new Vector2(66f, 78f) * scale * 1.15f;
        var mimg = med.gameObject.AddComponent<Image>(); mimg.sprite = medal; mimg.raycastTarget = false;

        // text
        float tx = -w / 2f + 250f * scale + 20f, tw = w - (250f * scale + 40f);
        Text3(inner, it.title, 36f * scale + 4f, new Color(0.94f, 0.72f, 0.16f), new Vector2(tx, h * 0.30f), tw);
        Text3(inner, it.name.ToUpper(), 72f * scale + 4f, Color.white, new Vector2(tx, h * 0.0f - 2f), tw);
        string sub = it.desc + (it.reward > 0 ? "   <color=#F0B828>+" + it.reward + " TOKENS</color>" : "");
        Text3(inner, sub, 30f * scale + 4f, new Color(0.67f, 0.68f, 0.75f), new Vector2(tx, -h * 0.30f), tw);

        // shine sweep
        var shine = NewUI("Shine", inner);
        shine.anchorMin = shine.anchorMax = new Vector2(0.5f, 0.5f);
        shine.sizeDelta = new Vector2(44f, h * 1.8f); shine.localRotation = Quaternion.Euler(0, 0, -25f);
        var si = shine.gameObject.AddComponent<Image>(); si.color = new Color(1f, 1f, 1f, 0.22f); si.raycastTarget = false;

        SoundManager.Instance?.PlayAchievement();
        if (it.title == "LEVEL UP!") JuiceFX.TrickMatched(true);

        // confetti (more for the celebration)
        int pieces = compact ? 18 : (celebrate ? 70 : 40);
        var conf = new List<(RectTransform rt, Vector2 v, float spin)>();
        Color[] cols = { new Color(0.94f, 0.72f, 0.16f), new Color(0.27f, 0.78f, 0.43f), new Color(0.27f, 0.55f, 0.9f),
                         new Color(0.9f, 0.31f, 0.35f), new Color(0.7f, 0.35f, 0.86f), Color.white };

        float showTime = compact ? 2.0f : (celebrate ? 2.8f : 3.0f);
        float t = 0f;
        bool spawned = false;
        while (t < showTime + 0.6f && !(skip && t > 0.35f))
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            // slide in, hold, slide out
            float yIn = Mathf.SmoothStep(h + 60f, restY, Mathf.Clamp01(t / 0.3f));
            float yOut = Mathf.SmoothStep(restY, h + 60f, Mathf.Clamp01((t - showTime) / 0.3f));
            frame.anchoredPosition = new Vector2(0f, t < showTime ? yIn : yOut);
            // medal bounce, rays spin, shine sweeps once
            float b = Mathf.Clamp01((t - 0.15f) / 0.35f);
            med.localScale = Vector3.one * (b < 0.6f ? Mathf.Lerp(0.2f, 1.35f, b / 0.6f) : Mathf.Lerp(1.35f, 1f, (b - 0.6f) / 0.4f));
            rayRt.Rotate(0, 0, -60f * dt);
            shine.anchoredPosition = new Vector2(Mathf.Lerp(-w / 2f - 60f, w / 2f + 60f, Mathf.Clamp01((t - 0.35f) / 0.6f)), 0f);
            if (!spawned && t > 0.25f)
            {
                spawned = true;
                Vector2 center = frame.anchoredPosition + new Vector2(0f, -h / 2f);
                for (int i = 0; i < pieces; i++)
                {
                    var c = NewUI("Confetti", safe);
                    c.anchorMin = c.anchorMax = new Vector2(0.5f, 1f);
                    float s = Random.value < 0.7f ? 10f : 16f;
                    c.sizeDelta = new Vector2(s, s);
                    c.anchoredPosition = center + new Vector2(Random.Range(-w / 2f, w / 2f), Random.Range(-h / 2f, h / 2f));
                    var ci = c.gameObject.AddComponent<Image>(); ci.color = cols[Random.Range(0, cols.Length)]; ci.raycastTarget = false;
                    conf.Add((c, new Vector2(Random.Range(-260f, 260f), Random.Range(150f, 520f)), Random.Range(-360f, 360f)));
                }
            }
            for (int i = 0; i < conf.Count; i++)
            {
                var (rt, v, spin) = conf[i];
                if (rt == null) continue;
                v.y -= 1100f * dt;                         // gravity
                rt.anchoredPosition += v * dt;
                rt.Rotate(0, 0, spin * dt);
                conf[i] = (rt, v, spin);
            }
            yield return null;
        }

        foreach (var c in conf) if (c.rt != null) Destroy(c.rt.gameObject);
        Destroy(frame.gameObject);
        Destroy(dim.gameObject);
        curDim = null; curFrame = null;
    }

    // ── style helpers ───────────────────────────────────────────
    void EnsureStyle()
    {
        if (tile == null)
            foreach (var s in Resources.FindObjectsOfTypeAll<Sprite>())
                if (s != null && s.name == "ui_tile_white") { tile = s; break; }
        if (font == null)
        {
            // the game's label font (the one most buttons and labels use), not the default
            var counts = new Dictionary<TMP_FontAsset, int>();
            foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.font == null || t.transform.root == transform || t.font.name.StartsWith("LiberationSans")) continue;
                counts.TryGetValue(t.font, out int n); counts[t.font] = n + 1;
            }
            int best = 0;
            foreach (var kv in counts) if (kv.Value > best) { best = kv.Value; font = kv.Key; }
        }
    }

    void SetTile(Image img, Color c)
    {
        img.color = c;
        if (tile != null) { img.sprite = tile; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.125f; }
    }

    void Text3(RectTransform parent, string s, float size, Color c, Vector2 pos, float width)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = s; t.richText = true; t.color = c; t.raycastTarget = false;
        t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * 0.6f; t.fontSize = size;
        t.alignment = TextAlignmentOptions.MidlineLeft; t.textWrappingMode = TextWrappingModes.NoWrap;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(width, size * 1.3f);
    }

    static RectTransform NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

    // the gold medal from Sprites/UI/icon_medal_gold.png, drawn in code so it works on every screen
    static Sprite MakeMedal()
    {
        string[] rows = {
            "...aa.aa...", "...aa.aa...", "...aa.aa...", "...aa.aa...", "...bbbbb...",
            "..bcccccb..", ".bccdccccb.", ".bcccccccb.", ".beeeeeeeb.", ".beeeeeeeb.",
            ".beeeeeeeb.", "..beeeeeb..", "...bbbbb...",
        };
        var pal = new Dictionary<char, Color32> {
            { 'a', new Color32(226, 58, 78, 255) }, { 'b', new Color32(26, 28, 46, 255) },
            { 'c', new Color32(255, 226, 122, 255) }, { 'd', new Color32(255, 255, 255, 255) },
            { 'e', new Color32(217, 162, 30, 255) },
        };
        var tex = new Texture2D(11, 13, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < 13; y++)
            for (int x = 0; x < 11; x++)
            {
                char ch = rows[12 - y][x];
                tex.SetPixel(x, y, pal.TryGetValue(ch, out var c) ? (Color)c : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 11, 13), new Vector2(0.5f, 0.5f), 1f);
    }

    // soft gold rays (pixel-stepped), like the trick burst
    static Sprite MakeRays()
    {
        const int N = 64, R = 12;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        float c = (N - 1) / 2f;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = x - c, dy = y - c, r = Mathf.Sqrt(dx * dx + dy * dy) / c;
                int ray = Mathf.FloorToInt((Mathf.Atan2(dy, dx) + Mathf.PI) / (2f * Mathf.PI / R)) % R;
                float a = Mathf.Floor(Mathf.Clamp01(1f - r) * 4f) / 4f * (ray % 2 == 0 ? 0.55f : 0f);
                tex.SetPixel(x, y, new Color(1f, 0.8f, 0.25f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 4f);
    }
}
