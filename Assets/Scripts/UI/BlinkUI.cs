using UnityEngine;

public class BlinkUI : MonoBehaviour
{
    [Tooltip("한 번 깜빡이는 데 걸리는 시간(초)")]
    public float blinkSeconds = 0.5f;
    [Range(0f, 1f)]
    [Tooltip("가장 흐려졌을 때의 투명도")]
    public float minAlpha = 0.1f;

    [Header("깜빡일 대상")]
    public SpriteRenderer[] arrows;   // 커서 방향 화살표
    public CanvasGroup[] keyGuides;   // KeyBoard, ArrowKey

    float time;
    void Start()
    {
        // 화살표를 각 커서의 진행 방향으로 돌립니다.
        foreach (SpriteRenderer arrow in arrows)
        {
            CutCursor cursor = arrow.GetComponentInParent<CutCursor>();
            float angle = Vector2.SignedAngle(Vector2.up, cursor.Forward);
            arrow.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
    void Update()
    {
        // 밝음 -> 흐림 -> 밝음을 부드럽게 반복합니다.
        time += Time.deltaTime;
        float wave = (Mathf.Cos(time / blinkSeconds * Mathf.PI * 2f) + 1f) * 0.5f;
        float alpha = Mathf.Lerp(minAlpha, 1f, wave);

        foreach (SpriteRenderer arrow in arrows)
        {
            Color color = arrow.color;
            color.a = alpha;
            arrow.color = color;
        }

        foreach (CanvasGroup guide in keyGuides)
            guide.alpha = alpha;
    }

    // StageManager가 대기 시작과 START 때 부릅니다.
    public void SetVisible(bool visible)
    {
        time = 0f;
        enabled = visible;

        foreach (SpriteRenderer arrow in arrows)
            arrow.gameObject.SetActive(visible);
        foreach (CanvasGroup guide in keyGuides)
        {
            // 부모가 꺼져 있으면 자식을 켜도 보이지 않으므로 함께 켭니다. (Arrow 묶음)
            Transform parent = guide.transform.parent;
            if (visible && parent != null && !parent.gameObject.activeSelf)
                parent.gameObject.SetActive(true);
            guide.gameObject.SetActive(visible);
        }
    }
}