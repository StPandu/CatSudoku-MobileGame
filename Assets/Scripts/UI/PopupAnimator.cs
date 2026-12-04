using UnityEngine;

public class PopupAnimator : MonoBehaviour
{
    [Header("Popup Settings")]
    public RectTransform popup;             // Assign your popup panel here
    public RectTransform rotatingImage;     // Assign the image you want to rotate
    public Vector3 startScale = new Vector3(0.5f, 0.5f, 0.5f);
    public Vector3 endScale = Vector3.one;
    public float scaleDuration = 0.5f;
    public float rotationDuration = 1f;     // Total time to rotate
    public float rotationSpeed = 360f;      // Degrees per second

    private bool isRotating = false;
    private float rotationTimeElapsed = 0f;

    public void ShowPopup()
    {
        popup.gameObject.SetActive(true);
        popup.localScale = startScale;
        StartCoroutine(AnimatePopup());

        if (rotatingImage != null)
        {
            rotationTimeElapsed = 0f;
            isRotating = true;
        }
    }

    private System.Collections.IEnumerator AnimatePopup()
    {
        float elapsedTime = 0f;

        while (elapsedTime < scaleDuration)
        {
            float t = elapsedTime / scaleDuration;
            popup.localScale = Vector3.Lerp(startScale, endScale, t);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        popup.localScale = endScale;
    }

    private void Update()
    {
        if (isRotating && rotatingImage != null)
        {
            if (rotationTimeElapsed < rotationDuration)
            {
                rotatingImage.Rotate(Vector3.forward, rotationSpeed * Time.deltaTime);
                rotationTimeElapsed += Time.deltaTime;
            }
            else
            {
                isRotating = false;
            }
        }
    }
}
