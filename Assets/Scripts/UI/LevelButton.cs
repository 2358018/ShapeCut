using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 레벨 선택 팝업의 버튼입니다. 누르면 고른 레벨을 기억하고 게임 씬으로 넘어갑니다.
// 버튼의 OnClick은 비워 두세요. 여기서 연결하므로 둘 다 하면 두 번 실행됩니다.
[RequireComponent(typeof(Button))]
public class LevelButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("버튼을 누르면 넘어갈 게임 씬 이름. Build Profiles의 Scene List에 켜져 있어야 합니다.")]
    public string sceneName = "SampleScene";
    [Tooltip("양의 몇 번째 레벨인지 (0부터)")]
    public int levelIndex;
    [Tooltip("최고 달성도나 잠김을 보여줄 글자")]
    public TextMeshProUGUI recordText;
    [Tooltip("마우스를 올렸을 때 보여줄 이미지. 비워 두면 자식 Image / ONIMG를 찾습니다.")]
    public GameObject hoverImage;

    int sheepIndex;
    Button button;

    void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(LoadLevel);
        EnsureHoverImage();
        ShowHover(false);
    }

    void OnEnable()
    {
        ShowHover(false);
    }

    void OnDisable()
    {
        ShowHover(false);
    }

    void Update()
    {
        // 설정 창이 버튼을 잠그면, 마우스가 위에 있어도 호버 이미지를 끕니다.
        if (hoverImage != null && hoverImage.activeSelf && (button == null || !button.interactable))
            ShowHover(false);
    }

    // 팝업이 열릴 때 부릅니다. 누를 수 있는 레벨이면 true를 돌려줍니다.
    public bool Setup(int newSheepIndex, SheepData sheep)
    {
        sheepIndex = newSheepIndex;
        ShowHover(false);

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

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && button.interactable)
            ShowHover(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ShowHover(false);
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

    void EnsureHoverImage()
    {
        if (hoverImage == null)
            hoverImage = FindHoverImage();
        if (hoverImage != null)
        {
            Graphic graphic = hoverImage.GetComponent<Graphic>();
            if (graphic != null)
                graphic.raycastTarget = false;
            return;
        }

        hoverImage = CreateHoverImage();
    }

    GameObject FindHoverImage()
    {
        string[] names = { "Image", "ONIMG", "Hover", "HoverImage" };
        foreach (string name in names)
        {
            Transform child = transform.Find(name);
            if (child != null)
                return child.gameObject;
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.name == "Record")
                continue;
            if (child.GetComponent<Image>() != null)
                return child.gameObject;
        }
        return null;
    }

    GameObject CreateHoverImage()
    {
        var imageObject = new GameObject("Image", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.layer = gameObject.layer;
        imageObject.transform.SetParent(transform, false);
        imageObject.transform.SetAsFirstSibling();

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one * 1.12f;

        Image image = imageObject.GetComponent<Image>();
        Image source = GetComponent<Image>();
        if (source != null)
        {
            image.sprite = source.sprite;
            image.preserveAspect = source.preserveAspect;
            image.type = source.type;
        }
        image.raycastTarget = false;
        imageObject.SetActive(false);
        return imageObject;
    }

    void ShowHover(bool hover)
    {
        if (hoverImage != null)
            hoverImage.SetActive(hover);
    }
}
