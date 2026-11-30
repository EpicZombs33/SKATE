using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Browsable achievements gallery. Builds one row per achievement from
/// AchievementManager.All, styled by locked/unlocked state. Rebuilds every time
/// it's opened so newly-earned achievements show up.
///
/// SCENE SETUP:
///   1. Build a panel (e.g. "AchievementsPanel") in your Canvas — full screen or a
///      large centered window with a dark background. Add a Close (X) button.
///   2. Inside it add a Unity "Scroll View". On its "Content" object add a
///      Vertical Layout Group + Content Size Fitter (Vertical Fit = Preferred Size)
///      so rows stack and scroll.
///   3. Make a row prefab with three TMP texts named exactly "Title", "Desc", "Status"
///      (a Horizontal/Vertical Layout Group on the row keeps them tidy). It can be a
///      prefab asset OR a disabled child in the scene — assign it to "entryPrefab".
///   4. Attach this script (anywhere, e.g. on the panel) and wire:
///        panel          -> the AchievementsPanel object
///        contentParent  -> the Scroll View's Content object
///        entryPrefab    -> your row prefab
///        headerText     -> (optional) a TMP text for "12 / 32 unlocked"
///   5. Add an "Achievements" button somewhere; set its OnClick -> AchievementListUI.Open.
///      Wire the Close button's OnClick -> AchievementListUI.Close.
/// </summary>
public class AchievementListUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The whole gallery panel — toggled on/off.")]
    public GameObject panel;
    [Tooltip("The Scroll View's Content object that rows are added to.")]
    public Transform contentParent;
    [Tooltip("Row prefab with child TMP texts named 'Title', 'Desc', 'Status'.")]
    public GameObject entryPrefab;
    [Tooltip("Optional header, e.g. '12 / 32 unlocked'.")]
    public TMP_Text headerText;
    [Tooltip("The 'Achievements' open button — auto-hidden while the panel is open.")]
    public GameObject openButton;

    [Header("Style")]
    public Color unlockedColor = new Color(1f, 0.84f, 0.30f);   // gold
    public Color lockedColor   = new Color(1f, 1f, 1f, 0.35f);  // dimmed

    void Awake()
    {
        // Start hidden
        if (panel != null) panel.SetActive(false);
    }

    public void Open()
    {
        // Activate the panel BEFORE building so layout/scroll rebuild on live objects.
        if (panel != null)
        {
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();   // render above the in-game power-up bar, etc.
        }
        Build();
        if (openButton != null) openButton.SetActive(false);
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        if (openButton != null) openButton.SetActive(true);
    }

    public void Toggle()
    {
        if (panel != null && panel.activeSelf) Close();
        else Open();
    }

    void Build()
    {
        if (contentParent == null || entryPrefab == null) return;

        // The template must never render and must never be destroyed — we clone it
        // every time the panel opens.
        entryPrefab.SetActive(false);

        // Clear rows from a previous open, but KEEP the template itself.
        for (int i = contentParent.childCount - 1; i >= 0; i--)
        {
            GameObject child = contentParent.GetChild(i).gameObject;
            if (child == entryPrefab) continue;
            Destroy(child);
        }

        int unlocked = 0;
        foreach (var def in AchievementManager.All)
        {
            bool got = AchievementManager.IsUnlocked(def.id);
            if (got) unlocked++;

            GameObject row = Instantiate(entryPrefab, contentParent);
            row.SetActive(true);

            SetChild(row, "Title",  def.title, got);
            SetChild(row, "Desc",   def.desc,  got);
            SetChild(row, "Status", got ? "UNLOCKED" : "LOCKED", got);
        }

        if (headerText != null)
            headerText.text = unlocked + " / " + AchievementManager.All.Length + " unlocked";

        // Force the scroll content to recompute its height so the rows are visible.
        if (contentParent is RectTransform crt)
            LayoutRebuilder.ForceRebuildLayoutImmediate(crt);
    }

    void SetChild(GameObject row, string childName, string text, bool unlocked)
    {
        Transform t = row.transform.Find(childName);
        if (t == null) return;
        TMP_Text tmp = t.GetComponent<TMP_Text>();
        if (tmp == null) return;
        tmp.text  = text;
        tmp.color = unlocked ? unlockedColor : lockedColor;
    }
}
