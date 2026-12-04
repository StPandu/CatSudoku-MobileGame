using UnityEngine;

public static class GameStats
{
    // Call this when a new level is reached
    public static void SaveLevel(int level)
    {
        // Only update if this is a higher level
        int currentLevel = PlayerPrefs.GetInt("PlayerLevel", 1);
        if (level > currentLevel)
        {
            PlayerPrefs.SetInt("PlayerLevel", level);
        }
    }

    // Call this when a hint is used
    public static void AddHint()
    {
        int hints = PlayerPrefs.GetInt("HintsUsed", 0);
        PlayerPrefs.SetInt("HintsUsed", hints + 1);
    }

    // Call to get saved level
    public static int GetLevel()
    {
        return PlayerPrefs.GetInt("PlayerLevel", 1);
    }

    // Call to get total hints used
    public static int GetHints()
    {
        return PlayerPrefs.GetInt("HintsUsed", 0);
    }

    // Optional: Reset stats if needed
    public static void ResetStats()
    {
        PlayerPrefs.DeleteKey("PlayerLevel");
        PlayerPrefs.DeleteKey("HintsUsed");
    }
}
