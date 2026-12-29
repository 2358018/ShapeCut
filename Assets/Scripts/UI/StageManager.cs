using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StageManager : MonoBehaviour
{
    [Tooltip("예고를 보여주는 시간(초)")]
    public float previewSeconds = 3f;

    [Header("성공 / 실패")]
    [Range(0f, 100f)]
    [Tooltip("유사도가 이 값(%) 이하이면 실패합니다.")]
    public float failSimilarity = 60f;
    [Tooltip("실패한 뒤 다시 시작할 때까지 기다리는 시간(초)")]
    public float restartDelay = 1.5f;

    [Header("연결")]
    public SceneDivider divider;
    public CutCursor[] cursors;
    public TextMeshProUGUI countdownText;
    public GameObject[] directionArrows;
    const float StartTextSeconds = 0.7f;

    IEnumerator Start()
    {
        // 1) 예고: 커서를 멈추고 밑그림을 보여줍니다.
        SetCursors(false);
        SetArrows(true);
        countdownText.gameObject.SetActive(true);

        // 2) 대기: 남은 초를 표시합니다.
        float remaining = previewSeconds;
        while (remaining > 0f)
        {
            countdownText.text = Mathf.CeilToInt(remaining).ToString();
            yield return null; // 다음 프레임까지 기다리기
            remaining -= Time.deltaTime;
        }

        // 3) 플레이: 결과가 나올 때까지 매 프레임 확인합니다.
        SetCursors(true);
        SetArrows(false);
        countdownText.text = "START!";

        float playTime = 0f;
        bool success;
        while (!TryGetResult(out success))
        {
            yield return null;
            playTime += Time.deltaTime;
            if (playTime >= StartTextSeconds)
                countdownText.gameObject.SetActive(false);
        }

        // 4) 결과: 커서를 멈추고 성공/실패를 표시합니다.
        SetCursors(false);
        countdownText.gameObject.SetActive(true);
        countdownText.text = success ? "SUCCESS!" : "FAIL";

        if (success && divider != null)
            divider.Hide();
        // 5) 실패하면 잠시 뒤 스테이지를 처음부터 다시 시작합니다.
        if (!success)
        {
            yield return new WaitForSeconds(restartDelay);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    // 결과가 정해졌으면 true를 돌려주고, success에 성공 여부를 담습니다.
    bool TryGetResult(out bool success)
    {
        success = false;

        // 두 커서가 모두 잘랐으면 유사도로 판단합니다.
        foreach (CutCursor cursor in cursors)
        {
            if (cursor.CutCompleted)
            {
                success = cursor.SimilarityPercent > failSimilarity;
                return true;
            }
        }

        // 한쪽이라도 못 자르고 끝에 도착했거나, 모두 도착했는데 조각이 없으면 실패입니다.
        bool allReachedEnd = true;
        foreach (CutCursor cursor in cursors)
        {
            if (!cursor.ReachedEnd)
                allReachedEnd = false;
            else if (!cursor.HasRegisteredCut)
                return true;
        }

        return allReachedEnd;
    }

    void SetCursors(bool canMove)
    {
        foreach (CutCursor cursor in cursors)
            cursor.enabled = canMove;
    }
    void SetArrows(bool visible)
    {
        foreach (GameObject arrow in directionArrows)
            arrow.SetActive(visible);
    }
}
