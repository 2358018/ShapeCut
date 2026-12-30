using UnityEngine;

// 헤어볼이 처음 바닥이나 이미 쌓인 양털에 닿을 때 Wool_Sound를 한 번 냅니다.
public class WoolLandingSound : MonoBehaviour
{
    bool played;

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (played || collision == null || collision.collider == null)
            return;

        Collider2D self = GetComponent<Collider2D>();
        if (self != null && self.isTrigger)
            return;

        if (!IsLandingHit(collision.collider))
            return;

        played = true;
        SoundManager.PlayWool();
    }

    static bool IsLandingHit(Collider2D other)
    {
        if (other.gameObject.name == "Floor")
            return true;

        if (other.gameObject.name != "Hairball")
            return false;

        return WoolPopcorn.Instance != null && WoolPopcorn.Instance.HasBallLanded(other);
    }
}
