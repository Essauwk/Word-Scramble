using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Radial fill + handle rotates in place (Z only). Handle is reparented to the dial root so
/// Handle Slide Area never moves it.
/// </summary>
public class RadialTimer : MonoBehaviour
{
    [SerializeField] private Image fillImage;
    [SerializeField] private RectTransform handleNeedle;

    private Slider slider;
    private RectTransform dialRect;

    private Vector2 restAnchoredPosition;
    private Quaternion restLocalRotation;
    private bool restPoseSaved;

    private void Awake()
    {
        dialRect = transform as RectTransform;

        slider = GetComponent<Slider>();
        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.interactable = false;
            slider.wholeNumbers = false;
            slider.handleRect = null;
        }

        if (fillImage == null && slider != null && slider.fillRect != null)
            fillImage = slider.fillRect.GetComponent<Image>();

        ResolveHandle();
        SaveRestPose();
    }

    private void OnEnable()
    {
        ResolveHandle();
        if (restPoseSaved)
            RestorePosition();
    }

    private void LateUpdate()
    {
        if (slider != null && slider.handleRect != null)
            slider.handleRect = null;
    }

    public void SetRemaining(float remainingSeconds, float durationSeconds)
    {
        float progress = durationSeconds > 0f
            ? Mathf.Clamp01(remainingSeconds / durationSeconds)
            : 0f;

        ApplyFill(progress);
        ApplyHandle(progress);
    }

    private void ApplyFill(float progress)
    {
        if (fillImage == null || fillImage.type != Image.Type.Filled)
            return;

        fillImage.fillAmount = progress;
    }

    private void ApplyHandle(float progress)
    {
        if (handleNeedle == null || !restPoseSaved) return;

        RestorePosition();

        float sweep = (1f - progress) * 360f;
        handleNeedle.localRotation = restLocalRotation * Quaternion.Euler(0f, 0f, sweep);
    }

    private void ResolveHandle()
    {
        if (handleNeedle == null)
        {
            Transform slide = transform.Find("Handle Slide Area");
            if (slide != null)
                handleNeedle = slide.Find("Handle") as RectTransform;
        }

        if (handleNeedle == null || dialRect == null) return;

        if (handleNeedle.parent != dialRect)
            handleNeedle.SetParent(dialRect, true);
    }

    private void SaveRestPose()
    {
        if (handleNeedle == null) return;

        restAnchoredPosition = handleNeedle.anchoredPosition;
        restLocalRotation = handleNeedle.localRotation;
        restPoseSaved = true;
    }

    private void RestorePosition()
    {
        if (handleNeedle == null || !restPoseSaved) return;
        handleNeedle.anchoredPosition = restAnchoredPosition;
    }
}
