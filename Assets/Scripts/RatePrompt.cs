using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// "Enjoying SKATE?" pop-up. After the player's 3rd win it shows the next time they land on
/// the main menu: RATE IT opens SKATE's Play Store page, LATER asks once more 5 wins later.
/// Never asks again after RATE IT or the second ask. Never offers anything for a rating.
/// </summary>
public class RatePrompt : MonoBehaviour
{
    const string KeyWins = "rate_wins", KeyNextAsk = "rate_next", KeyDone = "rate_done", KeyPending = "rate_pending";
    const int FirstAsk = 3, AskAgainAfter = 5;

    /// <summary>Call when the human wins a match.</summary>
    public static void OnWin()
    {
        if (PlayerPrefs.GetInt(KeyDone, 0) == 1) return;
        int w = PlayerPrefs.GetInt(KeyWins, 0) + 1;
        PlayerPrefs.SetInt(KeyWins, w);
        if (w >= PlayerPrefs.GetInt(KeyNextAsk, FirstAsk)) PlayerPrefs.SetInt(KeyPending, 1);
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name != "MainMenu") return;
        if (PlayerPrefs.GetInt(KeyPending, 0) != 1 || PlayerPrefs.GetInt(KeyDone, 0) == 1) return;
        if (FindAnyObjectByType<RatePrompt>() != null) return;
        new GameObject("RatePrompt").AddComponent<RatePrompt>();
    }

    static readonly Color Slate = new Color(0.15f, 0.16f, 0.22f);
    static readonly Color Gold  = new Color(1f, 0.80f, 0.20f);
    static readonly Color Green = new Color(0.20f, 0.55f, 0.25f);
    static readonly Color Grey  = new Color(0.23f, 0.24f, 0.31f);

    TMP_FontAsset font;
    GameObject canvasGo;
    float showAt;

    void Start()
    {
        var play = GameObject.Find("PlayButton");
        if (play != null) { var l = play.GetComponentInChildren<TMP_Text>(true); if (l != null) font = l.font; }
        showAt = Time.unscaledTime + 1.2f;          // let the menu settle first
    }

    void Update()
    {
        if (canvasGo != null || Time.unscaledTime < showAt) return;
        Build();
    }

    void Build()
    {
        canvasGo = new GameObject("RatePromptCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var c = canvasGo.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 440;                       // over the menu, under achievement toasts (450)
        var cs = canvasGo.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 1f;
        var root = (RectTransform)canvasGo.transform;

        var dim = Box(root, "Dim", new Color(0f, 0f, 0.02f, 0.75f));
        Stretch(dim, 0f);

        var frame = Box(root, "Frame", Gold);
        Center(frame, Vector2.zero, new Vector2(900f, 460f));
        var inner = Box(frame, "Inner", Slate);
        Stretch(inner, 8f);

        var title = Label(inner, "ENJOYING SKATE?", 60, Gold);
        Center(title.rectTransform, new Vector2(0f, 140f), new Vector2(820f, 80f));
        var body = Label(inner, "A quick rating on Google Play really helps\na small indie game get found.", 32, Color.white);
        Center(body.rectTransform, new Vector2(0f, 30f), new Vector2(820f, 110f));

        MakeBtn(inner, "RATE IT", Green, new Vector2(-190f, -130f), Rate);
        MakeBtn(inner, "LATER", Grey, new Vector2(190f, -130f), Later);
    }

    void Rate()
    {
        SoundManager.Instance?.PlayButtonClick();
        PlayerPrefs.SetInt(KeyDone, 1);
        PlayerPrefs.SetInt(KeyPending, 0);
        PlayerPrefs.Save();
        string id = Application.identifier;
#if UNITY_ANDROID && !UNITY_EDITOR
        Application.OpenURL("market://details?id=" + id);
#else
        Application.OpenURL("https://play.google.com/store/apps/details?id=" + id);
#endif
        Destroy(gameObject);
    }

    void Later()
    {
        SoundManager.Instance?.PlayButtonClick();
        bool askedBefore = PlayerPrefs.GetInt(KeyNextAsk, FirstAsk) > FirstAsk;
        if (askedBefore) PlayerPrefs.SetInt(KeyDone, 1);                    // asked twice: leave them be
        else PlayerPrefs.SetInt(KeyNextAsk, PlayerPrefs.GetInt(KeyWins, 0) + AskAgainAfter);
        PlayerPrefs.SetInt(KeyPending, 0);
        PlayerPrefs.Save();
        Destroy(gameObject);
    }

    // ── tiny builders ──
    static RectTransform Box(RectTransform parent, string name, Color col)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        go.GetComponent<Image>().color = col;
        return rt;
    }

    static void Stretch(RectTransform rt, float pad)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
    }

    static void Center(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    TMP_Text Label(RectTransform parent, string text, float size, Color col)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = col; t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        return t;
    }

    void MakeBtn(RectTransform parent, string text, Color col, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        var b = Box(parent, text + "Btn", col);
        Center(b, pos, new Vector2(320f, 100f));
        b.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(onClick);
        var l = Label(b, text, 40, Color.white);
        l.rectTransform.anchorMin = Vector2.zero; l.rectTransform.anchorMax = Vector2.one;
        l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero;
    }
}
