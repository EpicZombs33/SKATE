import re, sys, os
S=sys.argv[1]
def bal(s):
    t=re.sub(r'"(\\.|[^"\\])*"','""',s); t=re.sub(r'//[^\n]*','',t); return t.count('{')-t.count('}'),t.count('(')-t.count(')')
def patch(name,pairs):
    p=os.path.join(S,name); s=open(p,encoding='utf-8').read()
    for a,b in pairs:
        n=s.count(a); assert n==1,(name,n,a[:70]); s=s.replace(a,b)
    open(p,'w',encoding='utf-8').write(s); print(name,'balance',bal(s))
block=open(os.path.join(os.path.dirname(__file__),'fa_block.cs'),encoding='utf-8').read()
patch('CardDisplay.cs',[
 ("    public void SetCard(CardData data)\n    {",
  "    public void SetCard(CardData data) => SetCard(data, -1);\n\n    /// <summary>owner = player whose skater the card shows (-1 = work it out: your hand is you, otherwise whoever is playing).</summary>\n    public void SetCard(CardData data, int owner)\n    {"),
 ("        UpdateTierBadge(data);\n    }",
  "        UpdateTierBadge(data);\n\n        OwnerIndex = owner >= 0 ? owner : GuessOwner();\n        if (FullArtLayout) ApplyFullArt(data);\n    }"),
 ("    // ── Helpers ───", block+"    // ── Helpers ───"),
])
patch('CardLongPress.cs',[
 ("        if (pd != null) pd.SetCard(disp.GetCardData());",
  "        if (pd != null) { pd.SetCard(disp.GetCardData(), disp.OwnerIndex); AddDescription(preview, pd); }"),
 ("        rt.anchoredPosition = new Vector2(0f, 60f);",
  "        rt.anchoredPosition = new Vector2(CardDisplay.FullArtLayout ? -190f : 0f, 60f);   // room for the rules box on the right"),
 ("    void HidePreview()",
  """    // The new cards don't print the rules on the card, so the big copy gets a rules box beside it.
    static void AddDescription(GameObject preview, CardDisplay pd)
    {
        if (!CardDisplay.FullArtLayout) return;
        string desc = pd.DescriptionText();
        if (string.IsNullOrEmpty(desc)) return;
        var box = new GameObject("Description", typeof(RectTransform), typeof(Image));
        box.transform.SetParent(preview.transform, false);
        var rt = (RectTransform)box.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(8f, 0f);
        rt.sizeDelta = new Vector2(130f, 96f);
        var img = box.GetComponent<Image>();
        img.color = new Color(0.07f, 0.08f, 0.12f, 0.95f);
        img.raycastTarget = false;
        var tgo = new GameObject("Text", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        tgo.transform.SetParent(box.transform, false);
        var trt = (RectTransform)tgo.transform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(6f, 6f); trt.offsetMax = new Vector2(-6f, -6f);
        var t = tgo.GetComponent<TMPro.TextMeshProUGUI>();
        if (pd.bodyFont != null) t.font = pd.bodyFont;
        else if (pd.cardNameText != null) t.font = pd.cardNameText.font;
        t.text = desc;
        t.color = Color.white;
        t.raycastTarget = false;
        t.enableAutoSizing = true;
        t.fontSizeMin = 6f;
        t.fontSizeMax = 11f;
        t.alignment = TMPro.TextAlignmentOptions.Left;
        t.textWrappingMode = TMPro.TextWrappingModes.Normal;
    }

    void HidePreview()"""),
])
patch('HandUIManager.cs',[
 ("            if (CardAnimator.Instance != null)\n                CardAnimator.Instance.PlayCard(card, cardWorldPos);",
  "            CardDisplay.PlayOwner = 0;                     // your card: show your skater on the pile\n            if (CardAnimator.Instance != null)\n                CardAnimator.Instance.PlayCard(card, cardWorldPos);"),
 ("        if (CardAnimator.Instance != null)\n            CardAnimator.Instance.PlayCard(card, cardWorldPos);",
  "        CardDisplay.PlayOwner = 0;                         // your card: show your skater on the pile\n        if (CardAnimator.Instance != null)\n            CardAnimator.Instance.PlayCard(card, cardWorldPos);"),
])
patch('AIPlayer.cs',[
 ("        if (CardAnimator.Instance != null)\n        {\n            int idx = GameManager.Instance.players.IndexOf(aiPlayer);",
  "        CardDisplay.PlayOwner = GameManager.Instance.players.IndexOf(aiPlayer);   // their skater on the pile\n        if (CardAnimator.Instance != null)\n        {\n            int idx = GameManager.Instance.players.IndexOf(aiPlayer);"),
])
patch('TutorialManager.cs',[
 ("        if (gd != null && srcDisplay != null) gd.SetCard(srcDisplay.GetCardData());",
  "        if (gd != null && srcDisplay != null) gd.SetCard(srcDisplay.GetCardData(), srcDisplay.OwnerIndex);"),
])
