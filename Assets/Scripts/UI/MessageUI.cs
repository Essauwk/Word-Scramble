using System;
using System.Collections;
using UnityEngine;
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
    [SerializeField] private ParticleSystem confetti;

    private Coroutine activeRoutine;

    private void Awake()
    {
        HideAll();
    }

    public void HideAll()
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        if (messagePanel != null) messagePanel.SetActive(false);
        if (resultPanel != null) resultPanel.SetActive(false);
        if (confetti != null) confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void ShowTimedMessage(string text, float displayDuration, Action onComplete)
    {
        if (activeRoutine != null) StopCoroutine(activeRoutine);
        activeRoutine = StartCoroutine(TimedMessageRoutine(
            text, displayDuration, onComplete,
            messagePanel, messageCard, messageGroup, messageText, false));
    }

    public void ShowTimedResult(string text, bool won, float displayDuration, Action onComplete)
    {
        if (activeRoutine != null) StopCoroutine(activeRoutine);
        activeRoutine = StartCoroutine(TimedMessageRoutine(
            text, displayDuration, onComplete,
            resultPanel, resultCard, resultGroup, resultText, won));
    }

    private IEnumerator TimedMessageRoutine(
        string text, float displayDuration, Action onComplete,
        GameObject panel, RectTransform card, CanvasGroup group, TMP_Text label, bool playConfetti)
    {
        if (messagePanel != null) messagePanel.SetActive(panel == messagePanel);
        if (resultPanel != null) resultPanel.SetActive(panel == resultPanel);

        if (label != null) label.text = text;

        yield return AnimateCard(card, group);

        if (playConfetti && confetti != null)
            confetti.Play();

        yield return new WaitForSeconds(Mathf.Max(0f, displayDuration));

        HideAll();
        onComplete?.Invoke();
        activeRoutine = null;
    }

    private IEnumerator AnimateCard(RectTransform card, CanvasGroup group)
    {
        if (card == null) yield break;

        if (group != null) group.alpha = 0f;
        card.localScale = Vector3.zero;

        float elapsed = 0f;
        const float duration = 0.5f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float eased = BounceEaseOut(t);
            card.localScale = Vector3.one * eased;
            if (group != null) group.alpha = t;
            yield return null;
        }

        card.localScale = Vector3.one;
        if (group != null) group.alpha = 1f;
    }

    private static float BounceEaseOut(float t)
    {
        if (t < 1f / 2.75f) return 7.5625f * t * t;
        if (t < 2f / 2.75f) { t -= 1.5f / 2.75f; return 7.5625f * t * t + 0.75f; }
        if (t < 2.5f / 2.75f) { t -= 2.25f / 2.75f; return 7.5625f * t * t + 0.9375f; }
        t -= 2.625f / 2.75f;
        return 7.5625f * t * t + 0.984375f;
    }
}
