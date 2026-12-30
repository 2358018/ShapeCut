using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// ESC로 설정 판넬을 열고 닫습니다. 판넬이 숨겨져 있어도 동작해야 하므로 항상 켜진 오브젝트에 둡니다.
[DefaultExecutionOrder(-80)]
public class SettingsHotkey : MonoBehaviour
{
    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            return;

        SettingPanel panel = SettingPanel.Instance;
        if (panel == null)
            panel = FindFirstObjectByType<SettingPanel>(FindObjectsInactive.Include);
        if (panel == null)
            return;

        if (panel.gameObject.activeInHierarchy && SettingPanel.IsOpen)
        {
            panel.Close();
            SettingPanel.MarkEscapeHandled();
            return;
        }

        LevelPopup popup = FindFirstObjectByType<LevelPopup>();
        if (popup != null && popup.IsOpen)
            return;

        if (!CanOpenWithEscape())
            return;

        panel.Open();
        SettingPanel.MarkEscapeHandled();
    }

    static bool CanOpenWithEscape()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == "LevelSelect" || sceneName == "Tutorial")
            return true;

        return FindFirstObjectByType<StageManager>() != null
            || FindFirstObjectByType<CutCursor>() != null;
    }
}
