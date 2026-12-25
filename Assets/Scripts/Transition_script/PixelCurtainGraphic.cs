
using UnityEngine;
using UnityEngine.UI;

// Draws two opaque curtains with a square-pixel edge, in screen-space UI.
[AddComponentMenu("")]
public class PixelCurtainGraphic : MaskableGraphic
{
    private int columnsPerSide = 16;
    private int edgeVariation = 2;
    private float progress;

    public void SetCurtain(float opening, int columns, int variation)
    {
        opening = Mathf.Clamp01(opening);
        columns = Mathf.Clamp(columns, 1, 128);
        variation = Mathf.Clamp(variation, 0, columns);
        if (progress == opening && columnsPerSide == columns && edgeVariation == variation)
            return;

        progress = opening;
        columnsPerSide = columns;
        edgeVariation = variation;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (progress >= 1f) return;

        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f) return;

        float middle = rect.center.x;
        float halfWidth = rect.width * 0.5f;
        float pixelSize = halfWidth / columnsPerSide;
        int rows = Mathf.Clamp(Mathf.CeilToInt(rect.height / pixelSize), 1, 512);
        float rowHeight = rows == 512 ? rect.height / rows : pixelSize;
        Color32 tint = color;

        // At zero, the whole screen is covered. Each later step removes
        // whole columns, with deterministic row delays for a pixelated edge.
        for (int row = 0; row < rows; row++)
        {
            int delay = (row * 7 + row / 3 + 3) % (edgeVariation + 1);
            int cleared = Mathf.Clamp(
                Mathf.FloorToInt(progress * (columnsPerSide + edgeVariation) - delay),
                0, columnsPerSide);
            float y0 = rect.yMin + row * rowHeight;
            float y1 = Mathf.Min(rect.yMax, y0 + rowHeight);
            float gap = cleared * pixelSize;
            AddRectangle(vh, rect.xMin, middle - gap, y0, y1, tint);
            AddRectangle(vh, middle + gap, rect.xMax, y0, y1, tint);
        }
    }

    private static void AddRectangle(VertexHelper vh, float x0, float x1,
        float y0, float y1, Color32 tint)
    {
        if (x1 <= x0 || y1 <= y0) return;
        int i = vh.currentVertCount;
        vh.AddVert(new Vector3(x0, y0, 0f), tint, Vector2.zero);
        vh.AddVert(new Vector3(x0, y1, 0f), tint, Vector2.zero);
        vh.AddVert(new Vector3(x1, y1, 0f), tint, Vector2.zero);
        vh.AddVert(new Vector3(x1, y0, 0f), tint, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i + 2, i + 3, i);
    }
}
