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
    [Range(0f, 2f)]
    [Tooltip("덜 자른 털의 감점 배율. 1이면 더 자른 경우와 똑같이 감점하고, 작을수록 털이 남아도 너그럽습니다.")]
    public float underCutWeight = 1f;
    [Tooltip("누르면 언제든지 스테이지를 처음부터 다시 시작하는 키")]
    public Key restartKey = Key.R;

    [Header("이동 방식 전환")]
    [Tooltip("두 커서의 이동 방식을 바꾸는 키. 카운트다운 중에만 바꿉니다.")]
    public Key switchKey = Key.Tab;

    [Header("결과 연출")]
    [Tooltip("자른 뒤 카메라가 움직이기 전까지 멈춰 있는 시간(초). 잘린 털이 사라지는 시간과 맞춥니다.")]
    public float resultHoldSeconds = 0.6f;
    [Tooltip("카메라가 오른쪽으로 이동하는 거리 (월드 단위). 클수록 양이 화면 왼쪽으로 갑니다.")]
    public float cameraOffsetX = 4.5f;
    [Tooltip("카메라가 이동하는 시간(초)")]
    public float cameraMoveSeconds = 0.7f;
    [Tooltip("카메라가 멈추기 몇 초 전에 판넬을 띄울지")]
    public float panelLeadSeconds = 0.2f;
    [Tooltip("비워 두면 씬에서 찾습니다.")]
    public ResultPanel resultPanel;

    [Header("연결")]
    public SceneDivider divider;
    public CutCursor[] cursors;
    public TextMeshProUGUI countdownText;
    public BlinkUI blinkUI;

    [Header("밑그림")]
    public SketchView sketchView;
    public GameObject sketchButton;
    public Key sketchKey = Key.H;
    [Header("씬 이동")]
    [Tooltip("레벨 선택 씬 이름. Build Profiles의 Scene List에 켜져 있어야 합니다.")]
    public string levelSelectSceneName = "LevelSelect";
    [Tooltip("마지막 레벨까지 끝낸 뒤 넘어갈 씬 이름")]
    public string endingSceneName = "Ending";

    const float StartTextSeconds = 0.7f;

    enum Phase
    {
        Countdown,
        Playing,
        Result
    }

    Phase phase = Phase.Countdown;

    void Awake()
    {
        // 튜토리얼 씬은 TutorialManager가 흐름을 맡습니다.
        if (SceneManager.GetActiveScene().name == "Tutorial")
        {
            enabled = false;
            return;
        }

        CutCursor.SetCanChangeMoveMode(false);
        MoveModeHud.Ensure();
    }

    // 전환 키는 여기서만 읽습니다. 커서마다 읽으면 한 번 눌러도 두 번 바뀝니다.
    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || SettingPanel.IsOpen)
            return;

        // 재시작 키는 카운트다운, 플레이, 결과 화면 어디서나 쓸 수 있습니다.
        if (restartKey != Key.None && keyboard[restartKey].wasPressedThisFrame)
        {
            RestartStage();
            return;
        }
        if (phase == Phase.Result && sketchView != null
            && sketchKey != Key.None && keyboard[sketchKey].wasPressedThisFrame)
            sketchView.Toggle();
        // 이동 방식은 카운트다운 중에만 바꿉니다. 플레이가 시작되면 Tab을 무시합니다.
        if (phase != Phase.Countdown || switchKey == Key.None)
            return;

        if (keyboard[switchKey].wasPressedThisFrame)
            CutCursor.ToggleMoveMode();
    }

    string GetCountdownText(float remaining)
    {
        return Mathf.CeilToInt(remaining).ToString();
    }

    IEnumerator Start()
    {
        MoveModeHud.Ensure();
        if (sketchButton != null) sketchButton.SetActive(false);
        if (resultPanel == null)
            resultPanel = FindFirstObjectByType<ResultPanel>(FindObjectsInactive.Include);
        if (resultPanel != null && resultPanel.restartButton != null)
            resultPanel.restartButton.onClick.AddListener(RestartStage);
        if (resultPanel != null && resultPanel.nextButton != null)
            resultPanel.nextButton.onClick.AddListener(GoToNextLevel);
        if (resultPanel != null && resultPanel.levelSelectButton != null)
            resultPanel.levelSelectButton.onClick.AddListener(GoToLevelSelect);
        // 1) 예고: 커서를 멈추고 밑그림을 보여줍니다.
        SetCursors(false);
        blinkUI.Show(previewSeconds);
        countdownText.gameObject.SetActive(true);
        CutCursor.SetCanChangeMoveMode(true);
        MoveModeHud.ShowSelector();

        // 2) 대기: 남은 초를 표시합니다.
        float remaining = previewSeconds;
        int lastCountdown = -1;
        while (remaining > 0f)
        {
            int shown = Mathf.CeilToInt(remaining);
            countdownText.text = shown.ToString();
            if (shown != lastCountdown)
            {
                lastCountdown = shown;
                SoundManager.PlayCountdown(shown);
            }
            yield return null; // 다음 프레임까지 기다리기
            remaining -= Time.deltaTime;
        }

        // 3) 플레이: 결과가 나올 때까지 매 프레임 확인합니다.
        phase = Phase.Playing;
        CutCursor.SetCanChangeMoveMode(false);
        SetCursors(true);
        blinkUI.Hide();
        countdownText.text = "START!";
        SoundManager.PlayCountdownStart();
        MoveModeHud.ShowBadge();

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
        CutCursor.SetCanChangeMoveMode(false);
        MoveModeHud.Hide();
        SaveResult(success);
        if (sketchView != null) sketchView.SetVisible(false);
        if (sketchButton != null) sketchButton.SetActive(true);
        SetCursors(false);
        countdownText.gameObject.SetActive(true);
        countdownText.text = success ? "SUCCESS!" : "FAIL";

        if (success && divider != null)
            divider.Hide();

        // 5) 잠깐 멈춘 뒤 카메라를 옮기고 판넬을 띄웁니다. 재시작은 판넬의 버튼으로 합니다.
        yield return new WaitForSeconds(resultHoldSeconds);
        if (resultPanel == null)
        {
            Debug.LogWarning("ResultPanel을 찾지 못해 결과 판넬을 띄우지 않습니다.");
            yield break;
        }
        countdownText.gameObject.SetActive(false);
        yield return MoveCameraAndShowPanel(success);
    }

    // 카메라를 오른쪽으로 부드럽게 옮기고, 멈추기 조금 전에 판넬을 띄웁니다.
    IEnumerator MoveCameraAndShowPanel(bool success)
    {
        Camera cam = Camera.main;
        float similarity = GetFinalSimilarity();
        bool panelShown = false;

        if (cam != null)
        {
            Vector3 from = cam.transform.position;
            Vector3 to = from + Vector3.right * cameraOffsetX;
            for (float time = 0f; time < cameraMoveSeconds; time += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, time / cameraMoveSeconds);
                cam.transform.position = Vector3.Lerp(from, to, progress);
                if (!panelShown && time >= cameraMoveSeconds - panelLeadSeconds)
                {
                    resultPanel.Show(success, similarity);
                    panelShown = true;
                }
                yield return null;
            }
            cam.transform.position = to;
        }

        if (!panelShown)
            resultPanel.Show(success, similarity);
    }

    // 자르기를 끝내지 못했으면 0%입니다.
    float GetFinalSimilarity()
    {
        foreach (CutCursor cursor in cursors)
            if (cursor.CutCompleted)
                return cursor.SimilarityPercent;
        return 0f;
    }

    // 지금 스테이지를 처음부터 다시 시작합니다.
    void RestartStage()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void SaveResult(bool success)
    {
        LevelLoader loader = LevelLoader.Instance;
        if (loader != null && loader.Sheep != null)
            LevelProgress.Record(loader.Sheep, GameSession.LevelIndex, success, GetFinalSimilarity());
    }

    // 같은 게임 씬을 다시 불러오면 LevelLoader가 다음 레벨로 꾸밉니다.
    void GoToNextLevel()
    {
        LevelLoader loader = LevelLoader.Instance;
        if (loader == null || loader.database == null)
            GoToLevelSelect();
        else if (GameSession.MoveNext(loader.database))
            RestartStage();
        else
            SceneManager.LoadScene(endingSceneName);
    }

    void GoToLevelSelect()
    {
        SceneManager.LoadScene(levelSelectSceneName);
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
