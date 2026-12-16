using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelSelectUI : MonoBehaviour
{
    [SerializeField] private GameObject levelButtonPrefab;
    [SerializeField] private Transform contentParent;

    [SerializeField] private Sprite[] levelButtonSprites;

    private const int SpareRows = 2; // rows kept alive above and below the visible area

    private RectTransform content;
    private ScrollRect scrollRect;

    private int unlockedLevel;
    private int totalLevels;     // unlocked levels + the next, locked one
    private int columns;
    private int totalRows;

    private float cellW, cellH, spacingX, spacingY;
    private float padLeft, padTop, padBottom;
    private float rowHeight;
    private float contentHeight;

    private bool virtualized;
    private bool initialScrollDone;
    private float lastViewHeight = -1f;

    private readonly Dictionary<int, GameObject> active = new Dictionary<int, GameObject>();
    private readonly Stack<GameObject> pool = new Stack<GameObject>();
    private readonly List<int> releaseBuffer = new List<int>();

    void Start()
    {
        unlockedLevel = PlayerPrefs.GetInt("MaxLevel", 1);
        totalLevels = unlockedLevel + 1;

        content = contentParent as RectTransform;
        scrollRect = contentParent != null ? contentParent.GetComponentInParent<ScrollRect>() : null;
        GridLayoutGroup grid = contentParent != null ? contentParent.GetComponent<GridLayoutGroup>() : null;

        if (content == null || scrollRect == null || grid == null)
        {
            BuildAllButtons();
            return;
        }

        Canvas.ForceUpdateCanvases(); 

        cellW = grid.cellSize.x;
        cellH = grid.cellSize.y;
        spacingX = grid.spacing.x;
        spacingY = grid.spacing.y;
        padLeft = grid.padding.left;
        padTop = grid.padding.top;
        padBottom = grid.padding.bottom;
        rowHeight = cellH + spacingY;

        columns = grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount
            ? Mathf.Max(1, grid.constraintCount)
            : Mathf.Max(1, Mathf.FloorToInt((content.rect.width - grid.padding.horizontal + spacingX) / (cellW + spacingX)));

        // From here on we do the layout ourselves.
        grid.enabled = false;
        ContentSizeFitter fitter = contentParent.GetComponent<ContentSizeFitter>();
        if (fitter != null) fitter.enabled = false;

        totalRows = Mathf.CeilToInt(totalLevels / (float)columns);
        contentHeight = padTop + totalRows * cellH + Mathf.Max(0, totalRows - 1) * spacingY + padBottom;
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);

        virtualized = true;
        scrollRect.onValueChanged.AddListener(_ => RefreshVisible());

        float viewH = ViewportHeight();
        lastViewHeight = viewH;
        if (viewH > 1f)
        {
            ScrollToLevel(unlockedLevel);
            initialScrollDone = true;
        }

        RefreshVisible();
    }

    void Update()
    {
        if (!virtualized) return;

        float viewH = ViewportHeight();
        if (Mathf.Abs(viewH - lastViewHeight) <= 1f) return;

        lastViewHeight = viewH;

        if (!initialScrollDone && viewH > 1f)
        {
            ScrollToLevel(unlockedLevel);
            initialScrollDone = true;
        }

        RefreshVisible();
    }

    private float ViewportHeight()
    {
        RectTransform viewport = scrollRect.viewport != null ? scrollRect.viewport : content.parent as RectTransform;
        return viewport != null ? viewport.rect.height : 0f;
    }

    private void ScrollToLevel(int level)
    {
        float viewH = ViewportHeight();
        int row = (level - 1) / columns;
        float rowTop = padTop + row * rowHeight;

        float target = rowTop - (viewH - cellH) * 0.5f;
        float maxScroll = Mathf.Max(0f, contentHeight - viewH);
        target = Mathf.Clamp(target, 0f, maxScroll);

        scrollRect.StopMovement();
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, target);
    }

    private void RefreshVisible()
    {
        if (!virtualized) return;

        float viewH = ViewportHeight();
        float scrollY = Mathf.Max(0f, content.anchoredPosition.y); // how far the content has moved up

        int firstRow = Mathf.Clamp(Mathf.FloorToInt((scrollY - padTop) / rowHeight) - SpareRows, 0, totalRows - 1);
        int lastRow = Mathf.Clamp(Mathf.FloorToInt((scrollY + viewH - padTop) / rowHeight) + SpareRows, 0, totalRows - 1);

        int firstLevel = firstRow * columns + 1;
        int lastLevel = Mathf.Min(totalLevels, (lastRow + 1) * columns);

        releaseBuffer.Clear();
        foreach (int level in active.Keys)
            if (level < firstLevel || level > lastLevel)
                releaseBuffer.Add(level);

        foreach (int level in releaseBuffer)
        {
            GameObject obj = active[level];
            active.Remove(level);
            obj.SetActive(false);
            pool.Push(obj);
        }
        for (int level = firstLevel; level <= lastLevel; level++)
            if (!active.ContainsKey(level))
                ShowLevel(level);
    }

    private void ShowLevel(int level)
    {
        GameObject obj = pool.Count > 0 ? pool.Pop() : Instantiate(levelButtonPrefab, contentParent);
        obj.SetActive(true);

        PositionButton(obj.GetComponent<RectTransform>(), level);
        SetupButton(obj, level);

        active[level] = obj;
    }

    private void PositionButton(RectTransform rt, int level)
    {
        int index = level - 1;
        int row = index / columns;
        int col = index % columns;

        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(cellW, cellH);

        float left = padLeft + col * (cellW + spacingX);
        float top = padTop + row * rowHeight;

        rt.anchoredPosition = new Vector2(left + cellW * rt.pivot.x, -(top + cellH * (1f - rt.pivot.y)));
    }

    private void SetupButton(GameObject obj, int level)
    {
        if (!obj.TryGetComponent(out Button button)) return;

        TMP_Text label = obj.GetComponentInChildren<TMP_Text>();
        if (label != null)
            label.text = level.ToString();

        bool isLocked = level > unlockedLevel;
        button.interactable = !isLocked;

        Transform lockIcon = obj.transform.Find("LockIcon");
        if (lockIcon != null)
            lockIcon.gameObject.SetActive(isLocked);

        Image buttonImage = obj.GetComponent<Image>();
        if (buttonImage != null && levelButtonSprites != null && levelButtonSprites.Length > 0)
            buttonImage.sprite = levelButtonSprites[SpriteIndexFor(level)];

        button.onClick.RemoveAllListeners();

        int capturedLevel = level;
        button.onClick.AddListener(() =>
        {
            PlayerPrefs.SetInt("CurrentLevel", capturedLevel);
            UnityEngine.SceneManagement.SceneManager.LoadScene("GameScene");
        });
    }

    private int SpriteIndexFor(int level)
    {
        uint h = (uint)level * 2654435761u;
        h ^= h >> 15;
        return (int)(h % (uint)levelButtonSprites.Length);
    }

    private void BuildAllButtons()
    {
        if (contentParent == null || levelButtonPrefab == null) return;

        for (int level = 1; level <= totalLevels; level++)
        {
            GameObject obj = Instantiate(levelButtonPrefab, contentParent);
            SetupButton(obj, level);
        }
    }
}