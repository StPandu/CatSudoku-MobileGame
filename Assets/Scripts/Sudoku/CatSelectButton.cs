using UnityEngine;
using UnityEngine.UI;

public class CatSelectButton : MonoBehaviour
{
    public int catIndex;
    private static CatSelectButton currentlySelectedButton;

    private Shadow shadow;
    private Button button;

    public bool IsInteractable
{
    get { return button != null && button.interactable; }
}


    void Awake()
    {
        shadow = GetComponent<Shadow>();
        button = GetComponent<Button>();
        if (shadow != null)
            shadow.enabled = false;
    }

    public void OnClick()
    {
        if (!button.interactable) return;

        FindObjectOfType<CatSudokuManager>().OnCatSelected(catIndex);

        if (currentlySelectedButton != null && currentlySelectedButton != this)
        {
            if (currentlySelectedButton.shadow != null)
                currentlySelectedButton.shadow.enabled = false;
        }

        if (shadow != null)
            shadow.enabled = true;

        currentlySelectedButton = this;
    }

    public void SetInteractable(bool interactable)
    {
        if (button != null)
        {
            button.interactable = interactable;
            GetComponent<Image>().color = interactable ? Color.white : Color.gray;
        }

        if (!interactable && shadow != null)
        {
            shadow.enabled = false;
            if (currentlySelectedButton == this)
                currentlySelectedButton = null;
        }
    }

    public bool IsCurrentlySelected()
    {
        return currentlySelectedButton == this;
    }

    public static void DeselectIfSelected(CatSelectButton buttonToCheck)
    {
        if (currentlySelectedButton == buttonToCheck)
        {
            if (currentlySelectedButton.shadow != null)
                currentlySelectedButton.shadow.enabled = false;
            currentlySelectedButton = null;
        }
    }

    public static void DeselectCurrent()
{
    if (currentlySelectedButton != null && currentlySelectedButton.shadow != null)
    {
        currentlySelectedButton.shadow.enabled = false;
        currentlySelectedButton = null;
    }
}

}
