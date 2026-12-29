using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 가위가 닫힐 때마다 헤어볼이 튀어나와 두 조각으로 잘리는 이펙트입니다.
public class WoolCutEffect : MonoBehaviour
{
    public static WoolCutEffect Instance { get; private set; }

    [Header("헤어볼")]
    public Sprite[] hairballs;
    [Tooltip("가위질 한 번에 나오는 개수")]
    public int ballsPerSnip = 3;
    [Tooltip("헤어볼이 나오는 간격(초)")]
    public float spawnInterval = 0.05f;
    public float ballScale = 0.12f;
    [Tooltip("날 끝에서 이 거리 안의 랜덤한 위치에 나옵니다.")]
    public float spawnRadius = 0.15f;

    [Header("움직임")]
    [Tooltip("커지는 시간(초)")]
    public float popTime = 0.08f;
    [Tooltip("잘린 뒤 날아가는 시간(초)")]
    public float flyTime = 0.5f;
    public float sideSpeed = 2f;
    public float upSpeed = 2f;
    public float gravity = 9f;
    public float spinSpeed = 360f;

    [Header("그리기 순서")]
    [Tooltip("양(최대 20)보다 앞, 자르는 선(30)과 가위(31)보다 뒤")]
    public int sortingOrder = 29;

    // 그림 한 장마다 미리 만들어 둘 자르는 각도의 수
    const int CutsPerSprite = 4;

    // 미리 잘라 둔 헤어볼 하나 (조각 2개)
    class CutShape
    {
        public Material material;
        public float cutAngle;
        public readonly Mesh[] meshes = new Mesh[2];
        public readonly Vector2[] offsets = new Vector2[2];  // 헤어볼 중심에서 조각 중심까지
    }

    // 화면에 보이는 조각 하나
    class Half
    {
        public Transform transform;
        public MeshFilter filter;
        public MeshRenderer renderer;
    }

    readonly List<CutShape> shapes = new List<CutShape>();
    readonly Stack<Half> pool = new Stack<Half>();

    void Awake()
    {
        Instance = this;
        BuildShapes();
    }

    // 가위가 한 번 닫힐 때 CutCursor가 부릅니다.
    public void Play(Transform source, Vector2 direction)
    {
        if (shapes.Count == 0)
            return;

        for (int i = 0; i < ballsPerSnip; i++)
            StartCoroutine(PlayBall(source, direction, i * spawnInterval));
    }

    IEnumerator PlayBall(Transform source, Vector2 direction, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);
        if (source == null)
            yield break;

        CutShape shape = shapes[Random.Range(0, shapes.Count)];
        float scale = ballScale * Random.Range(0.8f, 1.2f);
        Vector2 center = (Vector2)source.position + Random.insideUnitCircle * spawnRadius;

        // 자른 면이 커서가 나아가는 방향과 비슷하게 놓이도록 돌립니다.
        float moveAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float angle = moveAngle - shape.cutAngle + Random.Range(-30f, 30f);
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);

        var halves = new Half[2];
        var positions = new Vector2[2];
        var velocities = new Vector2[2];
        var spins = new float[2];
        for (int i = 0; i < 2; i++)
        {
            halves[i] = GetHalf(shape, i);
            Vector2 side = ((Vector2)(rotation * shape.offsets[i])).normalized;
            velocities[i] = side * sideSpeed * Random.Range(0.8f, 1.2f) + Vector2.up * upSpeed;
            spins[i] = spinSpeed * Random.Range(-1f, 1f);
        }

        // 1) 두 조각을 붙인 채로 뿅 커집니다.
        for (float time = 0f; time < popTime; time += Time.deltaTime)
        {
            float size = scale * 1.2f * (time / popTime);
            for (int i = 0; i < 2; i++)
                Place(halves[i], center + (Vector2)(rotation * shape.offsets[i]) * size, angle, size);
            yield return null;
        }

        for (int i = 0; i < 2; i++)
            positions[i] = center + (Vector2)(rotation * shape.offsets[i]) * scale;

        // 2) 두 조각으로 갈라져 날아가다가, 끝에서 작아집니다.
        for (float time = 0f; time < flyTime; time += Time.deltaTime)
        {
            float shrink = 1f - Mathf.InverseLerp(0.6f, 1f, time / flyTime);
            for (int i = 0; i < 2; i++)
            {
                velocities[i] += Vector2.down * gravity * Time.deltaTime;
                positions[i] += velocities[i] * Time.deltaTime;
                Place(halves[i], positions[i], angle + spins[i] * time, scale * shrink);
            }
            yield return null;
        }

        // 3) 다음에 다시 쓰도록 돌려놓습니다.
        foreach (Half half in halves)
        {
            half.transform.gameObject.SetActive(false);
            pool.Push(half);
        }
    }

    static void Place(Half half, Vector2 position, float angle, float size)
    {
        half.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        half.transform.localScale = Vector3.one * size;
    }

    Half GetHalf(CutShape shape, int index)
    {
        Half half = pool.Count > 0 ? pool.Pop() : CreateHalf();
        half.filter.sharedMesh = shape.meshes[index];
        half.renderer.sharedMaterial = shape.material;
        half.renderer.sortingOrder = sortingOrder;
        half.transform.localScale = Vector3.zero;
        half.transform.gameObject.SetActive(true);
        return half;
    }

    Half CreateHalf()
    {
        var piece = new GameObject("HairballHalf");
        piece.transform.SetParent(transform, false);
        return new Half
        {
            transform = piece.transform,
            filter = piece.AddComponent<MeshFilter>(),
            renderer = piece.AddComponent<MeshRenderer>()
        };
    }

    // 시작할 때 헤어볼을 여러 각도로 한 번만 잘라 둡니다.
    void BuildShapes()
    {
        if (hairballs == null)
            return;

        var cutter = new GameObject("HairballCutter");
        var source = cutter.AddComponent<SpriteRenderer>();

        foreach (Sprite sprite in hairballs)
        {
            if (sprite == null)
                continue;

            source.sprite = sprite;
            List<Vector2> outline = SpriteCutUtility.GetWorldOutline(source);
            var material = new Material(Shader.Find("Sprites/Default"));
            material.mainTexture = sprite.texture;

            for (int i = 0; i < CutsPerSprite; i++)
            {
                float angle = 180f * i / CutsPerSprite + Random.Range(-15f, 15f);
                if (TryCreateShape(source, outline, material, angle, out CutShape shape))
                    shapes.Add(shape);
            }
        }

        Destroy(cutter);

        if (shapes.Count == 0)
            Debug.LogWarning("헤어볼을 자르지 못했습니다. Hairballs에 스프라이트가 들어 있는지 확인하세요.");
    }

    static bool TryCreateShape(
        SpriteRenderer source, List<Vector2> outline, Material material, float angle, out CutShape shape)
    {
        shape = null;
        if (outline.Count < 3)
            return false;

        // 헤어볼 중심을 지나는 긴 직선으로 자릅니다.
        Vector2 center = source.sprite.bounds.center;
        Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
        var line = new List<Vector2> { center - direction * 10f, center + direction * 10f };

        if (!SpriteCutUtility.TryGetCutPath(line, outline, out List<Vector2> cutPath))
            return false;
        if (!SpriteCutUtility.SplitAlongPath(outline, cutPath, out List<Vector2> pieceA, out List<Vector2> pieceB))
            return false;

        shape = new CutShape { material = material, cutAngle = angle };
        shape.meshes[0] = BuildCenteredMesh(pieceA, source, center, out shape.offsets[0]);
        shape.meshes[1] = BuildCenteredMesh(pieceB, source, center, out shape.offsets[1]);
        return true;
    }

    // 조각이 자기 중심을 기준으로 회전하도록 메시를 옮깁니다.
    static Mesh BuildCenteredMesh(List<Vector2> piece, SpriteRenderer source, Vector2 center, out Vector2 offset)
    {
        Mesh mesh = SpriteCutUtility.BuildMesh(piece, source);
        Vector3 middle = mesh.bounds.center;
        Vector3[] vertices = mesh.vertices;
        for (int i = 0; i < vertices.Length; i++)
            vertices[i] -= middle;

        mesh.vertices = vertices;
        mesh.RecalculateBounds();
        offset = (Vector2)middle - center;
        return mesh;
    }
}