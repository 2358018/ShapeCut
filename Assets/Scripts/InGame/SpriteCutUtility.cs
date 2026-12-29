using System.Collections.Generic;
using UnityEngine;

public static class SpriteCutUtility
{
    const float Epsilon = 0.0001f;

    struct PathHit
    {
        public Vector2 point;
        public int segment;
        public float t;
    }

    public static bool PointInPolygon(Vector2 point, IList<Vector2> polygon)
    {
        if (polygon == null || polygon.Count < 3)
            return false;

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

    public static bool PointTouchesPolygon(Vector2 point, IList<Vector2> polygon, float radius)
    {
        if (polygon == null || polygon.Count < 3)
            return false;

        if (PointInPolygon(point, polygon))
            return true;

        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[(i + 1) % polygon.Count];
            if (DistancePointToSegment(point, a, b) <= radius)
                return true;
        }

        return false;
    }

    public static bool SegmentHitsPolygon(Vector2 start, Vector2 end, IList<Vector2> polygon, float radius)
    {
        if (polygon == null || polygon.Count < 3)
            return false;

        if (PointTouchesPolygon(start, polygon, radius) || PointTouchesPolygon(end, polygon, radius))
            return true;

        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[(i + 1) % polygon.Count];
            if (TryIntersect(start, end, a, b, out _, out _))
                return true;
        }

        return false;
    }

        public static bool PointTouchesAnyOutline(
        Vector2 point,
        List<List<Vector2>> outlines,
        float radius)
    {
        if (outlines == null)
            return false;

        foreach (List<Vector2> outline in outlines)
        {
            if (PointTouchesPolygon(point, outline, radius))
                return true;
        }

        return false;
    }

    public static bool SegmentHitsAnyOutline(
        Vector2 start,
        Vector2 end,
        List<List<Vector2>> outlines,
        float radius)
    {
        if (outlines == null)
            return false;

        foreach (List<Vector2> outline in outlines)
        {
            if (SegmentHitsPolygon(start, end, outline, radius))
                return true;
        }

        return false;
    }

    public static List<List<Vector2>> GetWorldOutlines(SpriteRenderer renderer)
    {
        var outlines = new List<List<Vector2>>();
        if (renderer == null || renderer.sprite == null)
            return outlines;

        Sprite sprite = renderer.sprite;
        int shapeCount = sprite.GetPhysicsShapeCount();
        var localPoints = new List<Vector2>();

        for (int shape = 0; shape < shapeCount; shape++)
        {
            localPoints.Clear();
            sprite.GetPhysicsShape(shape, localPoints);
            if (localPoints.Count < 3)
                continue;

            outlines.Add(ToWorldPoints(renderer, localPoints));
        }

        return outlines;
    }

    public static List<Vector2> GetWorldOutline(SpriteRenderer renderer)
    {
        List<List<Vector2>> outlines = GetWorldOutlines(renderer);
        if (outlines.Count == 0)
            return new List<Vector2>();

        // 자르기는 가장 바깥의 큰 외곽선 하나를 사용합니다.
        List<Vector2> best = outlines[0];
        float bestArea = Mathf.Abs(SignedArea(best));

        for (int i = 1; i < outlines.Count; i++)
        {
            float area = Mathf.Abs(SignedArea(outlines[i]));
            if (area > bestArea)
            {
                best = outlines[i];
                bestArea = area;
            }
        }

        return best;
    }

    static List<Vector2> ToWorldPoints(SpriteRenderer renderer, List<Vector2> localPoints)
    {
        var worldPoints = new List<Vector2>(localPoints.Count);
        foreach (Vector2 local in localPoints)
        {
            Vector2 point = local;
            if (renderer.flipX) point.x = -point.x;
            if (renderer.flipY) point.y = -point.y;
            worldPoints.Add(renderer.transform.TransformPoint(point));
        }

        return worldPoints;
    }

    public static bool TryGetCutPath(
        IList<Vector2> path,
        IList<Vector2> polygon,
        out List<Vector2> cutPath)
    {
        cutPath = new List<Vector2>();
        var hits = new List<PathHit>();

        for (int i = 0; i < path.Count - 1; i++)
        {
            for (int e = 0; e < polygon.Count; e++)
            {
                Vector2 a = polygon[e];
                Vector2 b = polygon[(e + 1) % polygon.Count];
                if (!TryIntersect(path[i], path[i + 1], a, b, out Vector2 hit, out float t))
                    continue;

                if (ContainsHit(hits, hit))
                    continue;

                hits.Add(new PathHit { point = hit, segment = i, t = t });
            }
        }

        if (hits.Count < 2)
            return false;

        hits.Sort((left, right) =>
        {
            int segmentCompare = left.segment.CompareTo(right.segment);
            return segmentCompare != 0 ? segmentCompare : left.t.CompareTo(right.t);
        });

        PathHit enter = hits[0];
        PathHit exit = hits[hits.Count - 1];

        cutPath.Add(enter.point);
        for (int i = enter.segment + 1; i <= exit.segment; i++)
            AddUniquePoint(cutPath, path[i]);
        AddUniquePoint(cutPath, exit.point);
        RemoveLoops(cutPath);

        return cutPath.Count >= 2 &&
               (cutPath[cutPath.Count - 1] - cutPath[0]).sqrMagnitude > 0.0004f;
    }

    // 선이 자기 자신과 교차하거나 맞닿아 생긴 고리를 지웁니다. 그렇지 않은 선은 그대로 둡니다.
    static void RemoveLoops(List<Vector2> path)
    {
        for (int i = 0; i < path.Count - 3; i++)
        {
            // 가장 나중에 만나는 곳부터 찾아서, 그 사이의 고리를 한 번에 지웁니다.
            for (int j = path.Count - 2; j >= i + 2; j--)
            {
                if (!SegmentsMeet(path[i], path[i + 1], path[j], path[j + 1], out Vector2 hit))
                    continue;

                path.RemoveRange(i + 1, j - i);
                path.Insert(i + 1, hit);
                break;
            }
        }
    }

    // 두 선분이 교차하거나 거의 맞닿았는지 검사합니다. 지나온 선 위를 나란히 다시 지나는 경우도 찾습니다.
    static bool SegmentsMeet(Vector2 a, Vector2 b, Vector2 p, Vector2 q, out Vector2 hit)
    {
        const float touchDistance = 0.01f;
        if (TryIntersect(a, b, p, q, out hit, out _))
            return true;

        hit = a;
        if (DistancePointToSegment(a, p, q) <= touchDistance) return true;
        hit = b;
        if (DistancePointToSegment(b, p, q) <= touchDistance) return true;
        hit = p;
        if (DistancePointToSegment(p, a, b) <= touchDistance) return true;
        hit = q;
        return DistancePointToSegment(q, a, b) <= touchDistance;
    }

    public static bool SplitAlongPath(
        IList<Vector2> polygon,
        IList<Vector2> cutPath,
        out List<Vector2> pieceA,
        out List<Vector2> pieceB)
    {
        pieceA = new List<Vector2>();
        pieceB = new List<Vector2>();

        var poly = new List<Vector2>(polygon);
        Vector2 enter = cutPath[0];
        Vector2 exit = cutPath[cutPath.Count - 1];

        if (!InsertPointOnEdge(poly, enter) || !InsertPointOnEdge(poly, exit))
            return false;

        int enterIndex = IndexOfPoint(poly, enter);
        int exitIndex = IndexOfPoint(poly, exit);
        if (enterIndex < 0 || exitIndex < 0 || enterIndex == exitIndex)
            return false;

        List<Vector2> chainA = Walk(poly, enterIndex, exitIndex, 1);
        List<Vector2> chainB = Walk(poly, enterIndex, exitIndex, -1);

        pieceA = Combine(chainA, cutPath);
        pieceB = Combine(chainB, cutPath);
        return pieceA.Count >= 3 && pieceB.Count >= 3;
    }

    // 중심축을 따라 양 끝에 붙은 얇은 띠를 잘라냅니다. 전체가 얇으면 false를 돌려줍니다.
    // along: 중심축 방향, normal: 중심축에 수직인 방향, halfLimit: 중심축에서 한쪽으로 허용하는 굵기
    public static bool TryTrimThinEnds(
        List<Vector2> polygon,
        Vector2 origin,
        Vector2 along,
        Vector2 normal,
        float halfLimit,
        float minTrim,
        float bumpWidth,
        float bumpHeight,
        out List<Vector2> trimmed)
    {
        trimmed = polygon;
        if (!GetThickRange(polygon, origin, along, normal, halfLimit, out float thickMin, out float thickMax))
            return false;

        // 끝에서 bumpHeight 안에 옆으로 넓게 퍼지면, 꺾는 모서리에 남은 작은 턱입니다.
        // 턱까지 잘라서 옆의 잘린 선과 한 줄로 이어지게 합니다.
        if (GetThickRange(polygon, origin, along, normal, halfLimit + bumpWidth, out float wideMin, out float wideMax))
        {
            if (thickMax - wideMax <= bumpHeight)
                thickMax = wideMax;
            if (wideMin - thickMin <= bumpHeight)
                thickMin = wideMin;
        }

        float allMin = float.MaxValue;
        float allMax = float.MinValue;
        foreach (Vector2 point in polygon)
        {
            float high = Vector2.Dot(point - origin, along);
            allMin = Mathf.Min(allMin, high);
            allMax = Mathf.Max(allMax, high);
        }

        if (allMax - thickMax > minTrim)
            trimmed = ClipEnd(trimmed, origin, along, thickMax);
        if (thickMin - allMin > minTrim)
            trimmed = ClipEnd(trimmed, origin, -along, -thickMin);

        return trimmed.Count >= 3;
    }

    // 중심축에서 halfLimit보다 멀리 뻗은 부분의 위아래 범위를 구합니다. 없으면 false입니다.
    static bool GetThickRange(
        List<Vector2> polygon,
        Vector2 origin,
        Vector2 along,
        Vector2 normal,
        float halfLimit,
        out float thickMin,
        out float thickMax)
    {
        thickMin = float.MaxValue;
        thickMax = float.MinValue;

        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 a = polygon[i] - origin;
            Vector2 b = polygon[(i + 1) % polygon.Count] - origin;
            float sideA = Vector2.Dot(a, normal);
            float sideB = Vector2.Dot(b, normal);
            float highA = Vector2.Dot(a, along);
            float highB = Vector2.Dot(b, along);

            if (Mathf.Abs(sideA) > halfLimit)
            {
                thickMin = Mathf.Min(thickMin, highA);
                thickMax = Mathf.Max(thickMax, highA);
            }

            // 변이 기준 굵기를 넘나드는 정확한 위치도 포함합니다.
            for (int s = -1; s <= 1; s += 2)
            {
                float limit = halfLimit * s;
                if ((sideA > limit) == (sideB > limit))
                    continue;

                float high = Mathf.Lerp(highA, highB, (limit - sideA) / (sideB - sideA));
                thickMin = Mathf.Min(thickMin, high);
                thickMax = Mathf.Max(thickMax, high);
            }
        }

        return thickMin <= thickMax;
    }

    // direction 쪽으로 limit을 넘는 부분을 잘라냅니다.
    static List<Vector2> ClipEnd(List<Vector2> polygon, Vector2 origin, Vector2 direction, float limit)
    {
        var result = new List<Vector2>();
        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[(i + 1) % polygon.Count];
            float insideA = limit - Vector2.Dot(a - origin, direction);
            float insideB = limit - Vector2.Dot(b - origin, direction);

            if (insideA >= 0f)
                result.Add(a);
            if ((insideA >= 0f) != (insideB >= 0f))
                result.Add(Vector2.Lerp(a, b, insideA / (insideA - insideB)));
        }

        return CleanPolygon(result);
    }

    // 조각의 테두리 중에서 '새로 잘린 면'만 골라 돌려줍니다.
    public static List<List<Vector2>> GetCutEdges(IList<Vector2> piece, IList<Vector2> originalOutline)
    {
        var edges = new List<List<Vector2>>();
        int count = piece.Count;
        var isCut = new bool[count];
        int start = 0;

        for (int i = 0; i < count; i++)
        {
            isCut[i] = IsCutEdge(piece[i], piece[(i + 1) % count], originalOutline);
            if (!isCut[i])
                start = i;
        }

        List<Vector2> current = null;
        for (int n = 0; n < count; n++)
        {
            int i = (start + n) % count;
            if (!isCut[i])
            {
                current = null;
                continue;
            }

            if (current == null)
            {
                current = new List<Vector2> { piece[i] };
                edges.Add(current);
            }
            current.Add(piece[(i + 1) % count]);
        }

        return edges;
    }

    // 원래 외곽선에서 떨어져 있고 그림 안쪽을 지나면 잘린 면입니다.
    static bool IsCutEdge(Vector2 a, Vector2 b, IList<Vector2> outline)
    {
        const float tolerance = 0.01f;
        Vector2 middle = (a + b) * 0.5f;
        if (!PointInPolygon(middle, outline))
            return false;

        return DistanceToOutline(a, outline) > tolerance
            || DistanceToOutline(middle, outline) > tolerance
            || DistanceToOutline(b, outline) > tolerance;
    }

    static float DistanceToOutline(Vector2 point, IList<Vector2> outline)
    {
        float best = float.MaxValue;
        for (int i = 0; i < outline.Count; i++)
            best = Mathf.Min(best, DistancePointToSegment(point, outline[i], outline[(i + 1) % outline.Count]));
        return best;
    }

    public static Mesh BuildMesh(IList<Vector2> worldPolygon, SpriteRenderer source)
    {
        var cleaned = CleanPolygon(worldPolygon);
        var vertices = new Vector3[cleaned.Count];
        var uvs = new Vector2[cleaned.Count];

        for (int i = 0; i < cleaned.Count; i++)
        {
            Vector3 local = source.transform.InverseTransformPoint(cleaned[i]);
            vertices[i] = local;
            uvs[i] = LocalToUv(source, local);
        }

        var mesh = new Mesh { name = "CutPiece" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(Triangulate(cleaned), 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static List<Vector2> Combine(List<Vector2> chainEnterToExit, IList<Vector2> cutPath)
    {
        var piece = new List<Vector2>(chainEnterToExit);
        for (int i = cutPath.Count - 2; i >= 1; i--)
            AddUniquePoint(piece, cutPath[i]);
        return CleanPolygon(piece);
    }

    static List<Vector2> Walk(List<Vector2> polygon, int from, int to, int step)
    {
        var chain = new List<Vector2>();
        int index = from;
        chain.Add(polygon[index]);

        int guard = 0;
        while (index != to && guard++ <= polygon.Count)
        {
            index = (index + step + polygon.Count) % polygon.Count;
            chain.Add(polygon[index]);
        }

        return chain;
    }

    static bool InsertPointOnEdge(List<Vector2> polygon, Vector2 point)
    {
        if (IndexOfPoint(polygon, point) >= 0)
            return true;

        int bestEdge = -1;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[(i + 1) % polygon.Count];
            float distance = DistancePointToSegment(point, a, b);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestEdge = i;
            }
        }

        if (bestEdge < 0 || bestDistance > 0.02f)
            return false;

        polygon.Insert(bestEdge + 1, point);
        return true;
    }

    static List<int> Triangulate(IList<Vector2> polygon)
    {
        var triangles = new List<int>();
        int count = polygon.Count;
        if (count < 3)
            return triangles;

        var ids = new List<int>(count);
        for (int i = 0; i < count; i++)
            ids.Add(i);

        bool counterClockwise = SignedArea(polygon) > 0f;
        int guard = 0;

        while (ids.Count > 3 && guard++ < count * count)
        {
            bool clipped = false;
            for (int i = 0; i < ids.Count; i++)
            {
                int prev = ids[(i - 1 + ids.Count) % ids.Count];
                int curr = ids[i];
                int next = ids[(i + 1) % ids.Count];

                Vector2 a = polygon[prev];
                Vector2 b = polygon[curr];
                Vector2 c = polygon[next];

                if (!IsConvex(a, b, c, counterClockwise))
                    continue;
                if (ContainsOtherPoint(polygon, ids, prev, curr, next, a, b, c))
                    continue;

                if (counterClockwise)
                {
                    triangles.Add(prev);
                    triangles.Add(curr);
                    triangles.Add(next);
                }
                else
                {
                    triangles.Add(prev);
                    triangles.Add(next);
                    triangles.Add(curr);
                }

                ids.RemoveAt(i);
                clipped = true;
                break;
            }

            if (!clipped)
                break;
        }

        if (ids.Count == 3)
        {
            if (counterClockwise)
            {
                triangles.Add(ids[0]);
                triangles.Add(ids[1]);
                triangles.Add(ids[2]);
            }
            else
            {
                triangles.Add(ids[0]);
                triangles.Add(ids[2]);
                triangles.Add(ids[1]);
            }
        }

        return triangles;
    }

    static bool ContainsOtherPoint(
        IList<Vector2> polygon,
        List<int> ids,
        int prev,
        int curr,
        int next,
        Vector2 a,
        Vector2 b,
        Vector2 c)
    {
        foreach (int id in ids)
        {
            if (id == prev || id == curr || id == next)
                continue;
            if (PointInTriangle(polygon[id], a, b, c))
                return true;
        }
        return false;
    }

    static bool IsConvex(Vector2 a, Vector2 b, Vector2 c, bool counterClockwise)
    {
        float cross = Cross(b - a, c - b);
        return counterClockwise ? cross > Epsilon : cross < -Epsilon;
    }

    static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float c1 = Cross(b - a, p - a);
        float c2 = Cross(c - b, p - b);
        float c3 = Cross(a - c, p - c);
        bool hasNegative = c1 < -Epsilon || c2 < -Epsilon || c3 < -Epsilon;
        bool hasPositive = c1 > Epsilon || c2 > Epsilon || c3 > Epsilon;
        return !(hasNegative && hasPositive);
    }

    static Vector2 LocalToUv(SpriteRenderer renderer, Vector2 local)
    {
        Sprite sprite = renderer.sprite;
        if (renderer.flipX) local.x = -local.x;
        if (renderer.flipY) local.y = -local.y;

        Vector2 pixel = local * sprite.pixelsPerUnit + sprite.pivot;
        Rect rect = sprite.textureRect;
        Texture texture = sprite.texture;

        return new Vector2(
            (rect.x + pixel.x) / texture.width,
            (rect.y + pixel.y) / texture.height
        );
    }

    static float SignedArea(IList<Vector2> polygon)
    {
        float area = 0f;
        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[(i + 1) % polygon.Count];
            area += a.x * b.y - b.x * a.y;
        }
        return area * 0.5f;
    }

    static bool TryIntersect(
        Vector2 a,
        Vector2 b,
        Vector2 p,
        Vector2 q,
        out Vector2 hit,
        out float t)
    {
        hit = default;
        t = 0f;

        Vector2 r = b - a;
        Vector2 s = q - p;
        float denom = Cross(r, s);
        if (Mathf.Abs(denom) < Epsilon)
            return false;

        t = Cross(p - a, s) / denom;
        float u = Cross(p - a, r) / denom;
        if (t < 0f || t > 1f || u < 0f || u > 1f)
            return false;

        hit = a + t * r;
        return true;
    }

    static bool ContainsHit(List<PathHit> hits, Vector2 point)
    {
        foreach (PathHit hit in hits)
        {
            if ((hit.point - point).sqrMagnitude <= 0.0001f)
                return true;
        }
        return false;
    }

    static void AddUniquePoint(List<Vector2> points, Vector2 point)
    {
        if (points.Count > 0 && (points[points.Count - 1] - point).sqrMagnitude <= 0.0001f)
            return;
        points.Add(point);
    }

    static int IndexOfPoint(List<Vector2> points, Vector2 point)
    {
        for (int i = 0; i < points.Count; i++)
        {
            if ((points[i] - point).sqrMagnitude <= 0.0001f)
                return i;
        }
        return -1;
    }

    static List<Vector2> CleanPolygon(IList<Vector2> polygon)
    {
        var cleaned = new List<Vector2>();
        foreach (Vector2 point in polygon)
            AddUniquePoint(cleaned, point);

        if (cleaned.Count > 1 &&
            (cleaned[0] - cleaned[cleaned.Count - 1]).sqrMagnitude <= 0.0001f)
            cleaned.RemoveAt(cleaned.Count - 1);

        return cleaned;
    }

    static float DistancePointToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lengthSq = ab.sqrMagnitude;
        if (lengthSq < Epsilon)
            return (point - a).magnitude;

        float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSq);
        return (point - (a + ab * t)).magnitude;
    }

    static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }
}