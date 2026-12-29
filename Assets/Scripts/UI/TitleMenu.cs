using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 타이틀 화면의 시작 / 튜토리얼 / 설정 / 종료 버튼을 처리합니다.
// 버튼의 OnClick은 비워 두세요. 여기서 연결하므로 둘 다 하면 두 번 실행됩니다.
public class TitleMenu : MonoBehaviour
{
    [Header("버튼")]
    public Button startButton;
    public Button tutorialButton;
    public Button settingButton;
    public Button quitButton;

    [Header("연결")]
    [Tooltip("시작 버튼을 누르면 넘어갈 씬 이름. Build Profiles의 Scene List에 켜져 있어야 합니다.")]
    public string startSceneName = "LevelSelect";
    [Tooltip("튜토리얼 버튼을 누르면 넘어갈 씬 이름")]
    public string tutorialSceneName = "Tutorial";
    [Tooltip("설정 버튼을 누르면 열 판넬. 아직 없으면 비워 둡니다.")]
    public GameObject settingPanel;

    void Awake()
    {
        if (startButton != null) startButton.onClick.AddListener(StartGame);
        if (tutorialButton != null) tutorialButton.onClick.AddListener(StartTutorial);
        if (settingButton != null) settingButton.onClick.AddListener(OpenSetting);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);

        if (settingPanel != null) settingPanel.SetActive(false);
    }

    void StartGame()
    {
        SceneManager.LoadScene(startSceneName);
    }

    void StartTutorial()
    {
        GameSession.Select(0, 0);
        SceneManager.LoadScene(tutorialSceneName);
    }

    void OpenSetting()
    {
        if (settingPanel == null)
        {
            Debug.Log("설정 판넬이 아직 연결되지 않았습니다.");
            return;
        }
        settingPanel.SetActive(true);
    }

    // 설정 판넬의 닫기 버튼 OnClick에 연결해서 씁니다.
    public void CloseSetting()
    {
        if (settingPanel != null) settingPanel.SetActive(false);
    }

    // Application.Quit은 에디터에서 동작하지 않으므로, 에디터에서는 플레이 모드를 끝냅니다.
    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
