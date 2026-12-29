using System;
using UnityEngine;

// 레벨 하나의 난이도 설정입니다.
[Serializable]
public class LevelSettings
{
    [Range(-180f, 180f)]
    [Tooltip("중심축의 각도. 가위는 축의 끝에서 출발합니다.\n0 = 위에서 아래로, 90 = 오른쪽에서, 180 = 아래에서 위로, -90 = 왼쪽에서")]
    public float axisAngle;
    [Range(-2f, 2f)]
    [Tooltip("중심축과 가위 시작 위치를 옆으로 옮기는 거리 (월드 단위). 양수면 오른쪽, 축이 가로에 가까우면 아래쪽입니다.")]
    public float axisOffset;
    [Tooltip("켜면 방향키 가위가 중심축의 반대쪽 끝에서 출발해, 두 가위가 서로 반대 방향으로 움직입니다.")]
    public bool arrowStartsOpposite;
    [Range(-180f, 180f)]
    [Tooltip("밑그림을 돌리는 각도. 양수면 시계 반대 방향입니다.")]
    public float sketchRotation;
}

// 양 한 마리의 정보와 레벨 6개입니다.
// 저장 기록은 이 파일의 이름으로 구분하므로, 출시한 뒤에는 파일 이름을 바꾸지 마세요.
[CreateAssetMenu(menuName = "ShapeCut/Sheep Data")]
public class SheepData : ScriptableObject
{
    [Tooltip("레벨 선택 팝업에 보여줄 이름")]
    public string displayName;
    public GameObject sheepPrefab;

    [Header("밑그림")]
    [Tooltip("채점 기준이 되는 그림 (선 또는 전체 모양)")]
    public Sprite sketch;
    [Tooltip("안쪽을 채우는 그림. 없으면 비워 둡니다.")]
    public Sprite sketchFill;
    [Min(0.01f)]
    public float sketchScale = 2f;

    [Header("레벨 (위에서부터 1번)")]
    public LevelSettings[] levels = new LevelSettings[6];
}
