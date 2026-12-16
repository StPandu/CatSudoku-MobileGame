using System;
using System.Collections.Generic;
using UnityEngine;

public class AchievementManager : MonoBehaviour
{
    [Serializable]
    public class Achievement
    {
        public string id;
        public string title;          // e.g. "Master Speedrunner"
        [TextArea] public string description;
        public AchievementType type;
        public int maxStages;         // 1 or 3 depending on achievement

        public Sprite greyIcon;
        public Sprite bronzeIcon;
        public Sprite silverIcon;
        public Sprite goldIcon;
    }

    public enum AchievementType
    {
        LevelProgress,
        NoHint,
        NoUndo,
        SpeedRun,
        DailyLevels,
        RepeatPlay,
        ButtonClicks,
        Flawless
    }

    public const float SpeedrunBronzeSeconds = 240f;
    public const float SpeedrunSilverSeconds = 120f;
    public const float SpeedrunGoldSeconds = 90f;
    public const float FlawlessSeconds = 120f;

    // A level-1 time target stretched to the given level's difficulty.
    public static float TargetSeconds(float baseSeconds, int level)
    {
        return baseSeconds * DifficultySettings.GetTimeScale(level);
    }

    // 280 -> "4m 40s", 120 -> "2m", 45 -> "45s"
    public static string FormatDuration(float seconds)
    {
        int total = Mathf.RoundToInt(seconds);
        int minutes = total / 60;
        int secs = total % 60;

        if (minutes == 0) return $"{secs}s";
        return secs == 0 ? $"{minutes}m" : $"{minutes}m {secs}s";
    }

    public List<Achievement> allAchievements = new List<Achievement>();
    public List<AchievementItem> achievementItems;

    private Dictionary<string, Achievement> achievementMap = new Dictionary<string, Achievement>();

    private void Start()
    {
        foreach (var achievement in allAchievements)
        {
            if (!achievementMap.ContainsKey(achievement.id))
                achievementMap.Add(achievement.id, achievement);
        }

        UpdateAchievementUI();
    }

    public void UpdateAchievementUI()
    {
        for (int i = 0; i < allAchievements.Count; i++)
        {
            var achievement = allAchievements[i];
            int level = PlayerPrefs.GetInt($"Achievement_{achievement.id}_Level", 0);

            // Clamp level to maxStages to avoid showing invalid progress
            level = Mathf.Clamp(level, 0, achievement.maxStages);

            if (i < achievementItems.Count)
                achievementItems[i].UpdateVisual(achievement, level);
        }
    }

    public void UnlockAchievement(string id, int level)
    {
        if (!achievementMap.ContainsKey(id)) return;

        int current = PlayerPrefs.GetInt($"Achievement_{id}_Level", 0);
        level = Mathf.Clamp(level, 0, achievementMap[id].maxStages);

        if (level > current)
        {
            PlayerPrefs.SetInt($"Achievement_{id}_Level", level);
            PlayerPrefs.Save();
            UpdateAchievementUI();
        }
    }

    public void SetPlayerLevel(int level)
    {
        if (level >= 250)
            UnlockAchievement("level_progress", 3);
        else if (level >= 50)
            UnlockAchievement("level_progress", 2);
        else if (level >= 10)
            UnlockAchievement("level_progress", 1);
        else
            UnlockAchievement("level_progress", 0);
    }

    // 'level' is the level that was just completed: harder levels get longer time targets.
    public void CheckSpeedrunAchievement(float timeTaken, bool usedHint, int level)
    {
        if(usedHint)
            return;

        if (timeTaken <= TargetSeconds(SpeedrunGoldSeconds, level))
            UnlockAchievement("speedrun", 3);
        else if (timeTaken <= TargetSeconds(SpeedrunSilverSeconds, level))
            UnlockAchievement("speedrun", 2);
        else if (timeTaken <= TargetSeconds(SpeedrunBronzeSeconds, level))
            UnlockAchievement("speedrun", 1);
        else
            UnlockAchievement("speedrun", 0);
    }

    public void CheckDailyLevelsAchievement(int completedToday)
    {
        if (completedToday >= 50)
            UnlockAchievement("daily_levels", 3);
        else if (completedToday >= 25)
            UnlockAchievement("daily_levels", 2);
        else if (completedToday >= 5)
            UnlockAchievement("daily_levels", 1);
        else
            UnlockAchievement("daily_levels", 0);
    }

    public void CheckRepeatPlayAchievement(int totalPlays)
    {
        if (totalPlays >= 5)
            UnlockAchievement("repeatplay", 1);
        else
            UnlockAchievement("repeatplay", 0);
    }

    public void CheckButtonClickAchievement(string buttonId)
    {
        string key = $"ButtonClick_{buttonId}";
        int count = PlayerPrefs.GetInt(key, 0);

        if (count >= 10)
            UnlockAchievement("buttonclicks", 1);  // Only one stage: level 1 = completed
        else
            UnlockAchievement("buttonclicks", 0);
    }

    public void RegisterButtonClick(string buttonId)
    {
        string key = $"ButtonClick_{buttonId}";
        int count = PlayerPrefs.GetInt(key, 0) + 1;
        PlayerPrefs.SetInt(key, count);
        PlayerPrefs.Save();

        CheckButtonClickAchievement(buttonId);
    }

    // 'level' is the level that was just completed (used to scale the time targets).
    public void OnLevelCompleted(bool usedHint, bool usedUndo, float timeTaken, int dailyLevelsCompleted, int repeatPlayCount, int level)
    {
        if (!usedHint)
            UnlockAchievement("no_hint", 1);

        if (!usedUndo)
            UnlockAchievement("no_undo", 1);

        CheckSpeedrunAchievement(timeTaken, usedHint, level);
        CheckDailyLevelsAchievement(dailyLevelsCompleted);
        CheckRepeatPlayAchievement(repeatPlayCount);

        // Flawless = no hint, no undo, and quick (2 minutes on level 1, more on harder levels)
        if (!usedHint && !usedUndo && timeTaken <= TargetSeconds(FlawlessSeconds, level))
            UnlockAchievement("flawless", 1);
    }

    public void CheckFlawlessAchievement(bool usedHint, bool usedUndo, float completionTime, int level = 1)
    {
        if (!usedHint && !usedUndo && completionTime <= TargetSeconds(FlawlessSeconds, level))
        {
            UnlockAchievement("flawless", 1);
        }
        else
        {
            UnlockAchievement("flawless", 0);
        }
    }

}