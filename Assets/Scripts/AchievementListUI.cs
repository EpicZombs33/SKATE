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

    [Header("Pixel Style (optional — set by Tools > Restyle Achievements)")]
    public Sprite medalUnlocked;
    public Sprite medalLocked;
    public Image  progressFill;          // Image Type = Filled, Horizontal
    public Color  rowUnlockedColor  = new Color(0.17f, 0.18f, 0.24f);
    public Color  rowLockedColor    = new Color(0.13f, 0.14f, 0.19f);
    public Color  tagUnlockedColor  = new Color(0.18f, 0.62f, 0.28f);
    public Color  tagLockedColor    = new Color(0.23f, 0.24f, 0.31f);

    [Header("Style")]
    public Color unlockedColor = new Color(1f, 0.84f, 0.30f);   // gold
    public Color lockedColor   = new Color(1f, 1f, 1f, 0.35f);  // dimmed

    float prevTimeScale = 1f;
    bool  pausedByMe;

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

        // Pause the game while browsing achievements (same as the Pause menu) — otherwise
        // the AI keeps taking its turns behind the panel while you're looking at it.
        if (Time.timeScale > 0f)
        {
            prevTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            pausedByMe = true;
        }
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        if (openButton != null) openButton.SetActive(true);

        if (pausedByMe)
        {
            Time.timeScale = prevTimeScale;
            pausedByMe = false;
        }
    }

    void OnDisable()
    {
        if (pausedByMe) { Time.timeScale = prevTimeScale; pausedByMe = false; }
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
            StyleRow(row, got);
            Sprite badge = Resources.Load<Sprite>("Badges/" + def.id + (got ? "" : "_locked"));   // per-achievement medal
            Transform medalT = row.transform.Find("Medal");
            if (badge != null && medalT != null)
            {
                Image mi = medalT.GetComponent<Image>();
                if (mi != null) { mi.sprite = badge; mi.preserveAspect = true; mi.color = Color.white; }
            }
        }

        if (headerText != null)
            headerText.text = unlocked + " / " + AchievementManager.All.Length + " unlocked";
        if (progressFill != null && AchievementManager.All.Length > 0)
            progressFill.fillAmount = (float)unlocked / AchievementManager.All.Length;

        // Force the scroll content to recompute its height so the rows are visible.
        if (contentParent is RectTransform crt)
            LayoutRebuilder.ForceRebuildLayoutImmediate(crt);
    }

    // Medal, row brightness and status tag color (only if those pieces exist).
    void StyleRow(GameObject row, bool unlocked)
    {
        Image bg = row.GetComponent<Image>();
        if (bg != null && medalUnlocked != null) bg.color = unlocked ? rowUnlockedColor : rowLockedColor;

        Transform medal = row.transform.Find("Medal");
        if (medal != null)
        {
            Image m = medal.GetComponent<Image>();
            if (m != null) m.sprite = unlocked ? medalUnlocked : medalLocked;
        }
        Transform tag = row.transform.Find("StatusTile");
        if (tag != null)
        {
            Image t = tag.GetComponent<Image>();
            if (t != null) t.color = unlocked ? tagUnlockedColor : tagLockedColor;
        }
        Transform status = row.transform.Find("StatusTile/Status");
        if (status != null)
        {
            TMP_Text st = status.GetComponent<TMP_Text>();
            if (st != null) { st.text = unlocked ? "UNLOCKED" : "LOCKED"; st.color = unlocked ? Color.white : new Color(0.75f, 0.77f, 0.83f); }
        }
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
