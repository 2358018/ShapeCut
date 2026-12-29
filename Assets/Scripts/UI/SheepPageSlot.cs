using UnityEngine;

// 레벨 선택 화면에서 양이 서는 자리입니다.
// 씬에서 이 오브젝트를 옮기면 해당 페이지의 양 위치가 바뀝니다.
public class SheepPageSlot : MonoBehaviour
{
    [Tooltip("0 = 1페이지, 1 = 2페이지")]
    public int pageIndex;
    [Tooltip("그 페이지에서 몇 번째 자리인지 (0부터)")]
    public int slotIndex;

    void OnDrawGizmos()
    {
        Gizmos.color = pageIndex == 0
            ? new Color(0.35f, 0.85f, 0.35f, 0.9f)
            : new Color(0.35f, 0.6f, 1f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, 0.7f);
        Gizmos.DrawLine(transform.position + Vector3.left * 0.35f, transform.position + Vector3.right * 0.35f);
        Gizmos.DrawLine(transform.position + Vector3.down * 0.35f, transform.position + Vector3.up * 0.35f);
    }
}
