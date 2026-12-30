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

    public enum MoveMode
    {
        Instant,  // 누른 방향으로 바로 꺾는 방식
        Steer     // 좌우 키로 진행 각도를 서서히 돌리는 방식
    }

    const string MoveModeKey = "CutMoveMode";

    // 두 커서가 함께 쓰는 이동 방식. 저장해 두면 게임을 다시 켜도 마지막 선택이 남습니다.
    public static MoveMode CurrentMoveMode { get; private set; }
    public static bool CanChangeMoveMode { get; private set; }
    public static event System.Action MoveModeChanged;

    public static void SetCanChangeMoveMode(bool canChange)
    {
        CanChangeMoveMode = canChange;
    }

    public static void ToggleMoveMode()
    {
        if (!CanChangeMoveMode)
            return;

        SetMoveMode(CurrentMoveMode == MoveMode.Instant ? MoveMode.Steer : MoveMode.Instant);
    }

    public static void SetMoveMode(MoveMode mode)
    {
        if (!CanChangeMoveMode || CurrentMoveMode == mode)
            return;

        CurrentMoveMode = mode;
        SaveMoveMode();
        if (MoveModeChanged != null)
            MoveModeChanged();
    }

    public static string GetMoveModeLabel()
    {
        return CurrentMoveMode == MoveMode.Steer ? "천천히 휘기" : "바로 꺾기";
    }

    // 처음 실행하면 Instant이고, 이후에는 마지막으로 쓴 방식을 불러옵니다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetMoveMode()
    {
        CanChangeMoveMode = false;
        MoveModeChanged = null;
        LoadMoveMode();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void LoadMoveModeBeforeScene()
    {
        LoadMoveMode();
    }

    static void LoadMoveMode()
    {
        int saved = PlayerPrefs.GetInt(MoveModeKey, (int)MoveMode.Instant);
        CurrentMoveMode = saved == (int)MoveMode.Steer ? MoveMode.Steer : MoveMode.Instant;
    }

    static void SaveMoveMode()
    {
        PlayerPrefs.SetInt(MoveModeKey, (int)CurrentMoveMode);
        PlayerPrefs.Save();
    }

    public float moveSpeed = 5f;
    [Header("각도 회전 방식 (좌우로 서서히 휘기)")]
    [Range(0f, 180f)]
    [Tooltip("최대로 꺾이는 각도. 0이면 직진, 90이면 완전히 옆, 180이면 시작 방향의 반대쪽입니다.")]
    public float maxSteerAngle = 180f;
    [Min(0f)]
    [Tooltip("키를 누를 때 1초에 꺾이는 각도. 클수록 빨리 꺾입니다.")]
    public float steerSpeed = 240f;
    [Min(0f)]
    [Tooltip("키를 뗐을 때 1초에 직진 쪽으로 돌아오는 각도. 0이면 꺾인 각도를 그대로 유지합니다.")]
    public float steerReturnSpeed = 240f;
    [Min(0f)]
    [Tooltip("진행 방향 키를 누르는 동안 1초에 직진 쪽으로 맞춰지는 각도. 0이면 보정하지 않습니다.")]
    public float steerAlignSpeed = 360f;

    [Header("이동 공통")]
    [Tooltip("시작할 때 나아가는 방향. 이 반대 방향으로는 갈 수 없습니다.")]
    public Vector2 startDirection = Vector2.down;
    [Tooltip("옆으로 가다가 반대쪽으로 꺾으려면 앞으로 이만큼 나아가야 합니다.")]
    public float minTurnGap = 0.2f;
    [Tooltip("화면 맨 아래보다 더 내려갈 수 있는 거리 (월드 단위)")]
    public float bottomExtra = 1f;
    [Tooltip("털이 애니메이션으로 커져도 잘리도록 판정용 선의 양끝을 늘리는 길이")]
    public float endExtension = 0.3f;
    Vector2 moveDirection;
    float lastSide;          // 마지막으로 옆으로 간 쪽 (-1, 0, 1)
    float forwardSinceSide;  // 그 뒤로 앞으로 나아간 거리
    MoveMode activeMoveMode; // 이 커서가 지금 쓰고 있는 이동 방식
    float steerAngle;        // 각도 회전 방식에서 직진 기준으로 꺾인 각도 (양수면 화면 오른쪽)

    // StageManager가 성공/실패를 판단할 때 읽는 값입니다.
    public bool HasRegisteredCut { get; private set; }     // 이 커서가 하나라도 잘랐는지
    public bool ReachedEnd { get; private set; }           // 더 나아갈 수 없는 끝에 도착했는지
    public bool CutCompleted { get; private set; }         // 두 커서의 자르기가 모두 끝났는지
    public float SimilarityPercent { get; private set; }   // 그때의 유사도

    // 앞으로 나아가는 방향 (비어 있으면 아래쪽)
    public Vector2 Forward
    {
        get { return startDirection.sqrMagnitude > 0.0001f ? startDirection.normalized : Vector2.down; }
    }

    // 진행 방향이 세로보다 가로에 가까우면 true (45도가 경계)
    public bool MovesHorizontally
    {
        get { return Mathf.Abs(Forward.x) > Mathf.Abs(Forward.y); }
    }

    // 앞으로 가는 키의 화면 방향. StartGuide도 이 값으로 키를 강조합니다.
    public Vector2 ForwardKeyDirection
    {
        get
        {
            return MovesHorizontally
                ? new Vector2(Mathf.Sign(Forward.x), 0f)
                : new Vector2(0f, Mathf.Sign(Forward.y));
        }
    }

    // 앞으로 가는 키의 정반대 키만 막습니다. 두 이동 방식과 StartGuide의 키 이미지가 함께 씁니다.
    public bool IsKeyAllowed(Vector2 keyDirection)
    {
        return Vector2.Dot(keyDirection, ForwardKeyDirection) > -0.5f;
    }

    // 옆으로 꺾는 키의 화면 방향. 세로로 가면 오른쪽(A/D), 가로로 가면 위쪽(W/S)입니다.
    Vector2 SideKeyDirection
    {
        get { return MovesHorizontally ? Vector2.up : Vector2.right; }
    }

    public float pointSpacing = 0.05f;
    public float touchRadius = 0.08f;
    public ControlScheme controls = ControlScheme.Wasd;
    public Color cursorColor = Color.yellow;
    [Tooltip("자르는 선의 두께")]
    public float lineWidth = 0.04f;
    [Tooltip("잘린 면 아웃라인 두께 (그림 기준 px)")]
    public float cutOutlinePixels = 5f;
    public Color cutOutlineColor = Color.black;
    public SpriteRenderer sketch;
    [Tooltip("중심 띠로 인정할 여유값 (0.01 = 1px)")]
    public float stripTolerance = 0.01f;
    [Tooltip("이 굵기 이하인 위아래 끝부분을 재봉선으로 보고 지웁니다. 두 커서에 같은 값을 넣으세요.")]
    public float seamThickness = 0.12f;
    [Tooltip("이보다 짧은 끝부분은 재봉선으로 보지 않고 그대로 둡니다.")]
    public float minSeamLength = 0.05f;
    [Header("가위 모양")]
    public GameObject scissorsPrefab;
    [Tooltip("가위 크기")]
    public float scissorsScale = 0.2f;
    [Tooltip("프리팹 중심에서 날 끝까지의 거리")]
    public Vector2 scissorsTip = new Vector2(0f, 0f);
    [Tooltip("1초에 회전하는 각도. 클수록 빨리 돕니다.")]
    public float turnSpeed = 720f;
    [Tooltip("가위질 속도. 2면 0.4초에 한 번 싹뚝합니다.")]
    public float snipSpeed = 2f;
    // 가위 손잡이 레이어 이름에 들어 있는 글자 (PSD: "레이어 1 복사", "레이어 2 복사 2")
    const string HandleLayerKeyword = "복사";

    readonly List<SpriteRenderer> handleRenderers = new List<SpriteRenderer>();
    Transform scissorsPivot;
    Animator scissorsAnimator;
    int lastSnip;    // 마지막으로 확인한 가위질 횟수
    float targetAngle;
    readonly List<Vector2> path = new List<Vector2>();
    // 이번에 잘려 나간 조각들
    readonly List<WoolPiece> leftPieces = new List<WoolPiece>();
    readonly List<WoolPiece> rightPieces = new List<WoolPiece>();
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
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;
        line.useWorldSpace = true;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = cursorColor;
        line.endColor = cursorColor;
        line.sortingOrder = 30;

        previousPosition = transform.position;
        CreateCursorVisual();
        moveDirection = Forward;
        targetAngle = Vector2.SignedAngle(Vector2.up, moveDirection);
        if (scissorsPivot != null)
            scissorsPivot.localRotation = Quaternion.Euler(0f, 0f, targetAngle);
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
        
        ApplyMoveMode();
        Vector2 input = ReadMoveInput(keyboard);
        if (activeMoveMode == MoveMode.Steer)
        {
            float sideInput = Vector2.Dot(input, SideKeyDirection);
            bool align = Vector2.Dot(input, ForwardKeyDirection) > 0f;
            MoveWithSteering(sideInput, align, Time.deltaTime);
        }
        else
        {
            UpdateMoveDirection(input);
            Move(moveSpeed * Time.deltaTime);
        }
        RotateScissors(moveDirection);

        Vector2 current = transform.position;
        SetScissorsMoving(current != previousPosition);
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
        UpdateSnipEffect();   // 추가
        previousPosition = current;

        // 더 나아갈 수 없으면 끝에 도착한 것입니다.
        if (!ReachedEnd && !CanMoveForward())
        {
            if (cutting)
            {
                Debug.LogWarning(name + ": 그림 밖으로 나가기 전에 화면 끝에 닿았습니다. 그림과 화면 끝 사이에 틈을 두세요.");
                EndCut();
            }
            ReachedEnd = true;
        }
    }
     
    // 카운트다운이나 결과 화면에서 커서가 꺼지면 가위질도 멈춥니다.
    void OnDisable()
    {
        SetScissorsMoving(false);
    }

    // 커서가 움직일 때만 가위 애니메이션을 재생합니다.
    void SetScissorsMoving(bool moving)
    {
        if (scissorsAnimator != null)
            scissorsAnimator.speed = moving ? snipSpeed : 0f;
    }
    // 가위가 닫힐 때마다(애니메이션 한 바퀴) 헤어볼 이펙트를 냅니다.
    void UpdateSnipEffect()
    {
        if (scissorsAnimator == null)
            return;

        float time = scissorsAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        int snip = Mathf.FloorToInt(time);
        if (snip == lastSnip)
            return;

        lastSnip = snip;
        if (cutting)
            SoundManager.PlayScissors();
        if (cutting && WoolCutEffect.Instance != null)
            WoolCutEffect.Instance.Play(transform, moveDirection);
        if (cutting && WoolPopcorn.Instance != null)             // 추가
            WoolPopcorn.Instance.Play(transform.position);       // 추가
    }
    // 커서 중심이 가운데 선에 가장 가까이 갈 수 있는 거리
    float GetCenterMargin()
    {
        float cursorRadius = cursorCollider != null ? cursorCollider.radius : 0f;
        return cursorRadius + divider.lineWidth * 0.5f;
    }

    // 몸통 위아래에 붙은 얇은 재봉선을 지웁니다. 남길 몸통이 없으면 false를 돌려줍니다.
    bool TryRemoveSeam(List<Vector2> piece, out List<Vector2> body)
    {
        body = piece;
        if (divider == null || piece == null)
            return true;

        // 커서가 다가갈 수 없는 띠보다 기준이 얇아지지 않게 합니다.
        float halfLimit = Mathf.Max(seamThickness * 0.5f, GetCenterMargin() + stripTolerance);
        return SpriteCutUtility.TryTrimThinEnds(
            piece,
            divider.transform.position,
            divider.GetLineDirection(),
            divider.GetNormal(),
            halfLimit,
            minSeamLength,
            pointSpacing * 2f,    // 경로를 pointSpacing마다 기록하므로, 꺾는 곳의 턱도 이 정도 크기입니다.
            pointSpacing * 1.2f,
            out body);
    }

    // 키를 누르면 방향을 바꿉니다. 안 누르면 가던 방향을 유지합니다.
    void UpdateMoveDirection(Vector2 input)
    {
        // 시작 방향의 반대쪽으로 가려는 만큼은 지웁니다.
        Vector2 forward = Forward;
        float along = Vector2.Dot(input, forward);
        if (along < 0f)
            input -= forward * along;

        if (input.sqrMagnitude <= 0.0001f)
            return;

        Vector2 direction = input.normalized;
        if (IsTurningBack(direction))
            return;

        moveDirection = direction;
    }

    // 옆으로 가다가 곧바로 반대쪽 옆으로 가려는지 검사합니다. (선이 겹치는 것을 막습니다)
    bool IsTurningBack(Vector2 direction)
    {
        bool sideways = Mathf.Abs(Vector2.Dot(direction, Forward)) < 0.01f;
        return sideways
            && GetSideAmount(direction) * lastSide < 0f
            && forwardSinceSide < minTurnGap;
    }

    // 앞 방향을 기준으로 옆으로 얼마나 갔는지. 부호가 다르면 서로 반대쪽입니다.
    float GetSideAmount(Vector2 move)
    {
        Vector2 forward = Forward;
        return forward.x * move.y - forward.y * move.x;
    }

    // 이동 방식이 바뀌었으면, 이전 방식의 움직임을 지우고 직진부터 다시 시작합니다.
    void ApplyMoveMode()
    {
        if (activeMoveMode == CurrentMoveMode)
            return;

        activeMoveMode = CurrentMoveMode;
        steerAngle = 0f;
        moveDirection = Forward;
    }

    // 각도 회전 방식: 진행 각도를 서서히 돌립니다. 이동 속도는 항상 moveSpeed로 일정합니다.
    // sideInput: 꺾는 키 입력. 오른쪽(가로로 갈 때는 위쪽)이 양수입니다.
    // align: 진행 방향 키를 누르고 있으면 true. 중심축과 평행한 직진 방향으로 서서히 맞춥니다.
    void MoveWithSteering(float sideInput, bool align, float deltaTime)
    {
        // 앞 방향에 수직이면서, 꺾는 키의 화면 방향(오른쪽 또는 위쪽)을 향하는 방향
        Vector2 forward = Forward;
        Vector2 side = new Vector2(-forward.y, forward.x);
        if (Vector2.Dot(side, SideKeyDirection) < 0f)
            side = -side;

        float previousAngle = steerAngle;
        // 좌우 키가 먼저이고, 좌우를 누르지 않을 때만 보정합니다.
        float rotateSpeed = steerReturnSpeed;
        if (Mathf.Abs(sideInput) > 0.01f)
            rotateSpeed = steerSpeed;
        else if (align)
            rotateSpeed = steerAlignSpeed;
        steerAngle = Mathf.MoveTowards(steerAngle, sideInput * maxSteerAngle, rotateSpeed * deltaTime);

        // 회전 전후의 중간 각도로 움직여서 프레임 수가 달라도 거의 같은 곡선이 나오게 합니다.
        float radians = (previousAngle + steerAngle) * 0.5f * Mathf.Deg2Rad;
        Vector2 direction = forward * Mathf.Cos(radians) + side * Mathf.Sin(radians);

        Vector2 desired = (Vector2)transform.position + direction * (moveSpeed * deltaTime);
        Vector2 next = ClampPosition(desired);
        transform.position = new Vector3(next.x, next.y, transform.position.z);

        // 화면 옆이나 가운데 선에 막히면 각도를 되돌리고 직진합니다.
        bool blocked = (next - desired).sqrMagnitude > 0.00000001f;
        if (blocked)
            steerAngle = 0f;

        moveDirection = blocked ? forward : direction;
    }

    void Move(float distance)
    {
        Vector2 before = transform.position;
        Vector2 desired = before + moveDirection * distance;
        Vector2 next = ClampPosition(desired);

        // 화면 옆이나 가운데 선에 막히면, 남은 거리만큼 앞으로 꺾어서 나아갑니다.
        if ((next - desired).sqrMagnitude > 0.00000001f)
        {
            float remaining = Mathf.Max(0f, distance - (next - before).magnitude);
            next = ClampPosition(next + Forward * remaining);
            moveDirection = Forward;
        }

        transform.position = new Vector3(next.x, next.y, transform.position.z);

        Vector2 moved = next - before;
        float forwardMove = Vector2.Dot(moved, Forward);
        float sideMove = GetSideAmount(moved);
        if (Mathf.Abs(sideMove) > 0.00001f && forwardMove < 0.00001f)
        {
            lastSide = Mathf.Sign(sideMove);
            forwardSinceSide = 0f;
        }
        else
        {
            forwardSinceSide += forwardMove;
        }
    }

    // 화면 밖으로 나가거나 가운데 선을 넘지 않는 위치로 고칩니다.
    Vector2 ClampPosition(Vector2 position)
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            Vector2 center = cam.transform.position;
            Vector2 min = center - new Vector2(halfWidth, halfHeight);
            Vector2 max = center + new Vector2(halfWidth, halfHeight);

            // 나아가는 쪽의 화면 끝만 조금 더 나갈 수 있습니다.
            Vector2 exit = GetExitDirection();
            min += Vector2.Min(exit, Vector2.zero) * bottomExtra;
            max += Vector2.Max(exit, Vector2.zero) * bottomExtra;
            position.x = Mathf.Clamp(position.x, min.x, max.x);
            position.y = Mathf.Clamp(position.y, min.y, max.y);
        }

        if (divider != null)
            position = divider.ClampToSide(position, allowedSide, GetCenterMargin());

        return position;
    }

    // 앞으로 곧장 갔을 때 먼저 닿는 화면 끝의 방향 (위, 아래, 왼쪽, 오른쪽 중 하나)
    Vector2 GetExitDirection()
    {
        Vector2 forward = Forward;
        Camera cam = Camera.main;
        float aspect = cam != null ? cam.aspect : 1f;
        return Mathf.Abs(forward.x) > Mathf.Abs(forward.y) * aspect
            ? new Vector2(Mathf.Sign(forward.x), 0f)
            : new Vector2(0f, Mathf.Sign(forward.y));
    }

    // 축이 기울어져 있으면 화면 끝에 닿은 뒤에도 옆으로 미끄러질 수 있으므로,
    // 나가는 쪽으로 더 갈 수 있는지만 봅니다.
    bool CanMoveForward()
    {
        Vector2 position = transform.position;
        Vector2 next = ClampPosition(position + Forward * 0.01f);
        return Vector2.Dot(next - position, GetExitDirection()) > 0.0001f;
    }

    Vector2 ReadMoveInput(Keyboard keyboard)
    {
        Vector2 input = Vector2.zero;

        if (controls == ControlScheme.Wasd)
        {
            input += ReadKey(keyboard.wKey.isPressed, Vector2.up);
            input += ReadKey(keyboard.sKey.isPressed, Vector2.down);
            input += ReadKey(keyboard.aKey.isPressed, Vector2.left);
            input += ReadKey(keyboard.dKey.isPressed, Vector2.right);
        }
        else
        {
            input += ReadKey(keyboard.upArrowKey.isPressed, Vector2.up);
            input += ReadKey(keyboard.downArrowKey.isPressed, Vector2.down);
            input += ReadKey(keyboard.leftArrowKey.isPressed, Vector2.left);
            input += ReadKey(keyboard.rightArrowKey.isPressed, Vector2.right);
        }

        return input;
    }

    // 막힌 키는 누르지 않은 것으로 봅니다. 합치기 전에 걸러야 앞으로 가는 키와 상쇄되지 않습니다.
    Vector2 ReadKey(bool pressed, Vector2 direction)
    {
        return pressed && IsKeyAllowed(direction) ? direction : Vector2.zero;
    }
    
    bool IsTouchingCuttable(Vector2 point)
    {
        Cuttable[] targets = FindObjectsByType<Cuttable>(FindObjectsSortMode.None);
        foreach (Cuttable target in targets)
        {
            if (!TryGetOutlines(target, out List<List<Vector2>> outlines))
                continue;

            if (SpriteCutUtility.PointTouchesAnyOutline(point, outlines, touchRadius))
                return true;
        }

        return false;
    }

    bool SegmentHitsCuttable(Vector2 start, Vector2 end)
    {
        Cuttable[] targets = FindObjectsByType<Cuttable>(FindObjectsSortMode.None);
        foreach (Cuttable target in targets)
        {
            if (!TryGetOutlines(target, out List<List<Vector2>> outlines))
                continue;

            if (SpriteCutUtility.SegmentHitsAnyOutline(start, end, outlines, touchRadius))
                return true;
        }

        return false;
    }

    bool TryGetOutlines(Cuttable target, out List<List<Vector2>> outlines)
    {
        outlines = null;
        if (target == null || target.cut || target.AlreadyCutBy(controls))
            return false;

        SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
        if (renderer == null || renderer.sprite == null)
            return false;

        outlines = SpriteCutUtility.GetWorldOutlines(renderer);
        return outlines != null && outlines.Count > 0;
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
        var readyTargets = new List<Cuttable>();

        Cuttable[] targets = FindObjectsByType<Cuttable>(FindObjectsSortMode.None);
        List<Vector2> cutLine = ExtendEnds(path);  
        foreach (Cuttable target in targets)
        {
            if (target == null || target.cut || target.AlreadyCutBy(controls))
                continue;

            // 같은 커서 선이라도, 그림마다 외곽선이 다르므로 따로 검사합니다.
            if (!CanCut(target, cutLine))
            {
                Debug.Log(target.name + " 은(는) 이번 선으로 잘리지 않습니다.");
                continue;
            }

            target.SaveCut(controls, cutLine);
            registeredAny = true;
            HasRegisteredCut = true;
            Debug.Log(target.name + " 에 이번 커서 선을 저장했습니다.");

            if (target.BothCutsReady)
                readyTargets.Add(target);
        }

        // 준비된 그림이 있으면 한 번의 동작으로 모두 자릅니다.
        var remainingPieces = new List<List<Vector2>>();
        List<Vector2> largestPiece = null;  // 기존 방식 점수를 비교 출력할 때만 씁니다.
        float bestArea = -1f;

        foreach (Cuttable target in readyTargets)
        {
            List<Vector2> kept = PerformCombinedCut(target);
            performedAny = true;

            if (kept == null || kept.Count < 3)
                continue;

            remainingPieces.Add(kept);

            float area = Mathf.Abs(GetArea(kept));
            if (area > bestArea)
            {
                bestArea = area;
                largestPiece = kept;
            }
        }

        if (performedAny)
        {
            DropPieces();
            // 잘리지 않은 그림도 화면에 그대로 남으므로 함께 채점합니다.
            AddUncutOutlines(targets, remainingPieces);

            SimilarityResult result = GetSimilarity(remainingPieces, largestPiece);
            SimilarityPercent = result.Similarity;
            CutCompleted = true;

            if (SimilarityDisplay.Instance != null)
                SimilarityDisplay.Instance.Show(result);

            ClearAllCutLines();
        }

        return registeredAny && !performedAny;
    }
    // 모아 둔 조각을 왼쪽끼리, 오른쪽끼리 묶어 떨어뜨립니다.
    void DropPieces()
    {
        if (WoolDropper.Instance != null)
        {
            WoolDropper.Instance.Drop(leftPieces, -1f);
            WoolDropper.Instance.Drop(rightPieces, 1f);
        }
        else
        {
            Debug.LogWarning("WoolDropper가 없어 잘린 양털을 숨깁니다.");
            foreach (WoolPiece item in leftPieces) item.piece.SetActive(false);
            foreach (WoolPiece item in rightPieces) item.piece.SetActive(false);
        }

        leftPieces.Clear();
        rightPieces.Clear();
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

    List<Vector2> PerformCombinedCut(Cuttable target)
    {
        SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
        if (renderer == null || renderer.sprite == null)
            return null;

        // 이 그림만의 외곽선으로 자릅니다.
        List<Vector2> outline = SpriteCutUtility.GetWorldOutline(renderer);

        // 1) WASD 커서로 자른 뒤, 왼쪽 조각을 끕니다.
        if (!TrySplit(outline, target.wasdPath, out List<Vector2> firstA, out List<Vector2> firstB))
            return null;

        ChoosePieces(firstA, firstB, false, out List<Vector2> afterWasd, out List<Vector2> leftDiscard);

        // 2) 방향키 커서로 남은 조각을 자른 뒤, 오른쪽 조각을 끕니다.
        List<Vector2> kept = afterWasd;
        List<Vector2> rightDiscard = null;
        if (TrySplit(afterWasd, target.arrowPath, out List<Vector2> secondA, out List<Vector2> secondB))
            ChoosePieces(secondA, secondB, true, out kept, out rightDiscard);

        target.cut = true;

        GameObject leftPiece = CreatePiece(target.gameObject, renderer, leftDiscard, "Left");
        AddCutOutline(leftPiece, renderer, leftDiscard, outline);
        leftPieces.Add(new WoolPiece { piece = leftPiece, outline = leftDiscard });

        if (rightDiscard != null)
        {
            GameObject rightPiece = CreatePiece(target.gameObject, renderer, rightDiscard, "Right");
            AddCutOutline(rightPiece, renderer, rightDiscard, outline);
            rightPieces.Add(new WoolPiece { piece = rightPiece, outline = rightDiscard });
        }

        // 위아래 재봉선을 지웁니다. 얇은 띠만 남았다면 조각을 만들지 않고 모두 지웁니다.
        bool removeAll = !TryRemoveSeam(kept, out kept);
        if (!removeAll)
        {
            GameObject keptPiece = CreatePiece(target.gameObject, renderer, kept, "Kept");
            AddCutOutline(keptPiece, renderer, kept, outline);
        }

        Destroy(target.gameObject);
        return removeAll ? null : kept;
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
        // 축이 기울어져도 맞도록, 화면이 아니라 중심축을 기준으로 왼쪽과 오른쪽을 나눕니다.
        Vector2 rightward = divider != null ? -divider.GetLeftNormal() : Vector2.right;
        bool aIsLeft = Vector2.Dot(GetCenter(pieceA), rightward) <= Vector2.Dot(GetCenter(pieceB), rightward);
        List<Vector2> left = aIsLeft ? pieceA : pieceB;
        List<Vector2> right = aIsLeft ? pieceB : pieceA;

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
    float GetArea(List<Vector2> polygon)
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
        piece.transform.localScale = source.transform.lossyScale;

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
    // 잘린 면을 따라 아웃라인을 그립니다.
    void AddCutOutline(GameObject piece, SpriteRenderer renderer, List<Vector2> polygon, List<Vector2> originalOutline)
    {
        // 그림의 1px이 게임 화면에서 차지하는 크기
        float pixelSize = Mathf.Abs(renderer.transform.lossyScale.x) / renderer.sprite.pixelsPerUnit;
        float width = cutOutlinePixels * pixelSize;
        if (width <= 0f)
            return;

        foreach (List<Vector2> edge in SpriteCutUtility.GetCutEdges(polygon, originalOutline))
        {
            // 조각보다 아주 조금 앞에 놓습니다.
            var outlineObject = new GameObject("CutOutline");
            outlineObject.transform.position = new Vector3(0f, 0f, piece.transform.position.z - 0.01f);
            outlineObject.transform.SetParent(piece.transform, true);

            var outlineLine = outlineObject.AddComponent<LineRenderer>();
            outlineLine.useWorldSpace = false;
            outlineLine.material = new Material(Shader.Find("Sprites/Default"));
            outlineLine.startColor = cutOutlineColor;
            outlineLine.endColor = cutOutlineColor;
            outlineLine.startWidth = width;
            outlineLine.endWidth = width;
            outlineLine.numCornerVertices = 4;
            outlineLine.numCapVertices = 4;
            outlineLine.sortingLayerID = renderer.sortingLayerID;
            outlineLine.sortingOrder = renderer.sortingOrder;

            outlineLine.positionCount = edge.Count;
            for (int i = 0; i < edge.Count; i++)
                outlineLine.SetPosition(i, edge[i]);
        }
    }

    void DrawPath()
    {   
        line.positionCount = path.Count;
        for (int i = 0; i < path.Count; i++)
            line.SetPosition(i, path[i]);
    }

        void CreateCursorVisual()
    {
        // 가위가 연결되지 않았으면 예전처럼 점을 보여 줍니다.
        if (scissorsPrefab == null)
        {
            CreateDotVisual();
            return;
        }

        // 회전의 중심이 되는 빈 오브젝트 (커서 위치 = 날 끝)
        scissorsPivot = new GameObject("ScissorsPivot").transform;
        scissorsPivot.SetParent(transform, false);

        // 가위를 만들고, 날 끝이 회전 중심에 오도록 옮깁니다.
        GameObject scissors = Instantiate(scissorsPrefab, scissorsPivot);
        scissors.transform.localRotation = Quaternion.identity;
        scissors.transform.localScale = Vector3.one * scissorsScale;
        scissors.transform.localPosition = -(Vector3)scissorsTip * scissorsScale;

        // 움직이기 전까지는 가위질을 멈춰 둡니다.
        scissorsAnimator = scissors.GetComponentInChildren<Animator>();
        SetScissorsMoving(false);

        // 가위 전체를 양과 자르는 선보다 앞에 그립니다.
        var group = scissors.AddComponent<UnityEngine.Rendering.SortingGroup>();
        group.sortingOrder = 31;

        // 손잡이만 골라 두었다가 cursorColor로 칠합니다. (날은 원래 색 유지)
        foreach (SpriteRenderer part in scissors.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (part.name.Contains(HandleLayerKeyword))
                handleRenderers.Add(part);
        }

        if (handleRenderers.Count == 0)
            Debug.LogWarning("이름에 '" + HandleLayerKeyword + "'가 들어간 가위 손잡이를 찾지 못했습니다.");

        ApplyCursorColor();
    }

    // 가위 손잡이와 자르는 선에 cursorColor를 적용합니다.
    void ApplyCursorColor()
    {
        foreach (SpriteRenderer handle in handleRenderers)
        {
            if (handle != null)
                handle.color = cursorColor;
        }

        if (line != null)
        {
            line.startColor = cursorColor;
            line.endColor = cursorColor;
        }
    }

    // 플레이 중에 인스펙터에서 색을 바꿔도 바로 반영합니다.
    void OnValidate()
    {
        if (Application.isPlaying)
            ApplyCursorColor();
    }

    void RotateScissors(Vector2 input)
    {
        if (scissorsPivot == null)
            return;

        // 키를 누르고 있을 때만 방향을 바꾸고, 멈추면 마지막 방향을 유지합니다.
        if (input.sqrMagnitude > 0f)
            targetAngle = Vector2.SignedAngle(Vector2.up, input);

        float angle = Mathf.MoveTowardsAngle(
            scissorsPivot.localEulerAngles.z, targetAngle, turnSpeed * Time.deltaTime);
        scissorsPivot.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    void CreateDotVisual()
    {
        var visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visual.name = "CursorVisual";
        visual.transform.SetParent(transform, false);
        visual.transform.localScale = Vector3.one * 0.15f;
        Destroy(visual.GetComponent<Collider>());

        var renderer = visual.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        renderer.sharedMaterial.color = cursorColor;
        renderer.sortingOrder = 31;
    }
    // 잘리지 않고 남은 그림의 외곽선을 채점 목록에 더합니다.
    void AddUncutOutlines(Cuttable[] targets, List<List<Vector2>> pieces)
    {
        foreach (Cuttable target in targets)
        {
            // 방금 잘린 그림은 cut이 true이므로 여기서 빠집니다.
            if (target == null || target.cut)
                continue;

            SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
            if (renderer == null || !renderer.enabled || renderer.sprite == null)
                continue;

            List<Vector2> outline = SpriteCutUtility.GetWorldOutline(renderer);
            if (outline.Count >= 3)
                pieces.Add(outline);
        }
    }

    SimilarityResult GetSimilarity(List<List<Vector2>> pieces, List<Vector2> largestPiece)
    {
        if (sketch == null)
        {
            Debug.LogWarning("밑그림(sketch)이 비어 있어 유사도를 0%로 계산합니다.");
            return new SimilarityResult();
        }

        List<Vector2> sketchOutline = SpriteCutUtility.GetWorldOutline(sketch);
        // 덜 자름 가중치는 두 커서가 같아야 하므로 StageManager의 값을 함께 씁니다.
        StageManager stage = FindFirstObjectByType<StageManager>();
        float underCutWeight = stage != null ? stage.underCutWeight : 1f;
        SimilarityResult result = ShapeSimilarity.Compare(pieces, sketchOutline, underCutWeight);

        // 기준값을 조정할 때 참고하도록 가장 넓은 조각 하나만 채점한 점수도 출력합니다.
        float oldPercent = 0f;
        if (largestPiece != null)
            oldPercent = ShapeSimilarity.Compare(new List<List<Vector2>> { largestPiece }, sketchOutline, underCutWeight).Similarity;

        Debug.Log("유사도: " + result.Similarity.ToString("0.0") + "%"
            + " / 덜 자름: " + result.UnderCut.ToString("0.0") + "%"
            + " / 더 자름: " + result.OverCut.ToString("0.0") + "%"
            + " (가장 넓은 조각만: " + oldPercent.ToString("0.0") + "%, 채점한 조각: " + pieces.Count + "개)");
        return result;
    }
    List<Vector2> ExtendEnds(List<Vector2> source)
    {
        var result = new List<Vector2>(source);
        int last = source.Count - 1;
        Vector2 startDir = (source[0] - source[1]).normalized;
        Vector2 endDir = (source[last] - source[last - 1]).normalized;
        result.Insert(0, source[0] + startDir * endExtension);
        result.Add(source[last] + endDir * endExtension);
        return result;
    }
}
