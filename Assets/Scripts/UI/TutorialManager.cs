using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 튜토리얼 씬의 흐름입니다.
// 양이 규칙을 말하고, 스페이스바로 가위를 출발시키며, 자른 뒤 다시 맞춰 연습을 반복합니다.
[DefaultExecutionOrder(-50)]
public class TutorialManager : MonoBehaviour
{
    [Header("연습")]
    [Tooltip("양털이 잘리거나 가위가 끝에 도착한 뒤, 다시 맞추기까지 기다리는 시간(초)")]
    public float resetSeconds = 5f;
    [Tooltip("스페이스바를 이 시간(초) 동안 누르면 대사를 건너뜁니다.")]
    public float skipHoldSeconds = 3f;
    [Tooltip("이보다 짧게 눌렀다 떼면 다음 대사로 넘어갑니다.")]
    public float tapSeconds = 0.35f;
    public Key startKey = Key.Space;
    public Key restartKey = Key.R;
    public Key switchKey = Key.Tab;
    public Key exitKey = Key.Escape;

    [Header("씬 이동")]
    [Tooltip("나가기를 누르면 이동할 씬 이름")]
    public string exitSceneName = "LevelSelect";

    [Header("연결")]
    public SceneDivider divider;
    public CutCursor[] cursors;
    public BlinkUI blinkUI;
    public SketchView sketchView;
    public TextMeshProUGUI countdownText;

    [Header("대사")]
    [TextArea(2, 4)]
    public string[] lines =
    {
        "안녕! 나는 이 목장의 양이야. 오늘은 내 털을 예쁘게 자르는 방법을 알려 줄게.",
        "화면 가운데 선을 기준으로, 왼쪽 가위는 WASD, 오른쪽 가위는 방향키로 움직여.",
        "가위는 뒤로 돌아가지 못하고, 앞으로 가면서 옆으로 꺾을 수 있어.",
        "준비가 되면 스페이스바를 눌러. 키와 화살표가 깜빡이면 곧 출발한다는 뜻이야.",
        "Tab을 누르면 바로 꺾는 방식이랑, 천천히 휘는 방식을 바꿀 수 있어.",
        "R을 누르면 양털과 가위가 다시 맞춰져. 다 자르고 나면 5초 뒤에 다시 맞춰질 거야.",
        "스페이스바를 짧게 누르면 다음 말로 넘어가고, 약 3초 동안 누르면 설명을 건너뛰고 바로 연습할 수 있어.",
        "이제 마음껏 연습해 봐. 나가고 싶으면 Esc나 나가기 버튼을 누르면 돼."
    };

    // 연습 중에 씬을 다시 불러도 대사를 건너뛰고 바로 연습으로 돌아갑니다.
    static bool resumePractice;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetResume()
    {
        resumePractice = false;
    }

    enum Phase
    {
        Dialogue,
        Waiting,
        Playing,
        Resetting
    }

    Phase phase = Phase.Dialogue;
    int lineIndex;
    float holdTime;
    bool holding;
    bool skipTriggered;

    GameObject dialogueRoot;
    TextMeshProUGUI lineText;
    TextMeshProUGUI hintText;
    Image skipFill;
    GameObject waitHint;
    TextMeshProUGUI waitHintText;
    Button exitButton;
    TMP_FontAsset font;

    void Awake()
    {
        StageManager stage = FindFirstObjectByType<StageManager>();
        if (stage != null)
            stage.enabled = false;

        if (divider == null)
            divider = FindFirstObjectByType<SceneDivider>();
        if (cursors == null || cursors.Length == 0)
            cursors = FindObjectsByType<CutCursor>(FindObjectsSortMode.None);
        if (blinkUI == null)
            blinkUI = FindFirstObjectByType<BlinkUI>();
        if (sketchView == null)
            sketchView = FindFirstObjectByType<SketchView>();
        if (countdownText == null)
        {
            GameObject countdown = GameObject.Find("CountdownText");
            if (countdown != null)
                countdownText = countdown.GetComponent<TextMeshProUGUI>();
        }

        SetCursors(false);
        HideSketch();
        HideSimilarity();
        if (countdownText != null)
            countdownText.gameObject.SetActive(false);
        if (blinkUI != null)
            blinkUI.Hide();
    }

    void Start()
    {
        font = LoadFont();
        BuildUi();
        if (blinkUI != null)
            blinkUI.Hide();

        if (resumePractice)
            BeginPractice();
        else
            ShowLine(0);
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (exitKey != Key.None && keyboard[exitKey].wasPressedThisFrame)
        {
            ExitTutorial();
            return;
        }

        if (phase == Phase.Dialogue)
        {
            UpdateDialogue(keyboard);
            return;
        }

        if (restartKey != Key.None && keyboard[restartKey].wasPressedThisFrame)
        {
            RestartPractice();
            return;
        }

        if (phase == Phase.Waiting)
        {
            if (switchKey != Key.None && keyboard[switchKey].wasPressedThisFrame)
                CutCursor.ToggleMoveMode();

            if (startKey != Key.None && keyboard[startKey].wasPressedThisFrame)
                StartRun();
        }
    }

    void UpdateDialogue(Keyboard keyboard)
    {
        if (startKey == Key.None)
            return;

        if (keyboard[startKey].wasPressedThisFrame)
        {
            holding = true;
            holdTime = 0f;
            skipTriggered = false;
        }

        if (!holding)
            return;

        if (keyboard[startKey].isPressed)
        {
            holdTime += Time.deltaTime;
            SetSkipFill(holdTime / Mathf.Max(0.01f, skipHoldSeconds));
            if (!skipTriggered && holdTime >= skipHoldSeconds)
            {
                skipTriggered = true;
                holding = false;
                BeginPractice();
            }
            return;
        }

        holding = false;
        SetSkipFill(0f);
        if (!skipTriggered && holdTime <= tapSeconds)
            AdvanceLine();
    }

    void AdvanceLine()
    {
        if (lineIndex + 1 >= lines.Length)
            BeginPractice();
        else
            ShowLine(lineIndex + 1);
    }

    void ShowLine(int index)
    {
        phase = Phase.Dialogue;
        lineIndex = index;
        holdTime = 0f;
        holding = false;
        skipTriggered = false;
        SetCursors(false);
        if (blinkUI != null)
            blinkUI.Hide();
        if (dialogueRoot != null)
            dialogueRoot.SetActive(true);
        if (waitHint != null)
            waitHint.SetActive(false);
        if (lineText != null)
            lineText.text = lines[index];
        if (hintText != null)
            hintText.text = "스페이스: 다음    스페이스를 길게: 건너뛰기";
        SetSkipFill(0f);
    }

    void BeginPractice()
    {
        resumePractice = true;
        if (dialogueRoot != null)
            dialogueRoot.SetActive(false);
        EnterWaiting();
    }

    void EnterWaiting()
    {
        phase = Phase.Waiting;
        SetCursors(false);
        if (blinkUI != null)
            blinkUI.Show(3f);
        if (waitHint != null)
            waitHint.SetActive(true);
        RefreshWaitHint();
    }

    void StartRun()
    {
        phase = Phase.Playing;
        if (blinkUI != null)
            blinkUI.Hide();
        if (waitHint != null)
            waitHint.SetActive(false);
        SetCursors(true);
        StartCoroutine(WatchRun());
    }

    IEnumerator WatchRun()
    {
        while (phase == Phase.Playing && !BothFinished())
            yield return null;

        if (phase != Phase.Playing)
            yield break;

        phase = Phase.Resetting;
        SetCursors(false);
        if (waitHint != null)
        {
            waitHint.SetActive(true);
            if (waitHintText != null)
                waitHintText.text = "잠시 뒤 다시 맞출게요";
        }

        float remaining = resetSeconds;
        while (phase == Phase.Resetting && remaining > 0f)
        {
            remaining -= Time.deltaTime;
            yield return null;
        }

        if (phase == Phase.Resetting)
            RestartPractice();
    }

    bool BothFinished()
    {
        if (cursors == null || cursors.Length == 0)
            return false;

        foreach (CutCursor cursor in cursors)
        {
            if (cursor == null || !cursor.ReachedEnd)
                return false;
        }
        return true;
    }

    void RestartPractice()
    {
        resumePractice = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void ExitTutorial()
    {
        resumePractice = false;
        SceneManager.LoadScene(exitSceneName);
    }

    void RefreshWaitHint()
    {
        if (waitHintText == null)
            return;

        string mode = CutCursor.CurrentMoveMode == CutCursor.MoveMode.Steer ? "STEER" : "INSTANT";
        waitHintText.text = "스페이스바로 출발\n<size=60%>[Tab] " + mode + "    [R] 다시 맞추기</size>";
    }

    void SetCursors(bool canMove)
    {
        if (cursors == null)
            return;

        foreach (CutCursor cursor in cursors)
        {
            if (cursor != null)
                cursor.enabled = canMove;
        }
    }

    void HideSketch()
    {
        if (sketchView != null)
        {
            sketchView.SetVisible(false);
            sketchView.gameObject.SetActive(false);
        }

        LevelLoader loader = LevelLoader.Instance;
        if (loader != null)
        {
            if (loader.sketch != null)
                loader.sketch.gameObject.SetActive(false);
            if (loader.sketchFill != null)
                loader.sketchFill.gameObject.SetActive(false);
        }
    }

    void HideSimilarity()
    {
        SimilarityDisplay display = FindFirstObjectByType<SimilarityDisplay>(FindObjectsInactive.Include);
        if (display != null)
            display.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (phase == Phase.Waiting)
            RefreshWaitHint();
    }

    void BuildUi()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
            return;

        Transform root = canvas.transform.Find("TutorialUI");
        if (root != null)
            Destroy(root.gameObject);

        var ui = new GameObject("TutorialUI", typeof(RectTransform));
        ui.transform.SetParent(canvas.transform, false);
        Stretch(ui.GetComponent<RectTransform>());

        exitButton = CreateButton(ui.transform, "ExitButton", "나가기", new Vector2(1f, 1f), new Vector2(-140f, -70f), new Vector2(200f, 72f));
        exitButton.onClick.AddListener(ExitTutorial);

        waitHint = CreatePanel(ui.transform, "WaitHint", new Vector2(0.5f, 0.12f), new Vector2(760f, 120f));
        waitHintText = CreateText(waitHint.transform, "WaitHintText", 36f, TextAlignmentOptions.Center);
        waitHint.SetActive(false);

        dialogueRoot = CreatePanel(ui.transform, "Dialogue", new Vector2(0.5f, 0.16f), new Vector2(1100f, 260f));
        lineText = CreateText(dialogueRoot.transform, "Line", 34f, TextAlignmentOptions.Center);
        RectTransform lineRect = lineText.rectTransform;
        lineRect.anchorMin = new Vector2(0.06f, 0.32f);
        lineRect.anchorMax = new Vector2(0.94f, 0.92f);
        lineRect.offsetMin = Vector2.zero;
        lineRect.offsetMax = Vector2.zero;

        hintText = CreateText(dialogueRoot.transform, "Hint", 22f, TextAlignmentOptions.Center);
        RectTransform hintRect = hintText.rectTransform;
        hintRect.anchorMin = new Vector2(0.06f, 0.16f);
        hintRect.anchorMax = new Vector2(0.94f, 0.32f);
        hintRect.offsetMin = Vector2.zero;
        hintRect.offsetMax = Vector2.zero;
        hintText.color = new Color(0.25f, 0.2f, 0.16f, 0.85f);

        skipFill = CreateSkipBar(dialogueRoot.transform);
    }

    GameObject CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 size)
    {
        var panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;

        Image image = panel.GetComponent<Image>();
        image.sprite = LoadSprite("Assets/Art/UI/Panel.png", "Panel_0");
        image.type = Image.Type.Sliced;
        image.color = new Color(1f, 1f, 1f, 0.94f);
        return panel;
    }

    TextMeshProUGUI CreateText(Transform parent, string name, float size, TextAlignmentOptions align)
    {
        var textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        Stretch(textObject.GetComponent<RectTransform>());

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.alignment = align;
        text.color = new Color(0.2f, 0.16f, 0.12f, 1f);
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        return text;
    }

    Button CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = LoadSprite("Assets/Art/UI/button_short.png", "button_short_0");
        image.type = Image.Type.Sliced;
        image.color = Color.white;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;

        TextMeshProUGUI text = CreateText(buttonObject.transform, "Label", 30f, TextAlignmentOptions.Center);
        text.text = label;
        return button;
    }

    Image CreateSkipBar(Transform parent)
    {
        var track = new GameObject("SkipTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        track.transform.SetParent(parent, false);
        RectTransform trackRect = track.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0.2f, 0.06f);
        trackRect.anchorMax = new Vector2(0.8f, 0.13f);
        trackRect.offsetMin = Vector2.zero;
        trackRect.offsetMax = Vector2.zero;
        Image trackImage = track.GetComponent<Image>();
        trackImage.color = new Color(0.35f, 0.28f, 0.2f, 0.25f);

        var fill = new GameObject("SkipFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fill.transform.SetParent(track.transform, false);
        Stretch(fill.GetComponent<RectTransform>());
        Image fillImage = fill.GetComponent<Image>();
        fillImage.color = new Color(0.86f, 0.55f, 0.22f, 0.95f);
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillAmount = 0f;
        return fillImage;
    }

    void SetSkipFill(float amount)
    {
        if (skipFill != null)
            skipFill.fillAmount = Mathf.Clamp01(amount);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static TMP_FontAsset LoadFont()
    {
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Pretendard-Regular SDF");
        if (font != null)
            return font;

#if UNITY_EDITOR
        font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Font/Pretendard-1.3.9/public/static/Pretendard-Regular SDF.asset");
        if (font != null)
            return font;
        font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Font/TmoneyRoundWindExtraBold SDF.asset");
#endif
        return font != null ? font : TMP_Settings.defaultFontAsset;
    }

    static Sprite LoadSprite(string path, string spriteName)
    {
#if UNITY_EDITOR
        foreach (Object asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
        {
            Sprite sprite = asset as Sprite;
            if (sprite != null && sprite.name == spriteName)
                return sprite;
        }
#endif
        return null;
    }
}
