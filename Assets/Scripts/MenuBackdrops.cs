using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Puts the main menu's asphalt behind every full-screen menu panel that is just a plain solid dark
/// color (Profile, Shop, Credits, Achievements...), so those screens match the main menu instead of
/// looking like empty black boxes. Main menu scene only. Leaves alone: anything with its own picture,
/// see-through dimmers behind popups, and everything inside Ollie Run.
/// Panels built later (Profile, Tour...) are picked up too: it re-checks twice a second.
/// </summary>
public class MenuBackdrops : MonoBehaviour
{
    const string MenuScene = "MainMenu";
    static readonly Color Tint = Color.white;   // same brightness as the main menu (0.62 made the dark asphalt look black)
    Sprite asphalt;
    float next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name != MenuScene) return;
        if (FindAnyObjectByType<MenuBackdrops>() != null) return;
        new GameObject("MenuBackdrops").AddComponent<MenuBackdrops>();
    }

    // The menu screens built into the MainMenu scene. These get the asphalt by name, no guessing.
    static readonly string[] Named = { "ShopPanel", "HowToPlayPanel", "DailyPanel", "SettingsPanel", "CreditsPanel",
                                       "TokenStorePanel", "AchievementsPanel", "LootBoxPanel", "DifficultyPanel" };

    void Awake()
    {
        asphalt = Resources.Load<Sprite>("UI/menu_asphalt");
        if (asphalt == null) { Debug.LogWarning("MenuBackdrops: Resources/UI/menu_asphalt not found"); return; }
        int n = 0;
        foreach (Image img in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (System.Array.IndexOf(Named, img.gameObject.name) >= 0) { Apply(img); n++; }
        Debug.Log("MenuBackdrops: asphalt on " + n + " named menu screens");
    }

    void Apply(Image img)
    {
        img.enabled = true;          // some panels had their own Image switched off (only the framed child drew)
        img.sprite = asphalt;
        img.type = Image.Type.Simple;
        img.preserveAspect = false;
        img.color = Tint;
        // Most menu panels have a full-screen framed "Safe" child (gold border + dark fill) on top,
        // which hid the asphalt completely. Keep its border, drop its dark middle.
        foreach (Transform ch in img.transform)
        {
            var ci = ch.GetComponent<Image>();
            if (ci == null || ci.type != Image.Type.Sliced) continue;
            var crt = ci.rectTransform;
            if (crt.anchorMin == Vector2.zero && crt.anchorMax == Vector2.one) ci.fillCenter = false;
        }
    }

    void Update()
    {
        if (asphalt == null || Time.unscaledTime < next) return;
        next = Time.unscaledTime + 0.5f;
        foreach (Image img in FindObjectsByType<Image>(FindObjectsSortMode.None))
        {
            if (!img.isActiveAndEnabled || img.sprite != null) continue;
            Color c = img.color;
            if (c.a < 0.9f) continue;                                          // see-through popup dimmers stay as they are
            if (0.299f * c.r + 0.587f * c.g + 0.114f * c.b > 0.13f) continue;   // only the near-black screens
            var rt = img.rectTransform;
            if (rt.anchorMin != Vector2.zero || rt.anchorMax != Vector2.one) continue;   // full-screen panels only
            if (rt.offsetMin.sqrMagnitude > 4f || rt.offsetMax.sqrMagnitude > 4f) continue;
            Canvas cv = img.canvas;
            if (cv == null) continue;
            var cvRt = cv.rootCanvas.transform as RectTransform;
            var r = rt.rect; var cr = cvRt.rect;
            if (r.width < cr.width * 0.95f || r.height < cr.height * 0.95f) continue;      // must cover the whole screen
            if (img.GetComponentInParent<OllieRun>(true) != null) continue;               // Ollie Run has its own art
            Apply(img);
            Debug.Log("MenuBackdrops: asphalt behind " + img.name);
        }
    }
}
