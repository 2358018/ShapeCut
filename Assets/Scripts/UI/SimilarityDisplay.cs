using TMPro;
using UnityEngine;

public class SimilarityDisplay : MonoBehaviour
{
    public static SimilarityDisplay Instance;
    public TextMeshProUGUI label;

    void Awake()
    {
        Instance = this;
        if (label == null)
            label = GetComponent<TextMeshProUGUI>();
    }

    public void Show(SimilarityResult result)
    {
        SetPercent(result.Similarity);
    }

    // 결과 판넬이 숫자를 0%부터 올릴 때도 사용합니다.
    public void SetPercent(float percent)
    {
        if (label != null)
            label.text = percent.ToString("0.0") + "%";
    }
}