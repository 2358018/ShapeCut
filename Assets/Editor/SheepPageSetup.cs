using System.Linq;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// LevelSelect에 페이지 자리와 넘김 버튼을 만듭니다.
// 이미 있으면 위치는 그대로 두고, 빠진 연결만 채웁니다.
[InitializeOnLoad]
public static class SheepPageSetup
{
    const string ScenePath = "Assets/Scenes/LevelSelect.unity";
    const string NextSpritePath = "Assets/Art/UI/Next_Button.png";
    const string NextHoverPath = "Assets/Art/UI/Next_Button_Hover.png";
    const string BackSpritePath = "Assets/Art/UI/Back_button.png";

    static readonly Vector3[] DefaultPage1 =
    {
        new Vector3(-4.4f, 1.85f, 0f),
        new Vector3(0f, 1.85f, 0f),
        new Vector3(4.4f, 1.85f, 0f),
        new Vector3(-2.2f, -1.55f, 0f),
        new Vector3(2.2f, -1.55f, 0f)
    };

    static readonly Vector3[] DefaultPage2 =
    {
        new Vector3(-2.6f, 1.55f, 0f),
        new Vector3(2.6f, 1.55f, 0f),
        new Vector3(-2.6f, -1.55f, 0f),
        new Vector3(2.6f, -1.55f, 0f)
    };

    static SheepPageSetup()
    {
        EditorApplication.delayCall += TryAutoSetup;
    }

    [DidReloadScripts]
    static void OnScriptsReloaded()
    {
        EditorApplication.delayCall += TryAutoSetup;
    }

    [MenuItem("ShapeCut/레벨 선택 페이지 설치")]
    static void InstallFromMenu()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("ShapeCut", "플레이를 멈춘 뒤 다시 눌러 주세요.", "확인");
            return;
        }

        SetupOpenScene(true);
    }

    static void TryAutoSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (EditorApplication.isCompiling)
        {
            EditorApplication.delayCall += TryAutoSetup;
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            return;

        SetupOpenScene(false);
    }

    static void SetupOpenScene(bool showDialog)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (showDialog)
                EditorUtility.DisplayDialog("ShapeCut", "LevelSelect 씬을 연 뒤 다시 실행해 주세요.", "확인");
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("LevelSelect 씬에서 Canvas를 찾지 못했습니다.");
            return;
        }

        bool created = GameObject.Find("SheepPageManager") == null
            || GameObject.Find("Page1Slots") == null
            || canvas.transform.Find("PageButtons") == null;

        SheepPageSlot[] page1 = EnsureSlots("Page1Slots", 0, DefaultPage1);
        SheepPageSlot[] page2 = EnsureSlots("Page2Slots", 1, DefaultPage2);
        Button prevButton;
        Button nextButton;
        GameObject prevRoot;
        GameObject nextRoot;
        EnsurePageButtons(canvas, out prevButton, out nextButton, out prevRoot, out nextRoot);

        SheepPageManager manager = Object.FindFirstObjectByType<SheepPageManager>();
        if (manager == null)
        {
            var root = new GameObject("SheepPageManager");
            manager = root.AddComponent<SheepPageManager>();
            manager.transitionDuration = 0.8f;
            manager.stagger = 0.07f;
            manager.sheepFacesLeft = true;
        }

        manager.page1Slots = page1;
        manager.page2Slots = page2;
        manager.prevButton = prevButton;
        manager.nextButton = nextButton;
        manager.prevButtonRoot = prevRoot;
        manager.nextButtonRoot = nextRoot;
        manager.levelPopup = Object.FindFirstObjectByType<LevelPopup>();

        SheepButton[] sheep = Object.FindObjectsByType<SheepButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        System.Array.Sort(sheep, (a, b) => a.sheepIndex.CompareTo(b.sheepIndex));
        manager.sheep = sheep;

        PlaceSheep(sheep, page1, 0, 1);
        PlaceSheep(sheep, page2, page1.Length, 1);

        if (prevRoot != null)
            prevRoot.SetActive(false);
        if (nextRoot != null)
            nextRoot.SetActive(true);

        if (created || showDialog)
            EditorSceneManager.MarkSceneDirty(scene);
        if (showDialog)
            EditorUtility.DisplayDialog("ShapeCut", "페이지 자리와 넘김 버튼을 준비했습니다. 자리는 씬에서 옮기면 됩니다.", "확인");
    }

    static SheepPageSlot[] EnsureSlots(string rootName, int pageIndex, Vector3[] defaults)
    {
        Transform root = GameObject.Find(rootName) != null ? GameObject.Find(rootName).transform : null;
        if (root == null)
        {
            root = new GameObject(rootName).transform;
        }

        var slots = new SheepPageSlot[defaults.Length];
        for (int i = 0; i < defaults.Length; i++)
        {
            string slotName = "Slot_" + (i + 1);
            Transform child = root.Find(slotName);
            if (child == null)
            {
                var slotObject = new GameObject(slotName);
                slotObject.transform.SetParent(root);
                slotObject.transform.position = defaults[i];
                child = slotObject.transform;
            }

            SheepPageSlot slot = child.GetComponent<SheepPageSlot>();
            if (slot == null)
                slot = child.gameObject.AddComponent<SheepPageSlot>();
            slot.pageIndex = pageIndex;
            slot.slotIndex = i;
            slots[i] = slot;
        }

        return slots;
    }

    static void EnsurePageButtons(Canvas canvas, out Button prevButton, out Button nextButton,
        out GameObject prevRoot, out GameObject nextRoot)
    {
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
        }

        // 팝업보다 뒤에 그려지게 합니다.
        Transform popup = canvas.transform.Find("LevelPopup");
        if (popup != null)
            root.SetSiblingIndex(popup.GetSiblingIndex());

        prevRoot = EnsureArrowButton(root, "PrevPage", new Vector2(0f, 0.5f), new Vector2(120f, 0f),
            LoadSprite(BackSpritePath, "Back_button_2"), LoadSprite(BackSpritePath, "Back_button_2"));
        nextRoot = EnsureArrowButton(root, "NextPage", new Vector2(1f, 0.5f), new Vector2(-120f, 0f),
            LoadSprite(NextSpritePath, "Next_Button_0"), LoadSprite(NextHoverPath, "Next_Button_Hover_0"));
        prevButton = prevRoot.GetComponent<Button>();
        nextButton = nextRoot.GetComponent<Button>();
    }

    static GameObject EnsureArrowButton(Transform parent, string name, Vector2 anchor, Vector2 position,
        Sprite normalSprite, Sprite hoverSprite)
    {
        Transform existing = parent.Find(name);
        bool created = existing == null;
        GameObject buttonObject = created ? new GameObject(name, typeof(RectTransform)) : existing.gameObject;
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        if (created)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(150f, 150f);
        }

        Image hit = buttonObject.GetComponent<Image>();
        if (hit == null)
            hit = buttonObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = true;

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
            button = buttonObject.AddComponent<Button>();
        button.targetGraphic = hit;
        button.transition = Selectable.Transition.None;

        GameObject normal = EnsureImageChild(buttonObject.transform, "OFFIMG", normalSprite);
        GameObject hover = EnsureImageChild(buttonObject.transform, "ONIMG", hoverSprite != null ? hoverSprite : normalSprite);
        hover.SetActive(false);

        ButtonHover hoverScript = buttonObject.GetComponent<ButtonHover>();
        if (hoverScript == null)
            hoverScript = buttonObject.AddComponent<ButtonHover>();
        hoverScript.normalImage = normal;
        hoverScript.hoverImage = hover;
        return buttonObject;
    }

    static GameObject EnsureImageChild(Transform parent, string name, Sprite sprite)
    {
        Transform child = parent.Find(name);
        GameObject imageObject = child != null ? child.gameObject : new GameObject(name, typeof(RectTransform));
        imageObject.transform.SetParent(parent, false);

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = imageObject.GetComponent<Image>();
        if (image == null)
            image = imageObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return imageObject;
    }

    static void PlaceSheep(SheepButton[] sheep, SheepPageSlot[] slots, int startIndex, int parkDir)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            int sheepIndex = startIndex + i;
            SheepButton sheepButton = sheep.FirstOrDefault(item => item != null && item.sheepIndex == sheepIndex);
            if (sheepButton == null || slots[i] == null)
                continue;

            Vector3 slotPos = slots[i].transform.position;
            if (startIndex == 0)
                sheepButton.transform.position = slotPos;
            else
                sheepButton.transform.position = new Vector3(12.5f * parkDir, slotPos.y, 0f);
        }
    }

    static Sprite LoadSprite(string path, string spriteName)
    {
        foreach (Sprite sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
        {
            if (sprite.name == spriteName)
                return sprite;
        }

        Debug.LogError("그림을 찾지 못했습니다: " + path + " / " + spriteName);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
