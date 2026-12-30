using UnityEngine;
using UnityEngine.SceneManagement;

// 타이틀 화면 Main 아래 WindMill(풍차 날개)을 코드로 계속 회전시킵니다.
public class WindMillRotate : MonoBehaviour
{
    [Tooltip("초당 회전 각도. 음수면 시계 방향으로 돕니다.")]
    public float degreesPerSecond = -36f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AfterFirstScene()
    {
        AttachIfTitle();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachIfTitle();
    }

    static void AttachIfTitle()
    {
        if (SceneManager.GetActiveScene().name != "Title")
            return;

        Transform windMill = FindWindMill();
        if (windMill == null)
        {
            Debug.LogWarning("타이틀 씬에서 WindMill을 찾지 못했습니다.");
            return;
        }

        if (windMill.GetComponent<WindMillRotate>() == null)
            windMill.gameObject.AddComponent<WindMillRotate>();
    }

    static Transform FindWindMill()
    {
        GameObject main = GameObject.Find("Main");
        if (main != null)
        {
            Transform named = FindChildByName(main.transform, "WindMill");
            if (named == null)
                named = FindChildByName(main.transform, "Windmill");
            // 이름을 바꾸기 전 PSD 날개 레이어입니다.
            if (named == null)
                named = FindChildByName(main.transform, "레이어 10");
            if (named != null)
                return named;
        }

        GameObject found = GameObject.Find("WindMill");
        if (found != null)
            return found.transform;

        found = GameObject.Find("Windmill");
        return found != null ? found.transform : null;
    }

    static Transform FindChildByName(Transform root, string name)
    {
        if (root.name == name)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChildByName(root.GetChild(i), name);
            if (found != null)
                return found;
        }

        return null;
    }

    void Update()
    {
        transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime);
    }
}
