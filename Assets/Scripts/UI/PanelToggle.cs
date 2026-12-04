using UnityEngine;

public class PanelToggle : MonoBehaviour
{
    public GameObject panel;

    public void TogglePanel()
    {
        if (panel != null)
            panel.SetActive(!panel.activeSelf);
    }

    public void ClosePanel()
    {
        if (panel != null)
            panel.SetActive(false);
    }
}
