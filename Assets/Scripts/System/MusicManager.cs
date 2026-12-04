using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;

    private AudioSource audioSource;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Keep it across scenes
            audioSource = GetComponent<AudioSource>();
            LoadMusicPreference();
        }
        else
        {
            Destroy(gameObject); // Prevent duplicates
        }
    }

    public void SetMusic(bool isOn)
    {
        audioSource.mute = !isOn;
        PlayerPrefs.SetInt("MusicOn", isOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    void LoadMusicPreference()
    {
        bool isMusicOn = PlayerPrefs.GetInt("MusicOn", 1) == 1;
        audioSource.mute = !isMusicOn;
    }
}
