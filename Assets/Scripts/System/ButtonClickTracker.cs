using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class ButtonClickTracker : MonoBehaviour
{
    public AchievementManager achievementManager;  // Reference to AchievementManager
    public string buttonId;  // Unique ID for this button
    public float cooldown = 0.3f; // time in seconds between allowed plays
    private float lastPlayTime = -Mathf.Infinity;
    private Button button;

    
    private AudioSource audioSource;


    private void Awake()
    {
        button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.AddListener(OnButtonClicked);
            audioSource = GetComponent<AudioSource>();
        button = GetComponent<Button>();

        if (button != null)
            button.onClick.AddListener(PlayClickSound);
        }
    }

    private void OnButtonClicked()
    {
        if (achievementManager != null)
        {
            achievementManager.RegisterButtonClick(buttonId);
        }
        else
        {
            Debug.LogWarning("AchievementManager reference is missing!");
        }
    }

    void PlayClickSound()
    {
        if (Time.time - lastPlayTime >= cooldown)
        {
            audioSource.Play();
            lastPlayTime = Time.time;
        }
    }
}
