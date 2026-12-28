using System.Collections;
using TMPro;
using UnityEngine;

public class StageManager : MonoBehaviour
{
    [Tooltip("예고를 보여주는 시간(초)")]
    public float previewSeconds = 3f;

    public CutCursor[] cursors;
    public TextMeshProUGUI countdownText;

    IEnumerator Start()
    {
        // 1) 예고: 커서를 멈추고 밑그림을 보여줍니다.
        SetCursors(false);
        countdownText.gameObject.SetActive(true);

        // 2) 대기: 남은 초를 표시합니다.
        float remaining = previewSeconds;
        while (remaining > 0f)
        {
            countdownText.text = Mathf.CeilToInt(remaining).ToString();
            yield return null; // 다음 프레임까지 기다리기
            remaining -= Time.deltaTime;
        }

        SetCursors(true);

        countdownText.text = "START!";
        yield return new WaitForSeconds(0.7f);
        countdownText.gameObject.SetActive(false);
    }

    void SetCursors(bool canMove)
    {
        foreach (CutCursor cursor in cursors)
            cursor.enabled = canMove;
    }
}