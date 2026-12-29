using UnityEngine;

public class SketchView : MonoBehaviour
{
    [Tooltip("나타나거나 사라지는 데 걸리는 시간(초)")]
    public float fadeSeconds = 0.5f;

    SpriteRenderer[] renderers;
    float[] baseAlphas;      // 원래 투명도
    float visibility = 1f;   // 현재 값 (0 = 숨김, 1 = 원래대로)
    float target = 1f;       // 목표 값

    void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>();
        baseAlphas = new float[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            baseAlphas[i] = renderers[i].color.a;
    }

    void Update()
    {
        if (visibility == target)
            return;

        visibility = fadeSeconds > 0f
            ? Mathf.MoveTowards(visibility, target, Time.deltaTime / fadeSeconds)
            : target;

        for (int i = 0; i < renderers.Length; i++)
        {
            Color color = renderers[i].color;
            color.a = baseAlphas[i] * visibility;
            renderers[i].color = color;
        }
    }

    public void SetVisible(bool visible) { target = visible ? 1f : 0f; }

    // 버튼과 키가 함께 사용합니다.
    public void Toggle() { SetVisible(target < 0.5f); }
}