using UnityEngine;

public class UIController : MonoBehaviour
{
    public GameObject achievementsPanel;
    public AchievementManager achievementManager;

    public void OnOpenAchievements()
    {
        achievementsPanel.SetActive(true);
        achievementManager.UpdateAchievementUI(); // Always update when opened
    }

    public void OnCloseAchievements()
    {
        achievementsPanel.SetActive(false);
    }
}
