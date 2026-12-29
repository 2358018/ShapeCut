using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 레벨 선택 화면의 양입니다. 마우스로 누르거나, 키보드로 골라 Enter를 누를 수 있습니다.
// UI가 아닌 오브젝트라서 Collider2D와, 카메라의 Physics2DRaycaster가 필요합니다.
public class SheepButton : Selectable, IPointerClickHandler, ISubmitHandler
{
    [Tooltip("LevelDatabase에서 몇 번째 양인지 (0부터)")]
    public int sheepIndex;
    [Tooltip("골랐을 때 커지는 배율")]
    public float selectedScale = 1.1f;

    public event Action<SheepButton> Clicked;

    Vector3 baseScale;

    protected override void Awake()
    {
        base.Awake();
        baseScale = transform.localScale;
    }

    // ButtonHover처럼 마우스를 올려도 '선택'으로 처리해, 커지는 양은 항상 한 마리입니다.
    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        EventSystem events = EventSystem.current;
        if (IsInteractable() && events != null && !events.alreadySelecting)
            events.SetSelectedGameObject(gameObject);
    }

    public override void OnSelect(BaseEventData eventData)
    {
        base.OnSelect(eventData);
        transform.localScale = baseScale * selectedScale;
    }

    public override void OnDeselect(BaseEventData eventData)
    {
        base.OnDeselect(eventData);
        transform.localScale = baseScale;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            Press();
    }

    public void OnSubmit(BaseEventData eventData) { Press(); }

    void Press()
    {
        if (IsActive() && IsInteractable())
            Clicked?.Invoke(this);
    }
}
