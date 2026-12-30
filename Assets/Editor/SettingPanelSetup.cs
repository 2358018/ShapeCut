using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 설정 판넬 프리팹에 스크립트를 붙이고, 실행용 Resources 복사본을 맞춥니다.
// 메뉴 [ShapeCut > 설정 판넬 설치]로도 다시 실행할 수 있습니다.
[InitializeOnLoad]
public static class SettingPanelSetup
{
    const string PrefabPath = "Assets/Prefabs/SettingPanel.prefab";
    const string ResourceFolder = "Assets/Resources";
    const string ResourcePrefabPath = "Assets/Resources/SettingPanel.prefab";

    static SettingPanelSetup()
    {
        EditorApplication.delayCall += SetupIfNeeded;
    }

    [MenuItem("ShapeCut/설정 판넬 설치")]
    public static void SetupIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (!File.Exists(PrefabPath))
            return;

        bool changed = WirePrefab();
        changed |= SyncResourcePrefab();
        if (changed)
            AssetDatabase.SaveAssets();
    }

    static bool WirePrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        bool changed = false;

        try
        {
            if (root.GetComponent<SettingPanel>() == null)
            {
                root.AddComponent<SettingPanel>();
                changed = true;
            }

            if (root.GetComponent<CanvasGroup>() == null)
            {
                root.AddComponent<CanvasGroup>();
                changed = true;
            }

            changed |= SetLayerRecursively(root.transform, 5);
            changed |= WireButton(root.transform, "RestartButton");
            changed |= WireButton(root.transform, "LevelSelectButton");
            changed |= WireButton(root.transform, "TitleButton");
            changed |= WireButton(root.transform, "CloseButton");

            if (changed)
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return changed;
    }

    static bool SyncResourcePrefab()
    {
        if (!AssetDatabase.IsValidFolder(ResourceFolder))
            AssetDatabase.CreateFolder("Assets", "Resources");

        if (!File.Exists(ResourcePrefabPath)
            || File.GetLastWriteTimeUtc(PrefabPath) > File.GetLastWriteTimeUtc(ResourcePrefabPath))
        {
            if (File.Exists(ResourcePrefabPath))
                AssetDatabase.DeleteAsset(ResourcePrefabPath);
            AssetDatabase.CopyAsset(PrefabPath, ResourcePrefabPath);
            return true;
        }

        return false;
    }

    static bool WireButton(Transform root, string buttonName)
    {
        Transform buttonTransform = FindDeep(root, buttonName);
        if (buttonTransform == null)
            return false;

        bool changed = false;
        ButtonHover hover = buttonTransform.GetComponent<ButtonHover>();
        if (hover == null)
        {
            hover = buttonTransform.gameObject.AddComponent<ButtonHover>();
            changed = true;
        }

        GameObject onImage = FindDeep(buttonTransform, "ONIMG")?.gameObject;
        GameObject offImage = FindDeep(buttonTransform, "OFFIMG")?.gameObject;
        if (hover.hoverImage != onImage || hover.normalImage != offImage)
        {
            hover.hoverImage = onImage;
            hover.normalImage = offImage;
            changed = true;
        }

        return changed;
    }

    static bool SetLayerRecursively(Transform target, int layer)
    {
        bool changed = false;
        if (target.gameObject.layer != layer)
        {
            target.gameObject.layer = layer;
            changed = true;
        }

        for (int i = 0; i < target.childCount; i++)
            changed |= SetLayerRecursively(target.GetChild(i), layer);

        return changed;
    }

    static Transform FindDeep(Transform parent, string objectName)
    {
        if (parent.name == objectName)
            return parent;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindDeep(parent.GetChild(i), objectName);
            if (found != null)
                return found;
        }

        return null;
    }
}
