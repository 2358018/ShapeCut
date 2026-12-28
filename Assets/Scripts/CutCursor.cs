using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CutCursor : MonoBehaviour
{
    public enum ControlScheme
    {
        Wasd,
        ArrowKeys
    }

    public float moveSpeed = 5f;
    public float pointSpacing = 0.05f;
    public float touchRadius = 0.08f;
    public ControlScheme controls = ControlScheme.Wasd;
    public Color cursorColor = Color.yellow;
    public SpriteRenderer sketch;
    readonly List<Vector2> path = new List<Vector2>();
    LineRenderer line;
    bool cutting;
    Vector2 previousPosition;
    SceneDivider divider;
    float allowedSide;
    CircleCollider2D cursorCollider;

    void Awake()
    {
        line = gameObject.AddComponent<LineRenderer>();
        line.positionCount = 0;
        line.startWidth = 0.04f;
        line.endWidth = 0.04f;
        line.useWorldSpace = true;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = cursorColor;
        line.endColor = cursorColor;
        line.sortingOrder = 10;

        previousPosition = transform.position;
        CreateCursorVisual();   
        cursorCollider = GetComponent<CircleCollider2D>();
        divider = FindFirstObjectByType<SceneDivider>();
        if (divider != null)
            allowedSide = divider.GetSide(transform.position);
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;
        
        Vector3 beforeMove = transform.position;
        Vector2 input = ReadMoveInput(keyboard);
        if (input.sqrMagnitude > 0f)
            transform.position += (Vector3)(input.normalized * moveSpeed * Time.deltaTime);

        // 가운데 선을 넘지 못하게, 자기 쪽 경계로만 밀어냅니다.
        if (divider != null)
        {
            float cursorRadius = cursorCollider != null ? cursorCollider.radius : 0f;
            float lineHalfWidth = divider.lineWidth * 0.5f;
            float margin = cursorRadius + lineHalfWidth;

            Vector2 clamped = divider.ClampToSide(transform.position, allowedSide, margin);
            transform.position = new Vector3(clamped.x, clamped.y, transform.position.z);
        }

        Vector2 current = transform.position;
        bool touchingNow = IsTouchingCuttable(current);
        bool crossed = SegmentHitsCuttable(previousPosition, current);

        // 스프라이트에 닿거나 가로지르면 자르기를 시작합니다.
        if (!cutting && (touchingNow || crossed))
            BeginCut(previousPosition);

        if (cutting)
            RecordPoint();

        // 스프라이트 밖으로 나가면 자르기를 끝냅니다.
        if (cutting && !touchingNow)
            EndCut();

        previousPosition = current;
    }
     
    Vector2 ReadMoveInput(Keyboard keyboard)
    {
        Vector2 input = Vector2.zero;

        if (controls == ControlScheme.Wasd)
        {
            if (keyboard.wKey.isPressed) input.y += 1f;
            if (keyboard.sKey.isPressed) input.y -= 1f;
            if (keyboard.aKey.isPressed) input.x -= 1f;
            if (keyboard.dKey.isPressed) input.x += 1f;
        }
        else
        {
            if (keyboard.upArrowKey.isPressed) input.y += 1f;
            if (keyboard.downArrowKey.isPressed) input.y -= 1f;
            if (keyboard.leftArrowKey.isPressed) input.x -= 1f;
            if (keyboard.rightArrowKey.isPressed) input.x += 1f;
        }

        return input;
    }
    
    bool IsTouchingCuttable(Vector2 point)
    {
        Cuttable[] targets = FindObjectsByType<Cuttable>(FindObjectsSortMode.None);
        foreach (Cuttable target in targets)
        {
            if (!TryGetOutline(target, out List<Vector2> outline))
                continue;

            if (SpriteCutUtility.PointTouchesPolygon(point, outline, touchRadius))
                return true;
        }

        return false;
    }

    bool SegmentHitsCuttable(Vector2 start, Vector2 end)
    {
        Cuttable[] targets = FindObjectsByType<Cuttable>(FindObjectsSortMode.None);
        foreach (Cuttable target in targets)
        {
            if (!TryGetOutline(target, out List<Vector2> outline))
                continue;

            if (SpriteCutUtility.SegmentHitsPolygon(start, end, outline, touchRadius))
                return true;
        }

        return false;
    }

    bool TryGetOutline(Cuttable target, out List<Vector2> outline)
    {
        outline = null;
        if (target == null || target.cut || target.AlreadyCutBy(controls))
            return false;

        SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
        if (renderer == null || renderer.sprite == null)
            return false;

        outline = SpriteCutUtility.GetWorldOutline(renderer);
        return outline != null && outline.Count >= 3;
    }

    void BeginCut(Vector2 start)
    {
        cutting = true;
        path.Clear();
        path.Add(start);
        DrawPath();
    }

    void RecordPoint()
    {
        Vector2 current = transform.position;
        if (path.Count > 0 && (current - path[path.Count - 1]).sqrMagnitude < pointSpacing * pointSpacing)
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

        bool waitingForOtherCursor = false;
        if (path.Count >= 2)
            waitingForOtherCursor = TryRegisterCuts();

        path.Clear();

        // 다른 커서를 기다리는 동안에는 먼저 그은 선을 남겨 둡니다.
        if (!waitingForOtherCursor)
            line.positionCount = 0;
    }

    bool TryRegisterCuts()
    {
        bool registeredAny = false;
        bool performedAny = false;

        Cuttable[] targets = FindObjectsByType<Cuttable>(FindObjectsSortMode.None);
        foreach (Cuttable target in targets)
        {
            if (target == null || target.cut || target.AlreadyCutBy(controls))
                continue;

            if (!CanCut(target, path))
                continue;

            target.SaveCut(controls, path);
            registeredAny = true;

            // 두 커서가 모두 성공했을 때만 실제 자르기를 시작합니다.
            if (target.BothCutsReady)
            {
                PerformCombinedCut(target);
                performedAny = true;
            }
        }

        return registeredAny && !performedAny;
    }

    bool CanCut(Cuttable target, List<Vector2> cutLine)
    {
        SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
        if (renderer == null || renderer.sprite == null)
            return false;

        List<Vector2> outline = SpriteCutUtility.GetWorldOutline(renderer);
        if (!SpriteCutUtility.TryGetCutPath(cutLine, outline, out List<Vector2> cutPath))
            return false;

        return SpriteCutUtility.SplitAlongPath(outline, cutPath, out _, out _);
    }

    void PerformCombinedCut(Cuttable target)
    {
        SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
        if (renderer == null || renderer.sprite == null)
            return;

        List<Vector2> outline = SpriteCutUtility.GetWorldOutline(renderer);

        // 1) WASD 커서로 자른 뒤, 왼쪽 조각을 끕니다.
        if (!TrySplit(outline, target.wasdPath, out List<Vector2> firstA, out List<Vector2> firstB))
            return;

        ChoosePieces(firstA, firstB, false, out List<Vector2> afterWasd, out List<Vector2> leftDiscard);

        // 2) 방향키 커서로 남은 조각을 자른 뒤, 오른쪽 조각을 끕니다.
        List<Vector2> kept = afterWasd;
        List<Vector2> rightDiscard = null;
        if (TrySplit(afterWasd, target.arrowPath, out List<Vector2> secondA, out List<Vector2> secondB))
            ChoosePieces(secondA, secondB, true, out kept, out rightDiscard);

        target.cut = true;

        GameObject leftPiece = CreatePiece(target.gameObject, renderer, leftDiscard, "Left");
        leftPiece.SetActive(false);

        if (rightDiscard != null)
        {
            GameObject rightPiece = CreatePiece(target.gameObject, renderer, rightDiscard, "Right");
            rightPiece.SetActive(false);
        }

        CreatePiece(target.gameObject, renderer, kept, "Kept");
        ShowSimilarity(kept);
        ClearAllCutLines();
        Destroy(target.gameObject);
    }

    bool TrySplit(List<Vector2> outline, List<Vector2> cutLine, out List<Vector2> pieceA, out List<Vector2> pieceB)
    {
        pieceA = null;
        pieceB = null;
        if (cutLine == null)
            return false;

        if (!SpriteCutUtility.TryGetCutPath(cutLine, outline, out List<Vector2> cutPath))
            return false;

        return SpriteCutUtility.SplitAlongPath(outline, cutPath, out pieceA, out pieceB);
    }

    void ChoosePieces(
        List<Vector2> pieceA,
        List<Vector2> pieceB,
        bool hideRight,
        out List<Vector2> kept,
        out List<Vector2> discarded)
    {
        Vector2 centerA = GetCenter(pieceA);
        Vector2 centerB = GetCenter(pieceB);
        List<Vector2> left = centerA.x <= centerB.x ? pieceA : pieceB;
        List<Vector2> right = centerA.x <= centerB.x ? pieceB : pieceA;

        if (hideRight)
        {
            kept = left;
            discarded = right;
        }
        else
        {
            kept = right;
            discarded = left;
        }
    }

    void ClearAllCutLines()
    {
        CutCursor[] cursors = FindObjectsByType<CutCursor>(FindObjectsSortMode.None);
        foreach (CutCursor cursor in cursors)
            cursor.ClearCutLine();
    }

    public void ClearCutLine()
    {
        path.Clear();
        if (line != null)
            line.positionCount = 0;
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
        renderer.sharedMaterial.color = cursorColor;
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
