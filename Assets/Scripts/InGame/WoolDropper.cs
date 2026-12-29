using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 잘려 나간 조각 하나와 그 외곽선(월드 좌표)
public struct WoolPiece
{
    public GameObject piece;
    public List<Vector2> outline;
}

// 잘린 양털을 서서히 지우면서, 크기에 맞는 개수의 헤어볼로 바꿉니다.
public class WoolDropper : MonoBehaviour
{
    public static WoolDropper Instance { get; private set; }

    [Header("사라지기")]
    [Tooltip("양털이 다 사라질 때까지 걸리는 시간(초)")]
    public float fadeTime = 0.6f;
    [Range(0.5f, 1f)]
    [Tooltip("사라질 때 줄어드는 크기. 1이면 줄어들지 않습니다.")]
    public float endScale = 0.85f;

    [Header("헤어볼 개수")]
    [Range(0f, 3f)]
    [Tooltip("1이면 양털 면적만큼, 2면 두 배로 나옵니다.")]
    public float fillRatio = 1f;
    [Tooltip("한쪽에서 나오는 개수 (최소, 최대)")]
    public Vector2Int ballRange = new Vector2Int(5, 20);

    [Header("헤어볼 움직임")]
    [Tooltip("위로 튀는 속도 (최소, 최대)")]
    public Vector2 popUpSpeed = new Vector2(2f, 4f);
    [Tooltip("나온 자리에서 바깥쪽으로 떨어지는 거리 (최소, 최대)")]
    public Vector2 spread = new Vector2(0.3f, 1.5f);

    // 양털의 긴 쪽을 몇 칸으로 나눠 크기를 잴지
    const int GridSize = 24;

    MaterialPropertyBlock block;

    void Awake()
    {
        Instance = this;
        block = new MaterialPropertyBlock();
    }

    // side: 왼쪽 덩어리는 -1, 오른쪽 덩어리는 1
    public void Drop(List<WoolPiece> pieces, float side)
    {
        if (pieces.Count == 0)
            return;

        List<Vector2> points = SamplePoints(pieces, out float area, out Vector2 center);
        int count = GetBallCount(area);
        Debug.Log("잘린 양털 면적: " + area.ToString("0.00") + " / 헤어볼: " + count + "개");

        // 한꺼번에 줄어들도록 조각을 부모 하나에 묶습니다.
        var root = new GameObject("VanishingWool");
        root.transform.position = center;
        foreach (WoolPiece item in pieces)
            item.piece.transform.SetParent(root.transform, true);

        StartCoroutine(Vanish(root, points, count, side));
    }

    IEnumerator Vanish(GameObject root, List<Vector2> points, int count, float side)
    {
        MeshRenderer[] meshes = root.GetComponentsInChildren<MeshRenderer>();
        LineRenderer[] lines = root.GetComponentsInChildren<LineRenderer>();
        int spawned = 0;

        for (float time = 0f; time < fadeTime; time += Time.deltaTime)
        {
            float progress = time / fadeTime;

            // 처음에는 천천히, 끝으로 갈수록 빨리 투명해집니다.
            SetAlpha(meshes, lines, 1f - progress * progress);
            root.transform.localScale = Vector3.one * Mathf.Lerp(1f, endScale, progress);

            // 사라진 만큼 헤어볼을 내보냅니다.
            int target = Mathf.CeilToInt(count * progress);
            for (; spawned < target; spawned++)
                SpawnBall(points[spawned % points.Count], side);

            yield return null;
        }

        for (; spawned < count; spawned++)
            SpawnBall(points[spawned % points.Count], side);

        Destroy(root);
    }

    void SpawnBall(Vector2 position, float side)
    {
        if (WoolPopcorn.Instance != null)
            WoolPopcorn.Instance.SpawnFromWool(position, side, popUpSpeed, spread);
    }

    void SetAlpha(MeshRenderer[] meshes, LineRenderer[] lines, float alpha)
    {
        foreach (MeshRenderer mesh in meshes)
        {
            mesh.GetPropertyBlock(block);
            block.SetColor("_Color", new Color(1f, 1f, 1f, alpha));
            mesh.SetPropertyBlock(block);
        }

        // 잘린 면의 검은 선도 함께 지웁니다.
        foreach (LineRenderer line in lines)
        {
            Color color = line.startColor;
            color.a = alpha;
            line.startColor = color;
            line.endColor = color;
        }
    }

    int GetBallCount(float area)
    {
        float ballArea = WoolPopcorn.Instance != null ? WoolPopcorn.Instance.GetAverageBallArea() : 0f;
        if (ballArea <= 0f)
            return 0;

        int count = Mathf.RoundToInt(area / ballArea * fillRatio);
        return Mathf.Clamp(count, ballRange.x, ballRange.y);
    }

    // 격자점을 깔아 양털 안에 든 점만 모읍니다. 털이 겹친 곳도 한 번만 셉니다.
    static List<Vector2> SamplePoints(List<WoolPiece> pieces, out float area, out Vector2 center)
    {
        Vector2 min = pieces[0].outline[0];
        Vector2 max = min;
        foreach (WoolPiece item in pieces)
        {
            foreach (Vector2 point in item.outline)
            {
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
        }

        center = (min + max) * 0.5f;
        float cell = Mathf.Max(0.01f, Mathf.Max(max.x - min.x, max.y - min.y) / GridSize);

        var points = new List<Vector2>();
        for (float y = min.y + cell * 0.5f; y < max.y; y += cell)
        {
            for (float x = min.x + cell * 0.5f; x < max.x; x += cell)
            {
                var point = new Vector2(x, y);
                if (IsInsideAny(point, pieces))
                    points.Add(point);
            }
        }
        area = points.Count * cell * cell;

        // 너무 얇아서 점이 하나도 안 들어갔을 때
        if (points.Count == 0)
            points.Add(center);

        // 여기저기서 나오도록 순서를 섞습니다.
        for (int i = points.Count - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            Vector2 temp = points[i];
            points[i] = points[other];
            points[other] = temp;
        }
        return points;
    }

    static bool IsInsideAny(Vector2 point, List<WoolPiece> pieces)
    {
        foreach (WoolPiece item in pieces)
        {
            if (SpriteCutUtility.PointInPolygon(point, item.outline))
                return true;
        }
        return false;
    }
}