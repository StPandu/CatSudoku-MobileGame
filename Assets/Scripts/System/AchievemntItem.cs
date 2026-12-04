using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AchievementItem : MonoBehaviour
{
    public Image medalImage;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI progressText;

    private AchievementManager.Achievement currentAchievement;
    private int currentLevel;

    public void UpdateVisual(AchievementManager.Achievement achievement, int level)
    {
        currentAchievement = achievement;
        currentLevel = level;

        titleText.text = achievement.title;
        progressText.text = $"{level}/{achievement.maxStages}";

        if (achievement.maxStages == 1)
{
    if (level >= 1)
        medalImage.sprite = achievement.goldIcon;
    else
        medalImage.sprite = achievement.greyIcon;
}
else
{
    switch (level)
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

    }

    public void OnClick()
    {
        AchievementPopupController.Instance.Show(currentAchievement, currentLevel);
    }
}
