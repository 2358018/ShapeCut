using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 선택된 버튼에만 호버 이미지를 보여줍니다.
// 마우스를 올려도 '선택'으로 처리하므로, 마우스와 키보드를 섞어 써도 켜지는 버튼은 항상 하나입니다.
public class ButtonHover : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    [Tooltip("선택됐을 때 보여줄 이미지 (ONIMG / ONIMGS)")]
    public GameObject hoverImage;
    [Tooltip("평소에 보여줄 이미지 (OFFIMG)")]
    public GameObject normalImage;
    [Tooltip("켜면 OFFIMG를 끄지 않고, 호버 이미지만 겹쳐 보여 줍니다.")]
    public bool overlayHover;
    [Range(0f, 1f)]
    [Tooltip("누를 수 없을 때 평소 이미지의 불투명도")]
    public float lockedAlpha = 0.4f;

    bool locked;

    // 잠그면 마우스와 키보드 모두로 선택하거나 누를 수 없고, 평소 이미지가 흐려집니다.
    public void SetLocked(bool value)
    {
        locked = value;

        // interactable이 꺼진 버튼은 클릭되지 않고, 키보드로 이동할 때도 건너뜁니다.
        Button button = GetComponent<Button>();
        if (button != null)
            button.interactable = !locked;

        Graphic graphic = normalImage != null ? normalImage.GetComponent<Graphic>() : null;
        if (graphic != null)
        {
            Color color = graphic.color;
            color.a = locked ? lockedAlpha : 1f;
            graphic.color = color;
        }

        if (locked)
            ShowHover(false);
    }

    void OnEnable()
    {
        EventSystem events = EventSystem.current;
        ShowHover(events != null && events.currentSelectedGameObject == gameObject);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        EventSystem events = EventSystem.current;
        if (!locked && events != null && !events.alreadySelecting)
            events.SetSelectedGameObject(gameObject);
    }

    public void OnSelect(BaseEventData eventData) { ShowHover(true); }

    public void OnDeselect(BaseEventData eventData) { ShowHover(false); }

    void ShowHover(bool hover)
    {
        if (locked)
            hover = false;

        // 타이틀처럼 OFFIMG를 유지하고, ONIMGS만 켜서 호버를 표현합니다.
        if (overlayHover)
        {
            if (normalImage != null)
                normalImage.SetActive(true);
            if (hoverImage != null)
                hoverImage.SetActive(hover);
            return;
        }

        // 두 이미지가 모두 꺼지는 순간이 없도록 켜는 쪽을 먼저 처리합니다.
        GameObject show = hover ? hoverImage : normalImage;
        GameObject hide = hover ? normalImage : hoverImage;
        if (show != null) show.SetActive(true);
        if (hide != null) hide.SetActive(false);
    }
}
