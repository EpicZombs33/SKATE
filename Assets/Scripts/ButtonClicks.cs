using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

/// <summary>
/// Every button in the game makes the skateboard-wheel click (Resources/SFX/ui_click), in the menu
/// too (the menu has no SoundManager). Finds buttons by itself, including ones built in code
/// later, so nothing needs wiring. Follows the Sound FX volume from Settings.
/// Cards in your hand are left out: they're dragged, not clicked.
/// </summary>
public class ButtonClicks : MonoBehaviour
{
    public static bool Active { get; private set; }

    static ButtonClicks instance;
    AudioSource source;
    AudioClip click;
    float nextScan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("ButtonClicks");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ButtonClicks>();
    }

    void Awake()
    {
        click = Resources.Load<AudioClip>("SFX/ui_click");
        if (click == null) { Destroy(gameObject); return; }      // no clip: leave the old click sounds alone
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        Active = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) Active = false;
    }

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        nextScan = 0f;
    }

    // Look for new buttons now and then (menus and popups build some of theirs in code).
    void Update()
    {
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 0.75f;
        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (b == null || b.GetComponent<ButtonClickSound>() != null) continue;
            if (b.GetComponentInParent<CardDisplay>(true) != null) continue;
            // A component that hears the tap itself, so it keeps working even when a script
            // replaces the button's onClick later (several menus do that).
            b.gameObject.AddComponent<ButtonClickSound>();
        }
    }

    public static void PlayClick() { if (instance != null) instance.Play(); }

    void Play()
    {
        if (source == null || click == null) return;
        float v = SoundManager.GetSfxVolume();
        if (v <= 0f) return;
        source.pitch = 1f + Random.Range(-0.05f, 0.05f);
        source.PlayOneShot(click, v);
    }
}
