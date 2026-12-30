using UnityEngine;

// 씬에 있는 PlayMod / Mod UI를 켜고 끄며, 현재 이동 방식에 맞게 표시합니다.
// 카운트다운 때는 PlayMod, 플레이 중에는 Mod를 보여 줍니다.
public class MoveModeHud : MonoBehaviour
{
    public static MoveModeHud Instance { get; private set; }

    enum Display
    {
        Hidden,
        Selector,
        Badge
    }

    Display display = Display.Hidden;
    GameObject playMod;
    GameObject playInstant;
    GameObject playSteer;
    GameObject badge;
    GameObject badgeInstant;
    GameObject badgeSteer;

    public static MoveModeHud Ensure()
    {
        if (Instance != null)
            return Instance;

        MoveModeHud existing = FindFirstObjectByType<MoveModeHud>(FindObjectsInactive.Include);
        if (existing != null)
            return existing;

        var host = new GameObject("MoveModeHud");
        return host.AddComponent<MoveModeHud>();
    }

    public static void ShowSelector()
    {
        MoveModeHud hud = Ensure();
        if (hud != null)
            hud.SetDisplay(Display.Selector);
    }

    public static void ShowBadge()
    {
        MoveModeHud hud = Ensure();
        if (hud != null)
            hud.SetDisplay(Display.Badge);
    }

    public static void Hide()
    {
        if (Instance != null)
            Instance.SetDisplay(Display.Hidden);
    }

    void Awake()
    {
        Instance = this;
        Bind();
        CutCursor.MoveModeChanged += Refresh;
        ApplyDisplay();
    }

    void OnDestroy()
    {
        CutCursor.MoveModeChanged -= Refresh;
        if (Instance == this)
            Instance = null;
    }

    void SetDisplay(Display next)
    {
        display = next;
        ApplyDisplay();
    }

    void ApplyDisplay()
    {
        Bind();
        if (playMod != null)
            playMod.SetActive(display == Display.Selector);
        if (badge != null)
            badge.SetActive(display == Display.Badge);
        Refresh();
    }

    void Bind()
    {
        if (playMod == null)
            playMod = FindOrCreate("PlayMod");
        if (badge == null)
            badge = FindOrCreate("Mod");

        if (playMod != null)
        {
            playInstant = FindChild(playMod.transform, "Instant");
            playSteer = FindChild(playMod.transform, "Steer");
        }

        if (badge != null)
        {
            badgeInstant = FindChild(badge.transform, "Instant");
            badgeSteer = FindChild(badge.transform, "Steer");
        }
    }

    void Refresh()
    {
        bool steer = CutCursor.CurrentMoveMode == CutCursor.MoveMode.Steer;
        SetSlot(playInstant, !steer);
        SetSlot(playSteer, steer);

        if (badgeInstant != null)
            badgeInstant.SetActive(!steer);
        if (badgeSteer != null)
            badgeSteer.SetActive(steer);
    }

    // 고른 칸은 ONIMG, 나머지 칸은 OFFIMG를 보여 줍니다.
    static void SetSlot(GameObject slot, bool selected)
    {
        if (slot == null)
            return;

        GameObject onImage = FindChild(slot.transform, "ONIMG");
        GameObject offImage = FindChild(slot.transform, "OFFIMG");
        if (onImage != null)
            onImage.SetActive(selected);
        if (offImage != null)
            offImage.SetActive(!selected);
    }

    static GameObject FindOrCreate(string objectName)
    {
        GameObject found = FindNamed(objectName);
        if (found != null)
            return found;

        GameObject prefab = LoadPrefab(objectName);
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (prefab == null || canvas == null)
            return null;

        GameObject instance = Instantiate(prefab, canvas.transform, false);
        instance.name = objectName;
        return instance;
    }

    static GameObject FindNamed(string objectName)
    {
        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform transform in transforms)
        {
            if (transform.name == objectName)
                return transform.gameObject;
        }

        return null;
    }

    static GameObject LoadPrefab(string objectName)
    {
        GameObject prefab = Resources.Load<GameObject>(objectName);
        if (prefab != null)
            return prefab;

#if UNITY_EDITOR
        prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + objectName + ".prefab");
#endif
        return prefab;
    }

    static GameObject FindChild(Transform parent, string objectName)
    {
        if (parent == null)
            return null;
        if (parent.name == objectName)
            return parent.gameObject;

        for (int i = 0; i < parent.childCount; i++)
        {
            GameObject found = FindChild(parent.GetChild(i), objectName);
            if (found != null)
                return found;
        }

        return null;
    }
}
