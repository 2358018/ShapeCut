using System;
using UnityEngine;
using UnityEngine.UI;

// 카운트다운 동안 보이는 화살표와 키 이미지를 가위의 시작 위치와 진행 방향에 맞춥니다.
// 켜고 끄기와 깜빡임은 BlinkUI가 맡고, 여기서는 위치 / 회전 / 키 강조만 정합니다.
public class StartGuide : MonoBehaviour
{
    [Serializable]
    public class CursorGuide
    {
        public CutCursor cursor;
        [Tooltip("위쪽을 가리키는 화살표 그림")]
        public RectTransform arrow;
        [Tooltip("키 4개를 묶은 오브젝트")]
        public RectTransform keys;
        public Graphic up;
        public Graphic down;
        public Graphic left;
        public Graphic right;
    }

    public Canvas canvas;
    public SceneDivider divider;
    public CursorGuide[] guides;

    [Header("화살표 (월드 단위)")]
    [Tooltip("가위 시작 위치에서 앞으로 떨어진 거리")]
    public float arrowForward = 0.5f;
    [Tooltip("중심축에서 양옆으로 떨어진 거리")]
    public float arrowSide = 0.35f;
    [Tooltip("화살표 중심이 화면 끝에서 떨어져야 하는 최소 거리")]
    public float arrowScreenMargin = 0.45f;

    [Header("키 이미지 (UI 픽셀)")]
    [Tooltip("화면 구석에서 키 묶음의 중심까지의 거리 (가로, 세로)")]
    public Vector2 keyMargin = new Vector2(300f, 252f);
    [Tooltip("앞으로 가는 키의 크기 배율")]
    public float forwardKeyScale = 1.2f;
    [Range(0f, 1f)]
    [Tooltip("쓰지 않는 반대쪽 키의 불투명도. 0이면 완전히 숨깁니다.")]
    public float unusedKeyAlpha = 0.25f;

    CutCursor.MoveMode shownMode;

    // LevelLoader가 Awake에서 가위를 옮긴 뒤이므로 여기서 방향을 읽어도 됩니다.
    void Start()
    {
        shownMode = CutCursor.CurrentMoveMode;
        RefreshKeys();
    }

    // 화면 크기가 바뀌어도 맞도록, 안내가 보이는 동안 계속 맞춥니다.
    void LateUpdate()
    {
        if (shownMode != CutCursor.CurrentMoveMode)
        {
            shownMode = CutCursor.CurrentMoveMode;
            RefreshKeys();
        }

        foreach (CursorGuide guide in guides)
        {
            if (guide.cursor == null)
                continue;
            if (guide.arrow != null && guide.arrow.gameObject.activeInHierarchy)
                PlaceArrow(guide);
            if (guide.keys != null && guide.keys.gameObject.activeInHierarchy)
                PlaceKeys(guide);
        }
    }

    void RefreshKeys()
    {
        foreach (CursorGuide guide in guides)
            HighlightKeys(guide);
    }

    // WASD 가위는 축의 왼쪽(가로면 위쪽), 방향키 가위는 그 반대쪽입니다.
    static float GetSide(CutCursor cursor)
    {
        return cursor.controls == CutCursor.ControlScheme.Wasd ? 1f : -1f;
    }

    void PlaceArrow(CursorGuide guide)
    {
        Camera cam = Camera.main;
        if (cam == null || divider == null)
            return;

        Vector2 forward = guide.cursor.Forward;
        Vector2 position = (Vector2)guide.cursor.transform.position
            + forward * arrowForward
            + divider.GetLeftNormal() * (GetSide(guide.cursor) * arrowSide);

        // 화면 끝에서 출발해도 화살표가 잘리지 않게 합니다.
        Vector2 center = cam.transform.position;
        float halfHeight = cam.orthographicSize - arrowScreenMargin;
        float halfWidth = cam.orthographicSize * cam.aspect - arrowScreenMargin;
        position.x = Mathf.Clamp(position.x, center.x - halfWidth, center.x + halfWidth);
        position.y = Mathf.Clamp(position.y, center.y - halfHeight, center.y + halfHeight);

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
            (RectTransform)canvas.transform, cam.WorldToScreenPoint(position), uiCamera, out Vector3 uiPosition))
            guide.arrow.position = uiPosition;
        guide.arrow.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, forward));
    }

    // 출발하는 쪽 화면 구석 두 곳에 키 묶음을 하나씩 놓습니다.
    void PlaceKeys(CursorGuide guide)
    {
        Vector2 start = -guide.cursor.ForwardKeyDirection;
        float side = GetSide(guide.cursor);
        Vector2 corner = guide.cursor.MovesHorizontally
            ? new Vector2(start.x, side)      // WASD = 위, 방향키 = 아래
            : new Vector2(-side, start.y);    // WASD = 왼쪽, 방향키 = 오른쪽

        var canvasRect = (RectTransform)canvas.transform;
        Vector2 halfSize = canvasRect.rect.size * 0.5f;
        Vector2 position = canvasRect.rect.center + Vector2.Scale(corner, halfSize - keyMargin);

        // 묶음의 기준점은 아래쪽 줄에 있으므로, 키 4개의 가운데가 position에 오게 고칩니다.
        position -= GetKeysCenter(guide) * guide.keys.localScale.x;
        guide.keys.position = canvasRect.TransformPoint(position);
    }

    static Vector2 GetKeysCenter(CursorGuide guide)
    {
        if (guide.up == null || guide.down == null)
            return Vector2.zero;
        return (guide.up.rectTransform.anchoredPosition + guide.down.rectTransform.anchoredPosition) * 0.5f;
    }

    void HighlightKeys(CursorGuide guide)
    {
        if (guide.cursor == null)
            return;

        SetKey(guide.up, Vector2.up, guide.cursor);
        SetKey(guide.down, Vector2.down, guide.cursor);
        SetKey(guide.left, Vector2.left, guide.cursor);
        SetKey(guide.right, Vector2.right, guide.cursor);
    }

    // 앞으로 가는 키는 크게, 쓰지 않는 반대쪽 키는 깜빡이지 않고 흐리게, 옆으로 꺾는 키는 그대로 둡니다.
    void SetKey(Graphic key, Vector2 direction, CutCursor cursor)
    {
        if (key == null)
            return;

        bool isForward = Vector2.Dot(direction, cursor.ForwardKeyDirection) > 0.5f;
        bool unused = !cursor.IsKeyAllowed(direction);   // 실제로 막히는 키와 항상 같습니다.
        key.rectTransform.localScale = Vector3.one * (isForward ? forwardKeyScale : 1f);
        Color color = key.color;
        color.a = unused ? unusedKeyAlpha : 1f;
        key.color = color;

        // BlinkUI는 키 묶음 전체의 투명도를 바꾸므로, 쓰지 않는 키는 그 영향을 받지 않게 해서 깜빡임을 막습니다.
        if (unused)
        {
            CanvasGroup group = key.GetComponent<CanvasGroup>();
            if (group == null)
                group = key.gameObject.AddComponent<CanvasGroup>();
            group.ignoreParentGroups = true;
        }
    }
}
