using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ScreenSaverUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform logoContainer;
    [SerializeField] private TMP_Text tapToStartText;
    [SerializeField] private ScreenSaverManager manager;
    [SerializeField] private Button tapArea;

    [Header("Animation")]
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private float floatAmplitude = 20f;
    [SerializeField] private float floatCycle = 2f;
    [SerializeField] private float pulseMin = 0.95f;
    [SerializeField] private float pulseMax = 1.05f;
    [SerializeField] private float pulseCycle = 1.5f;

    private Coroutine animRoutine;
    private Vector2 logoBasePos;

    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (logoContainer != null) logoBasePos = logoContainer.anchoredPosition;

        if (tapArea != null)
            tapArea.onClick.AddListener(() => manager?.NotifyTapped());
    }

    public void Show(bool animate)
    {
        gameObject.SetActive(true);
        StopAnimations();

        if (animate)
            StartCoroutine(FadeTo(1f, fadeDuration, () => animRoutine = StartCoroutine(IdleAnimations())));
        else if (canvasGroup != null)
            canvasGroup.alpha = 1f;
    }

    public void Hide()
    {
        StopAnimations();
        StartCoroutine(FadeTo(0f, fadeDuration, () => gameObject.SetActive(false)));
    }

    private IEnumerator FadeTo(float target, float duration, System.Action onComplete = null)
    {
        if (canvasGroup == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        float start = canvasGroup.alpha;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, target, elapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = target;
        onComplete?.Invoke();
    }

    private IEnumerator IdleAnimations()
    {
        while (true)
        {
            float t = Time.time;

            if (logoContainer != null)
            {
                float y = logoBasePos.y + Mathf.Sin(t / floatCycle * Mathf.PI * 2f) * floatAmplitude;
                logoContainer.anchoredPosition = new Vector2(logoBasePos.x, y);
            }

            if (tapToStartText != null)
            {
                float scale = Mathf.Lerp(pulseMin, pulseMax, (Mathf.Sin(t / pulseCycle * Mathf.PI * 2f) + 1f) * 0.5f);
                tapToStartText.transform.localScale = Vector3.one * scale;
            }

            yield return null;
        }
    }

    private void StopAnimations()
    {
        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }
    }
}
