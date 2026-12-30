using System.IO;
using UnityEditor;
using UnityEngine;

// Prefabs/PlayMod, Prefabs/Mod를 실행용 Resources 복사본과 맞춥니다.
[InitializeOnLoad]
public static class MoveModeUiSetup
{
    const string PlayModPrefab = "Assets/Prefabs/PlayMod.prefab";
    const string ModPrefab = "Assets/Prefabs/Mod.prefab";
    const string PlayModResource = "Assets/Resources/PlayMod.prefab";
    const string ModResource = "Assets/Resources/Mod.prefab";

    static MoveModeUiSetup()
    {
        EditorApplication.delayCall += SyncIfNeeded;
    }

    static void SyncIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        bool changed = Sync(PlayModPrefab, PlayModResource);
        changed |= Sync(ModPrefab, ModResource);
        if (changed)
            AssetDatabase.SaveAssets();
    }

    static bool Sync(string sourcePath, string resourcePath)
    {
        if (!File.Exists(sourcePath))
            return false;

        if (!Directory.Exists("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        if (File.Exists(resourcePath)
            && File.GetLastWriteTimeUtc(resourcePath) >= File.GetLastWriteTimeUtc(sourcePath)
            && FilesMatch(sourcePath, resourcePath))
            return false;

        AssetDatabase.DeleteAsset(resourcePath);
        return AssetDatabase.CopyAsset(sourcePath, resourcePath);
    }

    static bool FilesMatch(string leftPath, string rightPath)
    {
        byte[] left = File.ReadAllBytes(leftPath);
        byte[] right = File.ReadAllBytes(rightPath);
        if (left.Length != right.Length)
            return false;

        for (int i = 0; i < left.Length; i++)
        {
            if (left[i] != right[i])
                return false;
        }

        return true;
    }
}
