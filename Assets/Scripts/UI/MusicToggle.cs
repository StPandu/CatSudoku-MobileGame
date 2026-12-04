using UnityEngine;
using UnityEngine.UI;

public class MusicToggle : MonoBehaviour
{
    public Toggle musicToggle;

    void Start()
    {
        bool isMusicOn = PlayerPrefs.GetInt("MusicOn", 1) == 1;
        musicToggle.isOn = isMusicOn;

        musicToggle.onValueChanged.AddListener(delegate {
            ToggleMusic(musicToggle.isOn);
        });
    }

    void ToggleMusic(bool isOn)
    {
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.SetMusic(isOn);
        }
    }
}
