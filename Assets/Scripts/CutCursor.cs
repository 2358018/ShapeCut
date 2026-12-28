using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CutCursor : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float pointSpacing = 0.05f;
    public SpriteRenderer sketch;
    readonly List<Vector2> path = new List<Vector2>();
    LineRenderer line;
    bool cutting;

    void Awake()
    {
        line = gameObject.AddComponent<LineRenderer>();
        line.positionCount = 0;
        line.startWidth = 0.04f;
        line.endWidth = 0.04f;
        line.useWorldSpace = true;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = Color.red;
        line.endColor = Color.red;
        line.sortingOrder = 10;

        CreateCursorVisual();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        Vector2 input = Vector2.zero;
        if (keyboard.wKey.isPressed) input.y += 1f;
        if (keyboard.sKey.isPressed) input.y -= 1f;
        if (keyboard.aKey.isPressed) input.x -= 1f;
        if (keyboard.dKey.isPressed) input.x += 1f;

        if (input.sqrMagnitude > 0f)
            transform.position += (Vector3)(input.normalized * moveSpeed * Time.deltaTime);

        if (keyboard.spaceKey.wasPressedThisFrame)
            BeginCut();

        if (cutting)
            RecordPoint();

        if (keyboard.spaceKey.wasReleasedThisFrame)
            EndCut();
    }

    void BeginCut()
    {
        cutting = true;
        path.Clear();
        path.Add(transform.position);
        DrawPath();
    }

    void RecordPoint()
    {
        Vector2 current = transform.position;
        if ((current - path[path.Count - 1]).sqrMagnitude < pointSpacing * pointSpacing)
            return;

        path.Add(current);
        DrawPath();
    }

    void EndCut()
    {
        if (!cutting)
            return;

        cutting = false;
        RecordPoint();

        if (path.Count >= 2)
            CutMarkedSprites();

        path.Clear();
        line.positionCount = 0;
    }

    void CutMarkedSprites()
    {
        Cuttable[] targets = FindObjectsByType<Cuttable>(FindObjectsSortMode.None);
        foreach (Cuttable target in targets)
        {
            SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null)
                continue;

            List<Vector2> outline = SpriteCutUtility.GetWorldOutline(renderer);
            if (!SpriteCutUtility.TryGetCutPath(path, outline, out List<Vector2> cutPath))
                continue;

            if (!SpriteCutUtility.SplitAlongPath(outline, cutPath, out List<Vector2> left, out List<Vector2> right))
                continue;

            GameObject pieceA = CreatePiece(target.gameObject, renderer, left, "A");
            GameObject pieceB = CreatePiece(target.gameObject, renderer, right, "B");

            Vector2 centerA = GetCenter(left);
            Vector2 centerB = GetCenter(right);

            List<Vector2> kept;
            if (centerA.x <= centerB.x)
            {
                pieceA.SetActive(false);
                kept = right;
            }
            else
            {
                pieceB.SetActive(false);
                kept = left;
            }

            ShowSimilarity(kept);
            Destroy(target.gameObject);
        }
    }
    Vector2 GetCenter(List<Vector2> polygon)
    {
        Vector2 sum = Vector2.zero;
        foreach (Vector2 point in polygon)
            sum += point;
        return sum / polygon.Count;
    }
    GameObject CreatePiece(GameObject source, SpriteRenderer renderer, List<Vector2> polygon, string suffix)
    {
        var piece = new GameObject(source.name + "_" + suffix);
        piece.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        piece.transform.localScale = source.transform.localScale;

        var filter = piece.AddComponent<MeshFilter>();
        filter.sharedMesh = SpriteCutUtility.BuildMesh(polygon, renderer);

        var meshRenderer = piece.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = renderer.sharedMaterial;
        meshRenderer.sortingLayerID = renderer.sortingLayerID;
        meshRenderer.sortingOrder = renderer.sortingOrder;

        var block = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block);
        block.SetTexture("_MainTex", renderer.sprite.texture);
        meshRenderer.SetPropertyBlock(block);
        return piece;
    }

    void DrawPath()
    {   
        line.positionCount = path.Count;
        for (int i = 0; i < path.Count; i++)
            line.SetPosition(i, path[i]);
    }

    void CreateCursorVisual()
    {
        var visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visual.name = "CursorVisual";
        visual.transform.SetParent(transform, false);
        visual.transform.localScale = Vector3.one * 0.15f;
        Destroy(visual.GetComponent<Collider>());

        var renderer = visual.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        renderer.sharedMaterial.color = Color.yellow;
        renderer.sortingOrder = 11;
    }
    void ShowSimilarity(List<Vector2> keptPiece)
    {
        if (sketch == null)
        {
            Debug.LogWarning("밑그림(sketch)이 비어 있습니다.");
            return;
        }

        List<Vector2> sketchOutline = SpriteCutUtility.GetWorldOutline(sketch);
        float percent = ShapeSimilarity.Compare(keptPiece, sketchOutline);

        if (SimilarityDisplay.Instance != null)
            SimilarityDisplay.Instance.Show(percent);

        Debug.Log("유사도: " + percent.ToString("0.0") + "%");
    }
}
