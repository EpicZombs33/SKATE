using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Makes the table feel alive:
///   • AI trash talk — speech bubbles next to the AI that just did something (random lines).
///   • Letter stamp — when anyone takes a letter it slams onto their plate with a shake.
///   • ON E! — anyone one letter from being out gets a pulsing red plate + "ON E!" tag.
/// Everything is built at runtime and found through LetterTrackerUI (the plates / letters),
/// so the only setup is Tools > Game Screen - 9 Table Juice (adds this + assigns the tile art).
/// Effects wait until a trick animation has finished so they're never hidden behind it.
/// </summary>
public class TableJuice : MonoBehaviour
{
    public static TableJuice Instance;
    public Sprite tile;                                   // ui_tile_white (sliced)
    [Range(0, 1)] public float trickTalkChance = 0.6f;    // not every trick gets a comment
    [Range(0, 1)] public float taunt = 0.4f;              // chance an AI teases you when you take a letter

    // ── the sayings ──────────────────────────────────────────────
    static readonly string[] TrickLines = { "Too easy!", "Clean!", "Watch this!", "Match THAT!", "Smooth!", "Feeling it!",
        "Your turn, pal", "Nailed it!", "Like butter!", "Did you see that?", "Easy money!", "Boom!", "Stomped it!",
        "Try and keep up!", "Textbook!", "Gnarly!", "Rad!", "No sweat!", "Steezy!", "Too smooth!" };
    static readonly string[] LetterLines = { "Ouch!", "No way!", "Lucky...", "That's not fair!", "Ugh!", "Next time!",
        "I slipped!", "Rigged!", "My bad", "Bail!", "Hmph.", "Not again!", "Wobbly...", "Didn't count!", "Oof!" };
    static readonly string[] BlockLines = { "Busted!", "Not so fast!", "Road closed!", "Detour!", "Nope!",
        "Hold up!", "Blocked!", "Sit this one out!" };
    static readonly string[] RecoverLines = { "Good as new!", "Patched up!", "Back in it!", "Shake it off!",
        "Feeling better!", "Can't stop me!" };
    static readonly string[] SpecialLines = { "Surprise!", "Plot twist!", "Heh heh.", "Didn't see that coming!", "Gotcha!" };
    static readonly string[] OutLines = { "GG...", "I'll be back!", "Good game!", "Rematch?", "Aw man!", "So close!" };
    static readonly string[] TauntLines = { "Ha! Nice try!", "Better luck next time!", "Hehe", "Too bad!", "Called it!",
        "Need a hand?", "Rookie move!", "Keep trying!" };
    static readonly string[] OnELines = { "One more...", "Gulp.", "Don't panic!", "Still in it!", "Pressure's on!" };

    int[] lastLetters;
    readonly Dictionary<int, GameObject> bubbles = new Dictionary<int, GameObject>();
    readonly Dictionary<int, GameObject> onE = new Dictionary<int, GameObject>();
    readonly Queue<IEnumerator> queue = new Queue<IEnumerator>();
    bool running;

    void Awake() { Instance = this; }

    // ── hooks ────────────────────────────────────────────────────
    /// <summary>Called by AIPlayer whenever an AI plays a card.</summary>
    public void OnAICard(Player ai, CardData card)
    {
        int i = Index(ai);
        if (i <= 0 || card == null) return;
        switch (card.cardType)
        {
            case CardType.Trick:    if (Random.value < trickTalkChance) Say(i, Pick(TrickLines)); break;
            case CardType.Obstacle: Say(i, Pick(BlockLines)); break;
            case CardType.Recovery: Say(i, Pick(RecoverLines)); break;
            default:                Say(i, Pick(SpecialLines)); break;
        }
    }

    void LateUpdate()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.players == null || gm.players.Count == 0) return;
        var ps = gm.players;
        if (lastLetters == null || lastLetters.Length != ps.Count)
        {
            lastLetters = new int[ps.Count];
            for (int i = 0; i < ps.Count; i++) lastLetters[i] = ps[i].lettersObtained.Count;
        }
        for (int i = 0; i < ps.Count; i++)
        {
            int n = ps[i].lettersObtained.Count;
            if (n > lastLetters[i])
            {
                string letter = "SKATE".Substring(Mathf.Clamp(n - 1, 0, 4), 1);
                Enqueue(StampRoutine(i, letter));
                if (ps[i].isEliminated) { if (i > 0) Say(i, Pick(OutLines)); }
                else if (i > 0) Say(i, n == 4 ? Pick(OnELines) : Pick(LetterLines));
                else if (Random.value < taunt) { int t = RandomAI(); if (t > 0) Say(t, Pick(TauntLines)); }
            }
            lastLetters[i] = n;
            bool showE = n == 4 && !ps[i].isEliminated && !gm.gameOver;
            SetOnE(i, showE);
        }
        PulseOnE();
        HighlightTurn(gm);
        UpdateShieldBadges(gm);
    }

    // ── whose turn ───────────────────────────────────────────────
    // Active AI: avatar ring turns orange and gently pulses. You: your plate glows gold.
    readonly Dictionary<int, Color> ringColor = new Dictionary<int, Color>();
    Color youPlateColor; bool haveYouColor;
    void HighlightTurn(GameManager gm)
    {
        int cur = gm.gameOver ? -1 : gm.players.IndexOf(gm.GetCurrentPlayer());
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
        for (int i = 0; i < gm.players.Count; i++)
        {
            var ring = AvatarOf(i);
            var img = ring != null ? ring.GetComponent<Image>() : null;
            if (img == null) continue;
            if (!ringColor.ContainsKey(i)) ringColor[i] = img.color;
            bool on = i == cur;
            Color hot = i == 0
                ? Color.Lerp(new Color(0.90f, 0.66f, 0.12f), new Color(1f, 0.88f, 0.40f), pulse)    // you: gold
                : Color.Lerp(new Color(0.95f, 0.45f, 0.10f), new Color(1f, 0.75f, 0.30f), pulse);   // AI: orange
            img.color = on ? hot : ringColor[i];
            ring.localScale = Vector3.one * (on ? 1f + 0.06f * pulse : 1f);
        }
        var you = LettersOf(0);
        var plate = you != null ? you.transform.parent.GetComponent<Image>() : null;
        if (plate != null)
        {
            if (!haveYouColor) { youPlateColor = plate.color; haveYouColor = true; }
            plate.color = cur == 0 ? Color.Lerp(youPlateColor, new Color(0.45f, 0.34f, 0.08f), 0.35f + 0.4f * pulse) : youPlateColor;
        }
    }

    // ── "..." thinking bubble while an AI decides ────────────────
    readonly Dictionary<int, GameObject> thinking = new Dictionary<int, GameObject>();
    public void Thinking(Player ai, bool on)
    {
        int i = Index(ai);
        if (i <= 0) return;
        if (thinking.TryGetValue(i, out var old) && old != null) Destroy(old);
        thinking.Remove(i);
        if (on) StartCoroutine(ThinkRoutine(i));
    }

    IEnumerator ThinkRoutine(int i)
    {
        GameObject go = BubbleAt(i, "...", 90);
        if (go == null) yield break;
        thinking[i] = go;
        var txt = go.GetComponentInChildren<TMP_Text>();
        string[] dots = { ".", "..", "..." };
        int k = 0;
        while (go != null)
        {
            if (txt != null) txt.text = dots[k++ % 3];
            float t = 0; while (t < 0.3f && go != null) { t += Time.unscaledDeltaTime; yield return null; }
        }
    }

    // ── speech bubbles ───────────────────────────────────────────
    // ── power-up used: its shop card pops up over the player's seat, then shrinks into their ring ──
    public void PowerUpPop(int playerIndex, string id, string label)
    {
        StartCoroutine(PowerUpPopRoutine(playerIndex, id, label));
    }

    IEnumerator PowerUpPopRoutine(int i, string id, string label)
    {
        RectTransform ring = AvatarOf(i);
        if (ring == null) yield break;
        Sprite art = Resources.Load<Sprite>("ShopPreviews/" + id);
        Vector3 local = transform.InverseTransformPoint(ring.position);
        // pop toward the middle of the screen so it never goes off an edge
        Vector2 at = new Vector2(local.x * 0.75f, Mathf.Clamp(local.y + 150f, -260f, 260f));

        var root = new GameObject("PowerUpPop", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        var rrt = (RectTransform)root.transform; rrt.anchoredPosition = at; rrt.localPosition = new Vector3(at.x, at.y, 0);

        // gold glow square behind the card (pixel tile), slowly spinning
        var glow = new GameObject("Glow", typeof(RectTransform), typeof(Image));
        glow.transform.SetParent(root.transform, false);
        var gi = glow.GetComponent<Image>(); gi.sprite = tile; gi.type = Image.Type.Sliced; gi.pixelsPerUnitMultiplier = 0.125f;
        gi.color = new Color(1f, 0.78f, 0.2f, 0.55f); gi.raycastTarget = false;
        ((RectTransform)glow.transform).sizeDelta = new Vector2(230, 230);

        var card = new GameObject("Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(root.transform, false);
        var ci = card.GetComponent<Image>(); ci.sprite = art; ci.preserveAspect = true; ci.raycastTarget = false;
        if (art == null) ci.color = new Color(0.23f, 0.24f, 0.32f);
        ((RectTransform)card.transform).sizeDelta = new Vector2(150, 210);

        var txt = MakeText(root.transform, label, 40, new Color(1f, 0.8f, 0.16f));
        txt.outlineWidth = 0.25f; txt.outlineColor = new Color32(20, 20, 30, 255);
        var trt = txt.rectTransform; trt.sizeDelta = new Vector2(520, 60); trt.anchoredPosition = new Vector2(0, -140);

        // pop in (overshoot), hold, then shrink into the ring
        float t = 0f;
        while (t < 0.22f) { t += Time.unscaledDeltaTime; float k = Mathf.Clamp01(t / 0.22f);
            rrt.localScale = Vector3.one * (k < 0.7f ? Mathf.Lerp(0.2f, 1.2f, k / 0.7f) : Mathf.Lerp(1.2f, 1f, (k - 0.7f) / 0.3f));
            glow.transform.Rotate(0, 0, 90f * Time.unscaledDeltaTime); yield return null; }
        t = 0f;
        while (t < 1.0f) { t += Time.unscaledDeltaTime; glow.transform.Rotate(0, 0, 90f * Time.unscaledDeltaTime); yield return null; }
        Vector3 start = rrt.localPosition, end = transform.InverseTransformPoint(ring.position);
        t = 0f;
        while (t < 0.3f && root != null) { t += Time.unscaledDeltaTime; float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.3f));
            rrt.localPosition = Vector3.Lerp(start, end, k); rrt.localScale = Vector3.one * Mathf.Lerp(1f, 0.15f, k);
            txt.alpha = 1f - k; yield return null; }
        if (root != null) Destroy(root);
    }

    // ── shield badge on the ring while a Letter Shield is up ──
    readonly Dictionary<int, GameObject> shieldBadges = new Dictionary<int, GameObject>();
    void UpdateShieldBadges(GameManager gm)
    {
        for (int i = 0; i < gm.players.Count; i++)
        {
            bool on = gm.players[i].shieldCharges > 0 && !gm.players[i].isEliminated;
            shieldBadges.TryGetValue(i, out var b);
            if (on && b == null)
            {
                RectTransform ring = AvatarOf(i);
                if (ring == null) continue;
                b = new GameObject("ShieldBadge", typeof(RectTransform), typeof(Image));
                b.transform.SetParent(ring, false);
                var img = b.GetComponent<Image>(); img.sprite = Resources.Load<Sprite>("ShopPreviews/pu_shield");
                img.preserveAspect = true; img.raycastTarget = false;
                var rt = (RectTransform)b.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);                     // top-left of the ring
                rt.sizeDelta = new Vector2(60, 84); rt.anchoredPosition = new Vector2(10, -16);
                shieldBadges[i] = b;
            }
            else if (!on && b != null) { Destroy(b); shieldBadges.Remove(i); }
            if (b != null) b.transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f));   // gentle pulse
        }
    }

    public void Say(int playerIndex, string line) => Enqueue(SayRoutine(playerIndex, line, 1.8f));
    public void SayFor(int playerIndex, string line, float hold) => Enqueue(SayRoutine(playerIndex, line, hold));

    IEnumerator SayRoutine(int i, string line, float hold)
    {
        if (thinking.TryGetValue(i, out var th) && th != null) { Destroy(th); thinking.Remove(i); }
        if (bubbles.TryGetValue(i, out var old) && old != null) Destroy(old);
        GameObject go = BubbleAt(i, line, 0);
        if (go == null) yield break;
        bubbles[i] = go;
        var rt = (RectTransform)go.transform;

        // pop in, hold, fade out
        yield return Scale(rt, 0f, 1f, 0.12f);
        float t = 0; while (t < hold && go != null) { t += Time.unscaledDeltaTime; yield return null; }
        yield return Fade(go, 0.25f);
        if (go != null) Destroy(go);
    }

    // A white speech bubble beside AI i's avatar (minWidth keeps the "..." bubble steady).
    GameObject BubbleAt(int i, string line, float minWidth)
    {
        RectTransform ring = AvatarOf(i);
        if (ring == null) return null;
        var go = new GameObject("Bubble", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var img = go.GetComponent<Image>();
        img.sprite = tile; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.125f;
        img.color = Color.white; img.raycastTarget = false;
        var txt = MakeText(go.transform, line, 26, new Color(0.10f, 0.11f, 0.18f));
        Vector2 pref = txt.GetPreferredValues(line);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(Mathf.Max(minWidth, pref.x + 40), 64);
        Vector3 local = transform.InverseTransformPoint(ring.position);
        float side = local.x > 0 ? -1 : 1;                        // seats on the right talk to the left
        float half = ring.rect.width * 0.5f;
        if (i == 1) { side = 1; half = ring.rect.width * 0.5f + 360; }   // top seat: past its letters plate
        rt.pivot = new Vector2(side > 0 ? 0 : 1, 0.5f);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(local.x + side * (half + 12), local.y + 24);
        return go;
    }

    // ── letter stamp ─────────────────────────────────────────────
    IEnumerator StampRoutine(int i, string letter)
    {
        TMP_Text letters = LettersOf(i);
        if (letters == null) yield break;
        var plate = letters.transform.parent as RectTransform;

        var go = new GameObject("Stamp", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var img = go.GetComponent<Image>();
        img.sprite = tile; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.125f;
        img.color = new Color(0.89f, 0.23f, 0.31f); img.raycastTarget = false;
        MakeText(go.transform, letter, 72, Color.white);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(88, 96);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = transform.InverseTransformPoint(letters.transform.position);
        rt.localRotation = Quaternion.Euler(0, 0, Random.Range(-10f, 10f));

        SoundManager.Instance?.PlayCardPlayed();
        yield return Scale(rt, 2.4f, 1f, 0.14f);                 // slam
        if (plate != null) StartCoroutine(Shake(plate, 10f, 0.25f));
        float t = 0; while (t < 0.55f) { t += Time.unscaledDeltaTime; yield return null; }
        yield return Fade(go, 0.3f);
        Destroy(go);
    }

    // ── ON E! warning ────────────────────────────────────────────
    void SetOnE(int i, bool on)
    {
        onE.TryGetValue(i, out var existing);
        if (!on) { if (existing != null) { Destroy(existing); onE.Remove(i); } return; }
        if (existing != null) return;
        TMP_Text letters = LettersOf(i);
        var plate = letters != null ? letters.transform.parent as RectTransform : null;
        if (plate == null) return;

        // red glow behind the plate
        var glow = new GameObject("OnEGlow", typeof(RectTransform), typeof(Image));
        glow.transform.SetParent(plate, false);
        glow.transform.SetAsFirstSibling();
        var grt = (RectTransform)glow.transform;
        grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one;
        grt.offsetMin = new Vector2(-16, -16); grt.offsetMax = new Vector2(16, 16);
        var gi = glow.GetComponent<Image>();
        gi.sprite = tile; gi.type = Image.Type.Sliced; gi.pixelsPerUnitMultiplier = 0.125f;
        gi.color = new Color(0.89f, 0.23f, 0.31f, 0.5f); gi.raycastTarget = false;
        // the plate image draws over its own children, so lift the glow behind the plate instead
        glow.transform.SetParent(plate.parent, true);
        glow.transform.SetSiblingIndex(plate.GetSiblingIndex());

        // "ON E!" tag above the plate
        var tag = new GameObject("OnETag", typeof(RectTransform), typeof(Image));
        tag.transform.SetParent(glow.transform, false);
        var trt = (RectTransform)tag.transform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1); trt.pivot = new Vector2(0.5f, 0);
        trt.sizeDelta = new Vector2(140, 52); trt.anchoredPosition = new Vector2(0, -8);
        var ti = tag.GetComponent<Image>();
        ti.sprite = tile; ti.type = Image.Type.Sliced; ti.pixelsPerUnitMultiplier = 0.125f;
        ti.color = new Color(0.89f, 0.23f, 0.31f); ti.raycastTarget = false;
        MakeText(tag.transform, "ON E!", 28, Color.white);
        onE[i] = glow;
    }

    void PulseOnE()
    {
        float a = 0.35f + 0.3f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f));
        foreach (var kv in onE)
            if (kv.Value != null) { var im = kv.Value.GetComponent<Image>(); var c = im.color; c.a = a; im.color = c; }
    }

    // ── helpers ──────────────────────────────────────────────────
    void Enqueue(IEnumerator r) { queue.Enqueue(r); if (!running) StartCoroutine(RunQueue()); }

    IEnumerator RunQueue()
    {
        running = true;
        while (queue.Count > 0)
        {
            // never under a trick animation
            while (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying) yield return null;
            StartCoroutine(queue.Dequeue());
            yield return null;
        }
        running = false;
    }

    TMP_Text MakeText(Transform parent, string s, float size, Color c)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(0, 6); rt.offsetMax = Vector2.zero;
        var t = go.GetComponent<TextMeshProUGUI>();
        var src = LetterTrackerUI.Instance != null ? LetterTrackerUI.Instance.ai1LettersText : null;
        if (src != null) t.font = src.font;
        t.text = s; t.fontSize = size; t.enableAutoSizing = false; t.color = c;
        t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
        t.fontStyle = FontStyles.Bold; t.raycastTarget = false;
        return t;
    }

    IEnumerator Scale(RectTransform rt, float from, float to, float time)
    {
        float t = 0;
        while (t < time && rt != null) { t += Time.unscaledDeltaTime; rt.localScale = Vector3.one * Mathf.Lerp(from, to, t / time); yield return null; }
        if (rt != null) rt.localScale = Vector3.one * to;
    }

    IEnumerator Fade(GameObject go, float time)
    {
        if (go == null) yield break;
        var cg = go.AddComponent<CanvasGroup>();
        float t = 0;
        while (t < time && go != null) { t += Time.unscaledDeltaTime; cg.alpha = 1 - t / time; yield return null; }
    }

    IEnumerator Shake(RectTransform rt, float amount, float time)
    {
        Vector2 start = rt.anchoredPosition; float t = 0;
        while (t < time && rt != null) { t += Time.unscaledDeltaTime; rt.anchoredPosition = start + Random.insideUnitCircle * amount * (1 - t / time); yield return null; }
        if (rt != null) rt.anchoredPosition = start;
    }

    TMP_Text LettersOf(int i)
    {
        var lt = LetterTrackerUI.Instance;
        if (lt == null) return null;
        switch (i) { case 0: return lt.playerLettersText; case 1: return lt.ai1LettersText; case 2: return lt.ai2LettersText; case 3: return lt.ai3LettersText; }
        return null;
    }

    RectTransform AvatarOf(int i)
    {
        if (i < 0) return null;
        if (i == 0)   // your seat: Face -> FaceMask -> Ring
        {
            var lt = LetterTrackerUI.Instance;
            var face = lt != null ? lt.playerAvatarImage : null;
            return face != null && face.transform.parent != null ? face.transform.parent.parent as RectTransform : null;
        }
        var letters = LettersOf(i);
        Transform panel = letters != null ? letters.transform : null;           // letters -> plate -> AI<n>Panel
        while (panel != null && !panel.name.EndsWith("Panel")) panel = panel.parent;
        var ring = panel != null ? panel.Find("Ring") as RectTransform : null;
        return ring != null ? ring : (panel as RectTransform);
    }

    int Index(Player p) => GameManager.Instance != null ? GameManager.Instance.players.IndexOf(p) : -1;
    int RandomAI() { var ps = GameManager.Instance.players; var list = new List<int>(); for (int i = 1; i < ps.Count; i++) if (!ps[i].isEliminated) list.Add(i); return list.Count > 0 ? list[Random.Range(0, list.Count)] : -1; }
    static string Pick(string[] a) => a[Random.Range(0, a.Length)];
}
