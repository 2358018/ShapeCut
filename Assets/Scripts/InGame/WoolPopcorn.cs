using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 가위가 닫힐 때마다 헤어볼이 팝콘처럼 튀어 올랐다가 바닥에 쌓이는 이펙트입니다.
public class WoolPopcorn : MonoBehaviour
{
    public static WoolPopcorn Instance { get; private set; }

    [Header("헤어볼")]
    public Sprite[] hairballs;
    [Tooltip("헤어볼이 나오는 간격(초)")]
    public float spawnInterval = 0.04f;

    [Header("크기")]
    [Tooltip("헤어볼 크기 (최소, 최대). 이 범위를 벗어난 크기는 나오지 않습니다.")]
    public Vector2 scaleRange = new Vector2(0.1f, 0.24f);
    [Range(1f, 5f)]
    [Tooltip("1이면 모든 크기가 고르게, 클수록 큰 헤어볼이 드물게 나옵니다.")]
    public float smallBias = 2f;

    [Header("개수")]
    [Tooltip("가위질 한 번에 튀어나오는 개수 (최소, 최대)")]
    public Vector2Int snipCount = new Vector2Int(2, 4);
    [Tooltip("공중에 동시에 떠 있을 수 있는 개수. 넘으면 그만큼 건너뜁니다.")]
    public int maxAirborne = 18;
    [Tooltip("화면에 쌓일 수 있는 최대 개수")]
    public int maxBalls = 150;

    [Header("튀어 오르기")]
    [Tooltip("위로 튀는 속도 (최소, 최대)")]
    public Vector2 upSpeed = new Vector2(5f, 8f);
    [Tooltip("클수록 빨리 떨어집니다.")]
    public float gravityScale = 1.5f;
    public float spinSpeed = 360f;
    [Tooltip("펑 하고 커지는 시간(초)")]
    public float popTime = 0.15f;

    [Header("쌓이기")]
    [Tooltip("화면 가운데에서 떨어질 곳까지의 거리 (최소, 최대)")]
    public Vector2 landingDistance = new Vector2(4f, 7.5f);
    [Tooltip("화면 맨 아래에서 바닥까지의 높이")]
    public float floorHeight = 0.3f;
    [Range(0f, 1f)] public float bounciness = 0.25f;
    [Range(0f, 1f)] public float friction = 0.6f;

    [Header("설정")]
    [Tooltip("헤어볼끼리만 부딪히게 하는 전용 레이어 번호. 비어 있는 번호를 쓰세요.")]
    public int hairballLayer = 8;
    [Tooltip("양(최대 20)과 가운데 선(25)보다 앞, 싹뚝 이펙트(29)보다 뒤")]
    public int sortingOrder = 28;

    readonly List<Rigidbody2D> airborneBalls = new List<Rigidbody2D>();
    readonly Collider2D[] contacts = new Collider2D[8];
    PhysicsMaterial2D bounceMaterial;
    float centerX;
    float floorY;
    int ballCount;

    void Awake()
    {
        Instance = this;
        bounceMaterial = new PhysicsMaterial2D("Hairball")
        {
            bounciness = bounciness,
            friction = friction
        };

        // 헤어볼 레이어는 자기 레이어하고만 부딪힙니다. (가운데 선, 커서는 통과)
        for (int layer = 0; layer < 32; layer++)
            Physics2D.IgnoreLayerCollision(hairballLayer, layer, layer != hairballLayer);
    }

    void Start()
    {
        BuildFloorAndWalls();
    }

    // 인스펙터에 잘못된 값을 넣어도 최소가 최대보다 커지지 않게 고칩니다.
    void OnValidate()
    {
        scaleRange.x = Mathf.Max(0.01f, scaleRange.x);
        scaleRange.y = Mathf.Max(scaleRange.x, scaleRange.y);
        snipCount.x = Mathf.Max(0, snipCount.x);
        snipCount.y = Mathf.Max(snipCount.x, snipCount.y);
    }

    // 카메라 크기에 맞춰 보이지 않는 바닥과 양옆 벽을 만듭니다.
    void BuildFloorAndWalls()
    {
        Camera cam = Camera.main;
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        centerX = cam.transform.position.x;
        floorY = cam.transform.position.y - halfHeight + floorHeight;

        CreateBox("Floor", new Vector2(centerX, floorY - 1f), new Vector2(halfWidth * 2f + 4f, 2f));
        CreateBox("LeftWall", new Vector2(centerX - halfWidth - 1f, floorY + 20f), new Vector2(2f, 44f));
        CreateBox("RightWall", new Vector2(centerX + halfWidth + 1f, floorY + 20f), new Vector2(2f, 44f));
    }

    void CreateBox(string boxName, Vector2 position, Vector2 size)
    {
        var box = new GameObject(boxName);
        box.layer = hairballLayer;
        box.transform.SetParent(transform);
        box.transform.position = position;

        var boxCollider = box.AddComponent<BoxCollider2D>();
        boxCollider.size = size;
        boxCollider.sharedMaterial = bounceMaterial;
    }

    // 가위가 한 번 닫힐 때 CutCursor가 부릅니다.
    public void Play(Vector2 position)
    {
        StartCoroutine(PopBalls(position));
    }

    IEnumerator PopBalls(Vector2 position)
    {
        // 정수 Random.Range는 최댓값을 빼고 뽑으므로 1을 더합니다.
        int count = Random.Range(snipCount.x, snipCount.y + 1);
        for (int i = 0; i < count; i++)
        {
            SpawnBall(position);
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    // 최소~최대 사이에서 크기를 뽑습니다. smallBias가 클수록 작은 쪽으로 치우칩니다.
    float GetRandomScale()
    {
        float amount = Mathf.Pow(Random.value, smallBias);
        return Mathf.Lerp(scaleRange.x, scaleRange.y, amount);
    }
    // 가위질할 때 나오는 헤어볼. 개수 제한을 넘으면 건너뜁니다.
    void SpawnBall(Vector2 position)
    {
        if (ballCount >= maxBalls || airborneBalls.Count >= maxAirborne)
            return;

        // 왼쪽 커서는 왼쪽으로, 오른쪽 커서는 오른쪽으로 보냅니다.
        float side = position.x < centerX ? -1f : 1f;
        float targetX = centerX + side * Random.Range(landingDistance.x, landingDistance.y);
        CreateBall(position, targetX, Random.Range(upSpeed.x, upSpeed.y));
    }

    // 사라지는 양털에서 나오는 헤어볼. WoolDropper가 개수를 정하므로 제한을 받지 않습니다.
    public void SpawnFromWool(Vector2 position, float side, Vector2 upRange, Vector2 spread)
    {
        float targetX = position.x + side * Random.Range(spread.x, spread.y);
        CreateBall(position, targetX, Random.Range(upRange.x, upRange.y));
    }

    // 헤어볼 하나가 차지하는 평균 면적. 그림은 타원으로, 크기는 scaleRange와 smallBias로 계산합니다.
    public float GetAverageBallArea()
    {
        if (hairballs == null || hairballs.Length == 0)
            return 0f;

        float spriteArea = 0f;
        foreach (Sprite sprite in hairballs)
            spriteArea += sprite.bounds.size.x * sprite.bounds.size.y * Mathf.PI * 0.25f;
        spriteArea /= hairballs.Length;

        float min = scaleRange.x;
        float range = scaleRange.y - scaleRange.x;
        float scaleSquared = min * min
            + 2f * min * range / (smallBias + 1f)
            + range * range / (2f * smallBias + 1f);
        return spriteArea * scaleSquared;
    }
    void CreateBall(Vector2 position, float targetX, float up)
    {
        if (hairballs == null || hairballs.Length == 0)
            return;

        ballCount++;
        Sprite sprite = hairballs[Random.Range(0, hairballs.Length)];
        float scale = GetRandomScale();
        float radius = (sprite.bounds.extents.x + sprite.bounds.extents.y) * 0.5f * scale * 0.85f;
        position.y = Mathf.Max(position.y, floorY + radius);

        // 움직이는 몸통. 겹친 헤어볼의 앞뒤가 바뀌지 않도록 z를 조금씩 다르게 둡니다.
        var ball = new GameObject("Hairball");
        ball.layer = hairballLayer;
        ball.transform.SetParent(transform);
        ball.transform.position = new Vector3(position.x, position.y, -0.001f * ballCount);

        // 보이는 그림. 크기 연출이 충돌 크기에 영향을 주지 않도록 따로 둡니다.
        var visual = new GameObject("Visual");
        visual.transform.SetParent(ball.transform, false);
        var spriteRenderer = visual.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = sortingOrder;

        // 올라가는 동안에는 서로 통과합니다.
        var circle = ball.AddComponent<CircleCollider2D>();
        circle.radius = radius;
        circle.sharedMaterial = bounceMaterial;
        circle.isTrigger = true;

        // 큰 헤어볼일수록 무겁게 해서 작은 것에 쉽게 밀리지 않게 합니다.
        float relativeSize = scale / scaleRange.y;
        var body = ball.AddComponent<Rigidbody2D>();
        body.mass = relativeSize * relativeSize;
        body.gravityScale = gravityScale;
        body.linearDamping = 0f;
        body.angularDamping = 3f;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.linearVelocity = GetPopVelocity(position, radius, targetX, up);
        body.angularVelocity = spinSpeed * Random.Range(-1f, 1f);
        airborneBalls.Add(body);
        ball.AddComponent<WoolLandingSound>();

        StartCoroutine(PopVisual(visual.transform, sprite.bounds.center, scale));
    }

    // targetX에 떨어지도록 옆으로 가는 속도를 계산합니다.
    Vector2 GetPopVelocity(Vector2 position, float radius, float targetX, float up)
    {
        float gravity = -Physics2D.gravity.y * gravityScale;
        float height = position.y - (floorY + radius);
        float airTime = (up + Mathf.Sqrt(up * up + 2f * gravity * height)) / gravity;
        return new Vector2((targetX - position.x) / airTime, up);
    }
    void FixedUpdate()
    {
        for (int i = airborneBalls.Count - 1; i >= 0; i--)
        {
            Rigidbody2D body = airborneBalls[i];
            Collider2D ballCollider = body.GetComponent<Collider2D>();

            // 떨어지기 시작하면 바닥과 다른 헤어볼에 부딪히게 합니다.
            if (ballCollider.isTrigger)
            {
                if (body.linearVelocity.y <= 0f)
                    ballCollider.isTrigger = false;
                continue;
            }

            if (HasLanded(ballCollider))
                airborneBalls.RemoveAt(i);
        }
    }

    // 이미 바닥에 쌓인 헤어볼인지 봅니다. 착지 효과음이 이 값을 씁니다.
    public bool HasBallLanded(Collider2D ballCollider)
    {
        if (ballCollider == null || ballCollider.isTrigger)
            return false;

        Rigidbody2D body = ballCollider.attachedRigidbody;
        return body != null && !airborneBalls.Contains(body);
    }

    // 바닥이나 이미 쌓인 헤어볼에 닿았는지 검사합니다. 공중에서 서로 부딪힌 것은 세지 않습니다.
    bool HasLanded(Collider2D ballCollider)
    {
        int count = ballCollider.GetContacts(contacts);
        for (int i = 0; i < count; i++)
        {
            Rigidbody2D other = contacts[i].attachedRigidbody;
            if (other == null || !airborneBalls.Contains(other))
                return true;
        }
        return false;
    }

    // 작았다가 크게 부풀고, 원래 크기로 돌아옵니다.
    IEnumerator PopVisual(Transform visual, Vector2 spriteCenter, float scale)
    {
        // 부풀 때도 최대 크기를 넘지 않게 합니다. 큰 헤어볼일수록 덜 부풉니다.
        float peak = Mathf.Min(1.4f, scaleRange.y / scale);

        for (float time = 0f; time < popTime; time += Time.deltaTime)
        {
            float progress = time / popTime;
            float size = progress < 0.5f
                ? Mathf.Lerp(0.2f, peak, progress * 2f)
                : Mathf.Lerp(peak, 1f, progress * 2f - 1f);
            SetVisualSize(visual, spriteCenter, scale * size);
            yield return null;
        }
        SetVisualSize(visual, spriteCenter, scale);
    }

    static void SetVisualSize(Transform visual, Vector2 spriteCenter, float size)
    {
        visual.localScale = Vector3.one * size;
        visual.localPosition = -spriteCenter * size;
    }
}