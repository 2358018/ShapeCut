using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Space로 현재 선택된 버튼을 누릅니다.
// 튜토리얼은 Space가 대사/출발에 쓰이므로 그 씬에서는 동작하지 않습니다.
[DefaultExecutionOrder(-70)]
public class UiSpaceSubmit : MonoBehaviour
{
    const string TutorialSceneName = "Tutorial";

    void Update()
    {
        if (SceneManager.GetActiveScene().name == TutorialSceneName)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.spaceKey.wasPressedThisFrame)
            return;

        EventSystem events = EventSystem.current;
        if (events == null)
            return;

        GameObject selected = events.currentSelectedGameObject;
        if (selected == null || !selected.activeInHierarchy)
            return;

        ExecuteEvents.Execute(selected, new BaseEventData(events), ExecuteEvents.submitHandler);
    }
}
