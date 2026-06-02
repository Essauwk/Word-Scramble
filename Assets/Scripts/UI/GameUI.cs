using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject gamePanel;
    [SerializeField] private CanvasGroup gamePanelGroup;

    [Header("Transitions")]
    [SerializeField] private float cutDuration = 0.3f;
    [SerializeField] private float typeCharDelay = 0.055f;
    [SerializeField] private float eraseCharDelay = 0.032f;
    [SerializeField] private float wordCounterPopScale = 1.25f;

    [Header("Header")]
    [SerializeField] private TMP_Text phaseText;
    [SerializeField] private RadialTimer radialTimer;
    [SerializeField] private Image legacyTimerBar;
    [SerializeField] private TMP_Text timerText;

    [Header("Word Card")]
    [SerializeField] private TMP_Text questionText;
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
    private Coroutine wordTypeRoutine;
    private Coroutine timerPulseRoutine;
    private Coroutine transitionRoutine;
    private bool warningActive;
    private Canvas rootCanvas;

    private Canvas GetCanvas()
    {
        if (rootCanvas == null)
            rootCanvas = GetComponentInParent<Canvas>();
        return rootCanvas;
    }

    private void Awake()
    {
        ResolveScrambledWordReference();
        ResolveQuestionTextReference();

        if (submitFeedback != null) submitFeedback.gameObject.SetActive(false);

        EnsureRadialTimer();
        EnsureGamePanelVisible();
    }

    private void OnEnable()
    {
        EnsureGamePanelVisible();
    }

    private void ResolveScrambledWordReference()
    {
        if (scrambledWordText != null) return;

        var texts = GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text t in texts)
        {
            if (t.name == "ScrambledWordText")
            {
                scrambledWordText = t;
                break;
            }
        }
    }

    private void ResolveQuestionTextReference()
    {
        if (questionText != null) return;

        var texts = GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text t in texts)
        {
            if (t.name == "QuestionText" || t.name == "InstructionText")
            {
                questionText = t;
                break;
            }
        }
    }

    private void EnsureRadialTimer()
    {
        if (radialTimer == null)
            radialTimer = GetComponentInChildren<RadialTimer>(true);

        if (radialTimer != null && legacyTimerBar != null)
            legacyTimerBar.gameObject.SetActive(false);
    }

    public void SetVisible(bool visible)
    {
        if (gamePanel != null)
            gamePanel.SetActive(visible);

        if (!visible && gamePanelGroup != null)
        {
            gamePanelGroup.blocksRaycasts = false;
            gamePanelGroup.interactable = false;
        }
        else
            EnsureGamePanelVisible();
    }

    public void EnsureGamePanelVisible()
    {
        if (gamePanel != null)
            gamePanel.SetActive(true);

        UIAnim.SnapGroupVisible(gamePanelGroup, interactable: true);
    }

    public void ShowWithEnterTransition(Action onComplete = null)
    {
        StopTransition();
        transitionRoutine = StartCoroutine(EnterGameRoutine(onComplete));
    }

    public void PlayPhaseExitAnimation(Action onComplete = null)
    {
        StopTransition();
        transitionRoutine = StartCoroutine(PhaseExitRoutine(onComplete));
    }

    public void PlayPhase2EnterAnimation(Action onComplete = null)
    {
        StopTransition();
        transitionRoutine = StartCoroutine(Phase2EnterRoutine(onComplete));
    }

    public void SetInteractable(bool interactable)
    {
        inputHandler?.SetInteractable(interactable);
    }

    public void ResetUI()
    {
        warningActive = false;
        StopRoutine(ref timerPulseRoutine);
        StopRoutine(ref wordTypeRoutine);

        if (timerText != null)
            timerText.transform.localScale = Vector3.one;

        radialTimer?.SetRemaining(1f, 1f);
        if (submitFeedback != null) submitFeedback.gameObject.SetActive(false);

        if (scrambledWordText != null)
        {
            scrambledWordText.text = string.Empty;
            scrambledWordText.maxVisibleCharacters = int.MaxValue;
        }

        if (questionText != null)
            questionText.maxVisibleCharacters = int.MaxValue;

        if (wordCounterText != null)
            wordCounterText.transform.localScale = Vector3.one;
    }

    public void ShowPhase(GamePhase phase)
    {
        if (phaseText != null)
        {
            phaseText.text = phase == GamePhase.Phase1 ? "PHASE 1" : "PHASE 2";
            phaseText.maxVisibleCharacters = int.MaxValue;
        }

        StopRoutine(ref wordTypeRoutine);
        if (scrambledWordText != null)
        {
            scrambledWordText.text = string.Empty;
            scrambledWordText.maxVisibleCharacters = 0;
        }
    }

    public void ShowWord(WordEntry word, int index, int total)
    {
        ResolveScrambledWordReference();
        ResolveQuestionTextReference();

        if (wordCounterText != null)
        {
            wordCounterText.text = $"{index} / {total}";
            StartCoroutine(PopTransform(wordCounterText.transform, wordCounterPopScale, 0.18f));
        }

        if (scrambledWordText == null)
            return;

        StopRoutine(ref wordTypeRoutine);
        string next = word?.scrambled ?? string.Empty;
        wordTypeRoutine = StartCoroutine(AnimateWordChange(next));
    }

    public void UpdateTimer(float remaining, float duration)
    {
        if (radialTimer == null)
            EnsureRadialTimer();

        if (radialTimer != null)
            radialTimer.SetRemaining(remaining, duration);
        else if (legacyTimerBar != null)
            legacyTimerBar.fillAmount = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;

        if (timerText != null)
        {
            int seconds = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(0f, remaining)), 0, 99);
            timerText.text = seconds.ToString("00");
        }

        bool shouldWarn = remaining <= 10f && remaining > 0f;
        if (shouldWarn && !warningActive)
        {
            warningActive = true;
            timerPulseRoutine = StartCoroutine(PulseTimerScale());
        }
        else if (!shouldWarn && warningActive)
        {
            warningActive = false;
            StopRoutine(ref timerPulseRoutine);
            if (timerText != null)
                timerText.transform.localScale = Vector3.one;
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
            StartCoroutine(BumpCardScale());

        feedbackRoutine = StartCoroutine(isCorrect ? CorrectFeedbackRoutine() : WrongFeedbackRoutine());
    }

    private IEnumerator EnterGameRoutine(Action onComplete)
    {
        EnsureGamePanelVisible();

        Canvas canvas = GetCanvas();

        if (gamePanel != null)
        {
            gamePanel.transform.localScale = Vector3.one;
            gamePanel.transform.localRotation = Quaternion.identity;

            // Flash to punctuate the cut from StartPage
            if (canvas != null)
                yield return UITransitionVfx.ScreenFlash(canvas,
                    new Color(0.15f, 0.4f, 1f, 0.45f), fadeIn: 0.07f, hold: 0.02f, fadeOut: 0.22f);

            // Cascade children in from below with springy stagger
            yield return UIAnim.CascadeChildrenIn(gamePanel.transform,
                staggerDelay: 0.025f, eachDuration: 0.35f, risePixels: 90f, startScale: 0.6f,
                "UITransitionVfx", "MessagePanel", "ResultPanel");
        }
        else
        {
            yield return UITransitionVfx.SoftCut(canvas, cutDuration);
        }

        const string phase1Label = "PHASE 1";
        if (phaseText != null)
        {
            TextTypewriter.PrepareHidden(phaseText, phase1Label);
            yield return TextTypewriter.TypeIn(phaseText, phase1Label, typeCharDelay * 0.8f);
        }

        inputHandler?.BeginInputRound();

        transitionRoutine = null;
        onComplete?.Invoke();
    }

    private IEnumerator PhaseExitRoutine(Action onComplete)
    {
        EnsureGamePanelVisible();

        if (scrambledWordText != null && scrambledWordText.text.Length > 0)
            yield return TextTypewriter.Erase(scrambledWordText, eraseCharDelay * 0.85f);

        if (gamePanel != null)
        {
            gamePanel.transform.localScale = Vector3.one;
            gamePanel.transform.localRotation = Quaternion.identity;
            // Set restoreLayoutAfter to true so Phase 2 reads the correct original positions!
            yield return UIAnim.SettleChildrenOut(gamePanel.transform, 0.015f, 0.20f, 80f, 0f, true, "UITransitionVfx", "MessagePanel", "ResultPanel");
        }
        else
        {
            yield return UITransitionVfx.SoftCut(GetCanvas(), cutDuration * 0.9f);
        }

        transitionRoutine = null;
        onComplete?.Invoke();
    }

    private IEnumerator Phase2EnterRoutine(Action onComplete)
    {
        EnsureGamePanelVisible();

        Canvas canvas = GetCanvas();

        if (gamePanel != null)
        {
            gamePanel.transform.localScale = Vector3.one;
            gamePanel.transform.localRotation = Quaternion.identity;

            // Swipe from right to differentiate Phase2 entry from Phase1
            if (canvas != null)
                StartCoroutine(UITransitionVfx.CurtainSwipe(canvas,
                    new Color(0.1f, 0.3f, 0.6f, 0.8f), fromLeft: false, duration: 0.32f, bandWidth: 500f));

            yield return UIAnim.CascadeChildrenIn(gamePanel.transform,
                staggerDelay: 0.025f, eachDuration: 0.32f, risePixels: 80f, startScale: 0.65f,
                "UITransitionVfx", "MessagePanel", "ResultPanel");
        }
        else
        {
            yield return UITransitionVfx.SoftCut(canvas, cutDuration);
        }

        const string phase2Label = "PHASE 2";
        if (phaseText != null)
        {
            TextTypewriter.PrepareHidden(phaseText, phase2Label);
            yield return TextTypewriter.TypeIn(phaseText, phase2Label, typeCharDelay * 0.9f);
        }

        transitionRoutine = null;
        onComplete?.Invoke();
    }

    private void StopTransition()
    {
        if (transitionRoutine == null) return;
        StopCoroutine(transitionRoutine);
        transitionRoutine = null;
        EnsureGamePanelVisible();
    }

    private IEnumerator AnimateWordChange(string newWord)
    {
        newWord ??= string.Empty;

        // 1. Erase previous scrambled word
        if (scrambledWordText != null && scrambledWordText.text.Length > 0 &&
            scrambledWordText.maxVisibleCharacters > 0)
        {
            yield return TextTypewriter.Erase(scrambledWordText, eraseCharDelay);
        }

        // 2. Question text subtle scale-pop (draw attention to the new question slot)
        if (questionText != null)
            StartCoroutine(PopTransform(questionText.transform, 1.04f, 0.15f));

        // 3. Type in the new scrambled word
        if (scrambledWordText != null)
            yield return TextTypewriter.TypeIn(scrambledWordText, newWord, typeCharDelay);

        wordTypeRoutine = null;
    }

    /// <summary>Quick scale-pop (no layout change) — draws attention without jarring.</summary>
    private IEnumerator PopTransform(Transform t, float peak, float duration)
    {
        if (t == null) yield break;
        yield return UIAnim.ScalePulse(t, peak, duration);
    }

    private IEnumerator CorrectFeedbackRoutine()
    {
        Transform t = submitFeedback.transform;
        Vector3 baseScale = Vector3.one;
        t.localScale = Vector3.zero;
        float elapsed = 0f;
        while (elapsed < 0.25f)
        {
            elapsed += Time.deltaTime;
            t.localScale = Vector3.LerpUnclamped(Vector3.zero, baseScale, elapsed / 0.25f);
            yield return null;
        }

        t.localScale = baseScale;
        yield return new WaitForSeconds(0.15f);
        submitFeedback.gameObject.SetActive(false);
        feedbackRoutine = null;
    }

    private IEnumerator WrongFeedbackRoutine()
    {
        Transform t = submitFeedback.transform;
        Vector3 basePos = t.localPosition;
        float elapsed = 0f;
        while (elapsed < 0.25f)
        {
            elapsed += Time.deltaTime;
            float shake = Mathf.Sin(elapsed * 40f) * 8f;
            t.localPosition = basePos + new Vector3(shake, 0f, 0f);
            yield return null;
        }

        t.localPosition = basePos;
        submitFeedback.gameObject.SetActive(false);
        feedbackRoutine = null;
    }

    private IEnumerator BumpCardScale()
    {
        if (cardBackground == null) yield break;

        Transform t = cardBackground.transform;
        Vector3 baseScale = Vector3.one;
        float elapsed = 0f;
        const float duration = 0.18f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI);
            t.localScale = baseScale * (1f + p * 0.04f);
            yield return null;
        }

        t.localScale = baseScale;
    }

    private IEnumerator PulseTimerScale()
    {
        if (timerText == null) yield break;

        Transform t = timerText.transform;
        Vector3 baseScale = Vector3.one;

        while (warningActive)
        {
            float wave = (Mathf.Sin(Time.time * 7f) + 1f) * 0.5f;
            t.localScale = baseScale * (1f + wave * 0.07f);
            yield return null;
        }

        t.localScale = baseScale;
    }

    private void StopRoutine(ref Coroutine routine)
    {
        if (routine == null) return;
        StopCoroutine(routine);
        routine = null;
    }
}
