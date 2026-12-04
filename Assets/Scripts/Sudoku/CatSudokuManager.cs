using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Newtonsoft.Json;
using TMPro;
using System;

public class CatSudokuManager : MonoBehaviour
{
    [Header("Grid Setup")]
    public GameObject cellPrefab;
    public Transform gridParent;

    [Header("Cat Sprites")]
    public Sprite[] catSprites;
    public Sprite emptySprite;

    [Header("UI")]
    public GameObject levelCompletePopup;
    public GameObject pauseMenu;
    public Button[] catButtons;

    public TextMeshProUGUI completionTimeText;
    public TextMeshProUGUI liveTimerText;
    public TextMeshProUGUI levelText;

    private int[,] puzzleSolution = new int[9, 9];
    private int[,] puzzleInitial = new int[9, 9];
    private GameObject[,] cellObjects = new GameObject[9, 9];
    private bool[,] isEditable = new bool[9, 9];

    private Stack<(int x, int y, int prevValue)> undoStack = new Stack<(int, int, int)>();
    private int selectedCat = 0;
    private int currentLevel;

    private float levelTimer = 0f;
    private bool isTimerRunning = false;

    private bool usedHintThisLevel = false;
    private bool usedUndoThisLevel = false;
    private bool levelCompleted = false;

    private void Start()
    {
        currentLevel = PlayerPrefs.GetInt("CurrentLevel", 1);
        PlayerPrefs.SetInt("PlayerLevel", currentLevel);
        PlayerPrefs.Save();

        UpdateDailyLevelProgress();

        if (levelText != null)
            levelText.text = "Level " + currentLevel;

        LoadOrGenerateLevel(currentLevel);
        CreateGrid();
        HighlightSelectedCat(-1);

        isTimerRunning = true;
        levelTimer = 0f;
        usedHintThisLevel = false;
        usedUndoThisLevel = false;
        levelCompleted = false;

        UpdateLiveTimerText(0f);
    }

    private void Update()
    {
        if (isTimerRunning)
        {
            levelTimer += Time.deltaTime;
            UpdateLiveTimerText(levelTimer);
        }
    }

    public void PauseTimer() => isTimerRunning = false;
    public void ResumeTimer() { if (!levelCompleted) isTimerRunning = true; }

    public void OpenPauseMenu()
    {
        pauseMenu.SetActive(true);
        PauseTimer();
    }

    public void ClosePauseMenu()
    {
        pauseMenu.SetActive(false);
        ResumeTimer();
    }

    private void UpdateLiveTimerText(float time)
    {
        if (liveTimerText != null)
            liveTimerText.text = $"Time: {FormatTime(time)}";
    }

    private string FormatTime(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60);
        int seconds = Mathf.FloorToInt(time % 60);
        return $"{minutes:D2}:{seconds:D2}";
    }

    void UpdateDailyLevelProgress()
    {
        string today = DateTime.Now.ToString("yyyyMMdd");
        string storedDate = PlayerPrefs.GetString("LastLevelDate", "");

        if (storedDate != today)
        {
            PlayerPrefs.SetString("LastLevelDate", today);
            PlayerPrefs.SetInt("DailyLevelsCompleted", 0);
        }
    }

    void LoadOrGenerateLevel(int level)
    {
        string keySol = $"Level_{level}_Solution";
        string keyInit = $"Level_{level}_Initial";

        if (PlayerPrefs.HasKey(keySol) && PlayerPrefs.HasKey(keyInit))
        {
            puzzleSolution = JsonConvert.DeserializeObject<int[,]>(PlayerPrefs.GetString(keySol));
            puzzleInitial = JsonConvert.DeserializeObject<int[,]>(PlayerPrefs.GetString(keyInit));
        }
        else
        {
            SudokuGenerator gen = new SudokuGenerator();
            puzzleSolution = gen.GenerateFullPuzzle();
            puzzleInitial = (int[,])puzzleSolution.Clone();

            for (int i = 0; i < 40; i++)
            {
                int x = UnityEngine.Random.Range(0, 9);
                int y = UnityEngine.Random.Range(0, 9);
                puzzleInitial[y, x] = 0;
            }

            PlayerPrefs.SetString(keySol, JsonConvert.SerializeObject(puzzleSolution));
            PlayerPrefs.SetString(keyInit, JsonConvert.SerializeObject(puzzleInitial));
            PlayerPrefs.Save();
        }
    }

    void CreateGrid()
    {
        foreach (Transform child in gridParent)
            Destroy(child.gameObject);

        for (int y = 0; y < 9; y++)
        {
            for (int x = 0; x < 9; x++)
            {
                GameObject cell = Instantiate(cellPrefab, gridParent);
                Image img = cell.GetComponentInChildren<Image>();
                int value = puzzleInitial[y, x];

                img.sprite = value > 0 ? catSprites[value - 1] : emptySprite;

                isEditable[y, x] = value == 0;

                int cx = x, cy = y;
                cell.GetComponent<Button>().onClick.AddListener(() => OnCellClicked(cx, cy));
                cellObjects[y, x] = cell;
            }
        }
    }

    void OnCellClicked(int x, int y)
    {
        if (selectedCat == 0 || !isEditable[y, x]) return;

        int previousValue = puzzleInitial[y, x];
        puzzleInitial[y, x] = selectedCat;
        undoStack.Push((x, y, previousValue));

        Image img = cellObjects[y, x].GetComponentInChildren<Image>();
        img.sprite = catSprites[selectedCat - 1];

        CheckAndLockCats();

        if (IsPuzzleCorrect())
            CompleteLevel();
    }

    public void OnCatSelected(int catIndex)
    {
        if (catButtons[catIndex].interactable)
        {
            selectedCat = catIndex + 1;
            HighlightSelectedCat(catIndex);
        }
    }

    void HighlightSelectedCat(int index)
    {
        for (int i = 0; i < catButtons.Length; i++)
        {
            var colors = catButtons[i].colors;
            colors.normalColor = (i == index) ? Color.white : Color.white;
            catButtons[i].colors = colors;
        }
    }

    public void Undo()
    {
        usedUndoThisLevel = true;

        if (undoStack.Count == 0) return;

        var (x, y, prevVal) = undoStack.Pop();
        puzzleInitial[y, x] = prevVal;

        Image img = cellObjects[y, x].GetComponentInChildren<Image>();
        img.sprite = prevVal > 0 ? catSprites[prevVal - 1] : emptySprite;

        CheckAndLockCats();
    }

    public void Hint()
    {
        usedHintThisLevel = true;

        int totalHintsUsed = PlayerPrefs.GetInt("HintsUsed", 0);
        PlayerPrefs.SetInt("HintsUsed", totalHintsUsed + 1);
        PlayerPrefs.Save();


        List<(int x, int y)> candidates = new List<(int, int)>();
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
                if (isEditable[y, x] && puzzleInitial[y, x] != puzzleSolution[y, x])
                    candidates.Add((x, y));

        if (candidates.Count == 0) return;

        var randomCell = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        int rx = randomCell.x;
        int ry = randomCell.y;

        puzzleInitial[ry, rx] = puzzleSolution[ry, rx];

        Image img = cellObjects[ry, rx].GetComponentInChildren<Image>();
        img.sprite = catSprites[puzzleSolution[ry, rx] - 1];
        isEditable[ry, rx] = false;

        CheckAndLockCats();

        if (IsPuzzleCorrect())
            CompleteLevel();
    }

    public void ResetLevel()
    {
        pauseMenu.SetActive(false); // Hide the popup (or replace with your popup GameObject)

        undoStack.Clear();
        usedHintThisLevel = false;
        usedUndoThisLevel = false;
        levelCompleted = false;

        levelTimer = 0f;
        isTimerRunning = true;
        UpdateLiveTimerText(0f);

        LoadOrGenerateLevel(currentLevel);  // Reload the same level
        CreateGrid();                       // Re-create the grid
        ClearSelectedCat();                // Deselect cat

        CheckAndLockCats();
    }


    bool IsPuzzleCorrect()
    {
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
                if (puzzleInitial[y, x] != puzzleSolution[y, x])
                    return false;
        return true;
    }

    void CheckAndLockCats()
{
    for (int cat = 1; cat <= 9; cat++)
    {
        int correctCount = 0;
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
                if (puzzleInitial[y, x] == cat && puzzleInitial[y, x] == puzzleSolution[y, x])
                    correctCount++;

        bool isCompleted = correctCount == 9;

        var catButton = catButtons[cat - 1].GetComponent<CatSelectButton>();
        if (catButton != null)
        {
            bool wasInteractable = catButton.IsInteractable;

            catButton.SetInteractable(!isCompleted);

            if (isCompleted && catButton.IsCurrentlySelected())
            {
                CatSelectButton.DeselectIfSelected(catButton);

                // Auto-select another unlocked cat
                SelectRandomUnlockedCat();
            }
        }
    }
}


    void SelectRandomUnlockedCat()
{
    List<int> unlockedCats = new List<int>();

    for (int cat = 1; cat <= 9; cat++)
    {
        var catButton = catButtons[cat - 1].GetComponent<CatSelectButton>();
        if (catButton != null && catButton.IsInteractable) // unlocked means interactable
        {
            unlockedCats.Add(cat);
        }
    }

    if (unlockedCats.Count > 0)
    {
        int randomCat = unlockedCats[UnityEngine.Random.Range(0, unlockedCats.Count)];
        OnCatSelected(randomCat - 1);  // cat index is zero-based for your function
    }
    else
    {
        ClearSelectedCat(); // no unlocked cats left
    }
}


    void ClearSelectedCat()
    {
        selectedCat = 0;
        HighlightSelectedCat(-1);
        CatSelectButton.DeselectCurrent();
    }

    

    void CompleteLevel()
{
    if (levelCompleted) return;
    levelCompleted = true;
    isTimerRunning = false;

    float completionTime = levelTimer;
    levelCompletePopup.SetActive(true);
    if (completionTimeText != null)
        completionTimeText.text = FormatTime(completionTime);

    SaveLevelCompletion();

    PlayerPrefs.SetInt("CurrentLevel", currentLevel);

    // Save best time (regardless of hints)
    float bestTime = PlayerPrefs.GetFloat($"Level_{currentLevel}_BestTime", float.MaxValue);
    if (completionTime < bestTime)
    {
        PlayerPrefs.SetFloat($"Level_{currentLevel}_BestTime", completionTime);
    }

    // Save best time without hints
    if (!usedHintThisLevel)
    {
        float noHintBestTime = PlayerPrefs.GetFloat("BestSpeedrunNoHintTime", float.MaxValue);
        if (completionTime < noHintBestTime)
        {
            PlayerPrefs.SetFloat("BestSpeedrunNoHintTime", completionTime);
        }
    }

    // Save global best time (regardless of hints)
    float bestGlobalTime = PlayerPrefs.GetFloat("BestSpeedrunTime", float.MaxValue);
    if (completionTime < bestGlobalTime)
    {
        PlayerPrefs.SetFloat("BestSpeedrunTime", completionTime);
    }

    PlayerPrefs.SetFloat("LastCompletionTime", completionTime);

    int todayCount = PlayerPrefs.GetInt("DailyLevelsCompleted", 0) + 1;
    PlayerPrefs.SetInt("DailyLevelsCompleted", todayCount);

    int maxLevel = PlayerPrefs.GetInt("MaxLevel", 1);
    if (currentLevel >= maxLevel)
    {
        PlayerPrefs.SetInt("MaxLevel", currentLevel + 1);
    }

    // Track repeat play count for this specific level
    string repeatKey = $"Level_{currentLevel}_PlayCount";
    int repeatCount = PlayerPrefs.GetInt(repeatKey, 0) + 1;
    PlayerPrefs.SetInt(repeatKey, repeatCount);

    AchievementManager achievementManager = FindObjectOfType<AchievementManager>();
    if (achievementManager != null)
    {
        achievementManager.SetPlayerLevel(currentLevel);
        achievementManager.OnLevelCompleted(usedHintThisLevel, usedUndoThisLevel, completionTime, todayCount, repeatCount);
    }

    PlayerPrefs.Save();
}


    void SaveLevelCompletion()
    {
        PlayerPrefs.SetInt("LastCompletedLevel", currentLevel);
        PlayerPrefs.Save();
    }
}
