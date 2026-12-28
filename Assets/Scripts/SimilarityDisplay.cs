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

    public void Show(float percent)
    {
        if (label != null)
            label.text = "유사도: " + percent.ToString("0") + "%";
    }
}