using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Add Board Layers
///
/// Adds two overlay Images (BoardLayer, WheelsLayer) to the TrickAnimPanel and
/// alongside the IdleSkater image.  Both layers sit BEHIND the character image
/// so the skater renders on top of the board.
///
/// After running this tool:
///   1. Let Unity recompile.
///   2. Export your board layer from Aseprite (board + trucks + wheels, character transparent):
///        → Resources/SkaterBoard/<trick>/   (e.g. SkaterBoard/ollie/, SkaterBoard/idle A/)
///        → Resources/SkaterWheels/<trick>/  (optional separate wheels layer)
///      Same 64x48 cell size as your character sheets. Slice in Unity.
///   3. DECK SKINS: the board art itself is the deck skin. Each deck design is a full
///      animated board set in its own subfolder:
///        → Resources/SkaterBoard/<trick>/            = the DEFAULT (Natural) deck
///        → Resources/SkaterBoard/neon_green/<trick>/ = the Neon Green deck
///        → Resources/SkaterBoard/skull/<trick>/      = the Skull deck   ...etc
///      Equip a deck in the shop → that deck's board plays for every trick.
///   4. Trucks / Wheels colors apply as tints at runtime — no extra art needed.
/// </summary>
public static class BoardLayerBuilder
{
    [MenuItem("Tools/Add Board Layers")]
    static void Build()
    {
        bool changed = false;

        // ── TrickAnimPanel ───────────────────────────────────────────────────
        TrickAnimationUI trickAnim = Object.FindFirstObjectByType<TrickAnimationUI>();
        if (trickAnim != null)
        {
            if (trickAnim.boardOverlayImage == null)
            {
                trickAnim.boardOverlayImage = AddOverlay(trickAnim.gameObject, "BoardLayer",
                    trickAnim.characterImage);
                Debug.Log("BoardLayerBuilder: added BoardLayer to TrickAnimPanel.");
            }
            if (trickAnim.wheelsOverlayImage == null)
            {
                trickAnim.wheelsOverlayImage = AddOverlay(trickAnim.gameObject, "WheelsLayer",
                    trickAnim.characterImage);
                Debug.Log("BoardLayerBuilder: added WheelsLayer to TrickAnimPanel.");
            }
            if (trickAnim.deckDesignImage == null)
            {
                // Deck design renders ON TOP of the character (the board), so add it last.
                trickAnim.deckDesignImage = AddOverlay(trickAnim.gameObject, "DeckDesignLayer", null);
                trickAnim.deckDesignImage.transform.SetAsLastSibling();
                Debug.Log("BoardLayerBuilder: added DeckDesignLayer to TrickAnimPanel.");
            }
            EditorUtility.SetDirty(trickAnim);
            changed = true;
        }
        else
        {
            Debug.LogWarning("BoardLayerBuilder: TrickAnimationUI not found in scene. " +
                             "Open the Game scene first.");
        }

        // ── IdleSkaterUI ─────────────────────────────────────────────────────
        IdleSkaterUI idleSkater = Object.FindFirstObjectByType<IdleSkaterUI>();
        if (idleSkater != null)
        {
            if (idleSkater.boardOverlayImage == null)
            {
                idleSkater.boardOverlayImage = AddSiblingOverlay(idleSkater.gameObject, "BoardLayer");
                Debug.Log("BoardLayerBuilder: added BoardLayer sibling to IdleSkater.");
            }
            if (idleSkater.wheelsOverlayImage == null)
            {
                idleSkater.wheelsOverlayImage = AddSiblingOverlay(idleSkater.gameObject, "WheelsLayer");
                Debug.Log("BoardLayerBuilder: added WheelsLayer sibling to IdleSkater.");
            }
            if (idleSkater.deckDesignImage == null)
            {
                idleSkater.deckDesignImage = AddSiblingOverlay(idleSkater.gameObject, "DeckDesignLayer");
                if (idleSkater.deckDesignImage != null)
                    idleSkater.deckDesignImage.transform.SetAsLastSibling();   // on top of the skater
                Debug.Log("BoardLayerBuilder: added DeckDesignLayer sibling to IdleSkater.");
            }
            EditorUtility.SetDirty(idleSkater);
            changed = true;
        }
        else
        {
            Debug.LogWarning("BoardLayerBuilder: IdleSkaterUI not found in scene.");
        }

        if (changed)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            Debug.Log("BoardLayerBuilder: Done. Save the scene, then drop your board sprites into " +
                      "Resources/SkaterBoard/<trick>/ and Resources/SkaterWheels/<trick>/");
        }
    }

    // Adds a child Image to the parent at the sibling index JUST BEFORE characterImage
    // so it renders behind the character.
    static Image AddOverlay(GameObject parent, string name, Image characterImage)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent.transform, false);

        // Stretch to fill the parent (same size as the character image)
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = obj.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget  = false;
        img.enabled        = false;   // hidden until board sprites are found

        // Position just before (below) the character image in the hierarchy
        if (characterImage != null)
            obj.transform.SetSiblingIndex(characterImage.transform.GetSiblingIndex());

        return img;
    }

    // Adds a sibling Image next to the IdleSkater (in the same parent).
    // Placed one index before the skater so it renders behind it.
    static Image AddSiblingOverlay(GameObject skaterObj, string name)
    {
        Transform parent = skaterObj.transform.parent;
        if (parent == null)
        {
            Debug.LogWarning("BoardLayerBuilder: IdleSkater has no parent — can't add sibling overlay.");
            return null;
        }

        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        // Match the skater's RectTransform size and position
        RectTransform skaterRT = skaterObj.GetComponent<RectTransform>();
        RectTransform rt       = obj.GetComponent<RectTransform>();
        rt.anchorMin        = skaterRT.anchorMin;
        rt.anchorMax        = skaterRT.anchorMax;
        rt.pivot            = skaterRT.pivot;
        rt.anchoredPosition = skaterRT.anchoredPosition;
        rt.sizeDelta        = skaterRT.sizeDelta;

        Image img = obj.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget  = false;
        img.enabled        = false;

        // Place just before the skater so it renders behind it
        obj.transform.SetSiblingIndex(skaterObj.transform.GetSiblingIndex());

        return img;
    }
}
