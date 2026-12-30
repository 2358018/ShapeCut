using UnityEngine;
using UnityEngine.SceneManagement;

// 씬이 열릴 때마다 설정 판넬과 ESC 입력을 준비합니다.
// 씬에 판넬이 없으면 Resources/SettingPanel 프리팹을 Canvas 아래에 만듭니다.
public static class SettingsBootstrap
{
    const string PrefabResourceName = "SettingPanel";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // 첫 씬은 sceneLoaded가 빠질 수 있어, 로드 직후에도 한 번 더 준비합니다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AfterFirstScene()
    {
        PrepareScene();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PrepareScene();
    }

    static void PrepareScene()
    {
        Time.timeScale = 1f;
        EnsurePanel();
        EnsureHotkey();
    }

    static void EnsurePanel()
    {
        SettingPanel existing = Object.FindFirstObjectByType<SettingPanel>(FindObjectsInactive.Include);
        if (existing != null)
        {
            existing.gameObject.SetActive(true);
            return;
        }

        GameObject named = FindNamedPanel();
        if (named != null)
        {
            named.SetActive(true);
            if (named.GetComponent<SettingPanel>() == null)
                named.AddComponent<SettingPanel>();
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        GameObject prefab = Resources.Load<GameObject>(PrefabResourceName);
        if (canvas == null || prefab == null)
            return;

        GameObject instance = Object.Instantiate(prefab, canvas.transform, false);
        instance.name = "SettingPanel";
        if (instance.GetComponent<SettingPanel>() == null)
            instance.AddComponent<SettingPanel>();
    }

    static void EnsureHotkey()
    {
        if (Object.FindFirstObjectByType<SettingsHotkey>() != null)
            return;

        new GameObject("SettingsHotkey").AddComponent<SettingsHotkey>();
    }

    static GameObject FindNamedPanel()
    {
        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform transform in transforms)
        {
            if (transform.name == "SettingPanel")
                return transform.gameObject;
        }

        return null;
    }
}
