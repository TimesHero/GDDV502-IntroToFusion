using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Toggle fullscreenToggle;

    private const string VolumeKey = "masterVolume";
    private const string FullscreenKey = "fullscreen";

    private void Start()
    {
        volumeSlider.value = PlayerPrefs.GetFloat(VolumeKey, 1f);
        fullscreenToggle.isOn = PlayerPrefs.GetInt(FullscreenKey, 0) == 1;

        SetVolume(volumeSlider.value);
        SetFullscreen(fullscreenToggle.isOn);

        volumeSlider.onValueChanged.AddListener(SetVolume);
        fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
    }

    public void SetVolume(float volume)
    {
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat(VolumeKey, volume);
    }

    public void SetFullscreen(bool isOn)
    {
        Screen.fullScreen = isOn;
        PlayerPrefs.SetInt(FullscreenKey, isOn ? 1 : 0);
    }
}
