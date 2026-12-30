using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 메뉴 [ShapeCut > 레벨 시스템 설치]를 누르면 레벨 데이터를 만들고 두 씬을 연결합니다.
// 이미 있는 데이터와 팝업은 건드리지 않으므로 여러 번 눌러도 됩니다.
public static class LevelSetupTool
{
    const string DataFolder = "Assets/Data";
    const string SheepFolder = DataFolder + "/Sheep";
    const string DatabasePath = DataFolder + "/LevelDatabase.asset";
    const string GameScenePath = "Assets/Scenes/SampleScene.unity";
    const string LevelSelectScenePath = "Assets/Scenes/LevelSelect.unity";
    const string GuideFolder = "Assets/Art/InGame/Guide/";
    const string UiFolder = "Assets/Art/UI/";
    const string FontPath = "Assets/Font/TmoneyRoundWindExtraBold SDF.asset";

    struct SheepSeed
    {
        public string prefab, displayName, sketchFile;
        public long sketchId, fillId;   // PSD 안에 그림이 여러 장일 때만 씁니다.
        public float scale;

        public SheepSeed(string prefab, string displayName, string sketchFile,
            float scale = 2f, long sketchId = 0, long fillId = 0)
        {
            this.prefab = prefab;
            this.displayName = displayName;
            this.sketchFile = sketchFile;
            this.scale = scale;
            this.sketchId = sketchId;
            this.fillId = fillId;
        }
    }

    // 밑그림이 6종뿐이라 뒤의 세 마리는 임시로 같은 그림을 다시 씁니다.
    static readonly SheepSeed[] Seeds =
    {
        new SheepSeed("CommonSheep", "평범한 양", "Shape_square.psd"),
        new SheepSeed("KindSheep", "착한 양", "Shape_Circle.psd"),
        new SheepSeed("SleepySheep", "졸린 양", "Shape_Triangle.psd"),
        new SheepSeed("GlassesSheep", "안경 양", "Shape_Diamond.psd"),
        new SheepSeed("HigeSheep", "수염 양", "Shape01.psd", 2f, 2059814807841768054, -3892584975808575207),
        new SheepSeed("BraveSheep", "용감한 양", "Guide.psd", 0.75f, 6825739669305720070, -4470515184340033019),
        new SheepSeed("AngrySheep", "화난 양", "Shape_Triangle.psd"),
        new SheepSeed("DumpSheep", "멍한 양", "Shape_Diamond.psd"),
        new SheepSeed("StoneSheep", "돌 양", "Shape01.psd", 2f, 2059814807841768054, -3892584975808575207),
    };

    [MenuItem("ShapeCut/레벨 시스템 설치")]
    static void Install()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("ShapeCut", "플레이를 멈춘 뒤 다시 눌러 주세요.", "확인");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        CreateData();
        bool gameReady = SetupGameScene();
        bool selectReady = SetupLevelSelectScene();

        bool success = gameReady && selectReady;
        EditorUtility.DisplayDialog("ShapeCut", success
            ? "설치가 끝났습니다. 지금 열린 LevelSelect 씬에서 플레이해 보세요."
            : "일부를 설치하지 못했습니다. Console의 빨간 메시지를 확인해 주세요.", "확인");
    }

    [MenuItem("ShapeCut/클리어 기록 지우기")]
    static void ClearProgress()
    {
        LevelDatabase database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);
        if (database == null || !EditorUtility.DisplayDialog("ShapeCut", "모든 레벨의 클리어 기록을 지울까요?", "지우기", "취소"))
            return;
        foreach (SheepData sheep in database.sheep)
            if (sheep != null) LevelProgress.Clear(sheep);
    }

    // ---------------------------------------------------------------- 데이터

    static void CreateData()
    {
        Directory.CreateDirectory(SheepFolder);
        AssetDatabase.Refresh();

        var sheepList = new List<SheepData>();
        foreach (SheepSeed seed in Seeds)
        {
            string path = SheepFolder + "/" + seed.prefab + ".asset";
            SheepData data = AssetDatabase.LoadAssetAtPath<SheepData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<SheepData>();
                data.displayName = seed.displayName;
                data.sheepPrefab = LoadSheepPrefab(seed.prefab);
                data.sketch = LoadSprite(GuideFolder + seed.sketchFile, seed.sketchId);
                data.sketchFill = seed.fillId != 0 ? LoadSprite(GuideFolder + seed.sketchFile, seed.fillId) : null;
                data.sketchScale = seed.scale;
                data.levels = CreateRecommendedLevels(seed.prefab);
                AssetDatabase.CreateAsset(data, path);
            }
            sheepList.Add(data);
        }

        LevelDatabase database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<LevelDatabase>();
            database.sheep = sheepList.ToArray();
            AssetDatabase.CreateAsset(database, DatabasePath);
        }
        AssetDatabase.SaveAssets();
    }

    // 양마다 도형에 맞춘 추천 난이도입니다. 이미 있는 파일은 덮어쓰지 않습니다.
    static LevelSettings[] CreateRecommendedLevels(string prefab)
    {
        switch (prefab)
        {
            case "KindSheep":
                return new[]
                {
                    new LevelSettings(),
                    new LevelSettings { axisAngle = 90f },
                    new LevelSettings { axisAngle = 20f },
                    new LevelSettings { axisOffset = 0.55f },
                    new LevelSettings { axisAngle = 90f, axisOffset = 0.6f },
                    new LevelSettings { axisAngle = 25f, axisOffset = 0.75f, arrowStartsOpposite = true },
                };
            case "SleepySheep":
                return new[]
                {
                    new LevelSettings(),
                    new LevelSettings { sketchRotation = 12f },
                    new LevelSettings { sketchRotation = 30f },
                    new LevelSettings { axisAngle = 18f, axisOffset = 0.3f, sketchRotation = -20f },
                    new LevelSettings { axisAngle = -22f, axisOffset = 0.4f, sketchRotation = 90f },
                    new LevelSettings { axisAngle = 180f, axisOffset = 0.45f, sketchRotation = 180f, arrowStartsOpposite = true },
                };
            case "GlassesSheep":
                return new[]
                {
                    new LevelSettings(),
                    new LevelSettings { axisAngle = 12f },
                    new LevelSettings { sketchRotation = 20f },
                    new LevelSettings { axisAngle = -18f, axisOffset = 0.35f, sketchRotation = 15f },
                    new LevelSettings { axisAngle = 25f, axisOffset = -0.5f, sketchRotation = -30f },
                    new LevelSettings { axisAngle = 30f, axisOffset = 0.55f, sketchRotation = 28f, arrowStartsOpposite = true },
                };
            case "HigeSheep":
                return new[]
                {
                    new LevelSettings(),
                    new LevelSettings { sketchRotation = 10f },
                    new LevelSettings { sketchRotation = 22f },
                    new LevelSettings { axisAngle = 20f, axisOffset = 0.35f },
                    new LevelSettings { axisAngle = -25f, axisOffset = -0.45f, sketchRotation = 28f },
                    new LevelSettings { axisAngle = 180f, axisOffset = 0.55f, sketchRotation = 35f, arrowStartsOpposite = true },
                };
            case "BraveSheep":
                return new[]
                {
                    new LevelSettings(),
                    new LevelSettings { sketchRotation = 10f },
                    new LevelSettings { axisAngle = 15f },
                    new LevelSettings { axisOffset = 0.3f, sketchRotation = 18f },
                    new LevelSettings { axisAngle = -20f, axisOffset = 0.4f, sketchRotation = -22f },
                    new LevelSettings { axisAngle = 25f, axisOffset = 0.5f, sketchRotation = 28f, arrowStartsOpposite = true },
                };
            case "AngrySheep":
                return new[]
                {
                    new LevelSettings(),
                    new LevelSettings { axisAngle = 15f },
                    new LevelSettings { axisAngle = -25f },
                    new LevelSettings { axisOffset = 0.3f, sketchRotation = -30f },
                    new LevelSettings { axisAngle = 20f, axisOffset = -0.4f, sketchRotation = 180f },
                    new LevelSettings { axisAngle = 180f, axisOffset = 0.45f, sketchRotation = -40f, arrowStartsOpposite = true },
                };
            case "DumpSheep":
                return new[]
                {
                    new LevelSettings(),
                    new LevelSettings { sketchRotation = 15f },
                    new LevelSettings { axisAngle = 90f },
                    new LevelSettings { axisOffset = 0.35f, sketchRotation = -22f },
                    new LevelSettings { axisAngle = 90f, axisOffset = -0.45f, sketchRotation = 25f },
                    new LevelSettings { axisAngle = -28f, axisOffset = 0.55f, sketchRotation = 32f, arrowStartsOpposite = true },
                };
            case "StoneSheep":
                return new[]
                {
                    new LevelSettings(),
                    new LevelSettings { axisAngle = 90f },
                    new LevelSettings { sketchRotation = 25f },
                    new LevelSettings { axisAngle = -22f, axisOffset = 0.4f },
                    new LevelSettings { axisAngle = 20f, axisOffset = -0.5f, sketchRotation = 30f, arrowStartsOpposite = true },
                    new LevelSettings { axisAngle = 180f, axisOffset = 0.6f, sketchRotation = 35f, arrowStartsOpposite = true },
                };
            default:
                return new[]
                {
                    new LevelSettings(),
                    new LevelSettings { sketchRotation = 15f },
                    new LevelSettings { axisAngle = 20f },
                    new LevelSettings { axisOffset = 0.4f, sketchRotation = 25f },
                    new LevelSettings { axisAngle = -25f, axisOffset = -0.5f, sketchRotation = 35f },
                    new LevelSettings { axisAngle = 180f, axisOffset = 0.6f, sketchRotation = 45f, arrowStartsOpposite = true },
                };
        }
    }

    // ---------------------------------------------------------------- 게임 씬

    static bool SetupGameScene()
    {
        Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        // 씬을 열면 쓰지 않는 에셋이 메모리에서 내려가므로, 연 뒤에 불러옵니다.
        LevelDatabase database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);
        SceneDivider divider = Object.FindFirstObjectByType<SceneDivider>();
        SketchView sketchView = Object.FindFirstObjectByType<SketchView>();
        CutCursor[] cursors = Object.FindObjectsByType<CutCursor>(FindObjectsSortMode.None);
        ResultPanel resultPanel = Object.FindFirstObjectByType<ResultPanel>(FindObjectsInactive.Include);
        SpriteRenderer sketch = sketchView != null ? sketchView.GetComponent<SpriteRenderer>() : null;
        if (divider == null || sketch == null || cursors.Length != 2 || resultPanel == null)
        {
            Debug.LogError("SampleScene에서 중심선, 밑그림, 가위 2개, 결과 판넬 중 일부를 찾지 못해 게임 씬을 바꾸지 않았습니다.");
            return false;
        }

        LevelLoader loader = Object.FindFirstObjectByType<LevelLoader>();
        if (loader == null)
        {
            loader = new GameObject("LevelLoader").AddComponent<LevelLoader>();
            Cuttable wool = Object.FindFirstObjectByType<Cuttable>();
            loader.placeholderSheep = wool != null ? wool.transform.root.gameObject : null;
        }
        loader.database = database;
        loader.divider = divider;
        loader.cursors = cursors;
        loader.sketch = sketch;
        loader.sketchFill = sketchView.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(r => r != sketch);
        EditorUtility.SetDirty(loader);

        resultPanel.levelSelectButton = resultPanel.GetComponentsInChildren<Button>(true)
            .FirstOrDefault(button => button.name == "LevelSelect_But");
        if (resultPanel.levelSelectButton == null)
            Debug.LogWarning("결과 판넬에서 LevelSelect_But을 찾지 못했습니다. ResultPanel의 Level Select Button에 직접 연결해 주세요.");
        EditorUtility.SetDirty(resultPanel);
        PrefabUtility.RecordPrefabInstancePropertyModifications(resultPanel);

        bool guideReady = ConnectStartGuide();
        EditorSceneManager.MarkSceneDirty(scene);
        return EditorSceneManager.SaveScene(scene) && guideReady;
    }

    // ---------------------------------------------------------------- 시작 안내 (화살표, 키 이미지)

    [MenuItem("ShapeCut/시작 안내 연결")]
    static void InstallStartGuide()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("ShapeCut", "플레이를 멈춘 뒤 다시 눌러 주세요.", "확인");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        bool success = ConnectStartGuide();
        if (success)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            success = EditorSceneManager.SaveScene(scene);
        }
        EditorUtility.DisplayDialog("ShapeCut", success
            ? "연결이 끝났습니다. LevelLoader의 Test Level을 바꿔 가며 플레이해 보세요."
            : "연결하지 못했습니다. Console의 빨간 메시지를 확인해 주세요.", "확인");
    }

    static bool ConnectStartGuide()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        SceneDivider divider = Object.FindFirstObjectByType<SceneDivider>();
        CutCursor[] cursors = Object.FindObjectsByType<CutCursor>(FindObjectsSortMode.None);
        CutCursor wasd = cursors.FirstOrDefault(c => c.controls == CutCursor.ControlScheme.Wasd);
        CutCursor arrowKeys = cursors.FirstOrDefault(c => c.controls == CutCursor.ControlScheme.ArrowKeys);
        if (canvas == null || divider == null || wasd == null || arrowKeys == null)
        {
            Debug.LogError("SampleScene에서 Canvas, 중심선, 가위 2개 중 일부를 찾지 못했습니다.");
            return false;
        }

        var guides = new[]
        {
            CreateGuide(canvas, wasd, "Arrow/ArrowLeft", "KeyBoard", "W", "S", "A", "D"),
            CreateGuide(canvas, arrowKeys, "Arrow/ArrowRight", "ArrowKey", "Up", "Down", "Left", "Right"),
        };
        if (guides.Any(guide => guide == null))
            return false;

        // 값을 조절해 둔 StartGuide가 있으면 연결만 새로 합니다.
        StartGuide startGuide = Object.FindFirstObjectByType<StartGuide>();
        if (startGuide == null)
            startGuide = new GameObject("StartGuide").AddComponent<StartGuide>();
        startGuide.canvas = canvas;
        startGuide.divider = divider;
        startGuide.guides = guides;
        EditorUtility.SetDirty(startGuide);
        return true;
    }

    static StartGuide.CursorGuide CreateGuide(Canvas canvas, CutCursor cursor, string arrowPath, string keysPath,
        string up, string down, string left, string right)
    {
        var guide = new StartGuide.CursorGuide
        {
            cursor = cursor,
            arrow = FindInCanvas<RectTransform>(canvas, arrowPath),
            keys = FindInCanvas<RectTransform>(canvas, keysPath),
            up = FindInCanvas<Graphic>(canvas, keysPath + "/" + up),
            down = FindInCanvas<Graphic>(canvas, keysPath + "/" + down),
            left = FindInCanvas<Graphic>(canvas, keysPath + "/" + left),
            right = FindInCanvas<Graphic>(canvas, keysPath + "/" + right),
        };
        bool complete = guide.arrow != null && guide.keys != null
            && guide.up != null && guide.down != null && guide.left != null && guide.right != null;
        return complete ? guide : null;
    }

    static T FindInCanvas<T>(Canvas canvas, string path) where T : Component
    {
        Transform item = canvas.transform.Find(path);
        T component = item != null ? item.GetComponent<T>() : null;
        if (component == null)
            Debug.LogError("SampleScene의 Canvas에서 " + path + "을(를) 찾지 못했습니다.");
        return component;
    }

    // ---------------------------------------------------------------- 레벨 선택 씬

    static bool SetupLevelSelectScene()
    {
        Scene scene = EditorSceneManager.OpenScene(LevelSelectScenePath, OpenSceneMode.Single);
        // 씬을 열면 쓰지 않는 에셋이 메모리에서 내려가므로, 연 뒤에 불러옵니다.
        LevelDatabase database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);
        Camera cam = Camera.main;
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (cam == null || canvas == null)
        {
            Debug.LogError("LevelSelect 씬에서 카메라나 Canvas를 찾지 못해 씬을 바꾸지 않았습니다.");
            return false;
        }

        // 양은 UI가 아니라서, 카메라가 클릭을 찾아 줘야 합니다.
        if (cam.GetComponent<Physics2DRaycaster>() == null)
            cam.gameObject.AddComponent<Physics2DRaycaster>();

        // 게임 씬의 Canvas와 같은 기준 해상도
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
        }

        // 예전 임시 버튼은 지우지 않고 끄기만 합니다.
        Transform oldButton = canvas.transform.Find("Level_1");
        if (oldButton != null)
            oldButton.gameObject.SetActive(false);

        if (GameObject.Find("Background") == null)
            CreateBackground(cam);
        if (Object.FindFirstObjectByType<SheepButton>() == null)
            CreateSheepButtons(database);
        if (Object.FindFirstObjectByType<LevelPopup>() == null)
            CreatePopup(database, canvas);

        EditorSceneManager.MarkSceneDirty(scene);
        return EditorSceneManager.SaveScene(scene);
    }

    static void CreateBackground(Camera cam)
    {
        var background = new GameObject("Background").AddComponent<SpriteRenderer>();
        background.sprite = LoadSprite("Assets/Art/BGA/LevelSelect/Stage_back.png");
        background.sortingOrder = -100;
        if (background.sprite == null)
            return;

        // 화면보다 조금 크게 채웁니다.
        float height = cam.orthographicSize * 2f;
        Vector2 size = background.sprite.bounds.size;
        float scale = Mathf.Max(height / size.y, height * 16f / 9f / size.x) * 1.02f;
        background.transform.localScale = Vector3.one * scale;
    }

    static void CreateSheepButtons(LevelDatabase database)
    {
        Transform root = new GameObject("SheepButtons").transform;
        for (int i = 0; i < database.sheep.Length; i++)
        {
            SheepData sheep = database.sheep[i];
            if (sheep == null || sheep.sheepPrefab == null)
                continue;

            int row = i / 3;
            int column = i % 3;
            var holder = new GameObject("Sheep_" + (i + 1) + "_" + sheep.name);
            holder.transform.SetParent(root);
            holder.transform.position = new Vector3((column - 1) * 5f, (1 - row) * 3.1f, 0f);
            holder.transform.localScale = Vector3.one * 0.28f;

            // 양 한 마리를 한 장처럼 묶어, 아래 줄의 양이 앞에 보이게 합니다.
            holder.AddComponent<SortingGroup>().sortingOrder = row;
            holder.AddComponent<CircleCollider2D>().radius = 4.8f;
            SheepButton button = holder.AddComponent<SheepButton>();
            button.sheepIndex = i;
            button.transition = Selectable.Transition.None;

            var sheepObject = (GameObject)PrefabUtility.InstantiatePrefab(sheep.sheepPrefab, holder.transform);
            sheepObject.transform.localPosition = Vector3.zero;
        }
    }

    static void CreatePopup(LevelDatabase database, Canvas canvas)
    {
        Color brown = new Color(0.36f, 0.22f, 0.12f);
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        RectTransform root = CreateRect("LevelPopup", canvas.transform);
        Stretch(root);
        LevelPopup popup = root.gameObject.AddComponent<LevelPopup>();
        popup.database = database;

        RectTransform window = CreateRect("Window", root);
        Stretch(window);
        popup.window = window.gameObject;

        // 뒤를 어둡게 하고, 뒤에 있는 양이 눌리지 않게 막습니다.
        RectTransform dim = CreateRect("Dim", window);
        Stretch(dim);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);

        Image panel = CreateImage("Panel", window, UiFolder + "Panel2.png", Vector2.zero, new Vector2(1100f, 796f));
        Transform parent = panel.transform;

        popup.titleText = CreateText("Title", parent, font, 60f, brown, new Vector2(0f, 282f), new Vector2(600f, 90f));

        popup.sketchImage = CreateImage("Sketch", parent, null, new Vector2(-290f, -90f), new Vector2(300f, 300f));
        popup.sketchImage.preserveAspect = true;
        popup.sketchImage.raycastTarget = false;
        popup.sketchImage.color = new Color(0.2f, 0.6f, 0.25f);

        popup.levelButtons = new LevelButton[6];
        for (int i = 0; i < popup.levelButtons.Length; i++)
        {
            var position = new Vector2(-20f + 170f * (i % 3), i < 3 ? 70f : -160f);
            Image icon = CreateImage("Level_" + (i + 1), parent, UiFolder + "stage_" + (i + 1) + ".png",
                position, new Vector2(130f, 136f));
            Button button = AddButton(icon);

            LevelButton levelButton = button.gameObject.AddComponent<LevelButton>();
            levelButton.levelIndex = i;
            levelButton.recordText = CreateText("Record", icon.transform, font, 26f, brown,
                new Vector2(0f, -90f), new Vector2(170f, 36f));
            Image hover = CreateImage("Image", icon.transform, UiFolder + "stage_" + (i + 1) + ".png",
                Vector2.zero, Vector2.zero);
            RectTransform hoverRect = hover.rectTransform;
            hoverRect.anchorMin = Vector2.zero;
            hoverRect.anchorMax = Vector2.one;
            hoverRect.offsetMin = Vector2.zero;
            hoverRect.offsetMax = Vector2.zero;
            hoverRect.localScale = Vector3.one * 1.12f;
            hover.raycastTarget = false;
            hover.gameObject.SetActive(false);
            hover.transform.SetAsFirstSibling();
            levelButton.hoverImage = hover.gameObject;
            popup.levelButtons[i] = levelButton;
        }

        Image close = CreateImage("Close", parent, UiFolder + "Close_button.png", new Vector2(520f, 350f), new Vector2(100f, 92f));
        popup.closeButton = AddButton(close);

        window.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- 도우미

    static RectTransform CreateRect(string name, Transform parent)
    {
        var item = new GameObject(name, typeof(RectTransform));
        item.layer = LayerMask.NameToLayer("UI");
        item.transform.SetParent(parent, false);
        return (RectTransform)item.transform;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static Image CreateImage(string name, Transform parent, string spritePath, Vector2 position, Vector2 size)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = rect.gameObject.AddComponent<Image>();
        if (spritePath != null)
            image.sprite = LoadSprite(spritePath);
        return image;
    }

    static Button AddButton(Image image)
    {
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.88f, 0.88f, 0.88f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        button.colors = colors;
        return button;
    }

    static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font, float size, Color color,
        Vector2 position, Vector2 area)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = area;
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
            text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    static GameObject LoadSheepPrefab(string name)
    {
        string path = "Assets/Prefabs/Sheep/" + name + ".prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
            Debug.LogError("양 프리팹을 찾지 못했습니다: " + path);
        return prefab;
    }

    // id가 0이면 파일의 첫 번째 그림을 돌려줍니다.
    static Sprite LoadSprite(string path, long id = 0)
    {
        foreach (Sprite sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
        {
            if (id == 0)
                return sprite;
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string _, out long localId) && localId == id)
                return sprite;
        }
        Debug.LogError("그림을 찾지 못했습니다: " + path);
        return null;
    }
}
