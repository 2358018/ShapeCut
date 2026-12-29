using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class DirectionArrow : MonoBehaviour
{
    [Tooltip("한 번 깜빡이는 데 걸리는 시간(초)")]
    public float blinkSeconds = 0.5f;
    [Range(0f, 1f)]
    [Tooltip("가장 흐려졌을 때의 투명도")]
    public float minAlpha = 0.1f;

    SpriteRenderer arrow;
    float time;

    void Start()
    {
        arrow = GetComponent<SpriteRenderer>();

        // 화살표 그림이 위쪽을 보고 있으므로, 위쪽을 기준으로 회전합니다.
        CutCursor cursor = GetComponentInParent<CutCursor>();
        float angle = Vector2.SignedAngle(Vector2.up, cursor.Forward);
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void Update()
    {
        // 밝음 -> 흐림 -> 밝음을 부드럽게 반복합니다.
        time += Time.deltaTime;
        float wave = (Mathf.Cos(time / blinkSeconds * Mathf.PI * 2f) + 1f) * 0.5f;

        Color color = arrow.color;
        color.a = Mathf.Lerp(minAlpha, 1f, wave);
        arrow.color = color;
    }
}