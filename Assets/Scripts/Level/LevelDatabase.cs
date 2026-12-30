using UnityEngine;

// 양들의 순서입니다. 레벨 선택 화면과 '다음 레벨'이 이 순서를 따릅니다.
// 다음 레벨은 같은 번호의 레벨을 양 순서대로 돈 뒤, 다음 번호로 넘어갑니다.
[CreateAssetMenu(menuName = "ShapeCut/Level Database")]
public class LevelDatabase : ScriptableObject
{
    public SheepData[] sheep;

    public SheepData GetSheep(int sheepIndex)
    {
        if (sheep == null || sheepIndex < 0 || sheepIndex >= sheep.Length)
            return null;
        return sheep[sheepIndex];
    }

    public LevelSettings GetLevel(int sheepIndex, int levelIndex)
    {
        SheepData data = GetSheep(sheepIndex);
        if (data == null || data.levels == null || levelIndex < 0 || levelIndex >= data.levels.Length)
            return null;
        return data.levels[levelIndex];
    }
}
