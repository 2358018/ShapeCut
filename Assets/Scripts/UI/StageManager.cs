using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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
    [Tooltip("누르면 언제든지 스테이지를 처음부터 다시 시작하는 키")]
    public Key restartKey = Key.R;

    [Header("이동 방식 전환")]
    [Tooltip("두 커서의 이동 방식을 바꾸는 키")]
    public Key switchKey = Key.Tab;
    [Tooltip("켜면 카운트다운 중에만 바꿀 수 있고, 끄면 플레이 중에도 바꿀 수 있습니다.")]
    public bool switchOnlyDuringCountdown = true;

    [Header("연결")]
    public SceneDivider divider;
    public CutCursor[] cursors;
    public TextMeshProUGUI countdownText;
    public BlinkUI blinkUI;
    const float StartTextSeconds = 0.7f;

    enum Phase
    {
        Countdown,
        Playing,
        Result
    }

    Phase phase = Phase.Countdown;

    // 전환 키는 여기서만 읽습니다. 커서마다 읽으면 한 번 눌러도 두 번 바뀝니다.
    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        // 재시작 키는 카운트다운, 플레이, 결과 화면 어디서나 쓸 수 있습니다.
        if (restartKey != Key.None && keyboard[restartKey].wasPressedThisFrame)
        {
            RestartStage();
            return;
        }

        bool canSwitch = phase == Phase.Countdown
            || (phase == Phase.Playing && !switchOnlyDuringCountdown);
        if (!canSwitch || switchKey == Key.None)
            return;

        if (keyboard[switchKey].wasPressedThisFrame)
            CutCursor.ToggleMoveMode();
    }

    // 카운트다운 숫자 아래에 지금 이동 방식을 작게 보여줍니다. (이 글꼴에는 한글이 없어 영어로 씁니다)
    string GetCountdownText(float remaining)
    {
        string mode = CutCursor.CurrentMoveMode == CutCursor.MoveMode.Steer ? "STEER" : "INSTANT";
        return Mathf.CeilToInt(remaining) + "\n<size=30%><nobr>[" + switchKey + "] " + mode + "</nobr></size>";
    }

    IEnumerator Start()
    {
        // 1) 예고: 커서를 멈추고 밑그림을 보여줍니다.
        SetCursors(false);
        blinkUI.SetVisible(true);
        countdownText.gameObject.SetActive(true);

        // 2) 대기: 남은 초를 표시합니다.
        float remaining = previewSeconds;
        while (remaining > 0f)
        {
            countdownText.text = GetCountdownText(remaining);
            yield return null; // 다음 프레임까지 기다리기
            remaining -= Time.deltaTime;
        }

        // 3) 플레이: 결과가 나올 때까지 매 프레임 확인합니다.
        phase = Phase.Playing;
        SetCursors(true);
        blinkUI.SetVisible(false);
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
        phase = Phase.Result;
        SetCursors(false);
        countdownText.gameObject.SetActive(true);
        countdownText.text = success ? "SUCCESS!" : "FAIL";

        if (success && divider != null)
            divider.Hide();
        // 5) 실패하면 잠시 뒤 스테이지를 처음부터 다시 시작합니다.
        if (!success)
        {
            yield return new WaitForSeconds(restartDelay);
            RestartStage();
        }
    }

    // 지금 스테이지를 처음부터 다시 시작합니다.
    void RestartStage()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
}
