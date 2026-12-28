using System.Collections.Generic;
using UnityEngine;

public static class ShapeSimilarity
{
    // 두 다각형이 얼마나 겹치는지 0~100으로 반환합니다.
    public static float Compare(IList<Vector2> piece, IList<Vector2> sketch, int grid = 64)
    {
        if (piece == null || sketch == null || piece.Count < 3 || sketch.Count < 3)
            return 0f;

        Bounds bounds = GetBounds(piece, sketch);
        if (bounds.size.x < 0.0001f || bounds.size.y < 0.0001f)
            return 0f;

        int overlap = 0;
        int union = 0;

        for (int y = 0; y < grid; y++)
        {
            for (int x = 0; x < grid; x++)
            {
                float px = bounds.min.x + (x + 0.5f) / grid * bounds.size.x;
                float py = bounds.min.y + (y + 0.5f) / grid * bounds.size.y;
                Vector2 point = new Vector2(px, py);

                bool inPiece = PointInPolygon(point, piece);
                bool inSketch = PointInPolygon(point, sketch);

                if (inPiece || inSketch)
                    union++;
                if (inPiece && inSketch)
                    overlap++;
            }
        }

        if (union == 0)
            return 0f;

        return overlap * 100f / union;
    }

    static Bounds GetBounds(IList<Vector2> a, IList<Vector2> b)
    {
        Vector2 min = a[0];
        Vector2 max = a[0];

        Encapsulate(a, ref min, ref max);
        Encapsulate(b, ref min, ref max);

        var bounds = new Bounds();
        bounds.SetMinMax(min, max);
        return bounds;
    }

    static void Encapsulate(IList<Vector2> points, ref Vector2 min, ref Vector2 max)
    {
        foreach (Vector2 p in points)
        {
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
    }

    // 점이 다각형 안에 있는지 검사합니다.
    static bool PointInPolygon(Vector2 point, IList<Vector2> polygon)
    {
        bool inside = false;
        int count = polygon.Count;

        for (int i = 0, j = count - 1; i < count; j = i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[j];

            bool crosses = (a.y > point.y) != (b.y > point.y);
            if (!crosses)
                continue;

            float x = (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x;
            if (point.x < x)
                inside = !inside;
        }

        return inside;
    }
}