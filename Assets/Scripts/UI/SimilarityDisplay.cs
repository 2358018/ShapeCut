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
        if (label == null)
            return;

        // 둘째 줄은 작게 표시해 기존 텍스트 상자 근처에 들어가게 합니다.
        label.text = "Similar " + result.Similarity.ToString("0") + "%\n"
            + "<size=60%>Under " + result.UnderCut.ToString("0") + "% / Over "
            + result.OverCut.ToString("0") + "%</size>";
    }
}