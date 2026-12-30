using UnityEngine;

// 지금 고른 양과 레벨을 기억합니다. static이라서 씬이 바뀌거나 다시 시작해도 유지됩니다.
// 번호는 0부터 시작합니다. (0 = 첫 번째)
public static class GameSession
{
    public static bool HasSelection { get; private set; }
    public static int SheepIndex { get; private set; }
    public static int LevelIndex { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSelection()
    {
        HasSelection = false;
        SheepIndex = 0;
        LevelIndex = 0;
    }

    public static void Select(int sheepIndex, int levelIndex)
    {
        HasSelection = true;
        SheepIndex = sheepIndex;
        LevelIndex = levelIndex;
    }

    // 다음 레벨로 넘어갑니다. 같은 레벨 번호의 다음 양으로 가고,
    // 마지막 양이면 첫 양의 다음 레벨 번호로 갑니다.
    // 예: 1-1 → 2-1 → … → 9-1 → 1-2 → …
    // 남은 레벨이 없으면 그대로 두고 false를 돌려줍니다.
    public static bool MoveNext(LevelDatabase database)
    {
        if (database == null || database.sheep == null || database.sheep.Length == 0)
            return false;

        int sheepCount = database.sheep.Length;
        int maxLevelCount = 0;
        for (int i = 0; i < sheepCount; i++)
        {
            SheepData sheep = database.sheep[i];
            if (sheep != null && sheep.levels != null && sheep.levels.Length > maxLevelCount)
                maxLevelCount = sheep.levels.Length;
        }

        for (int levelIndex = LevelIndex; levelIndex < maxLevelCount; levelIndex++)
        {
            int firstSheep = levelIndex == LevelIndex ? SheepIndex + 1 : 0;
            for (int sheepIndex = firstSheep; sheepIndex < sheepCount; sheepIndex++)
            {
                if (database.GetLevel(sheepIndex, levelIndex) != null)
                {
                    Select(sheepIndex, levelIndex);
                    return true;
                }
            }
        }

        return false;
    }
}
