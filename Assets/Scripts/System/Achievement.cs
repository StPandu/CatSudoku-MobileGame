using UnityEngine;

public enum AchievementType
{
    LevelProgress,
    NoHints,
    NoUndos,
    ClickCount,
    TimeBased,
    DailyLevels,
    RepeatPlay,
    Flawless
}

[System.Serializable]
public class Achievement
{
    public string id;                    // Unique ID (e.g., "no_hint_gold")
    public string title;                 // "Hintless Hero"
    public string description;           // "Complete a level without using hints"
    public AchievementType type;

    public Sprite greyIcon;
    public Sprite bronzeIcon;
    public Sprite silverIcon;
    public Sprite goldIcon;
}
