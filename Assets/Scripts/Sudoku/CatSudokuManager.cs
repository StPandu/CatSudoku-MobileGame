using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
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

    [Header("Helpers")]
    [Tooltip("Tint a cat when it repeats in its row, column or 3x3 box. Never reveals the solution.")]
    public bool highlightConflicts = true;
    public Color conflictColor = new Color(1f, 0.5f, 0.5f, 1f);

    [Tooltip("Tapping a cell that already holds the selected cat clears it.")]
    public bool tapSameCatToErase = true;

    [Tooltip("Optional: the Image on your eraser button. It is tinted while eraser mode is on.")]
    public Image eraserButtonImage;

    private int[,] puzzleSolution = new int[9, 9];
    private int[,] puzzleInitial = new int[9, 9];
    private int[,] puzzleGiven = new int[9, 9]; // the puzzle as generated, never changed (saves are checked against it)
    private GameObject[,] cellObjects = new GameObject[9, 9];
    private Image[,] cellImages = new Image[9, 9];
    private bool[,] isEditable = new bool[9, 9];
    private bool eraserMode = false;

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
        ClearOldSavedPuzzles();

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

        TryLoadSavedProgress(); 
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
        int seed = level * 100003 + 17;
        if (seed == 0) seed = 1; // the generator treats 0 as "random"

        SudokuGenerator gen = new SudokuGenerator(seed);
        puzzleSolution = gen.GenerateFullPuzzle();
        puzzleInitial = gen.CreatePuzzle(puzzleSolution, DifficultySettings.GetBlanks(level));
        puzzleGiven = (int[,])puzzleInitial.Clone();
    }

    void ClearOldSavedPuzzles()
    {
        if (PlayerPrefs.GetInt("PuzzleCacheCleared", 0) == 1) return;

        int maxLevel = PlayerPrefs.GetInt("MaxLevel", 1);
        for (int level = 1; level <= maxLevel + 1; level++)
        {
            PlayerPrefs.DeleteKey($"Level_{level}_Solution");
            PlayerPrefs.DeleteKey($"Level_{level}_Initial");
        }

        PlayerPrefs.SetInt("PuzzleCacheCleared", 1);
        PlayerPrefs.Save();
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
                cellImages[y, x] = img;

                int cx = x, cy = y;
                cell.GetComponent<Button>().onClick.AddListener(() => OnCellClicked(cx, cy));
                cellObjects[y, x] = cell;
            }
        }
    }

    void OnCellClicked(int x, int y)
    {
        if (!isEditable[y, x]) return;

        int previousValue = puzzleInitial[y, x];
        int newValue;

        if (eraserMode)
        {
            if (previousValue == 0) return;      // nothing to erase
            newValue = 0;
        }
        else if (selectedCat == 0)
        {
            return;                              // no cat chosen
        }
        else if (tapSameCatToErase && previousValue == selectedCat)
        {
            newValue = 0;                        // tapping the same cat again clears the cell
        }
        else
        {
            newValue = selectedCat;
        }

        undoStack.Push((x, y, previousValue));
        SetCellValue(x, y, newValue);

        CheckAndLockCats();
        RefreshConflicts();

        if (IsPuzzleCorrect())
            CompleteLevel();
        else
            SaveProgress();
    }

    void SetCellValue(int x, int y, int value)
    {
        puzzleInitial[y, x] = value;
        cellImages[y, x].sprite = value > 0 ? catSprites[value - 1] : emptySprite;
    }

    public void OnCatSelected(int catIndex)
    {
        if (catButtons[catIndex].interactable)
        {
            if (eraserMode) SetEraserMode(false);

            selectedCat = catIndex + 1;
            HighlightSelectedCat(catIndex);
        }
    }

    public void ToggleEraser()
    {
        SetEraserMode(!eraserMode);
    }

    void SetEraserMode(bool on)
    {
        eraserMode = on;

        if (on)
            ClearSelectedCat();

        if (eraserButtonImage != null)
            eraserButtonImage.color = on ? new Color(1f, 0.85f, 0.4f, 1f) : Color.white;
    }

    void RefreshConflicts()
    {
        bool[,] conflicts = highlightConflicts
            ? SudokuRules.FindConflicts(puzzleInitial, isEditable)
            : new bool[9, 9];

        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
                if (cellImages[y, x] != null)
                    cellImages[y, x].color = conflicts[y, x] ? conflictColor : Color.white;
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

        while (undoStack.Count > 0)
        {
            var (x, y, prevVal) = undoStack.Pop();
            if (!isEditable[y, x]) continue;

            usedUndoThisLevel = true; // only counts when something was actually undone
            SetCellValue(x, y, prevVal);

            CheckAndLockCats();
            RefreshConflicts();
            SaveProgress();
            return;
        }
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
        RefreshConflicts();

        if (IsPuzzleCorrect())
            CompleteLevel();
        else
            SaveProgress();
    }

    public void ResetLevel()
    {
        pauseMenu.SetActive(false); 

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
        SetEraserMode(false);
        ClearSavedProgress();              // a reset starts the level from scratch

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
        if (catButton != null && catButton.IsInteractable) 
        {
            unlockedCats.Add(cat);
        }
    }

    if (unlockedCats.Count > 0)
    {
        int randomCat = unlockedCats[UnityEngine.Random.Range(0, unlockedCats.Count)];
        OnCatSelected(randomCat - 1); 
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
    ClearSavedProgress(); // finished levels start fresh next time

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

    float adjustedTime = completionTime / DifficultySettings.GetTimeScale(currentLevel);

    // Save best time without hints
    if (!usedHintThisLevel)
    {
        float noHintBestTime = PlayerPrefs.GetFloat("BestSpeedrunNoHintTime", float.MaxValue);
        if (adjustedTime < noHintBestTime)
        {
            PlayerPrefs.SetFloat("BestSpeedrunNoHintTime", adjustedTime);
        }
    }
    float bestGlobalTime = PlayerPrefs.GetFloat("BestSpeedrunTime", float.MaxValue);
    if (adjustedTime < bestGlobalTime)
    {
        PlayerPrefs.SetFloat("BestSpeedrunTime", adjustedTime);
    }

    PlayerPrefs.SetFloat("LastCompletionTime", completionTime);

    int maxLevel = PlayerPrefs.GetInt("MaxLevel", 1);
    if (currentLevel >= maxLevel)
    {
        PlayerPrefs.SetInt("MaxLevel", currentLevel + 1);
    }
    string repeatKey = $"Level_{currentLevel}_PlayCount";
    int repeatCount = PlayerPrefs.GetInt(repeatKey, 0) + 1;
    PlayerPrefs.SetInt(repeatKey, repeatCount);

    int todayCount = PlayerPrefs.GetInt("DailyLevelsCompleted", 0);
    if (repeatCount == 1)
    {
        todayCount++;
        PlayerPrefs.SetInt("DailyLevelsCompleted", todayCount);
    }

    AchievementManager achievementManager = FindObjectOfType<AchievementManager>();
    if (achievementManager != null)
    {
        achievementManager.SetPlayerLevel(currentLevel);
        achievementManager.OnLevelCompleted(usedHintThisLevel, usedUndoThisLevel, completionTime, todayCount, repeatCount, currentLevel);
    }

    PlayerPrefs.Save();
}


    string SaveKey(int level) => $"LevelProgress_{level}";

    void SaveProgress(bool flush = false)
    {
        if (levelCompleted || currentLevel <= 0) return;

        var moves = undoStack.ToArray(); // newest first
        Array.Reverse(moves);            // oldest first

        PlayerPrefs.SetString(SaveKey(currentLevel),
            PuzzleProgress.Serialize(puzzleGiven, puzzleInitial, isEditable, levelTimer,
                                     usedHintThisLevel, usedUndoThisLevel, moves));

        if (flush) PlayerPrefs.Save();
    }

    void ClearSavedProgress()
    {
        PlayerPrefs.DeleteKey(SaveKey(currentLevel));
    }

    void TryLoadSavedProgress()
    {
        string key = SaveKey(currentLevel);
        if (!PlayerPrefs.HasKey(key)) return;

        PuzzleProgress saved;
        if (!PuzzleProgress.TryParse(PlayerPrefs.GetString(key), puzzleGiven, puzzleSolution, out saved))
        {
            PlayerPrefs.DeleteKey(key);
            return;
        }

        for (int y = 0; y < 9; y++)
        {
            for (int x = 0; x < 9; x++)
            {
                SetCellValue(x, y, saved.board[y, x]);
                isEditable[y, x] = saved.editable[y, x];
            }
        }

        undoStack.Clear();
        foreach (var move in saved.undoMoves)
            undoStack.Push((move.x, move.y, move.prev));

        levelTimer = saved.time;
        usedHintThisLevel = saved.usedHint;
        usedUndoThisLevel = saved.usedUndo;

        CheckAndLockCats();
        RefreshConflicts();
        UpdateLiveTimerText(levelTimer);
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) SaveProgress(true);
    }

    void OnApplicationQuit()
    {
        SaveProgress(true);
    }

    void OnDestroy()
    {
        SaveProgress(true);
    }

    void SaveLevelCompletion()
    {
        PlayerPrefs.SetInt("LastCompletedLevel", currentLevel);
        PlayerPrefs.Save();
    }
}