using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// A quiet skateboard-rolling loop under the music on the main menu (Resources/SFX/roll_loop),
/// like someone cruising by. Only on the menu, never during a match. Follows the Sound FX
/// volume from Settings, kept low so it sits under the music. Sets itself up.
/// </summary>
public class MenuAmbience : MonoBehaviour
{
    const string MenuScene = "MainMenu";
    const float Level = 0.22f;          // share of the Sound FX volume — a background texture, not a sound effect

    const bool On = false;              // set to true to bring the rolling back
    static MenuAmbience instance;
    AudioSource source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!On) return;                // turned off: didn't sound good under the music
        if (instance != null) return;
        AudioClip clip = Resources.Load<AudioClip>("SFX/roll_loop");
        if (clip == null) return;
        var go = new GameObject("MenuAmbience");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MenuAmbience>();
        instance.source = go.AddComponent<AudioSource>();
        instance.source.clip = clip;
        instance.source.loop = true;
        instance.source.playOnAwake = false;
        instance.source.spatialBlend = 0f;
    }

    void Update()
    {
        bool onMenu = SceneManager.GetActiveScene().name == MenuScene;
        float v = SoundManager.GetSfxVolume() * Level;
        source.volume = v;
        if (onMenu && v > 0f) { if (!source.isPlaying) source.Play(); }
        else if (source.isPlaying) source.Stop();
    }
}
