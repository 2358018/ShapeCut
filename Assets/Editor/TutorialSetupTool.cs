using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 메뉴 [ShapeCut > 튜토리얼 설치]를 누르면 인게임 씬을 복사해 튜토리얼 씬을 만들고,
// 빌드 목록에 넣습니다. 이미 있으면 빠진 연결만 고칩니다.
public static class TutorialSetupTool
{
    const string GameScenePath = "Assets/Scenes/SampleScene.unity";
    const string TutorialScenePath = "Assets/Scenes/Tutorial.unity";

    [MenuItem("ShapeCut/튜토리얼 설치")]
    public static void Install()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TutorialScenePath) == null
            && !AssetDatabase.CopyAsset(GameScenePath, TutorialScenePath))
        {
            Debug.LogError("SampleScene을 복사해 Tutorial 씬을 만들지 못했습니다.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(TutorialScenePath, OpenSceneMode.Single);
        SetupTutorialScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddTutorialToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("튜토리얼 씬을 설치했습니다.");
    }

    static void SetupTutorialScene()
    {
        StageManager stage = Object.FindFirstObjectByType<StageManager>();
        if (stage != null)
            stage.enabled = false;

        TutorialManager tutorial = Object.FindFirstObjectByType<TutorialManager>();
        if (tutorial == null)
        {
            GameObject host = stage != null ? stage.gameObject : new GameObject("TutorialManager");
            tutorial = host.AddComponent<TutorialManager>();
        }

        tutorial.divider = Object.FindFirstObjectByType<SceneDivider>();
        tutorial.cursors = Object.FindObjectsByType<CutCursor>(FindObjectsSortMode.None);
        tutorial.blinkUI = Object.FindFirstObjectByType<BlinkUI>();
        tutorial.sketchView = Object.FindFirstObjectByType<SketchView>();
        GameObject countdown = GameObject.Find("CountdownText");
        if (countdown != null)
            tutorial.countdownText = countdown.GetComponent<TMPro.TextMeshProUGUI>();

        LevelLoader loader = Object.FindFirstObjectByType<LevelLoader>();
        if (loader != null)
        {
            loader.testSheep = 1;
            loader.testLevel = 1;
        }
    }

    static void AddTutorialToBuildSettings()
    {
        string guid = AssetDatabase.AssetPathToGUID(TutorialScenePath);
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(scene => scene.path == TutorialScenePath))
            return;

        int insertAt = scenes.FindIndex(scene => scene.path == "Assets/Scenes/Title.unity");
        var entry = new EditorBuildSettingsScene(TutorialScenePath, true);
        if (insertAt >= 0)
            scenes.Insert(insertAt + 1, entry);
        else
            scenes.Add(entry);
        EditorBuildSettings.scenes = scenes.ToArray();

        if (string.IsNullOrEmpty(guid))
            Debug.LogWarning("Tutorial 씬 GUID를 아직 읽지 못했습니다. 빌드 목록은 경로로 넣었습니다.");
    }
}
