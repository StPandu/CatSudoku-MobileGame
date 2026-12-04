using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelManager : MonoBehaviour
{
    public GameObject levelCompletePopup;

    public void ShowLevelCompletePopup()
    {
        levelCompletePopup.SetActive(true);
    }

    public void ContinueToNextLevel()
    {
        int currentLevel = PlayerPrefs.GetInt("CurrentLevel", 1);
        int maxLevel = PlayerPrefs.GetInt("MaxLevel", 1);

        int nextLevel = currentLevel + 1;

        // Clamp nextLevel so it doesn't go beyond max unlocked level
        if (nextLevel > maxLevel) nextLevel = maxLevel;

        PlayerPrefs.SetInt("CurrentLevel", nextLevel);
        PlayerPrefs.Save();

        SceneManager.LoadScene("GameScene");
    }

    public void ReturnToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
