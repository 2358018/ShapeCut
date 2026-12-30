using UnityEngine;

// 모든 씬이 함께 쓰는 전체 음량입니다. PlayerPrefs에 저장해서 게임을 다시 켜도 유지됩니다.
public static class SoundSettings
{
    const string VolumeKey = "MasterVolume";

    public static float Volume { get; private set; } = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void LoadAndApply()
    {
        Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        Apply();
    }

    public static void SetVolume(float volume)
    {
        Volume = Mathf.Clamp01(volume);
        Apply();
        PlayerPrefs.SetFloat(VolumeKey, Volume);
        PlayerPrefs.Save();
    }

    static void Apply()
    {
        AudioListener.volume = Volume;
    }
}
