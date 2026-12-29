using System.Collections.Generic;
using UnityEngine;

// 비교 결과. 세 값을 더하면 100이 됩니다. (비교할 수 없으면 모두 0)
public struct SimilarityResult
{
    public float Similarity;  // 밑그림과 겹친 비율
    public float UnderCut;    // 덜 자른 비율 (밑그림 밖에 남은 부분)
    public float OverCut;     // 더 자른 비율 (밑그림 안인데 잘려 나간 부분)
}

public static class ShapeSimilarity
{
    // 남은 조각 전체를 한 덩어리로 보고 밑그림과 비교합니다.
    public static SimilarityResult Compare(IList<List<Vector2>> pieces, IList<Vector2> sketch, int grid = 64)
    {
        var result = new SimilarityResult();
        if (pieces == null || sketch == null || sketch.Count < 3)
            return result;

        Bounds bounds = GetBounds(pieces, sketch);
        if (bounds.size.x < 0.0001f || bounds.size.y < 0.0001f)
            return result;

        int overlap = 0;
        int underCut = 0;
        int overCut = 0;

        for (int y = 0; y < grid; y++)
        {
            for (int x = 0; x < grid; x++)
            {
                float px = bounds.min.x + (x + 0.5f) / grid * bounds.size.x;
                float py = bounds.min.y + (y + 0.5f) / grid * bounds.size.y;
                Vector2 point = new Vector2(px, py);

                bool inPiece = PointInAnyPiece(point, pieces);
                bool inSketch = PointInPolygon(point, sketch);

                if (inPiece && inSketch)
                    overlap++;
                else if (inPiece)
                    underCut++;
                else if (inSketch)
                    overCut++;
            }
        }

        int union = overlap + underCut + overCut;
        if (union == 0)
            return result;

        result.Similarity = overlap * 100f / union;
        result.UnderCut = underCut * 100f / union;
        result.OverCut = overCut * 100f / union;
        return result;
    }

    // 조각이 겹쳐 있어도 한 번만 세도록, 하나에라도 들어 있으면 true입니다.
    static bool PointInAnyPiece(Vector2 point, IList<List<Vector2>> pieces)
    {
        foreach (List<Vector2> piece in pieces)
        {
            if (piece != null && piece.Count >= 3 && PointInPolygon(point, piece))
                return true;
        }

        return false;
    }

    static Bounds GetBounds(IList<List<Vector2>> pieces, IList<Vector2> sketch)
    {
        Vector2 min = sketch[0];
        Vector2 max = sketch[0];

        Encapsulate(sketch, ref min, ref max);
        foreach (List<Vector2> piece in pieces)
        {
            if (piece != null && piece.Count >= 3)
                Encapsulate(piece, ref min, ref max);
        }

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