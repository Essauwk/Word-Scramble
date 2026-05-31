using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject gamePanel;
    [SerializeField] private CanvasGroup gamePanelGroup;

    [Header("Header")]
    [SerializeField] private TMP_Text phaseText;
    [SerializeField] private Image timerBar;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Color timerNormalColor = new(0.2f, 0.7f, 1f);
    [SerializeField] private Color timerWarningColor = new(1f, 0.3f, 0.3f);

    [Header("Word Card")]
    [SerializeField] private RectTransform wordCardPanel;
    [SerializeField] private CanvasGroup wordCardGroup;
    [SerializeField] private TMP_Text scrambledWordText;
    [SerializeField] private TMP_Text wordCounterText;
    [SerializeField] private Image cardBackground;

    [Header("Input Feedback")]
    [SerializeField] private Image submitFeedback;
    [SerializeField] private Sprite correctSprite;
    [SerializeField] private Sprite wrongSprite;
    [SerializeField] private Color correctColor = Color.green;
    [SerializeField] private Color wrongColor = Color.red;

    [Header("Input")]
    [SerializeField] private InputHandler inputHandler;

    private Coroutine feedbackRoutine;
    private Coroutine cardRoutine;
    private Coroutine timerPulseRoutine;
    private Vector2 cardShownPos;
    private Vector2 cardHiddenPos;
    private bool warningActive;

    private void Awake()
    {
        if (wordCardPanel != null)
        {
            cardShownPos = wordCardPanel.anchoredPosition;
            cardHiddenPos = cardShownPos + new Vector2(Screen.width * 0.25f, 0f);
        }

        if (submitFeedback != null) submitFeedback.gameObject.SetActive(false);
    }

    public void SetVisible(bool visible)
    {
        if (gamePanel != null) gamePanel.SetActive(visible);
        if (gamePanelGroup != null) gamePanelGroup.alpha = visible ? 1f : 0f;
    }

    public void SetInteractable(bool interactable)
    {
        inputHandler?.SetInteractable(interactable);
    }

    public void ResetUI()
    {
        warningActive = false;
        if (timerBar != null) timerBar.color = timerNormalColor;
        StopRoutine(ref timerPulseRoutine);
        if (submitFeedback != null) submitFeedback.gameObject.SetActive(false);
    }

    public void ShowPhase(GamePhase phase)
    {
        if (phaseText != null)
            phaseText.text = phase == GamePhase.Phase1 ? "PHASE 1" : "PHASE 2";
    }

    public void ShowWord(WordEntry word, int index, int total)
    {
        if (scrambledWordText != null) scrambledWordText.text = word.scrambled;
        if (wordCounterText != null) wordCounterText.text = $"Word {index} of {total}";
        PlayWordEnter();
    }

    public void UpdateTimer(float remaining, float duration)
    {
        if (timerBar != null)
            timerBar.fillAmount = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;

        if (timerText != null)
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, remaining));
            timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }

        bool shouldWarn = remaining <= 10f && remaining > 0f;
        if (shouldWarn && !warningActive)
        {
            warningActive = true;
            if (timerBar != null) timerBar.color = timerWarningColor;
            timerPulseRoutine = StartCoroutine(PulseTimerBar());
        }
        else if (!shouldWarn && warningActive)
        {
            warningActive = false;
            StopRoutine(ref timerPulseRoutine);
            if (timerBar != null) timerBar.color = timerNormalColor;
        }
    }

    public void ShowAnswerFeedback(bool isCorrect)
    {
        if (submitFeedback == null) return;

        StopRoutine(ref feedbackRoutine);
        submitFeedback.gameObject.SetActive(true);
        submitFeedback.sprite = isCorrect ? correctSprite : wrongSprite;
        submitFeedback.color = isCorrect ? correctColor : wrongColor;

        if (isCorrect && cardBackground != null)
            StartCoroutine(FlashCardCorrect());

        feedbackRoutine = StartCoroutine(isCorrect ? CorrectFeedbackRoutine() : WrongFeedbackRoutine());
    }

    public void PlayPhaseExitAnimation()
    {
        if (wordCardPanel == null) return;
        StopRoutine(ref cardRoutine);
        cardRoutine = StartCoroutine(SlideCard(wordCardPanel.anchoredPosition, wordCardPanel.anchoredPosition + new Vector2(0f, 200f), 0.4f, fadeOut: true));
    }

    private void PlayWordEnter()
    {
        if (wordCardPanel == null) return;
        StopRoutine(ref cardRoutine);
        wordCardPanel.anchoredPosition = cardHiddenPos;
        if (wordCardGroup != null) wordCardGroup.alpha = 0f;
        cardRoutine = StartCoroutine(SlideCard(cardHiddenPos, cardShownPos, 0.4f, fadeOut: false));
    }

    private IEnumerator SlideCard(Vector2 from, Vector2 to, float duration, bool fadeOut)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = 1f - Mathf.Pow(1f - elapsed / duration, 3f);
            wordCardPanel.anchoredPosition = Vector2.Lerp(from, to, t);
            if (wordCardGroup != null)
                wordCardGroup.alpha = fadeOut ? 1f - t : t;
            yield return null;
        }

        wordCardPanel.anchoredPosition = to;
        if (wordCardGroup != null)
            wordCardGroup.alpha = fadeOut ? 0f : 1f;
    }

    private IEnumerator CorrectFeedbackRoutine()
    {
        Transform t = submitFeedback.transform;
        Vector3 baseScale = Vector3.one;
        t.localScale = Vector3.zero;
        float elapsed = 0f;
        while (elapsed < 0.3f)
        {
            elapsed += Time.deltaTime;
            t.localScale = Vector3.LerpUnclamped(Vector3.zero, baseScale * 1.2f, elapsed / 0.3f);
            yield return null;
        }
        t.localScale = baseScale;
        yield return new WaitForSeconds(0.2f);
        submitFeedback.gameObject.SetActive(false);
    }

    private IEnumerator WrongFeedbackRoutine()
    {
        Transform t = submitFeedback.transform;
        Vector3 basePos = t.localPosition;
        float elapsed = 0f;
        while (elapsed < 0.3f)
        {
            elapsed += Time.deltaTime;
            float shake = Mathf.Sin(elapsed * 40f) * 10f;
            t.localPosition = basePos + new Vector3(shake, 0f, 0f);
            yield return null;
        }
        t.localPosition = basePos;
        submitFeedback.gameObject.SetActive(false);
    }

    private IEnumerator FlashCardCorrect()
    {
        Color original = cardBackground.color;
        cardBackground.color = correctColor;
        yield return new WaitForSeconds(0.15f);
        cardBackground.color = original;
    }

    private IEnumerator PulseTimerBar()
    {
        while (warningActive && timerBar != null)
        {
            float pulse = 0.85f + (Mathf.Sin(Time.time * 6f) + 1f) * 0.075f;
            timerBar.transform.localScale = new Vector3(1f, pulse, 1f);
            yield return null;
        }
        if (timerBar != null) timerBar.transform.localScale = Vector3.one;
    }

    private void StopRoutine(ref Coroutine routine)
    {
        if (routine == null) return;
        StopCoroutine(routine);
        routine = null;
    }
}
