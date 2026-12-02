using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A full-screen dim with rectangular holes, plus a dashed gold outline around each hole.
/// Drawn as one mesh — no masks needed.
/// </summary>
public class SpotlightGraphic : MaskableGraphic
{
    public float dimAlpha = 0.72f;
    readonly List<Rect> holes = new List<Rect>();
    static readonly Color32 Gold = new Color32(240, 184, 40, 255);

    public void SetHoles(List<Rect> h)
    {
        holes.Clear(); holes.AddRange(h);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (dimAlpha <= 0f) return;
        Rect full = rectTransform.rect;
        Color32 dim = new Color(0.02f, 0.02f, 0.05f, dimAlpha);

        // split the screen into horizontal bands at every hole edge, then fill the gaps in each band
        var ys = new List<float> { full.yMin, full.yMax };
        foreach (var h in holes) { ys.Add(Mathf.Clamp(h.yMin, full.yMin, full.yMax)); ys.Add(Mathf.Clamp(h.yMax, full.yMin, full.yMax)); }
        ys.Sort();
        for (int i = 0; i < ys.Count - 1; i++)
        {
            float y0 = ys[i], y1 = ys[i + 1];
            if (y1 - y0 < 0.5f) continue;
            float mid = (y0 + y1) / 2f;
            var cuts = new List<Vector2>();
            foreach (var h in holes) if (mid > h.yMin && mid < h.yMax) cuts.Add(new Vector2(h.xMin, h.xMax));
            cuts.Sort((a, b) => a.x.CompareTo(b.x));
            float x = full.xMin;
            foreach (var c in cuts)
            {
                if (c.x > x) Quad(vh, x, y0, c.x, y1, dim);
                x = Mathf.Max(x, c.y);
            }
            if (x < full.xMax) Quad(vh, x, y0, full.xMax, y1, dim);
        }

        // dashed gold outline
        const float dash = 18f, gap = 12f, th = 6f;
        foreach (var h in holes)
        {
            for (float x = h.xMin; x < h.xMax; x += dash + gap)
            {
                float x1 = Mathf.Min(x + dash, h.xMax);
                Quad(vh, x, h.yMax - th, x1, h.yMax, Gold);
                Quad(vh, x, h.yMin, x1, h.yMin + th, Gold);
            }
            for (float y = h.yMin; y < h.yMax; y += dash + gap)
            {
                float y1 = Mathf.Min(y + dash, h.yMax);
                Quad(vh, h.xMin, y, h.xMin + th, y1, Gold);
                Quad(vh, h.xMax - th, y, h.xMax, y1, Gold);
            }
        }
    }

    static void Quad(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 c)
    {
        int i = vh.currentVertCount;
        vh.AddVert(new Vector3(x0, y0), c, Vector2.zero);
        vh.AddVert(new Vector3(x0, y1), c, Vector2.zero);
        vh.AddVert(new Vector3(x1, y1), c, Vector2.zero);
        vh.AddVert(new Vector3(x1, y0), c, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }
}
