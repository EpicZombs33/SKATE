using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Plays background music on the main menu. The real SoundManager only exists once
/// the Game scene has loaded, so the first menu visit used to be silent. This creates
/// itself automatically (no scene setup), plays Resources/Music/MenuMusic, follows the
/// Music volume setting, and steps aside as soon as SoundManager is around.
/// </summary>
public class MenuMusic : MonoBehaviour
{
    static MenuMusic instance;
    AudioSource source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Boot();
    }

    // Coming back to the menu after a match: if the game's SoundManager didn't survive
    // the scene change, start the menu music again.
    static void OnSceneLoaded(Scene s, LoadSceneMode m) => Boot();

    static void Boot()
    {
        if (instance != null || SoundManager.Instance != null) return;
        AudioClip clip = Resources.Load<AudioClip>("Music/MenuMusic");
        if (clip == null) return;

        var go = new GameObject("MenuMusic");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MenuMusic>();
        instance.source = go.AddComponent<AudioSource>();
        instance.source.clip = clip;
        instance.source.loop = true;
        instance.source.playOnAwake = false;
        instance.source.volume = SoundManager.GetMusicVolume();
        if (instance.source.volume > 0f) instance.source.Play();
    }

    void Update()
    {
        // SoundManager (Game scene) handles music from here on, and it persists
        // back to the menu, so this one is no longer needed.
        if (SoundManager.Instance != null)
        {
            source.Stop();
            instance = null;
            Destroy(gameObject);
            return;
        }

        float v = SoundManager.GetMusicVolume();   // live with the Settings slider
        source.volume = v;
        if (v > 0f && !source.isPlaying) source.Play();
        else if (v <= 0f && source.isPlaying) source.Stop();
    }
}
