using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public void LoadSceneByName(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void OnPlayButtonPressed()
    {
        int latestUnlocked = PlayerPrefs.GetInt("MaxLevel", 1);
        PlayerPrefs.SetInt("CurrentLevel", latestUnlocked);
        SceneManager.LoadScene("GameScene");
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
