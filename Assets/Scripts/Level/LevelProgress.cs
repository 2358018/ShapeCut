using UnityEngine;

// 레벨별 클리어 여부와 최고 달성도를 PlayerPrefs에 저장합니다.
public static class LevelProgress
{
    static string GetKey(SheepData sheep, int levelIndex, string kind)
    {
        return "Level_" + sheep.name + "_" + levelIndex + "_" + kind;
    }

    public static bool IsCleared(SheepData sheep, int levelIndex)
    {
        return PlayerPrefs.GetInt(GetKey(sheep, levelIndex, "Cleared"), 0) == 1;
    }

    // 양마다 첫 레벨은 항상 열려 있고, 나머지는 바로 앞 레벨을 클리어하면 열립니다.
    public static bool IsUnlocked(SheepData sheep, int levelIndex)
    {
        return levelIndex == 0 || IsCleared(sheep, levelIndex - 1);
    }

    public static float GetBest(SheepData sheep, int levelIndex)
    {
        return PlayerPrefs.GetFloat(GetKey(sheep, levelIndex, "Best"), 0f);
    }

    // 한 번 클리어한 레벨은 나중에 실패해도 클리어로 남습니다.
    public static void Record(SheepData sheep, int levelIndex, bool success, float similarity)
    {
        if (success)
            PlayerPrefs.SetInt(GetKey(sheep, levelIndex, "Cleared"), 1);
        if (similarity > GetBest(sheep, levelIndex))
            PlayerPrefs.SetFloat(GetKey(sheep, levelIndex, "Best"), similarity);
        PlayerPrefs.Save();
    }

    public static void Clear(SheepData sheep)
    {
        for (int i = 0; i < sheep.levels.Length; i++)
        {
            PlayerPrefs.DeleteKey(GetKey(sheep, i, "Cleared"));
            PlayerPrefs.DeleteKey(GetKey(sheep, i, "Best"));
        }
        PlayerPrefs.Save();
    }
}
