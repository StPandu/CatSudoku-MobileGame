using UnityEngine;
using TMPro;

public class StatsUI : MonoBehaviour
{
    public GameObject statsPanel;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI hintsText;

    public void ShowStats()
    {
        int level = PlayerPrefs.GetInt("CurrentLevel", 1);
        int hints = PlayerPrefs.GetInt("HintsUsed", 0);

        levelText.text = " " + level;
        hintsText.text =  " " + hints;

        statsPanel.SetActive(true);
    }

    public void HideStats()
    {
        statsPanel.SetActive(false);
    }
}
