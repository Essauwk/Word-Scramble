using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MessageUI : MonoBehaviour
{
    [SerializeField] private GameObject messagePanel;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private CanvasGroup messageGroup;
    [SerializeField] private CanvasGroup resultGroup;
    [SerializeField] private RectTransform messageCard;
    [SerializeField] private RectTransform resultCard;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button continueButton;
    [SerializeField] private ParticleSystem confetti;

    [Header("Animation")]
    [SerializeField] private float fadeInDuration  = 0.40f;
    [SerializeField] private float fadeOutDuration = 0.32f;
    [SerializeField] private float typeCharDelay   = 0.048f;
    [SerializeField] private float cardSlideOffsetY = -60f;   // card settles up from below

    private Coroutine activeRoutine;
    private Action pendingButtonAction;

    // ─────────────────────────────────────────────────────────────
    //  Boot
    // ─────────────────────────────────────────────────────────────

    private void Awake()
    {
        ResolveReferences();

        if (continueButton != null)
        {
            // Defensive: avoid duplicate listeners across domain reload quirks.
            continueButton.onClick.RemoveListener(HandleContinueClicked);
            continueButton.onClick.AddListener(HandleContinueClicked);
            UIAnim.EnsureButtonFeedback(continueButton);
        }

        HideAll();
    }

    private void ResolveReferences()
    {
        // ResultText auto-resolve
        if (resultText == null && resultPanel != null)
        {
            foreach (TMP_Text t in resultPanel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.name == "ResultText" || t.name == "MessageText (1)" ||
                    t.name == "Text (TMP)" || t.name == "Text")
                {
                    resultText = t;
                    break;
                }
            }
        }

        // MessageCard auto-resolve (direct child of messagePanel that fills it)
        if (messageCard == null && messagePanel != null)
        {
            var mc = messagePanel.transform.Find("MessageCard");
            if (mc != null) messageCard = mc.GetComponent<RectTransform>();
        }

        // ResultCard auto-resolve
        if (resultCard == null && resultPanel != null)
        {
            var rc = resultPanel.transform.Find("ResultCard");
            if (rc != null) resultCard = rc.GetComponent<RectTransform>();
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  Public API
    // ─────────────────────────────────────────────────────────────

    public void HideAll()
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        pendingButtonAction = null;

        if (messagePanel != null)
        {
            ResetCard(messageCard);
            messagePanel.SetActive(false);
        }

        if (resultPanel != null)
        {
            ResetCard(resultCard);
            resultPanel.SetActive(false);
        }

        if (confetti != null)
            confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        SnapGroupHidden(messageGroup);
        SnapGroupHidden(resultGroup);
    }

    /// <summary>
    /// Shows MessagePanel with typewriter text, then an elastic-pop ContinueButton.
    /// onContinue fires immediately when the button is pressed (before exit anim).
    /// </summary>
    public void ShowMessageWithButton(Action onContinue,
        string overrideMessageText  = null,
        string overrideButtonLabel  = null)
    {
        if (activeRoutine != null) StopCoroutine(activeRoutine);

        if (continueButton != null)
        {
            if (!string.IsNullOrWhiteSpace(overrideButtonLabel))
            {
                var label = continueButton.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = overrideButtonLabel;
            }

            continueButton.gameObject.SetActive(true);
            // Make it clickable even if an animation gets interrupted.
            continueButton.interactable = true;
            continueButton.transform.localScale = Vector3.one;
        }

        pendingButtonAction = onContinue;
        activeRoutine = StartCoroutine(ShowMessageRoutine(overrideMessageText));
    }

    /// <summary>
    /// Shows ResultPanel with typewriter text, waits displayDuration, then fades out.
    /// </summary>
    public void ShowTimedResult(bool won, float displayDuration, Action onComplete,
        string overrideResultText = null)
    {
        if (activeRoutine != null) StopCoroutine(activeRoutine);
        if (continueButton != null) continueButton.gameObject.SetActive(false);
        activeRoutine = StartCoroutine(TimedResultRoutine(won, displayDuration, onComplete, overrideResultText));
    }

    // ─────────────────────────────────────────────────────────────
    //  MessagePanel Routine
    // ─────────────────────────────────────────────────────────────

    private IEnumerator ShowMessageRoutine(string overrideText)
    {
        if (resultPanel != null) resultPanel.SetActive(false);

        // Prepare text (hidden)
        string fullMsg = (messageText != null ? messageText.text : string.Empty);
        if (!string.IsNullOrWhiteSpace(overrideText)) fullMsg = overrideText;
        TextTypewriter.PrepareHidden(messageText, fullMsg);

        // Reset + activate panel
        ResetCard(messageCard);
        if (messageGroup != null) messageGroup.alpha = 0f;
        if (messagePanel != null) messagePanel.SetActive(true);

        // 1. Fade in the full-page background
        yield return UIAnim.FadeGroupSafe(messageGroup, 0f, 1f, fadeInDuration, interactableWhenDone: false);

        // 2. Card slides up from below with elastic spring
        if (messageCard != null)
            yield return UIAnim.RotateSlideIn(messageCard, cardSlideOffsetY, -6f, 0.88f, 0.55f);

        UIAnim.SnapGroupVisible(messageGroup, interactable: true);

        // 3. Typewriter text reveal
        if (messageText != null && fullMsg.Length > 0)
            yield return TextTypewriter.TypeIn(messageText, fullMsg, typeCharDelay);

        // 4. ContinueButton springs in after text finishes
        if (continueButton != null)
        {
            continueButton.interactable = true;
        }

        activeRoutine = null;
    }

    // ─────────────────────────────────────────────────────────────
    //  Continue Button
    // ─────────────────────────────────────────────────────────────

    private void HandleContinueClicked()
    {
        if (pendingButtonAction == null) return;

        var action = pendingButtonAction;
        pendingButtonAction = null;

        if (continueButton != null)
            continueButton.interactable = false;

        if (activeRoutine != null)
            StopCoroutine(activeRoutine);

        // Fire the game logic callback immediately so Phase2 prep starts
        action?.Invoke();
        activeRoutine = StartCoroutine(ContinueExitRoutine());
    }

    private IEnumerator ContinueExitRoutine()
    {
        if (continueButton != null)
            yield return UIAnim.ButtonPunch(continueButton.transform, 0.24f);

        // Fade out the whole page
        yield return UIAnim.FadeGroupSafe(messageGroup, 1f, 0f, fadeOutDuration, interactableWhenDone: false);

        HideAll();
        activeRoutine = null;
    }

    // ─────────────────────────────────────────────────────────────
    //  ResultPanel Routine
    // ─────────────────────────────────────────────────────────────

    private IEnumerator TimedResultRoutine(bool won, float displayDuration, Action onComplete,
        string overrideResultText)
    {
        if (messagePanel != null) messagePanel.SetActive(false);

        ResolveReferences();

        // Prepare text (hidden)
        string fullResult = (resultText != null ? resultText.text : string.Empty);
        if (!string.IsNullOrWhiteSpace(overrideResultText)) fullResult = overrideResultText;
        TextTypewriter.PrepareHidden(resultText, fullResult);

        // Reset + activate panel
        ResetCard(resultCard);
        if (resultGroup != null) resultGroup.alpha = 0f;
        if (resultPanel != null) resultPanel.SetActive(true);

        // 1. Fade in background
        yield return UIAnim.FadeGroupSafe(resultGroup, 0f, 1f, fadeInDuration, interactableWhenDone: false);

        // 2. Card slides up from below
        if (resultCard != null)
            yield return UIAnim.RotateSlideIn(resultCard, cardSlideOffsetY, 6f, 0.88f, 0.55f);

        UIAnim.SnapGroupVisible(resultGroup, interactable: true);

        // 3. Typewriter — also run a scale pulse while text is coming in
        if (resultText != null && fullResult.Length > 0)
        {
            // Scale pulse overlaps with typing for a celebratory feel
            StartCoroutine(UIAnim.ScalePulse(resultText.transform, 1.18f, 0.6f));
            yield return TextTypewriter.TypeIn(resultText, fullResult, typeCharDelay);
        }

        // 4. Confetti on win
        if (won && confetti != null)
            confetti.Play();

        // 5. Hold for configured duration
        yield return new WaitForSeconds(Mathf.Max(0f, displayDuration));

        // 6. Fade out
        if (resultCard != null)
            StartCoroutine(UIAnim.ExplodeOut(resultCard, 0.35f, 0f, 8f));

        yield return UIAnim.FadeGroupSafe(resultGroup, 1f, 0f, fadeOutDuration + 0.1f,
            interactableWhenDone: false);

        HideAll();
        onComplete?.Invoke();
        activeRoutine = null;
    }

    // ─────────────────────────────────────────────────────────────
    //  Helpers
    // ─────────────────────────────────────────────────────────────

    private static void ResetCard(RectTransform card)
    {
        if (card == null) return;
        card.localScale    = Vector3.one;
        card.localRotation = Quaternion.identity;
    }

    private static void SnapGroupHidden(CanvasGroup group)
    {
        if (group == null) return;
        group.alpha          = 0f;
        group.blocksRaycasts = false;
        group.interactable   = false;
    }
}
