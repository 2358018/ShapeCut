using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 레벨 선택 팝업의 버튼입니다. 누르면 고른 레벨을 기억하고 게임 씬으로 넘어갑니다.
// 버튼의 OnClick은 비워 두세요. 여기서 연결하므로 둘 다 하면 두 번 실행됩니다.
[RequireComponent(typeof(Button))]
public class LevelButton : MonoBehaviour
{
    [Tooltip("버튼을 누르면 넘어갈 게임 씬 이름. Build Profiles의 Scene List에 켜져 있어야 합니다.")]
    public string sceneName = "SampleScene";
    [Tooltip("양의 몇 번째 레벨인지 (0부터)")]
    public int levelIndex;
    [Tooltip("최고 달성도나 잠김을 보여줄 글자")]
    public TextMeshProUGUI recordText;

    int sheepIndex;

    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(LoadLevel);
    }

    // 팝업이 열릴 때 부릅니다. 누를 수 있는 레벨이면 true를 돌려줍니다.
    public bool Setup(int newSheepIndex, SheepData sheep)
    {
        sheepIndex = newSheepIndex;

        bool exists = sheep.levels != null && levelIndex < sheep.levels.Length;
        gameObject.SetActive(exists);
        if (!exists)
            return false;

        bool unlocked = LevelProgress.IsUnlocked(sheep, levelIndex);
        GetComponent<Button>().interactable = unlocked;
        if (recordText != null)
            recordText.text = GetRecordText(sheep, unlocked);
        return unlocked;
    }

    string GetRecordText(SheepData sheep, bool unlocked)
    {
        if (!unlocked)
            return "잠김";
        if (LevelProgress.IsCleared(sheep, levelIndex))
            return "최고 " + LevelProgress.GetBest(sheep, levelIndex).ToString("0.0") + "%";
        return "도전!";
    }

    void LoadLevel()
    {
        GameSession.Select(sheepIndex, levelIndex);
        SceneManager.LoadScene(sceneName);
    }
}
