using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

// LevelSelect의 양을 2페이지로 나눠 보여 줍니다.
// 다음 페이지: 지금 양은 왼쪽으로 나가고, 다음 양은 오른쪽에서 들어옵니다.
// 이전 페이지는 반대입니다. 자리(SheepPageSlot)는 씬에서 직접 옮길 수 있습니다.
[ExecuteAlways]
public class SheepPageManager : MonoBehaviour
{
    [Header("페이지")]
    [Tooltip("1페이지 자리. 위에서부터, 왼쪽에서 오른쪽 순서입니다.")]
    public SheepPageSlot[] page1Slots;
    [Tooltip("2페이지 자리. 위에서부터, 왼쪽에서 오른쪽 순서입니다.")]
    public SheepPageSlot[] page2Slots;
    [Tooltip("씬의 양. 비워 두면 sheepIndex 순서로 찾습니다.")]
    public SheepButton[] sheep;

    [Header("버튼")]
    public Button prevButton;
    public Button nextButton;
    public GameObject prevButtonRoot;
    public GameObject nextButtonRoot;

    [Header("연출")]
    [Tooltip("한 번 페이지를 넘기는 대략의 시간(초)")]
    public float transitionDuration = 0.8f;
    [Tooltip("양마다 출발을 늦추는 간격(초)")]
    public float stagger = 0.07f;
    [Tooltip("화면 밖으로 더 보내는 거리")]
    public float offscreenMargin = 3.5f;
    [Tooltip("양 그림이 왼쪽을 보고 있으면 켭니다.")]
    public bool sheepFacesLeft = true;

    [Header("연결")]
    public LevelPopup levelPopup;

    [Tooltip("에디터에서 미리 볼 페이지. 0 = 1페이지, 1 = 2페이지")]
    public int previewPage;

    int currentPage;
    bool transitioning;
    bool popupOpen;
    bool settingsOpen;

    public int CurrentPage { get { return currentPage; } }
    public bool IsTransitioning { get { return transitioning; } }

    void OnEnable()
    {
        if (!Application.isPlaying)
            PreviewPage(previewPage);
    }

    void Start()
    {
        if (!Application.isPlaying)
            return;

        EnsurePlaySetup();
        CollectSheep();
        BindButtons();
        ShowPageImmediate(0);
    }

    void Update()
    {
        if (!Application.isPlaying)
            PreviewPage(previewPage);
    }

    public void ShowNextPage()
    {
        if (CanTurnPage() && currentPage < 1)
            StartCoroutine(TransitionTo(currentPage + 1));
    }

    public void ShowPrevPage()
    {
        if (CanTurnPage() && currentPage > 0)
            StartCoroutine(TransitionTo(currentPage - 1));
    }

    public void SetPopupOpen(bool open)
    {
        popupOpen = open;
        ApplyInputLock();
        if (!open && !settingsOpen)
            SelectFirstSheepOnPage();
    }

    public void SetSettingsOpen(bool open)
    {
        settingsOpen = open;
        ApplyInputLock();
        if (!open && !popupOpen)
            SelectFirstSheepOnPage();
    }

    public bool IsSheepOnCurrentPage(SheepButton sheepButton)
    {
        if (sheepButton == null)
            return false;

        int start = PageStartIndex(currentPage);
        int count = PageSlotCount(currentPage);
        return sheepButton.sheepIndex >= start && sheepButton.sheepIndex < start + count;
    }

    bool CanTurnPage()
    {
        return Application.isPlaying && !transitioning && !popupOpen && !settingsOpen;
    }

    void BindButtons()
    {
        if (prevButton != null)
        {
            prevButton.onClick.RemoveListener(ShowPrevPage);
            prevButton.onClick.AddListener(ShowPrevPage);
        }
        if (nextButton != null)
        {
            nextButton.onClick.RemoveListener(ShowNextPage);
            nextButton.onClick.AddListener(ShowNextPage);
        }
        if (levelPopup == null)
            levelPopup = FindFirstObjectByType<LevelPopup>();
    }

    void CollectSheep()
    {
        SheepButton[] found = FindObjectsByType<SheepButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        System.Array.Sort(found, (a, b) => a.sheepIndex.CompareTo(b.sheepIndex));
        sheep = found;

        foreach (SheepButton sheepButton in sheep)
        {
            if (sheepButton != null)
                sheepButton.gameObject.SetActive(true);
        }
    }

    void ShowPageImmediate(int page)
    {
        currentPage = page;
        transitioning = false;

        PlacePageOnSlots(page);
        ParkOtherPage(page, page == 0 ? 1 : -1);
        ApplyInputLock();
        SelectFirstSheepOnPage();
    }

    IEnumerator TransitionTo(int nextPage)
    {
        transitioning = true;
        ApplyInputLock();
        ClearSelection();
        SoundManager.StartSheepRun();

        int exitDir = nextPage > currentPage ? -1 : 1;     // 다음이면 왼쪽, 이전이면 오른쪽
        int enterFrom = -exitDir;                          // 나가는 쪽의 반대에서 들어옴
        SheepButton[] outgoing = GetSheepOnPage(currentPage);
        SheepButton[] incoming = GetSheepOnPage(nextPage);
        SheepPageSlot[] incomingSlots = GetSlots(nextPage);

        int finishedOut = 0;
        int finishedIn = 0;
        float runDuration = Mathf.Max(0.28f, transitionDuration * 0.52f);

        for (int i = 0; i < outgoing.Length; i++)
        {
            SheepButton sheepButton = outgoing[i];
            if (sheepButton == null)
            {
                finishedOut++;
                continue;
            }

            Vector3 target = ExitPoint(sheepButton.transform.position, exitDir);
            StartCoroutine(RunSheep(sheepButton, target, runDuration, i * stagger, exitDir, () => finishedOut++));
        }

        // 나가는 양이 화면 가장자리에 닿으면 다음 양을 출발시킵니다.
        while (!AnyReachedEdge(outgoing, exitDir) && finishedOut < outgoing.Length)
            yield return null;

        for (int i = 0; i < incoming.Length; i++)
        {
            SheepButton sheepButton = incoming[i];
            SheepPageSlot slot = i < incomingSlots.Length ? incomingSlots[i] : null;
            if (sheepButton == null || slot == null)
            {
                finishedIn++;
                continue;
            }

            Vector3 start = EnterPoint(slot.transform.position, enterFrom);
            sheepButton.transform.position = start;
            StartCoroutine(RunSheep(sheepButton, slot.transform.position, runDuration, i * stagger, -enterFrom, () => finishedIn++));
        }

        while (finishedOut < outgoing.Length || finishedIn < incoming.Length)
            yield return null;

        currentPage = nextPage;
        PlacePageOnSlots(currentPage);
        ParkOtherPage(currentPage, exitDir);
        transitioning = false;
        SoundManager.StopSheepRun();
        ApplyInputLock();
        SelectFirstSheepOnPage();
    }

    IEnumerator RunSheep(SheepButton sheepButton, Vector3 target, float duration, float delay, float faceDir, System.Action onFinished)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        sheepButton.PrepareForPageRun(faceDir, sheepFacesLeft);
        Vector3 start = sheepButton.transform.position;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            sheepButton.transform.position = Vector3.LerpUnclamped(start, target, t);
            UpdateSortOrder(sheepButton);
            yield return null;
        }

        sheepButton.transform.position = target;
        sheepButton.FinishPageRun();
        UpdateSortOrder(sheepButton);
        onFinished?.Invoke();
    }

    void PlacePageOnSlots(int page)
    {
        SheepButton[] pageSheep = GetSheepOnPage(page);
        SheepPageSlot[] slots = GetSlots(page);
        int count = Mathf.Min(pageSheep.Length, slots.Length);

        for (int i = 0; i < count; i++)
        {
            if (pageSheep[i] == null || slots[i] == null)
                continue;

            pageSheep[i].gameObject.SetActive(true);
            pageSheep[i].transform.position = slots[i].transform.position;
            if (Application.isPlaying)
                pageSheep[i].FinishPageRun();
            UpdateSortOrder(pageSheep[i]);
        }
    }

    void ParkOtherPage(int visiblePage, int parkDir)
    {
        int otherPage = visiblePage == 0 ? 1 : 0;
        SheepButton[] pageSheep = GetSheepOnPage(otherPage);
        SheepPageSlot[] slots = GetSlots(otherPage);

        for (int i = 0; i < pageSheep.Length; i++)
        {
            if (pageSheep[i] == null)
                continue;

            Vector3 slotPos = i < slots.Length && slots[i] != null
                ? slots[i].transform.position
                : pageSheep[i].transform.position;
            pageSheep[i].gameObject.SetActive(true);
            pageSheep[i].transform.position = ExitPoint(slotPos, parkDir);
            if (Application.isPlaying)
                pageSheep[i].FinishPageRun();
            pageSheep[i].interactable = false;
        }
    }

    void PreviewPage(int page)
    {
        CollectSheepIfNeeded();
        if (sheep == null || sheep.Length == 0)
            return;

        PlacePageOnSlots(page);
        ParkOtherPage(page, page == 0 ? 1 : -1);
    }

    void CollectSheepIfNeeded()
    {
        if (sheep != null && sheep.Length > 0 && sheep[0] != null)
            return;

        SheepButton[] found = FindObjectsByType<SheepButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        System.Array.Sort(found, (a, b) => a.sheepIndex.CompareTo(b.sheepIndex));
        sheep = found;
    }

    SheepButton[] GetSheepOnPage(int page)
    {
        CollectSheepIfNeeded();
        int start = PageStartIndex(page);
        int count = PageSlotCount(page);
        var list = new List<SheepButton>();

        if (sheep == null)
            return list.ToArray();

        for (int i = 0; i < sheep.Length; i++)
        {
            if (sheep[i] != null && sheep[i].sheepIndex >= start && sheep[i].sheepIndex < start + count)
                list.Add(sheep[i]);
        }

        list.Sort((a, b) => a.sheepIndex.CompareTo(b.sheepIndex));
        return list.ToArray();
    }

    SheepPageSlot[] GetSlots(int page)
    {
        SheepPageSlot[] slots = page == 0 ? page1Slots : page2Slots;
        if (slots != null && slots.Length > 0)
            return slots;

        SheepPageSlot[] found = FindObjectsByType<SheepPageSlot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var list = new List<SheepPageSlot>();
        foreach (SheepPageSlot slot in found)
        {
            if (slot != null && slot.pageIndex == page)
                list.Add(slot);
        }
        list.Sort((a, b) => a.slotIndex.CompareTo(b.slotIndex));
        slots = list.ToArray();
        if (page == 0) page1Slots = slots;
        else page2Slots = slots;
        return slots;
    }

    int PageStartIndex(int page)
    {
        return page <= 0 ? 0 : PageSlotCount(0);
    }

    int PageSlotCount(int page)
    {
        SheepPageSlot[] slots = GetSlots(page);
        return slots != null ? slots.Length : 0;
    }

    Vector3 ExitPoint(Vector3 from, int dir)
    {
        return new Vector3(OffscreenX(dir), from.y, from.z);
    }

    Vector3 EnterPoint(Vector3 slotPosition, int fromDir)
    {
        return new Vector3(OffscreenX(fromDir), slotPosition.y, slotPosition.z);
    }

    float OffscreenX(int dir)
    {
        Camera cam = Camera.main;
        float halfWidth = 9f;
        if (cam != null)
            halfWidth = cam.orthographicSize * cam.aspect;
        return dir * (halfWidth + offscreenMargin);
    }

    bool AnyReachedEdge(SheepButton[] pageSheep, int exitDir)
    {
        Camera cam = Camera.main;
        foreach (SheepButton sheepButton in pageSheep)
        {
            if (sheepButton == null)
                continue;

            if (cam == null)
            {
                if (exitDir < 0 && sheepButton.transform.position.x <= -8.5f) return true;
                if (exitDir > 0 && sheepButton.transform.position.x >= 8.5f) return true;
                continue;
            }

            Vector3 viewport = cam.WorldToViewportPoint(sheepButton.transform.position);
            if (exitDir < 0 && viewport.x <= 0.02f) return true;
            if (exitDir > 0 && viewport.x >= 0.98f) return true;
        }
        return false;
    }

    void ApplyInputLock()
    {
        bool sheepUsable = Application.isPlaying && !transitioning && !popupOpen && !settingsOpen;
        CollectSheepIfNeeded();

        if (sheep != null)
        {
            foreach (SheepButton sheepButton in sheep)
            {
                if (sheepButton == null)
                    continue;
                sheepButton.interactable = sheepUsable && IsSheepOnCurrentPage(sheepButton);
            }
        }

        bool showPrev = Application.isPlaying && !transitioning && !popupOpen && !settingsOpen && currentPage > 0;
        bool showNext = Application.isPlaying && !transitioning && !popupOpen && !settingsOpen && currentPage < 1;
        SetButtonVisible(prevButtonRoot, prevButton, showPrev);
        SetButtonVisible(nextButtonRoot, nextButton, showNext);

        if (sheepUsable)
            RebuildKeyboardNavigation(showPrev, showNext);
    }

    // 양은 월드 좌표, 페이지 버튼은 Overlay UI라서 자동 내비게이션이 이전 버튼을 찾지 못합니다.
    // 현재 페이지 양끼리 잇고, 왼쪽 끝은 이전 버튼, 오른쪽 끝은 다음 버튼으로 연결합니다.
    void RebuildKeyboardNavigation(bool showPrev, bool showNext)
    {
        SheepButton[] pageSheep = GetSheepOnPage(currentPage);
        SheepButton leftMost = null;
        SheepButton rightMost = null;

        foreach (SheepButton sheepButton in pageSheep)
        {
            if (sheepButton == null)
                continue;

            Navigation navigation = new Navigation();
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnLeft = FindSheepNeighbor(sheepButton, pageSheep, Vector3.left);
            navigation.selectOnRight = FindSheepNeighbor(sheepButton, pageSheep, Vector3.right);
            navigation.selectOnUp = FindSheepNeighbor(sheepButton, pageSheep, Vector3.up);
            navigation.selectOnDown = FindSheepNeighbor(sheepButton, pageSheep, Vector3.down);

            if (navigation.selectOnLeft == null && showPrev && prevButton != null)
                navigation.selectOnLeft = prevButton;
            if (navigation.selectOnRight == null && showNext && nextButton != null)
                navigation.selectOnRight = nextButton;

            sheepButton.navigation = navigation;

            if (leftMost == null || sheepButton.transform.position.x < leftMost.transform.position.x)
                leftMost = sheepButton;
            if (rightMost == null || sheepButton.transform.position.x > rightMost.transform.position.x)
                rightMost = sheepButton;
        }

        SetButtonNavigation(prevButton, leftMost, true);
        SetButtonNavigation(nextButton, rightMost, false);
    }

    static void SetButtonNavigation(Button button, SheepButton sheepOnInside, bool previousButton)
    {
        if (button == null)
            return;

        Navigation navigation = new Navigation();
        navigation.mode = Navigation.Mode.Explicit;
        if (previousButton)
            navigation.selectOnRight = sheepOnInside;
        else
            navigation.selectOnLeft = sheepOnInside;
        button.navigation = navigation;
    }

    static Selectable FindSheepNeighbor(SheepButton from, SheepButton[] pageSheep, Vector3 dir)
    {
        dir.Normalize();
        Vector3 fromPos = from.transform.position;
        float bestScore = float.NegativeInfinity;
        SheepButton best = null;

        foreach (SheepButton other in pageSheep)
        {
            if (other == null || other == from)
                continue;

            Vector3 toOther = other.transform.position - fromPos;
            float distance = toOther.sqrMagnitude;
            if (distance <= 0.0001f)
                continue;

            float dot = Vector3.Dot(dir, toOther.normalized);
            if (dot <= 0.7f)
                continue;

            float score = dot / distance;
            if (score > bestScore)
            {
                bestScore = score;
                best = other;
            }
        }

        return best;
    }

    static void SetButtonVisible(GameObject root, Button button, bool visible)
    {
        if (root != null)
            root.SetActive(visible);
        else if (button != null)
            button.gameObject.SetActive(visible);
    }

    public void SelectFirstSheepOnPage()
    {
        if (!Application.isPlaying || EventSystem.current == null || transitioning || popupOpen || settingsOpen)
            return;

        SheepButton[] pageSheep = GetSheepOnPage(currentPage);
        if (pageSheep.Length > 0 && pageSheep[0] != null)
            EventSystem.current.SetSelectedGameObject(pageSheep[0].gameObject);
    }

    static void ClearSelection()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    static void UpdateSortOrder(SheepButton sheepButton)
    {
        SortingGroup group = sheepButton.GetComponent<SortingGroup>();
        if (group != null)
            group.sortingOrder = Mathf.RoundToInt(-sheepButton.transform.position.y * 10f);
    }

    // 씬에 자리나 버튼이 아직 없으면 기본 배치로 만듭니다.
    void EnsurePlaySetup()
    {
        if (GetSlots(0).Length == 0)
            CreateDefaultSlots(0, new[]
            {
                new Vector3(-4.4f, 1.85f, 0f),
                new Vector3(0f, 1.85f, 0f),
                new Vector3(4.4f, 1.85f, 0f),
                new Vector3(-2.2f, -1.55f, 0f),
                new Vector3(2.2f, -1.55f, 0f)
            });
        if (GetSlots(1).Length == 0)
            CreateDefaultSlots(1, new[]
            {
                new Vector3(-2.6f, 1.55f, 0f),
                new Vector3(2.6f, 1.55f, 0f),
                new Vector3(-2.6f, -1.55f, 0f),
                new Vector3(2.6f, -1.55f, 0f)
            });

        if (nextButton == null || prevButton == null)
            CreateRuntimeButtons();
    }

    void CreateDefaultSlots(int page, Vector3[] positions)
    {
        string rootName = page == 0 ? "Page1Slots" : "Page2Slots";
        Transform root = GameObject.Find(rootName) != null ? GameObject.Find(rootName).transform : new GameObject(rootName).transform;
        var slots = new SheepPageSlot[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            var slotObject = new GameObject("Slot_" + (i + 1));
            slotObject.transform.SetParent(root);
            slotObject.transform.position = positions[i];
            SheepPageSlot slot = slotObject.AddComponent<SheepPageSlot>();
            slot.pageIndex = page;
            slot.slotIndex = i;
            slots[i] = slot;
        }

        if (page == 0) page1Slots = slots;
        else page2Slots = slots;
    }

    void CreateRuntimeButtons()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
            return;

        Transform root = canvas.transform.Find("PageButtons");
        if (root == null)
        {
            var rootObject = new GameObject("PageButtons", typeof(RectTransform));
            root = rootObject.transform;
            root.SetParent(canvas.transform, false);
            RectTransform rect = rootObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Transform popup = canvas.transform.Find("LevelPopup");
            if (popup != null)
                root.SetSiblingIndex(popup.GetSiblingIndex());
        }

        prevButtonRoot = CreateRuntimeArrow(root, "PrevPage", new Vector2(0f, 0.5f), new Vector2(120f, 0f), true);
        nextButtonRoot = CreateRuntimeArrow(root, "NextPage", new Vector2(1f, 0.5f), new Vector2(-120f, 0f), false);
        prevButton = prevButtonRoot.GetComponent<Button>();
        nextButton = nextButtonRoot.GetComponent<Button>();
        prevButtonRoot.SetActive(false);
    }

    GameObject CreateRuntimeArrow(Transform parent, string name, Vector2 anchor, Vector2 position, bool previous)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            return existing.gameObject;

        var buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(150f, 150f);

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = LoadUiSprite(previous);
        image.preserveAspect = true;
        image.color = image.sprite != null ? Color.white : new Color(0.45f, 0.3f, 0.16f, 0.95f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        return buttonObject;
    }

    static Sprite LoadUiSprite(bool previous)
    {
#if UNITY_EDITOR
        string path = previous ? "Assets/Art/UI/Back_button.png" : "Assets/Art/UI/Next_Button.png";
        string spriteName = previous ? "Back_button_2" : "Next_Button_0";
        foreach (UnityEngine.Object asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
        {
            Sprite sprite = asset as Sprite;
            if (sprite != null && sprite.name == spriteName)
                return sprite;
        }
#endif
        return null;
    }
}
