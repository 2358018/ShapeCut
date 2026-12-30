using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 레벨 선택 화면의 양입니다. 마우스로 누르거나, 키보드로 골라 Enter나 Space를 누를 수 있습니다.
// UI가 아닌 오브젝트라서 Collider2D와, 카메라의 Physics2DRaycaster가 필요합니다.
public class SheepButton : Selectable, IPointerClickHandler, ISubmitHandler
{
    [Tooltip("LevelDatabase에서 몇 번째 양인지 (0부터)")]
    public int sheepIndex;
    [Tooltip("골랐을 때 커지는 배율")]
    public float selectedScale = 1.1f;

    public event Action<SheepButton> Clicked;

    Vector3 baseScale;
    SheepSelectAnim selectAnim;
    bool jumping;
    bool pageRunning;

    protected override void Awake()
    {
        base.Awake();
        baseScale = transform.localScale;
        selectAnim = GetComponent<SheepSelectAnim>();
    }

    protected override void OnDisable()
    {
        jumping = false;
        base.OnDisable();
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
        if (selectAnim != null)
            selectAnim.SetHover(true);
    }

    public override void OnDeselect(BaseEventData eventData)
    {
        base.OnDeselect(eventData);
        transform.localScale = baseScale;
        if (selectAnim != null)
            selectAnim.SetHover(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            Press();
    }

    public void OnSubmit(BaseEventData eventData) { Press(); }

    void Press()
    {
        if (!IsActive() || !IsInteractable() || jumping || pageRunning)
            return;

        SoundManager.PlaySheep();

        if (selectAnim != null)
        {
            jumping = true;
            if (!selectAnim.PlayJump(OnJumpFinished))
                jumping = false;
            return;
        }

        Clicked?.Invoke(this);
    }

    void OnJumpFinished()
    {
        jumping = false;
        if (IsActive() && IsInteractable())
            Clicked?.Invoke(this);
    }

    public void SetRunning(bool value)
    {
        if (selectAnim != null)
            selectAnim.SetRunning(value);
    }

    // 페이지를 넘길 때 달리기 시작합니다. faceDir이 음수면 왼쪽, 양수면 오른쪽입니다.
    public void PrepareForPageRun(float faceDir, bool facesLeftByDefault)
    {
        pageRunning = true;
        jumping = false;
        FaceDirection(faceDir, facesLeftByDefault);
        SetRunning(true);
    }

    // 달리기를 멈추고, 원래 크기와 방향으로 되돌립니다.
    public void FinishPageRun()
    {
        pageRunning = false;
        jumping = false;
        SetRunning(false);
        if (baseScale != Vector3.zero)
            transform.localScale = baseScale;
        if (selectAnim != null)
            selectAnim.SetHover(false);
    }

    void FaceDirection(float faceDir, bool facesLeftByDefault)
    {
        if (baseScale == Vector3.zero)
            baseScale = transform.localScale;

        Vector3 scale = baseScale;
        bool faceLeft = faceDir < 0f;
        bool flip = facesLeftByDefault ? !faceLeft : faceLeft;
        scale.x = Mathf.Abs(baseScale.x) * (flip ? -1f : 1f);
        transform.localScale = scale;
    }
}
