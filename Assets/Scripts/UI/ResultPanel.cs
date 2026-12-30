using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 결과 판넬입니다. 시작할 때 숨어 있다가 StageManager가 Show를 부르면 나타납니다.
// 오브젝트를 끄면 SimilarityDisplay가 준비되지 않으므로, 끄지 않고 투명하게 숨깁니다.
[RequireComponent(typeof(CanvasGroup))]
public class ResultPanel : MonoBehaviour
{
    [Header("연결")]
    public SimilarityDisplay similarityDisplay;
    public GameObject clearTitle;
    public GameObject failTitle;
    [Tooltip("실패했을 때 처음 선택되는 버튼")]
    public Button restartButton;
    [Tooltip("성공했을 때 처음 선택되는 버튼")]
    public Button nextButton;
    public Button levelSelectButton;
    [Tooltip("달성도가 다 올라간 뒤에 나타날 버튼들")]
    public GameObject[] buttons;

    [Header("연출")]
    [Tooltip("판넬이 나타나는 데 걸리는 시간(초)")]
    public float showSeconds = 0.35f;
    [Tooltip("판넬이 오른쪽에서 미끄러져 들어오는 거리 (UI 픽셀)")]
    public float slideDistance = 150f;
    [Tooltip("달성도가 0%부터 올라가는 시간(초)")]
    public float countSeconds = 0.8f;

    CanvasGroup group;
    RectTransform rect;
    Vector2 shownPosition;   // 에디터에서 배치한 위치
    GameObject lastSelected; // 마지막으로 선택된 버튼. 버튼이 나타나기 전에는 비어 있습니다.
    bool behindSettings;
    bool[] buttonWasInteractable;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        rect = (RectTransform)transform;
        shownPosition = rect.anchoredPosition;
        Hide();
    }

    void Hide()
    {
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        SetTitles(false, false);
        SetButtons(false);
    }

    public void Show(bool success, float similarity)
    {
        gameObject.SetActive(true);
        StopAllCoroutines();
        SoundManager.PlayResult(success, similarity);
        StartCoroutine(ShowRoutine(success, similarity));
    }

    IEnumerator ShowRoutine(bool success, float similarity)
    {
        SetPercent(0f);

        // 1) 오른쪽에서 미끄러지며 나타납니다.
        for (float time = 0f; time < showSeconds; time += Time.deltaTime)
        {
            float progress = EaseOut(time / showSeconds);
            group.alpha = progress;
            rect.anchoredPosition = shownPosition + Vector2.right * (slideDistance * (1f - progress));
            yield return null;
        }
        group.alpha = 1f;
        rect.anchoredPosition = shownPosition;

        // 2) 달성도가 0%부터 올라갑니다.
        for (float time = 0f; time < countSeconds; time += Time.deltaTime)
        {
            SetPercent(similarity * EaseOut(time / countSeconds));
            yield return null;
        }
        SetPercent(similarity);

        // 3) 성공/실패와 버튼을 보여주고, 이때부터 누를 수 있게 합니다.
        //    실패하면 다음 레벨 버튼은 흐리게 하고 누르지 못하게 잠급니다.
        SetTitles(success, !success);
        ButtonHover nextHover = nextButton != null ? nextButton.GetComponent<ButtonHover>() : null;
        if (nextHover != null)
            nextHover.SetLocked(!success);
        SetButtons(true);
        group.interactable = true;
        group.blocksRaycasts = true;

        // 4) 키보드를 바로 쓸 수 있게 버튼 하나를 미리 선택합니다.
        Button first = success ? nextButton : restartButton;
        if (first != null && EventSystem.current != null)
        {
            lastSelected = first.gameObject;
            EventSystem.current.SetSelectedGameObject(lastSelected);
        }
    }

    // 빈 곳을 클릭하면 선택이 풀려 키보드를 쓸 수 없으므로, 마지막 버튼을 다시 선택합니다.
    void LateUpdate()
    {
        EventSystem events = EventSystem.current;
        if (lastSelected == null || events == null)
            return;

        if (behindSettings || SettingPanel.IsOpen)
            return;

        GameObject selected = events.currentSelectedGameObject;
        if (selected == null)
            events.SetSelectedGameObject(lastSelected);
        else
            lastSelected = selected;
    }

    public void SetBehindSettings(bool hidden)
    {
        behindSettings = hidden;
        if (buttons == null)
            return;

        if (hidden)
        {
            buttonWasInteractable = new bool[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i] != null ? buttons[i].GetComponent<Button>() : null;
                if (button == null)
                    continue;
                buttonWasInteractable[i] = button.interactable;
                button.interactable = false;
            }
            return;
        }

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i] != null ? buttons[i].GetComponent<Button>() : null;
            if (button == null)
                continue;
            if (buttonWasInteractable != null && i < buttonWasInteractable.Length)
                button.interactable = buttonWasInteractable[i];
        }

        if (lastSelected != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(lastSelected);
    }

    // 처음에는 빠르게, 끝으로 갈수록 천천히 움직입니다.
    static float EaseOut(float progress)
    {
        float left = 1f - Mathf.Clamp01(progress);
        return 1f - left * left * left;
    }

    void SetPercent(float percent)
    {
        if (similarityDisplay != null)
            similarityDisplay.SetPercent(percent);
    }

    void SetTitles(bool clear, bool fail)
    {
        if (clearTitle != null) clearTitle.SetActive(clear);
        if (failTitle != null) failTitle.SetActive(fail);
    }

    void SetButtons(bool visible)
    {
        if (buttons == null)
            return;
        foreach (GameObject button in buttons)
            if (button != null) button.SetActive(visible);
    }
}
