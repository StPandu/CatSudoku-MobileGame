using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AchievementPopupController : MonoBehaviour
{
    public static AchievementPopupController Instance;

    [Header("UI References")]
    public GameObject popupPanel;
    public Image medalImage;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descriptionText;
    public Button closeButton;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            popupPanel.SetActive(false);
            closeButton.onClick.AddListener(Close);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void Show(AchievementManager.Achievement achievement, int currentLevel)
    {
        popupPanel.SetActive(true);
        titleText.text = achievement.title;

        if (achievement.maxStages == 1)
        {
            medalImage.sprite = currentLevel == 1 ? achievement.goldIcon : achievement.greyIcon;
        }
        else
        {
            switch (currentLevel)
            {
                case 3:
                    medalImage.sprite = achievement.goldIcon;
                    break;
                case 2:
                    medalImage.sprite = achievement.silverIcon;
                    break;
                case 1:
                    medalImage.sprite = achievement.bronzeIcon;
                    break;
                default:
                    medalImage.sprite = achievement.greyIcon;
                    break;
            }
        }

        medalImage.SetNativeSize();

        // Get actual level number for time-based achievements
        int actualGameLevel = PlayerPrefs.GetInt("LastCompletedLevel", 1);
        descriptionText.text = GenerateDescription(achievement, currentLevel, actualGameLevel);
    }

    public void Close()
    {
        popupPanel.SetActive(false);
    }

    private string GenerateDescription(AchievementManager.Achievement achievement, int achievementStage, int actualLevel)
    {
        string id = achievement.id;
        int maxStages = achievement.maxStages;

        if (maxStages == 1)
        {
            switch (id)
            {
                case "no_hint":
                    return achievementStage == 1
                        ? "Great job! You completed a level without using hints."
                        : "Finish a level without using hints to unlock.";
                case "no_undo":
                    return achievementStage == 1
                        ? "Awesome! You completed a level without using undo."
                        : "Complete a level without undo to unlock.";
                case "repeatplay":
                    return achievementStage == 1
                        ? "You are persistent! You replayed the same level multiple times, freak."
                        : "Idk how to get this you find out.";
                case "buttonclicks":
                    return achievementStage == 1
                        ? "You clicked the title 10 times meow."
                        : "Meow meow meow meow meow meow meow meow meow meow";
                case "flawless":
                    return achievementStage == 1
                        ? "Perfect run! No hints, no undos, and fast. You are flawless."
                        : $"Complete a level without hints, without undos, and under {AchievementManager.FormatDuration(AchievementManager.TargetSeconds(AchievementManager.FlawlessSeconds, PlayerPrefs.GetInt("MaxLevel", 1)))} (harder levels give you more time) to unlock.";
                default:
                    return achievementStage == 1
                        ? $"You have completed the achievement: {achievement.title}!"
                        : $"Complete the task to unlock this achievement.";
            }
        }

        switch (id)
        {
            case "level_progress":
                int playerLevel = PlayerPrefs.GetInt("PlayerLevel", 0);
                string nextLevelText = achievementStage switch
                {
                    0 => "Reach level 10 to unlock Bronze.",
                    1 => "Reach level 50 to unlock Silver.",
                    2 => "Reach level 250 to unlock Gold.",
                    _ => "You are a cadoku master now!"
                };
                return $"Your current level: {playerLevel}.\n{nextLevelText}";

            case "daily_levels":
                int dailyCompleted = PlayerPrefs.GetInt("DailyLevelsCompleted", 0);
                string nextDailyText = achievementStage switch
                {
                    0 => "Complete 5 levels a day for Bronze.",
                    1 => "Complete 25 levels a day for Silver.",
                    2 => "Complete 50 levels a day for Gold.",
                    _ => "You truly are a cadoku player."
                };
                return $"You have completed {dailyCompleted} daily levels today.\n{nextDailyText}";

            case "speedrun":
    int targetLevel = PlayerPrefs.GetInt("MaxLevel", 1);

    float bestNoHintTime = PlayerPrefs.GetFloat("BestSpeedrunNoHintTime", float.MaxValue);

    string formattedNoHint = bestNoHintTime == float.MaxValue
        ? "No best time yet."
        : $"Your best, scaled to level {targetLevel} difficulty: {AchievementManager.FormatDuration(bestNoHintTime * DifficultySettings.GetTimeScale(targetLevel))}";

    string nextSpeedText = achievementStage switch
    {
        0 => $"Finish a level under {AchievementManager.FormatDuration(AchievementManager.TargetSeconds(AchievementManager.SpeedrunBronzeSeconds, targetLevel))} for Bronze.",
        1 => $"Finish a level under {AchievementManager.FormatDuration(AchievementManager.TargetSeconds(AchievementManager.SpeedrunSilverSeconds, targetLevel))} for Silver.",
        2 => $"Finish a level under {AchievementManager.FormatDuration(AchievementManager.TargetSeconds(AchievementManager.SpeedrunGoldSeconds, targetLevel))} for Gold.",
        _ => "You have mastered speedrunning!"
    };

    if (achievementStage < 3)
        nextSpeedText += $"\n(Shown for level {targetLevel}. Harder levels give you more time.)";

    return $"{formattedNoHint}\n{nextSpeedText}";



            default:
                return achievementStage == maxStages
                    ? $"You have completed the achievement: {achievement.title}!"
                    : $"Progress: {achievementStage}/{maxStages}";
        }
    }
}