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

    // 다음 레벨로 넘어갑니다. 양의 마지막 레벨이면 다음 양의 첫 레벨로 가고,
    // 남은 레벨이 없으면 그대로 두고 false를 돌려줍니다.
    public static bool MoveNext(LevelDatabase database)
    {
        if (database.GetLevel(SheepIndex, LevelIndex + 1) != null)
        {
            Select(SheepIndex, LevelIndex + 1);
            return true;
        }

        if (database.GetLevel(SheepIndex + 1, 0) != null)
        {
            Select(SheepIndex + 1, 0);
            return true;
        }

        return false;
    }
}
