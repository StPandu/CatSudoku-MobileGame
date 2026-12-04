using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelSelectUI : MonoBehaviour
{
    [SerializeField] private GameObject levelButtonPrefab;
    [SerializeField] private Transform contentParent;

    // Array of sprites to assign randomly to buttons
    [SerializeField] private Sprite[] levelButtonSprites;

    void Start()
    {
        GenerateLevelButtons();
    }

    void GenerateLevelButtons()
    {
        int unlockedLevel = PlayerPrefs.GetInt("MaxLevel", 1);
        int levelsToShow = unlockedLevel + 1;

        for (int levelIndex = 1; levelIndex <= levelsToShow; levelIndex++)
        {
            GameObject buttonObj = Instantiate(levelButtonPrefab, contentParent);

            if (buttonObj.TryGetComponent(out Button button) &&
                buttonObj.GetComponentInChildren<TMP_Text>() is TMP_Text levelText)
            {
                levelText.text = $"{levelIndex}";

                bool isLocked = levelIndex > unlockedLevel;
                button.interactable = !isLocked;

                Transform lockIcon = buttonObj.transform.Find("LockIcon");
                if (lockIcon != null)
                    lockIcon.gameObject.SetActive(isLocked);

                // Assign random sprite here
                Image buttonImage = buttonObj.GetComponent<Image>();
                if (buttonImage != null && levelButtonSprites.Length > 0)
                {
                    int randomIndex = Random.Range(0, levelButtonSprites.Length);
                    buttonImage.sprite = levelButtonSprites[randomIndex];
                }

                int capturedIndex = levelIndex;
                button.onClick.AddListener(() =>
                {
                    PlayerPrefs.SetInt("CurrentLevel", capturedIndex);
                    UnityEngine.SceneManagement.SceneManager.LoadScene("GameScene");
                });
            }
        }
    }
}
