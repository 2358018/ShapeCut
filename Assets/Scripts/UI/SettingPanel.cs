using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 설정 판넬입니다. 슬라이더로 전체 음량을 바꾸고, 버튼으로 재시작 / 레벨 선택 / 타이틀 / 닫기를 합니다.
// 자식 이름은 프리팹과 같아야 합니다. 인스펙터를 비워 두면 이름으로 찾습니다.
[DefaultExecutionOrder(-20)]
public class SettingPanel : MonoBehaviour
{
    public static SettingPanel Instance { get; private set; }
    public static bool IsOpen { get { return Instance != null && Instance.open; } }
    public static int EscapeHandledFrame { get; private set; }

    [Header("연결")]
    public Slider soundSlider;
    public Button restartButton;
    public Button levelSelectButton;
    public Button titleButton;
    public Button closeButton;

    [Header("씬 이동")]
    public string levelSelectSceneName = "LevelSelect";
    public string titleSceneName = "Title";

    CanvasGroup group;
    bool open;
    bool pausedGame;
    bool[] cursorWasEnabled;
    CutCursor[] cursors;
    GameObject lastSelected;
    GameObject previousSelected;
    TitleMenu titleMenu;
    SheepPageManager pageManager;
    LevelPopup levelPopup;
    ResultPanel resultPanel;

    void Awake()
    {
        Instance = this;
        Bind();
        HideImmediate();
    }

    void OnEnable()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (pausedGame)
            ResumeGame();
    }

    public static void MarkEscapeHandled()
    {
        EscapeHandledFrame = Time.frameCount;
    }

    public static bool EscapeAlreadyHandled()
    {
        return EscapeHandledFrame == Time.frameCount;
    }

    public void Open()
    {
        if (open)
            return;

        Bind();
        previousSelected = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject
            : null;

        open = true;
        gameObject.SetActive(true);
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
        transform.SetAsLastSibling();

        if (soundSlider != null)
            soundSlider.SetValueWithoutNotify(SoundSettings.Volume);

        LockBehindUi(true);
        if (ShouldPauseGame())
            PauseGame();

        SelectFirst();
    }

    public void Close()
    {
        if (!open)
            return;

        open = false;
        HideImmediate();
        if (pausedGame)
            ResumeGame();
        LockBehindUi(false);
        RestorePreviousSelection();
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        pausedGame = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToLevelSelect()
    {
        Time.timeScale = 1f;
        pausedGame = false;
        SceneManager.LoadScene(levelSelectSceneName);
    }

    public void GoToTitle()
    {
        Time.timeScale = 1f;
        pausedGame = false;
        SceneManager.LoadScene(titleSceneName);
    }

    void Bind()
    {
        if (group == null)
        {
            group = GetComponent<CanvasGroup>();
            if (group == null)
                group = gameObject.AddComponent<CanvasGroup>();
        }

        SetLayerRecursively(transform, 5);
        FindControls();
        EnsureHover(restartButton);
        EnsureHover(levelSelectButton);
        EnsureHover(titleButton);
        EnsureHover(closeButton);
        SetupNavigation();
        BindListeners();
    }

    void FindControls()
    {
        if (soundSlider == null)
            soundSlider = GetComponentInChildren<Slider>(true);
        if (restartButton == null)
            restartButton = FindButton("RestartButton");
        if (levelSelectButton == null)
            levelSelectButton = FindButton("LevelSelectButton");
        if (titleButton == null)
            titleButton = FindButton("TitleButton");
        if (closeButton == null)
            closeButton = FindButton("CloseButton");
    }

    void BindListeners()
    {
        if (soundSlider != null)
        {
            soundSlider.minValue = 0f;
            soundSlider.maxValue = 1f;
            soundSlider.onValueChanged.RemoveListener(SoundSettings.SetVolume);
            soundSlider.onValueChanged.AddListener(SoundSettings.SetVolume);
        }

        BindButton(restartButton, Restart);
        BindButton(levelSelectButton, GoToLevelSelect);
        BindButton(titleButton, GoToTitle);
        BindButton(closeButton, Close);
    }

    static void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
            return;
        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    void HideImmediate()
    {
        if (group == null)
            return;

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    void LateUpdate()
    {
        if (!open)
            return;

        EventSystem events = EventSystem.current;
        if (events == null)
            return;

        GameObject selected = events.currentSelectedGameObject;
        if (selected == null || !selected.transform.IsChildOf(transform))
        {
            if (lastSelected != null)
                events.SetSelectedGameObject(lastSelected);
        }
        else
            lastSelected = selected;
    }

    void SelectFirst()
    {
        GameObject first = null;
        if (soundSlider != null)
            first = soundSlider.gameObject;
        else if (closeButton != null)
            first = closeButton.gameObject;

        lastSelected = first;
        if (first != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(first);
    }

    void RestorePreviousSelection()
    {
        if (EventSystem.current == null)
            return;

        if (previousSelected != null && previousSelected.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(previousSelected);
        else if (pageManager != null && (levelPopup == null || !levelPopup.IsOpen))
            pageManager.SelectFirstSheepOnPage();
    }

    void LockBehindUi(bool locked)
    {
        if (titleMenu == null)
            titleMenu = FindFirstObjectByType<TitleMenu>();
        if (titleMenu != null)
            titleMenu.SetButtonsLocked(locked);

        if (pageManager == null)
            pageManager = FindFirstObjectByType<SheepPageManager>();
        if (pageManager != null)
            pageManager.SetSettingsOpen(locked);

        if (levelPopup == null)
            levelPopup = FindFirstObjectByType<LevelPopup>();
        if (levelPopup != null)
            levelPopup.SetBehindSettings(locked);

        if (resultPanel == null)
            resultPanel = FindFirstObjectByType<ResultPanel>(FindObjectsInactive.Include);
        if (resultPanel != null)
            resultPanel.SetBehindSettings(locked);
    }

    bool ShouldPauseGame()
    {
        return FindFirstObjectByType<CutCursor>() != null
            || FindFirstObjectByType<StageManager>() != null
            || FindFirstObjectByType<TutorialManager>() != null;
    }

    void PauseGame()
    {
        pausedGame = true;
        Time.timeScale = 0f;
        cursors = FindObjectsByType<CutCursor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        cursorWasEnabled = new bool[cursors.Length];
        for (int i = 0; i < cursors.Length; i++)
        {
            if (cursors[i] == null)
                continue;
            cursorWasEnabled[i] = cursors[i].enabled;
            cursors[i].enabled = false;
        }
    }

    void ResumeGame()
    {
        pausedGame = false;
        Time.timeScale = 1f;
        if (cursors == null || cursorWasEnabled == null)
            return;

        for (int i = 0; i < cursors.Length; i++)
        {
            if (cursors[i] != null)
                cursors[i].enabled = cursorWasEnabled[i];
        }
    }

    void SetupNavigation()
    {
        Selectable slider = soundSlider;
        Selectable restart = restartButton;
        Selectable levelSelect = levelSelectButton;
        Selectable title = titleButton;
        Selectable close = closeButton;

        SetNav(slider, null, restart != null ? restart : close, null, null);
        SetNav(restart, slider, close, null, levelSelect != null ? levelSelect : title);
        SetNav(levelSelect, slider, close, restart != null ? restart : null, title);
        SetNav(title, slider, close, levelSelect != null ? levelSelect : restart, null);
        SetNav(close, levelSelect != null ? levelSelect : slider, null, null, null);
    }

    static void SetNav(Selectable selectable, Selectable up, Selectable down, Selectable left, Selectable right)
    {
        if (selectable == null)
            return;

        Navigation navigation = new Navigation();
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnUp = up;
        navigation.selectOnDown = down;
        navigation.selectOnLeft = left;
        navigation.selectOnRight = right;
        selectable.navigation = navigation;
    }

    static void EnsureHover(Button button)
    {
        if (button == null)
            return;

        ButtonHover hover = button.GetComponent<ButtonHover>();
        if (hover == null)
            hover = button.gameObject.AddComponent<ButtonHover>();

        if (hover.hoverImage == null)
            hover.hoverImage = FindChild(button.transform, "ONIMG");
        if (hover.normalImage == null)
            hover.normalImage = FindChild(button.transform, "OFFIMG");
    }

    Button FindButton(string objectName)
    {
        Transform found = FindDeep(transform, objectName);
        return found != null ? found.GetComponent<Button>() : null;
    }

    static GameObject FindChild(Transform parent, string objectName)
    {
        Transform found = FindDeep(parent, objectName);
        return found != null ? found.gameObject : null;
    }

    static Transform FindDeep(Transform parent, string objectName)
    {
        if (parent.name == objectName)
            return parent;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindDeep(parent.GetChild(i), objectName);
            if (found != null)
                return found;
        }

        return null;
    }

    static void SetLayerRecursively(Transform target, int layer)
    {
        target.gameObject.layer = layer;
        for (int i = 0; i < target.childCount; i++)
            SetLayerRecursively(target.GetChild(i), layer);
    }
}
