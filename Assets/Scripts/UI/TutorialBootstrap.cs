using UnityEngine;
using UnityEngine.SceneManagement;

// Tutorial 씬이 열릴 때마다 TutorialManager를 붙입니다.
// AfterSceneLoad는 첫 씬에서만 호출되므로, 타이틀에서 넘어올 때는 sceneLoaded를 씁니다.
public static class TutorialBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Tutorial")
            return;
        if (Object.FindFirstObjectByType<TutorialManager>() != null)
            return;

        foreach (CutCursor cursor in Object.FindObjectsByType<CutCursor>(FindObjectsSortMode.None))
            cursor.enabled = false;

        new GameObject("TutorialManager").AddComponent<TutorialManager>();
    }
}
