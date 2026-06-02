using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ScreenSaverUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform logoContainer;
    [SerializeField] private TMP_Text tapToStartText;
    [SerializeField] private Button tapArea;

    [Header("Idle motion")]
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
    }

    public void Show(bool animate)
    {
        gameObject.SetActive(true);
        StopAnimations();

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;

        animRoutine = StartCoroutine(IdleAnimations());
    }

    public void Hide()
    {
        StopAnimations();

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        gameObject.SetActive(false);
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
