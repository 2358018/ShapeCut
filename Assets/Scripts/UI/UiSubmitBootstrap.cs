using UnityEngine;
using UnityEngine.SceneManagement;

// 씬이 열릴 때마다 Space 버튼 클릭 입력을 준비합니다.
public static class UiSubmitBootstrap
{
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
        EnsureSpaceSubmit();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureSpaceSubmit();
    }

    static void EnsureSpaceSubmit()
    {
        if (Object.FindFirstObjectByType<UiSpaceSubmit>() != null)
            return;

        new GameObject("UiSpaceSubmit").AddComponent<UiSpaceSubmit>();
    }
}
