using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 양을 누르면 밑그림과 레벨 6개를 보여주는 팝업입니다.
// 이 스크립트는 항상 켜져 있는 오브젝트에 두고, 보이는 부분(window)만 켜고 끕니다.
public class LevelPopup : MonoBehaviour
{
    public LevelDatabase database;

    [Header("연결")]
    public GameObject window;
    public TextMeshProUGUI titleText;
    public Image sketchImage;
    public LevelButton[] levelButtons;
    public Button closeButton;

    SheepButton[] sheepButtons;
    SheepButton openedBy;   // 닫을 때 다시 선택할 양
    SheepPageManager pageManager;
    bool behindSettings;
    bool[] buttonWasInteractable;

    public bool IsOpen { get { return window != null && window.activeSelf; } }

    void Awake()
    {
        sheepButtons = FindObjectsByType<SheepButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        pageManager = FindFirstObjectByType<SheepPageManager>();
        if (pageManager == null)
            pageManager = new GameObject("SheepPageManager").AddComponent<SheepPageManager>();
        foreach (SheepButton sheepButton in sheepButtons)
            sheepButton.Clicked += Open;
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);
        window.SetActive(false);
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (SettingPanel.IsOpen || SettingPanel.EscapeAlreadyHandled() || behindSettings)
            return;
        if (window.activeSelf && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            Close();
    }

    public void SetBehindSettings(bool hidden)
    {
        behindSettings = hidden;
        if (!IsOpen || levelButtons == null)
            return;

        if (hidden)
        {
            buttonWasInteractable = new bool[levelButtons.Length];
            for (int i = 0; i < levelButtons.Length; i++)
            {
                Button button = levelButtons[i] != null ? levelButtons[i].GetComponent<Button>() : null;
                if (button == null)
                    continue;
                buttonWasInteractable[i] = button.interactable;
                button.interactable = false;
            }
            if (closeButton != null)
                closeButton.interactable = false;
            return;
        }

        for (int i = 0; i < levelButtons.Length; i++)
        {
            Button button = levelButtons[i] != null ? levelButtons[i].GetComponent<Button>() : null;
            if (button == null)
                continue;
            button.interactable = buttonWasInteractable != null && i < buttonWasInteractable.Length
                ? buttonWasInteractable[i]
                : button.interactable;
        }
        if (closeButton != null)
            closeButton.interactable = true;
    }

    public void Open(SheepButton sheepButton)
    {
        if (pageManager != null && (pageManager.IsTransitioning || !pageManager.IsSheepOnCurrentPage(sheepButton)))
            return;

        SheepData sheep = database != null ? database.GetSheep(sheepButton.sheepIndex) : null;
        if (sheep == null)
        {
            Debug.LogError(sheepButton.name + ": 양 데이터를 찾지 못했습니다.");
            return;
        }

        openedBy = sheepButton;
        window.SetActive(true);
        titleText.text = sheep.displayName;
        sketchImage.sprite = sheep.sketchFill != null ? sheep.sketchFill : sheep.sketch;
        sketchImage.enabled = sketchImage.sprite != null;

        // 열린 레벨 중 가장 뒤의 것을 미리 선택합니다.
        GameObject selected = null;
        foreach (LevelButton levelButton in levelButtons)
        {
            if (levelButton.Setup(sheepButton.sheepIndex, sheep))
                selected = levelButton.gameObject;
        }

        // 팝업 뒤의 양은 키보드로도 고를 수 없게 합니다.
        SetSheepInteractable(false);
        if (pageManager != null)
            pageManager.SetPopupOpen(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(selected);
    }

    public void Close()
    {
        window.SetActive(false);
        if (pageManager != null)
            pageManager.SetPopupOpen(false);
        else
            SetSheepInteractable(true);

        if (openedBy != null && EventSystem.current != null
            && (pageManager == null || pageManager.IsSheepOnCurrentPage(openedBy)))
            EventSystem.current.SetSelectedGameObject(openedBy.gameObject);
    }

    void SetSheepInteractable(bool value)
    {
        foreach (SheepButton sheepButton in sheepButtons)
        {
            if (sheepButton == null)
                continue;
            if (!value)
                sheepButton.interactable = false;
            else if (pageManager == null || pageManager.IsSheepOnCurrentPage(sheepButton))
                sheepButton.interactable = true;
        }
    }
}
