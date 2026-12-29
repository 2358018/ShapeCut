using UnityEngine;
using System.Collections;
public class SceneDivider : MonoBehaviour
{
    [Header("선의 방향")]
    [Tooltip("0이면 세로선, 90이면 가로선입니다.")]
    public float angle = 0f;

    [Header("선의 모양")]
    public float lineLength = 20f;
    public float lineWidth = 0.06f;
    public Color lineColor = Color.white;
    public float fadeSeconds = 0.5f;
    public int lineLayer = 25;
    LineRenderer line;
    EdgeCollider2D edge;
    void Awake()
    {
        line = gameObject.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;
        line.useWorldSpace = true;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = lineColor;
        line.endColor = lineColor;
        line.sortingOrder = lineLayer;

        edge = GetComponent<EdgeCollider2D>();
        if (edge == null)
            edge = gameObject.AddComponent<EdgeCollider2D>();
        edge.edgeRadius = lineWidth * 0.5f;
    }

    void Update()
    {
        DrawLine();
    }

    void DrawLine()
    {
        Vector2 direction = GetLineDirection();
        Vector2 center = transform.position;
        Vector2 start = center - direction * (lineLength * 0.5f);
        Vector2 end = center + direction * (lineLength * 0.5f);

        line.SetPosition(0, start);
        line.SetPosition(1, end);

        // Edge Collider는 오브젝트 기준 좌표를 사용합니다.
        Vector2 localStart = transform.InverseTransformPoint(start);
        Vector2 localEnd = transform.InverseTransformPoint(end);
        edge.points = new Vector2[] { localStart, localEnd };
        edge.edgeRadius = lineWidth * 0.5f;
    }
// 성공했을 때 가운데 선을 숨깁니다.
    public void Hide()
    {
        edge.enabled = false;
        StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        float time = 0f;
        while (time < fadeSeconds)
        {
            time += Time.deltaTime;
            Color color = lineColor;
            color.a = Mathf.Lerp(lineColor.a, 0f, time / fadeSeconds);
            line.startColor = color;
            line.endColor = color;
            yield return null;
        }
        line.enabled = false;
    }   
    // 선이 뻗어 나가는 방향
    public Vector2 GetLineDirection()
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
    }

    // 선에 수직인 방향. 왼쪽/오른쪽을 구분할 때 사용
    public Vector2 GetNormal()
    {
        Vector2 direction = GetLineDirection();
        return new Vector2(-direction.y, direction.x);
    }

    // 선에 수직이면서 WASD 가위 쪽을 향하는 방향.
    // 선이 세로에 가까우면 왼쪽, 가로에 가까우면 위쪽입니다. (45도가 경계)
    public Vector2 GetLeftNormal()
    {
        Vector2 normal = GetNormal();
        bool pointsLeft = Mathf.Abs(normal.x) >= Mathf.Abs(normal.y) ? normal.x < 0f : normal.y > 0f;
        return pointsLeft ? normal : -normal;
    }

    // 점이 선의 어느 쪽에 있는지. 양수면 한쪽, 음수면 반대쪽
    public float GetSide(Vector2 point)
    {
        Vector2 fromCenter = point - (Vector2)transform.position;
        return Vector2.Dot(fromCenter, GetNormal());
    }

    // 커서가 자기 쪽을 벗어나지 못하게 위치를 고친다
    // 커서가 자기 쪽을 벗어나지 못하게 위치를 고친다
    public Vector2 ClampToSide(Vector2 point, float allowedSide, float margin = 0f)
    {
        float side = GetSide(point);
        float limit = allowedSide >= 0f ? margin : -margin;

        if (allowedSide >= 0f && side >= limit)
            return point;
        if (allowedSide < 0f && side <= limit)
            return point;

        Vector2 normal = GetNormal();
        return point - normal * (side - limit);
    }
}