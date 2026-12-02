using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Beta tester FEEDBACK button. Shows on every screen (main menu, game, every panel),
/// always on top and inside the safe area. Builds itself when the game starts,
/// so there is nothing to set up in any scene.
///
/// Tapping it opens the tester's email app with a message to you that already has
/// the game version and phone model filled in. If you make a Google Form later,
/// paste its link into FormUrl and the button opens the form instead.
///
/// Turn it off for the real launch by setting ShowButton to false.
/// </summary>
public class BetaFeedbackButton : MonoBehaviour
{
    public const bool ShowButton = true;                      // false for the public launch
    public const string Email = "durfeesgamingdev@gmail.com";
    public const string FormUrl = "";                         // optional Google Form link
    public const bool FloatingButton = false;                 // old code-made button (replaced by the scene button)

    static BetaFeedbackButton instance;
    RectTransform safe, button;
    Rect lastSafe;
    Vector2Int lastRes;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!ShowButton || instance != null) return;
        var go = new GameObject("BetaFeedbackButton");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<BetaFeedbackButton>();
        instance.Build();
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        safe = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>();
        safe.SetParent(transform, false);

        // The FEEDBACK button now lives in each scene (Tools > Feedback Button - Add To This Scene),
        // so it shows from the very first frame like the other buttons. This object still sends
        // the email (OpenFeedback) and holds the +1000 DEV button in Development Builds.
        if (FloatingButton)
            button = MakeButton(safe, "FEEDBACK", new Color(0.23f, 0.24f, 0.31f), Open);
        ApplySafeArea();
        HideForNewScreen();
        Place(SceneManager.GetActiveScene());
        SceneManager.sceneLoaded += (s, m) => { HideForNewScreen(); Place(s); StyleFont(); };
        StyleFont();
    }

    RectTransform helpButton;   // the "?" How To Play button on the main menu

    void Update()
    {
        if (Screen.safeArea != lastSafe || Screen.width != lastRes.x || Screen.height != lastRes.y)
            ApplySafeArea();
    }

    // Main menu: sit just to the right of the "?" button, centered on it.
    float coverCheck; bool helpCovered;

    // Is something (How to Play, Settings, Shop...) drawn on top of the "?" button?
    bool HelpCovered()
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null) return false;
        var c = new Vector3[4]; helpButton.GetWorldCorners(c);
        Canvas hc = helpButton.GetComponentInParent<Canvas>();
        Camera cam = (hc != null && hc.renderMode != RenderMode.ScreenSpaceOverlay) ? hc.worldCamera : null;
        var data = new UnityEngine.EventSystems.PointerEventData(es) { position = RectTransformUtility.WorldToScreenPoint(cam, (c[0] + c[2]) / 2f) };
        var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        es.RaycastAll(data, hits);
        foreach (var h in hits)
        {
            if (h.gameObject == null || h.gameObject.transform.IsChildOf(transform)) continue;   // ignore FEEDBACK itself
            return !h.gameObject.transform.IsChildOf(helpButton);                              // first thing hit isn't "?"
        }
        return false;
    }

    int hideFrames;

    // a new screen just loaded: stay hidden until it's in its final spot (no snapping)
    void HideForNewScreen()
    {
        hideFrames = 3;
        if (button != null) button.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (button == null) return;
        bool waiting = hideFrames > 0;
        if (waiting) hideFrames--;

        // In a game: hide while paused (pause menu, pop-ups) and on the results screen.
        if (SceneManager.GetActiveScene().name == "Game")
        {
            var gm = GameManager.Instance;
            bool hide = waiting || Time.timeScale == 0f || (gm != null && gm.gameOver);
            if (button.gameObject.activeSelf == hide) button.gameObject.SetActive(!hide);
            return;
        }

        if (helpButton == null || !helpButton.gameObject.activeInHierarchy)
        {
            if (button.gameObject.activeSelf == waiting) button.gameObject.SetActive(!waiting);
            return;
        }
        // Main menu: hide while a panel (Shop, How to Play, Settings...) covers the "?" button.
        PositionNextToHelp();          // placed first, then shown — so it never snaps
        helpCovered = HelpCovered();   // every frame, so it hides/shows the same moment a panel opens/closes
        bool hideMenu = waiting || helpCovered;
        if (button.gameObject.activeSelf == hideMenu) button.gameObject.SetActive(!hideMenu);
    }

    // Main menu: sit just to the right of the "?" button, same height, centered on it.
    void PositionNextToHelp()
    {
        var c = new Vector3[4];
        helpButton.GetWorldCorners(c);                   // 0 bottom-left, 2 top-right
        Canvas hc = helpButton.GetComponentInParent<Canvas>();
        Camera cam = (hc != null && hc.renderMode != RenderMode.ScreenSpaceOverlay) ? hc.worldCamera : null;
        Vector2 br = RectTransformUtility.WorldToScreenPoint(cam, c[3]);   // bottom-right
        Vector2 tr = RectTransformUtility.WorldToScreenPoint(cam, c[2]);   // top-right
        Vector2 mid = (br + tr) * 0.5f;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, br, null, out Vector2 lb) &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, tr, null, out Vector2 lt))
        {
            float h = Mathf.Round(lt.y - lb.y);                // same height as the "?" tile
            if (h > 20f) button.sizeDelta = new Vector2(Mathf.Round(h * 2.4f), h);
        }
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, mid, null, out Vector2 local))
        {
            button.anchorMin = button.anchorMax = new Vector2(0.5f, 0.5f);
            button.pivot = new Vector2(0, 0.5f);
            button.anchoredPosition = local + new Vector2(16, 0);
        }
    }

    void ApplySafeArea()
    {
        lastSafe = Screen.safeArea;
        lastRes = new Vector2Int(Screen.width, Screen.height);
        Rect s = Screen.safeArea;
        safe.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
        safe.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
        safe.offsetMin = safe.offsetMax = Vector2.zero;
    }

    // Game screen: right under the pause button (top left).
    // Main menu: next to the "?" button (see LateUpdate). Every other screen: bottom left corner.
    void Place(Scene s)
    {
        if (button == null) return;
        helpButton = null;
        if (s.name == "MainMenu")
        {
            var h = GameObject.Find("HowToPlayButton");
            if (h != null) helpButton = (RectTransform)h.transform;
        }
        bool game = s.name == "Game";
        Vector2 corner = game ? new Vector2(0, 1) : new Vector2(0, 0);
        button.anchorMin = button.anchorMax = button.pivot = corner;
        button.anchoredPosition = game ? new Vector2(16, -152) : new Vector2(16, 16);
    }

    void Open() => OpenFeedback();

    /// <summary>Opens the email app (or the Google Form) with the version and phone filled in.</summary>
    public static void OpenFeedback()
    {
        if (!string.IsNullOrEmpty(FormUrl)) { Application.OpenURL(FormUrl); return; }
        string subject = "SKATE Beta Feedback (v" + Application.version + ")";
        string body = "What happened / what you think:\n\n\n\n" +
                      "---\nGame version: " + Application.version +
                      "\nPhone: " + SystemInfo.deviceModel +
                      "\nAndroid: " + SystemInfo.operatingSystem +
                      "\nScreen: " + SceneManager.GetActiveScene().name;
        Application.OpenURL("mailto:" + Email +
                            "?subject=" + System.Uri.EscapeDataString(subject) +
                            "&body=" + System.Uri.EscapeDataString(body));
    }

    // ---------- shared helpers (also used by DevTokenButton) ----------

    public static RectTransform MakeButton(RectTransform parent, string label, Color color,
                                           UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.sizeDelta = new Vector2(200, 64);

        var img = go.GetComponent<Image>();
        img.color = color;
        Sprite tile = FindSprite("ui_tile_white");
        if (tile != null) { img.sprite = tile; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.25f; }
        go.GetComponent<Button>().onClick.AddListener(onClick);

        var t = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(rt, false);
        t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
        t.text = label;
        t.fontSize = 26;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return rt;
    }

    static Sprite FindSprite(string name)
    {
        foreach (var s in Resources.FindObjectsOfTypeAll<Sprite>())
            if (s != null && s.name == name) return s;
        return null;
    }

    // Use the same pixel font the rest of the game uses.
    // Copy the look of the big deck button labels (PLAY, SHOP, END TURN...):
    // same font, same bold style, same outline material, same size (34).
    public static void CopyGameFont(GameObject root)
    {
        string[] names = { "PLAY", "SHOP", "ACHIEVEMENTS", "END TURN", "RESUME", "PLAY AGAIN" };
        TMP_Text src = null;
        foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.transform.root == root.transform || t.font == null) continue;
            string txt = t.text.Trim().ToUpper();
            if (System.Array.IndexOf(names, txt) >= 0) { src = t; break; }
        }
        if (src == null) return;
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            t.font = src.font;
            t.fontSharedMaterial = src.fontSharedMaterial;
            t.fontStyle = src.fontStyle;
            t.enableAutoSizing = true;          // 34 like the deck labels, shrinks only if it can't fit
            t.fontSizeMax = 34; t.fontSizeMin = 20; t.fontSize = 34;
            t.margin = new Vector4(12, 0, 12, 0);
        }
    }

    // Use the same tile art as the game's square buttons (the "?" and pause tiles).
    public static void CopyTileArt(GameObject root)
    {
        Image src = null;
        foreach (var i in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (i.sprite != null && i.sprite.name == "ui_tile_white" && i.transform.root != root.transform) { src = i; break; }
        if (src == null) return;
        foreach (var b in root.GetComponentsInChildren<Button>(true))
        {
            var img = b.GetComponent<Image>();
            img.sprite = src.sprite; img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = src.pixelsPerUnitMultiplier;
        }
    }

    void StyleFont()
    {
        if (button == null) { CopyGameFont(gameObject); return; }
        CopyGameFont(gameObject);
        CopyTileArt(gameObject);
    }
}
