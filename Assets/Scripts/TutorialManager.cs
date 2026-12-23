using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// First-game tutorial + one-time tips. Builds itself in the Game scene (no setup needed).
///
/// FIRST GAME (until "skate_tutorial_done" is set):
///   1 Welcome (spotlight your seat, tap to continue)
///   2 Hold a card to see it bigger (spotlight hand, pixel hand pointer) — moves on when you hold one
///   3 Drag a card onto the discard pile (spotlight hand + discard, ghost card slides over) — moves on when you play
///   4 Tap the draw pile to draw back up to 5 (spotlight draw pile) — moves on when your hand is full
///   5 Tap END TURN (spotlight End Turn) — moves on when your turn ends
///   6 Now they must match your trick (spotlight the AI seats, tap to continue)
///   7 Match it or take a letter (spotlight hand + TAKE LETTER) — the first time someone sets you a trick
///   8 You're ready! (tap to finish)
/// Tips never show in the same game as the tutorial, and at least 20 seconds apart.
/// ONE-TIME TIPS (any game, each shows once ever): Police card, first letter, ON E, power-ups.
///
/// TutorialManager.ResetTutorial() shows everything again (DELETE DATA in Settings also resets it).
/// "Blocking" steps pause the game (Time.timeScale = 0) until you tap.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    const string DoneKey = "skate_tutorial_done";
    const string StepKey = "skate_tutorial_step";   // how far they got, so quitting doesn't restart it
    const string TipKey  = "skate_tip_";

    public static TutorialManager Instance;

    /// <summary>True while the first-game tutorial is still set to run.</summary>
    public static bool IsOn => PlayerPrefs.GetInt(DoneKey, 0) == 0;

    /// <summary>Settings OFF: skip the tutorial and the one-time tips.</summary>
    public static void TurnOff()
    {
        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.DeleteKey(StepKey);
        foreach (string id in new[] { "police", "letter", "one", "powerups" }) PlayerPrefs.SetInt(TipKey + id, 1);
        PlayerPrefs.Save();
    }

    public static void ResetTutorial()
    {
        PlayerPrefs.DeleteKey(DoneKey);
        PlayerPrefs.DeleteKey(StepKey);
        foreach (string id in new[] { "police", "letter", "one", "powerups" }) PlayerPrefs.DeleteKey(TipKey + id);
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded += (s, m) => TrySpawn(s);
        TrySpawn(SceneManager.GetActiveScene());
    }

    static void TrySpawn(Scene s)
    {
        if (s.name != "Game") return;
        // the last game's TutorialManager may not be cleaned up yet when the next game loads —
        // only skip if there's already one in THIS game
        if (Instance != null && Instance.gameObject.scene == s) return;
        var go = new GameObject("TutorialManager");
        SceneManager.MoveGameObjectToScene(go, s);   // lives and dies with this game
        go.AddComponent<TutorialManager>();
    }

    // ── UI pieces ───────────────────────────────────────────────
    RectTransform root, safe;
    SpotlightGraphic spot;
    GameObject blocker;                 // full-screen tap catcher for blocking steps
    RectTransform bubble, pointer, ghost;
    TMP_Text titleText, subText;
    Sprite tile, handSprite;
    TMP_FontAsset font;

    // ── state ───────────────────────────────────────────────────
    int step;                           // tutorial step (0 = not started); 99 = finished
    bool showing, blocking;
    float prevTimeScale = 1f, shownAt, pollTimer;
    int handCountAtStep, lettersAtStep;
    bool previewSeen;
    string currentTip;                  // one-time tip on screen (null = none)
    bool tutorialThisGame;              // tutorial ran this game -> no tips until next game
    float lastTipTime = -999f;
    readonly List<RectTransform> targets = new List<RectTransform>();
    RectTransform ghostFrom, ghostTo;

    bool TutorialActive => PlayerPrefs.GetInt(DoneKey, 0) == 0;

    void Awake()
    {
        Instance = this;
        // Pick up where they left off. Quitting a match used to throw the tutorial away and start
        // it from step 1 the next game, because only finishing a match marked it done.
        step = TutorialActive ? Mathf.Clamp(PlayerPrefs.GetInt(StepKey, 0), 0, 7) : 99;
        tutorialThisGame = step < 99;
        Build();
        Hide();
    }

    void OnDestroy()
    {
        if (blocking) Time.timeScale = prevTimeScale;
        SaveStep();                       // leaving the match keeps your place
        if (Instance == this) Instance = null;
    }

    void OnApplicationPause(bool paused) { if (paused) SaveStep(); }   // phone call, home button

    void SaveStep()
    {
        if (step == 99) return;           // already finished — DoneKey covers it
        GameAnalytics.TutorialStep(Mathf.Clamp(step, 0, 7));   // where people give up
        PlayerPrefs.SetInt(StepKey, Mathf.Clamp(step, 0, 7));
        PlayerPrefs.Save();
    }

    // ── build the overlay (own canvas, above the game, below the FEEDBACK button) ─────
    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        root = (RectTransform)transform;

        // dim with holes
        var sg = NewUI("Spotlight", root);
        Stretch(sg);
        spot = sg.gameObject.AddComponent<SpotlightGraphic>();
        spot.raycastTarget = false;

        // tap-anywhere catcher (blocking steps only)
        var bl = NewUI("TapCatcher", root);
        Stretch(bl);
        var bimg = bl.gameObject.AddComponent<Image>(); bimg.color = new Color(0, 0, 0, 0);
        bl.gameObject.AddComponent<Button>().onClick.AddListener(OnTap);
        blocker = bl.gameObject;

        // safe area holder for the bubble
        safe = NewUI("Safe", root);
        ApplySafeArea();

        handSprite = MakeHandSprite();
    }

    void ApplySafeArea()
    {
        Rect s = Screen.safeArea;
        safe.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
        safe.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
        safe.offsetMin = safe.offsetMax = Vector2.zero;
    }

    void EnsureStyle()
    {
        if (tile == null && TableJuice.Instance != null) tile = TableJuice.Instance.tile;
        if (font == null && UIManager.Instance != null && UIManager.Instance.statusText != null) font = UIManager.Instance.statusText.font;
    }

    // ── main loop ───────────────────────────────────────────────
    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.players == null || gm.players.Count == 0) return;
        ApplySafeArea();
        EnsureStyle();

        // somebody else paused the game (pause menu) — get out of the way
        bool pausedByOthers = Time.timeScale == 0f && !blocking;
        if (root.gameObject.activeSelf) spot.enabled = !pausedByOthers;
        if (bubble != null) bubble.gameObject.SetActive(showing && !pausedByOthers);
        if (ghost != null) ghost.gameObject.SetActive(!pausedByOthers);
        if (pointer != null) pointer.gameObject.SetActive(!pausedByOthers);
        if (pausedByOthers) return;

        if (showing) { UpdateShowing(gm); return; }

        if (gm.gameOver)
        {
            if (step != 99 && step > 0) FinishTutorial();
            return;
        }

        pollTimer -= Time.unscaledDeltaTime;
        if (pollTimer > 0f) return;
        pollTimer = 0.2f;

        Player you = gm.players[0];
        bool yourTurn = gm.GetCurrentPlayer() == you && !you.isEliminated;
        bool animating = TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying;
        bool handReady = HandUIManager.Instance != null && HandUIManager.Instance.handPanel != null &&
                         HandUIManager.Instance.handPanel.childCount > 0;
        var tm = gm.turnManager;

        if (step != 99)
        {
            switch (step)
            {
                case 0:   // welcome
                    if (yourTurn && !animating && handReady)
                        Show("WELCOME TO SKATE!", "Play a trick card. The next skater has to play the same trick or take a letter. Spell S-K-A-T-E and you're out!",
                             true, new[] { Seat(), YouPlate() }, null);
                    break;
                case 1:   // hold a card
                    if (yourTurn && !animating && handReady)
                    {
                        previewSeen = false;
                        handCountAtStep = HandCount(you);
                        Show("HOLD A CARD TO SEE IT BIGGER", "Try it now!", false, new[] { HandRect() }, HandRect());
                        ShowPointer(true);
                    }
                    break;
                case 2:   // drag to play
                    if (yourTurn && !animating && handReady)
                    {
                        handCountAtStep = HandCount(you);
                        Show("DRAG A CARD ONTO DISCARD TO PLAY IT", "Drop it on the dashed spot!", false,
                             new[] { HandRect(), Discard() }, Discard());
                        StartGhost(HandRect(), Discard());
                    }
                    break;
                case 3:   // draw back up to 5
                    if (yourTurn && !animating && handReady)
                    {
                        if (you.hand.hand.Count >= you.hand.maxHandSize || gm.DrawPileCount == 0) { step = 4; break; }
                        Show("TAP THE DRAW PILE TO DRAW A CARD", "Fill your hand back up before you end your turn", false,
                             new[] { DrawPile() }, DrawPile());
                    }
                    else if (!yourTurn) step = 5;                 // turn already over
                    break;
                case 4:   // end turn
                    if (yourTurn && !animating)
                    {
                        var end = UIManager.Instance != null ? (RectTransform)UIManager.Instance.endTurnButton.transform : null;
                        Show("NOW TAP END TURN", "That passes the turn to the next skater", false, new[] { end }, end);
                    }
                    else if (!yourTurn) step = 5;
                    break;
                case 5:   // they must match
                    if (!yourTurn && !animating)
                    {
                        if (tm != null && tm.GetLastTrickPlayed() != null && tm.GetLastTrickOriginatorIndex() == 0)
                            Show("NOW THEY HAVE TO MATCH YOUR TRICK", "Can't match it? They take a letter!", true,
                                 new[] { Find("AI1Panel"), Find("AI2Panel"), Find("AI3Panel") }, null);
                        else step = 6;   // you played something other than a trick — skip this one
                    }
                    break;
                case 6:   // match it or take a letter
                    if (yourTurn && !animating && handReady && tm != null && tm.GetLastTrickPlayed() != null &&
                        tm.GetLastTrickOriginatorIndex() != 0)
                    {
                        handCountAtStep = HandCount(you);
                        lettersAtStep = you.lettersObtained.Count;
                        var take = UIManager.Instance != null ? (RectTransform)UIManager.Instance.takeLetterButton.transform : null;
                        Show("MATCH IT OR TAKE A LETTER", "Play the same trick, or tap TAKE LETTER", false,
                             new[] { HandRect(), take }, HandRect());
                    }
                    break;
                case 7:   // done
                    if (yourTurn && !animating)
                        Show("YOU'RE READY!", "Have fun! Tap FEEDBACK any time to tell me what you think.", true, new RectTransform[0], null);
                    break;
            }
            return;
        }

        // one-time tips (not in the tutorial game, and spaced out)
        if (tutorialThisGame || animating || Time.unscaledTime - lastTipTime < 20f) return;
        if (you.lettersObtained.Count >= 4 && !you.isEliminated && TryTip("one", "YOU'RE ON E!", "One more letter and you're out!", YouPlate())) return;
        if (you.lettersObtained.Count >= 1 && TryTip("letter", "YOU GOT A LETTER!", "Spell S-K-A-T-E and you're out", YouPlate())) return;
        if (!yourTurn || !handReady) return;
        if (TryTip("hold", "HOLD A CARD TO READ IT", "Keep your finger on any card to see it big", HandRect())) return;
        if (HasCard(you, "Police") && TryTip("police", "POLICE CARDS BLOCK THE NEXT PLAYER!", "Break the Law cancels them", HandRect())) return;
        if (HasPowerUps() && TryTip("powerups", "YOU HAVE POWER-UPS!", "Tap POWER-UPS to use them", Find("PowerUpBar"))) return;
    }

    void UpdateShowing(GameManager gm)
    {
        Player you = gm.players[0];
        if (handRectProxy != null && targets.Contains(handRectProxy)) HandRect();   // keep up with the fan
        RefreshHoles();
        AnimatePointer();
        AnimateGhost();

        if (currentTip != null)
        {
            if (Time.unscaledTime - shownAt > 7f) Close();   // tips fade away on their own
            return;
        }

        switch (step)
        {
            case 1:
                if (GameObject.Find("_CardPreview") != null) previewSeen = true;
                else if (previewSeen) Close();                    // held a card and let go — nice
                else if (HandCount(you) < handCountAtStep || gm.GetCurrentPlayer() != you)
                {
                    Close();                                       // they played a card instead — they know how
                    if (step == 2) step = 3;                      // so skip the "drag to play" step (go on to drawing)
                }
                break;
            case 2:
                if (HandCount(you) < handCountAtStep || gm.GetCurrentPlayer() != you || gm.gameOver) Close();
                break;
            case 3:
                if (you.hand.hand.Count >= you.hand.maxHandSize || gm.DrawPileCount == 0 || gm.GetCurrentPlayer() != you || gm.gameOver) Close();
                break;
            case 4:
                if (gm.GetCurrentPlayer() != you || gm.gameOver) Close();
                break;
            case 6:
                if (HandCount(you) < handCountAtStep || you.lettersObtained.Count > lettersAtStep ||
                    gm.GetCurrentPlayer() != you || gm.gameOver) Close();
                break;
        }
    }

    // ── show / close ────────────────────────────────────────────
    void Show(string title, string sub, bool block, RectTransform[] spots, RectTransform pointAt, bool catchTaps = false)
    {
        EnsureStyle();
        targets.Clear();
        foreach (var t in spots) if (t != null) targets.Add(t);
        showing = true; blocking = block; shownAt = Time.unscaledTime;
        root.gameObject.SetActive(true);
        spot.enabled = true;
        spot.dimAlpha = targets.Count > 0 || block ? 0.72f : 0f;
        blocker.SetActive(block || catchTaps);
        if (block) { prevTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f; Time.timeScale = 0f; }
        BuildBubble(title, block ? sub + "\n<size=80%><color=#8A8478>tap anywhere to continue</color></size>" : sub, pointAt);
        RefreshHoles();
    }

    bool TryTip(string id, string title, string sub, RectTransform at)
    {
        if (PlayerPrefs.GetInt(TipKey + id, 0) == 1) return false;
        PlayerPrefs.SetInt(TipKey + id, 1); PlayerPrefs.Save();
        currentTip = id;
        lastTipTime = Time.unscaledTime;
        Show(title, sub + "\n<size=80%><color=#8A8478>tap anywhere to close</color></size>", false, new RectTransform[0], at, true);
        return true;
    }

    void OnTap() { if (showing) Close(); }

    void Close()
    {
        bool wasTip = currentTip != null;
        currentTip = null;
        if (blocking) Time.timeScale = prevTimeScale;
        showing = false; blocking = false;
        ShowPointer(false);
        StopGhost();
        Hide();
        if (wasTip || step == 99) return;

        step++;
        if (step > 7) FinishTutorial();
    }

    void FinishTutorial()
    {
        if (step != 99) GameAnalytics.TutorialFinished();
        step = 99;
        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.DeleteKey(StepKey);
        PlayerPrefs.Save();
    }

    void Hide()
    {
        targets.Clear();
        if (spot != null) { spot.SetHoles(new List<Rect>()); spot.dimAlpha = 0f; }
        if (blocker != null) blocker.SetActive(false);
        if (bubble != null) Destroy(bubble.gameObject);
        bubble = null;
    }

    // ── bubble (pixel tile, gold TIP tag, stepped tail) ─────────
    void BuildBubble(string title, string sub, RectTransform pointAt)
    {
        if (bubble != null) Destroy(bubble.gameObject);
        bubble = NewUI("TipBubble", safe);
        var img = bubble.gameObject.AddComponent<Image>();
        SetTile(img, new Color(0.95f, 0.92f, 0.84f));
        // tapping the bubble also closes non-blocking steps/tips (handy if someone is stuck)
        bubble.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (showing) Close(); });

        titleText = MakeText(bubble, title, 44, new Color(0.10f, 0.11f, 0.18f));
        subText   = MakeText(bubble, sub,   28, new Color(0.40f, 0.38f, 0.42f));
        float w = Mathf.Max(titleText.GetPreferredValues(title).x, subText.GetPreferredValues(sub).x) + 90f;
        w = Mathf.Clamp(w, 420f, 1500f);
        float subH = subText.GetPreferredValues(sub, w - 90f, 400f).y;
        float h = 70f + subH + 44f;
        bubble.sizeDelta = new Vector2(w, h);
        Place(titleText.rectTransform, new Vector2(0, h / 2f - 52f), new Vector2(w - 60f, 60f));
        Place(subText.rectTransform, new Vector2(0, h / 2f - 92f - subH / 2f + 14f), new Vector2(w - 60f, subH + 10f));

        // gold TIP tag on the top-left corner
        var tag = NewUI("Tag", bubble);
        var tagImg = tag.gameObject.AddComponent<Image>(); tagImg.raycastTarget = false;
        SetTile(tagImg, new Color(0.94f, 0.72f, 0.16f));
        tag.anchorMin = tag.anchorMax = new Vector2(0, 1); tag.pivot = new Vector2(0, 0.5f);
        tag.sizeDelta = new Vector2(110, 52); tag.anchoredPosition = new Vector2(22, 0);
        var tt = MakeText(tag, "TIP", 32, new Color(0.16f, 0.10f, 0.02f));
        Place(tt.rectTransform, Vector2.zero, new Vector2(110, 52));

        // where it sits: above the thing it points at, or in the middle of the screen
        bubble.anchorMin = bubble.anchorMax = new Vector2(0.5f, 0.5f);
        bubble.pivot = new Vector2(0.5f, 0.5f);
        if (pointAt != null && TryLocalRect(pointAt, safe, out Rect r))
        {
            float x = Mathf.Clamp(r.center.x, -safe.rect.width / 2f + w / 2f + 10f, safe.rect.width / 2f - w / 2f - 10f);
            float y = r.yMax + h / 2f + 46f;
            bool below = y + h / 2f > safe.rect.height / 2f - 10f;   // no room above? go below it
            if (below) y = r.yMin - h / 2f - 46f;
            // never let it leave the screen (top/bottom), even if the thing it points at is near an edge
            float halfH = safe.rect.height / 2f;
            y = Mathf.Clamp(y, -halfH + h / 2f + 50f, halfH - h / 2f - 40f);   // room for the TIP tag and tail
            bubble.anchoredPosition = new Vector2(x, y);
            MakeTail(bubble, r.center.x - x, below);
        }
        else bubble.anchoredPosition = new Vector2(0, 40f);

        if (pointer != null) pointer.SetAsLastSibling();
        if (ghost != null) ghost.SetAsLastSibling();
    }

    void MakeTail(RectTransform b, float xOffset, bool pointUp)
    {
        float half = b.sizeDelta.x / 2f - 50f;
        xOffset = Mathf.Clamp(xOffset, -half, half);
        for (int k = 0; k < 4; k++)
        {
            var sq = NewUI("Tail" + k, b);
            var si = sq.gameObject.AddComponent<Image>(); si.color = new Color(0.95f, 0.92f, 0.84f); si.raycastTarget = false;
            sq.anchorMin = sq.anchorMax = new Vector2(0.5f, pointUp ? 1f : 0f);
            float size = 40f - k * 10f;
            sq.sizeDelta = new Vector2(size, 10f);
            sq.anchoredPosition = new Vector2(xOffset, (pointUp ? 1 : -1) * (5f + k * 10f));
        }
    }

    // ── spotlight holes follow their targets every frame ────────
    void RefreshHoles()
    {
        var holes = new List<Rect>();
        foreach (var t in targets)
            if (t != null && TryLocalRect(t, root, out Rect r)) holes.Add(Grow(r, 16f));
        spot.SetHoles(holes);
    }

    // ── pixel hand pointer (step 1) ─────────────────────────────
    void ShowPointer(bool on)
    {
        if (!on) { if (pointer != null) Destroy(pointer.gameObject); pointer = null; return; }
        pointer = NewUI("Pointer", root);
        var pi = pointer.gameObject.AddComponent<Image>(); pi.sprite = handSprite; pi.raycastTarget = false;
        pointer.sizeDelta = new Vector2(100, 100);
    }

    void AnimatePointer()
    {
        if (pointer == null) return;
        var hand = HandUIManager.Instance != null ? HandUIManager.Instance.handPanel : null;
        if (hand == null || hand.childCount == 0) return;
        var mid = hand.GetChild(hand.childCount / 2) as RectTransform;
        if (mid == null || !TryLocalRect(mid, root, out Rect r)) return;
        float press = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
        pointer.anchorMin = pointer.anchorMax = new Vector2(0.5f, 0.5f);
        pointer.anchoredPosition = new Vector2(r.center.x + 30f, r.center.y - 40f - press * 24f);
    }

    // ── ghost card sliding hand -> discard (step 2) ─────────────
    void StartGhost(RectTransform from, RectTransform to)
    {
        StopGhost();
        ghostFrom = from; ghostTo = to;
        var hm = HandUIManager.Instance;
        if (hm == null || hm.cardPrefab == null || hm.handPanel == null || hm.handPanel.childCount == 0) return;
        var source = hm.handPanel.GetChild(0);
        var srcDisplay = source.GetComponent<CardDisplay>();
        var go = Instantiate(hm.cardPrefab, root);
        go.name = "_TutorialGhost";
        var gd = go.GetComponent<CardDisplay>();
        if (gd != null && srcDisplay != null) gd.SetCard(srcDisplay.GetCardData(), srcDisplay.OwnerIndex);
        foreach (var g in go.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;   // never block a real drop
        foreach (var b in go.GetComponentsInChildren<Selectable>(true)) b.enabled = false;
        var cg = go.GetComponent<CanvasGroup>(); if (cg == null) cg = go.AddComponent<CanvasGroup>();
        cg.alpha = 0.6f; cg.blocksRaycasts = false; cg.interactable = false;
        ghost = (RectTransform)go.transform;
        ghost.anchorMin = ghost.anchorMax = ghost.pivot = new Vector2(0.5f, 0.5f);
        ghost.localRotation = Quaternion.identity;
        // match the on-screen size of the real card
        float s = source.lossyScale.x / Mathf.Max(0.0001f, root.lossyScale.x);
        ghost.localScale = Vector3.one * s;
    }

    void StopGhost() { if (ghost != null) Destroy(ghost.gameObject); ghost = null; }

    void AnimateGhost()
    {
        if (ghost == null || ghostFrom == null || ghostTo == null) return;
        if (!TryLocalRect(ghostFrom, root, out Rect a) || !TryLocalRect(ghostTo, root, out Rect b)) return;
        float t = (Time.unscaledTime * 0.6f) % 1f;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.75f));       // slide, then a short pause on the pile
        ghost.anchoredPosition = Vector2.Lerp(a.center, b.center, k);
        var cg = ghost.GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = t > 0.9f ? 0f : 0.6f;
    }

    // ── targets ─────────────────────────────────────────────────
    RectTransform handRectProxy;
    RectTransform HandRect()
    {
        // a stand-in rect that covers all the cards in the hand (the fan is wider than the panel)
        var hand = HandUIManager.Instance != null ? HandUIManager.Instance.handPanel as RectTransform : null;
        if (hand == null) return null;
        if (handRectProxy == null)
        {
            handRectProxy = NewUI("_HandBounds", root);
            handRectProxy.anchorMin = handRectProxy.anchorMax = handRectProxy.pivot = new Vector2(0.5f, 0.5f);
        }
        bool any = false; Rect u = default;
        foreach (Transform c in hand)
            if (c is RectTransform rc && TryLocalRect(rc, root, out Rect r)) { u = any ? Union(u, r) : r; any = true; }
        if (!any && TryLocalRect(hand, root, out Rect hr)) { u = hr; any = true; }
        if (any) { handRectProxy.sizeDelta = u.size; handRectProxy.anchoredPosition = u.center; }
        return handRectProxy;
    }

    RectTransform Discard()
    {
        // the discard pile itself (the drop area around it is much bigger than the pile)
        if (DiscardPileUI.Instance != null) return (RectTransform)DiscardPileUI.Instance.transform;
        if (CardDropZone.All != null && CardDropZone.All.Count > 0 && CardDropZone.All[0] != null)
            return (RectTransform)CardDropZone.All[0].transform;
        return null;
    }

    RectTransform DrawPile() => DrawPileUI.Instance != null ? (RectTransform)DrawPileUI.Instance.transform : null;
    RectTransform Seat() => Find("PlayerSeat");
    RectTransform YouPlate() => Find("YouPlate");

    static RectTransform Find(string name)
    {
        var go = GameObject.Find(name);
        return go != null ? go.transform as RectTransform : null;
    }

    static int HandCount(Player p) => p.hand.hand.Count + p.specialHand.hand.Count;

    static bool HasCard(Player p, string name)
    {
        foreach (var c in p.hand.hand) if (c != null && c.cardName == name) return true;
        foreach (var c in p.specialHand.hand) if (c != null && c.cardName == name) return true;
        return false;
    }

    static bool HasPowerUps()
    {
        foreach (string id in new[] { "pu_draw", "pu_reroll", "pu_peek", "pu_skip", "pu_shield", "pu_hand", "pu_wax" })
            if (ShopInventory.GetCount(id) > 0) return true;
        return false;
    }

    // ── helpers ─────────────────────────────────────────────────
    // A UI element's rectangle in another rect's local space (works across canvases).
    static bool TryLocalRect(RectTransform t, RectTransform space, out Rect result)
    {
        result = default;
        if (t == null || !t.gameObject.activeInHierarchy) return false;
        var c = new Vector3[4]; t.GetWorldCorners(c);
        Canvas cv = t.GetComponentInParent<Canvas>();
        Camera cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.rootCanvas.worldCamera : null;
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        foreach (var w in c)
        {
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, w);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(space, sp, null, out Vector2 lp)) return false;
            min = Vector2.Min(min, lp); max = Vector2.Max(max, lp);
        }
        result = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return true;
    }

    static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
    static Rect Grow(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + by * 2f, r.height + by * 2f);

    static RectTransform NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    void SetTile(Image img, Color c)
    {
        img.color = c;
        if (tile != null) { img.sprite = tile; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.125f; }
    }

    TMP_Text MakeText(Transform parent, string s, float size, Color c)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = s; t.fontSize = size; t.color = c; t.richText = true;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    // 10x10 pixel-art pointing hand (dark outline, white fill)
    static Sprite MakeHandSprite()
    {
        string[] rows = {
            "..XX......",
            ".XooX.....",
            ".XooX.....",
            ".XooXXXX..",
            ".XooXooXXX",
            "XXooXooXoX",
            "XooooooooX",
            "XooooooooX",
            ".XooooooX.",
            "..XXXXXX..",
        };
        var tex = new Texture2D(10, 10, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < 10; y++)
            for (int x = 0; x < 10; x++)
            {
                char ch = rows[9 - y][x];
                tex.SetPixel(x, y, ch == 'X' ? new Color(0.10f, 0.11f, 0.18f) : ch == 'o' ? Color.white : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 10, 10), new Vector2(0.5f, 1f), 1f);
    }
}
