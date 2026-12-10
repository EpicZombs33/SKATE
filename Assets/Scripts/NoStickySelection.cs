using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Fixes cards (and other buttons) sometimes looking "stuck clicked."
///
/// Unity's UI Buttons use a ColorTint transition with separate Normal/Highlighted/
/// Pressed/Selected colors. On a touchscreen, tapping a button leaves it as the
/// EventSystem's "currentSelectedGameObject" -- there's no mouse to move away and
/// clear that focus like on desktop -- so the button keeps rendering its (dimmer)
/// Selected tint indefinitely, until some other selectable happens to steal focus.
/// This game has no controller/keyboard navigation, so nothing needs that lingering
/// selection. Clearing it every frame makes every button cleanly return to its
/// Normal color the instant it's released.
/// </summary>
public class NoStickySelection : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("NoStickySelection");
        DontDestroyOnLoad(go);
        go.AddComponent<NoStickySelection>();
    }

    void LateUpdate()
    {
        var es = EventSystem.current;
        if (es == null || es.currentSelectedGameObject == null) return;
        // A text box (the Profile name box) has to stay selected so you can type in it.
        if (es.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>() != null) return;
        es.SetSelectedGameObject(null);
    }
}
