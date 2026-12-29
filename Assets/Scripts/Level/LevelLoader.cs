using UnityEngine;

// 게임 씬이 시작될 때, 고른 레벨에 맞게 양 / 밑그림 / 중심축 / 가위 위치를 바꿉니다.
// 커서와 SketchView가 Awake에서 위치와 투명도를 기억하므로, 그보다 먼저 실행해야 합니다.
[DefaultExecutionOrder(-100)]
public class LevelLoader : MonoBehaviour
{
    public static LevelLoader Instance { get; private set; }

    public LevelDatabase database;

    [Header("테스트 (게임 씬을 바로 실행했을 때)")]
    [Min(1)] public int testSheep = 1;
    [Min(1)] public int testLevel = 1;

    [Header("연결")]
    [Tooltip("씬에 놓아 둔 양. 이 자리에 고른 양을 만들고, 이 양은 지웁니다.")]
    public GameObject placeholderSheep;
    public SpriteRenderer sketch;
    public SpriteRenderer sketchFill;
    public SceneDivider divider;
    public CutCursor[] cursors;

    [Header("가위 시작 위치")]
    [Tooltip("중심에서 가위까지의 최대 거리. 양털보다 바깥이어야 합니다. 화면을 벗어나면 화면 끝에서 출발합니다.")]
    public float maxStartDistance = 5.5f;

    // 두 커서가 중심축의 어느 쪽인지 구분할 수 있을 만큼만 벌립니다.
    const float CursorGap = 0.001f;

    public SheepData Sheep { get; private set; }

    void Awake()
    {
        Instance = this;

        if (!GameSession.HasSelection)
            GameSession.Select(testSheep - 1, testLevel - 1);

        LevelSettings level = database != null
            ? database.GetLevel(GameSession.SheepIndex, GameSession.LevelIndex)
            : null;
        if (level == null)
        {
            Debug.LogError("레벨 데이터를 찾지 못해 씬에 놓인 그대로 시작합니다. (양 "
                + (GameSession.SheepIndex + 1) + ", 레벨 " + (GameSession.LevelIndex + 1) + ")");
            return;
        }

        Sheep = database.GetSheep(GameSession.SheepIndex);
        PlaceSheep();
        PlaceSketch(level);
        PlaceAxis(level);
    }

    void PlaceSheep()
    {
        if (Sheep.sheepPrefab == null)
        {
            Debug.LogWarning(Sheep.name + ": 양 프리팹이 비어 있어 씬에 놓인 양을 씁니다.");
            return;
        }

        Vector3 position = Vector3.zero;
        if (placeholderSheep != null)
        {
            position = placeholderSheep.transform.position;
            // Destroy는 프레임 끝에 지우므로, 그 전에 잘리거나 채점되지 않게 먼저 끕니다.
            placeholderSheep.SetActive(false);
            Destroy(placeholderSheep);
        }

        GameObject sheep = Instantiate(Sheep.sheepPrefab, position, Quaternion.identity);
        sheep.name = Sheep.sheepPrefab.name;
    }

    void PlaceSketch(LevelSettings level)
    {
        if (sketch == null)
            return;

        if (Sheep.sketch != null)
        {
            sketch.sprite = Sheep.sketch;
            bool hasFill = Sheep.sketchFill != null;
            if (sketchFill != null)
            {
                // 그림이 한 장뿐이면 전체가 칠해진 모양이므로, 양이 비치도록 채움의 투명도로 그립니다.
                if (!hasFill)
                {
                    Color color = sketch.color;
                    color.a = sketchFill.color.a;
                    sketch.color = color;
                }
                sketchFill.sprite = Sheep.sketchFill;
                sketchFill.enabled = hasFill;
            }
        }

        sketch.transform.localScale = Vector3.one * Sheep.sketchScale;
        sketch.transform.rotation = Quaternion.Euler(0f, 0f, level.sketchRotation);
    }

    void PlaceAxis(LevelSettings level)
    {
        if (divider == null)
            return;

        divider.angle = level.axisAngle;
        Vector2 left = divider.GetLeftNormal();
        Vector2 center = (Vector2)divider.transform.position - left * level.axisOffset;
        divider.transform.position = new Vector3(center.x, center.y, divider.transform.position.z);

        foreach (CutCursor cursor in cursors)
        {
            bool isWasd = cursor.controls == CutCursor.ControlScheme.Wasd;

            // 축의 끝에서 중심 쪽으로 출발합니다. 방향키 가위만 반대쪽 끝에서 출발할 수도 있습니다.
            Vector2 toStart = divider.GetLineDirection();
            if (level.arrowStartsOpposite && !isWasd)
                toStart = -toStart;
            Vector2 start = center + toStart * Mathf.Min(maxStartDistance, GetDistanceToScreenEdge(center, toStart));

            // WASD 가위는 항상 화면 왼쪽(축이 가로면 위쪽), 방향키 가위는 그 반대쪽입니다.
            float side = isWasd ? 1f : -1f;
            Vector2 position = start + left * (side * CursorGap);
            cursor.startDirection = -toStart;
            cursor.transform.position = new Vector3(position.x, position.y, cursor.transform.position.z);
        }
    }

    static float GetDistanceToScreenEdge(Vector2 from, Vector2 direction)
    {
        Camera cam = Camera.main;
        if (cam == null)
            return float.MaxValue;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector2 center = cam.transform.position;
        float distance = float.MaxValue;
        if (Mathf.Abs(direction.x) > 0.0001f)
            distance = Mathf.Min(distance, (center.x + Mathf.Sign(direction.x) * halfWidth - from.x) / direction.x);
        if (Mathf.Abs(direction.y) > 0.0001f)
            distance = Mathf.Min(distance, (center.y + Mathf.Sign(direction.y) * halfHeight - from.y) / direction.y);
        return distance;
    }
}
