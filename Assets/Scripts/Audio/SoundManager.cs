using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 모든 씬의 배경음과 효과음을 재생합니다.
// 음량은 SoundSettings가 AudioListener.volume으로 한꺼번에 조절합니다.
[DefaultExecutionOrder(-90)]
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    const int MaxWoolVoices = 5;
    const string InGameSceneName = "SampleScene";

    AudioSource bgmSource;
    AudioSource sfxSource;
    AudioSource sheepRunSource;
    AudioSource[] woolSources;

    AudioClip mainBgm;
    AudioClip inGameBgm;
    AudioClip moveClip;
    AudioClip pressClip;
    AudioClip sheepClip;
    AudioClip sheepRunClip;
    AudioClip scissorsClip;
    AudioClip scissorsClip2;
    AudioClip woolClip;
    AudioClip failClip;
    AudioClip successOverClip;
    AudioClip successUnderClip;
    AudioClip countdownClip;
    AudioClip countdownOne;
    AudioClip countdownTwo;
    AudioClip countdownThree;

    bool scissorsUseSecond;
    GameObject lastSelected;
    readonly HashSet<int> hookedButtons = new HashSet<int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        Ensure();
    }

    public static SoundManager Ensure()
    {
        if (Instance != null)
            return Instance;

        SoundManager existing = FindFirstObjectByType<SoundManager>();
        if (existing != null)
            return existing;

        var host = new GameObject("SoundManager");
        return host.AddComponent<SoundManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        CreateSources();
        LoadClips();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        PlayBgmForScene(SceneManager.GetActiveScene().name);
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        hookedButtons.Clear();
        lastSelected = null;
        StopSheepRun();
        PlayBgmForScene(scene.name);
    }

    void LateUpdate()
    {
        HookButtons();
        WatchSelection();
    }

    public static void PlayMove()
    {
        Ensure().PlaySfx(Ensure().moveClip);
    }

    public static void PlayPress()
    {
        Ensure().PlaySfx(Ensure().pressClip);
    }

    public static void PlaySheep()
    {
        Ensure().PlaySfx(Ensure().sheepClip);
    }

    public static void PlayScissors()
    {
        SoundManager manager = Ensure();
        AudioClip clip = manager.scissorsUseSecond ? manager.scissorsClip2 : manager.scissorsClip;
        manager.scissorsUseSecond = !manager.scissorsUseSecond;
        manager.PlaySfx(clip);
    }

    public static void PlayWool()
    {
        Ensure().PlayWoolInternal();
    }

    public static void PlayCountdown(int number)
    {
        SoundManager manager = Ensure();
        AudioClip numberClip = null;
        if (number == 3) numberClip = manager.countdownThree;
        else if (number == 2) numberClip = manager.countdownTwo;
        else if (number == 1) numberClip = manager.countdownOne;

        manager.PlaySfx(numberClip);
        manager.PlaySfx(manager.countdownClip);
    }

    public static void PlayCountdownStart()
    {
        Ensure().PlaySfx(Ensure().countdownClip);
    }

    public static void PlayResult(bool success, float similarity)
    {
        SoundManager manager = Ensure();
        if (!success)
            manager.PlaySfx(manager.failClip);
        else if (similarity > 80f)
            manager.PlaySfx(manager.successOverClip);
        else
            manager.PlaySfx(manager.successUnderClip);
    }

    public static void StartSheepRun()
    {
        SoundManager manager = Ensure();
        if (manager.sheepRunClip == null || manager.sheepRunSource == null)
            return;

        manager.sheepRunSource.clip = manager.sheepRunClip;
        manager.sheepRunSource.loop = true;
        manager.sheepRunSource.Play();
    }

    public static void StopSheepRun()
    {
        if (Instance == null || Instance.sheepRunSource == null)
            return;

        Instance.sheepRunSource.Stop();
        Instance.sheepRunSource.clip = null;
    }

    void PlayBgmForScene(string sceneName)
    {
        AudioClip clip = sceneName == InGameSceneName ? inGameBgm : mainBgm;
        if (clip == null || bgmSource == null)
            return;

        if (bgmSource.clip == clip && bgmSource.isPlaying)
            return;

        bgmSource.clip = clip;
        bgmSource.loop = true;
        bgmSource.Play();
    }

    void PlaySfx(AudioClip clip)
    {
        if (clip == null || sfxSource == null)
            return;

        sfxSource.PlayOneShot(clip);
    }

    void PlayWoolInternal()
    {
        if (woolClip == null || woolSources == null)
            return;

        for (int i = 0; i < woolSources.Length; i++)
        {
            if (woolSources[i] != null && !woolSources[i].isPlaying)
            {
                woolSources[i].clip = woolClip;
                woolSources[i].loop = false;
                woolSources[i].Play();
                return;
            }
        }
    }

    void CreateSources()
    {
        bgmSource = CreateSource("Bgm");
        sfxSource = CreateSource("Sfx");
        sheepRunSource = CreateSource("SheepRun");
        woolSources = new AudioSource[MaxWoolVoices];
        for (int i = 0; i < MaxWoolVoices; i++)
            woolSources[i] = CreateSource("Wool_" + (i + 1));
    }

    AudioSource CreateSource(string sourceName)
    {
        var child = new GameObject(sourceName);
        child.transform.SetParent(transform, false);
        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = false;
        return source;
    }

    void LoadClips()
    {
        mainBgm = LoadClip("Sound/Main_BGM");
        inGameBgm = LoadClip("Sound/InGame_BGM");
        moveClip = LoadClip("Sound/Move");
        pressClip = LoadClip("Sound/press");
        sheepClip = LoadClip("Sound/Sheep");
        sheepRunClip = LoadClip("Sound/Sheep_Run");
        scissorsClip = LoadClip("Sound/scissors_sound");
        scissorsClip2 = LoadClip("Sound/scissors_sound_2");
        woolClip = LoadClip("Sound/Wool_Sound");
        failClip = LoadClip("Sound/Fail_Sound");
        successOverClip = LoadClip("Sound/Success80over_Sound");
        successUnderClip = LoadClip("Sound/Success80under_Sound");
        countdownClip = LoadClip("Sound/Countdown/Countdown");
        countdownOne = LoadClip("Sound/Countdown/One");
        countdownTwo = LoadClip("Sound/Countdown/Two");
        countdownThree = LoadClip("Sound/Countdown/Three");
    }

    static AudioClip LoadClip(string resourcePath)
    {
        AudioClip clip = Resources.Load<AudioClip>(resourcePath);
        if (clip != null)
            return clip;

#if UNITY_EDITOR
        clip = LoadClipFromSoundAsset(resourcePath);
        if (clip != null)
            return clip;
#endif

        Debug.LogWarning("사운드를 찾지 못했습니다: " + resourcePath);
        return clip;
    }

#if UNITY_EDITOR
    static AudioClip LoadClipFromSoundAsset(string resourcePath)
    {
        string relative = resourcePath.StartsWith("Sound/")
            ? resourcePath.Substring("Sound/".Length)
            : resourcePath;
        string[] extensions = { ".mp3", ".wav" };
        foreach (string extension in extensions)
        {
            AudioClip clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/Soundasset/" + relative + extension);
            if (clip != null)
                return clip;
        }

        return null;
    }
#endif

    void HookButtons()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Button button in buttons)
        {
            if (button == null)
                continue;

            int id = button.GetInstanceID();
            if (!hookedButtons.Add(id))
                continue;

            button.onClick.AddListener(PlayPress);
        }
    }

    void WatchSelection()
    {
        EventSystem events = EventSystem.current;
        if (events == null)
            return;

        GameObject selected = events.currentSelectedGameObject;
        if (selected == lastSelected)
            return;

        GameObject previous = lastSelected;
        lastSelected = selected;
        if (selected == null || previous == null)
            return;

        if (!IsHoverTarget(selected) || !IsUserDrivenSelection(selected))
            return;

        PlayMove();
    }

    static bool IsHoverTarget(GameObject selected)
    {
        if (selected.GetComponent<SheepButton>() != null)
            return true;

        Button button = selected.GetComponent<Button>();
        return button != null && button.IsInteractable();
    }

    static bool IsUserDrivenSelection(GameObject selected)
    {
        if (WasNavigatePressed())
            return true;

        return IsPointerOver(selected);
    }

    static bool WasNavigatePressed()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return false;

        return keyboard.upArrowKey.wasPressedThisFrame
            || keyboard.downArrowKey.wasPressedThisFrame
            || keyboard.leftArrowKey.wasPressedThisFrame
            || keyboard.rightArrowKey.wasPressedThisFrame
            || keyboard.wKey.wasPressedThisFrame
            || keyboard.aKey.wasPressedThisFrame
            || keyboard.sKey.wasPressedThisFrame
            || keyboard.dKey.wasPressedThisFrame
            || keyboard.tabKey.wasPressedThisFrame;
    }

    static bool IsPointerOver(GameObject selected)
    {
        Mouse mouse = Mouse.current;
        EventSystem events = EventSystem.current;
        if (mouse == null || events == null)
            return false;

        var pointer = new PointerEventData(events) { position = mouse.position.ReadValue() };
        var hits = new List<RaycastResult>();
        events.RaycastAll(pointer, hits);
        foreach (RaycastResult hit in hits)
        {
            if (hit.gameObject == null)
                continue;
            if (hit.gameObject == selected || hit.gameObject.transform.IsChildOf(selected.transform))
                return true;
        }

        Camera cam = Camera.main;
        if (cam == null)
            return false;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        RaycastHit2D hit2D = Physics2D.GetRayIntersection(ray);
        return hit2D.collider != null
            && (hit2D.collider.gameObject == selected
                || hit2D.collider.transform.IsChildOf(selected.transform));
    }
}
