using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum GamePhase
{
    None,
    Phase1,
    Phase2
}

public class PhaseManager : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private WordManager wordManager;
    [SerializeField] private InputHandler inputHandler;

    public event Action<GamePhase> OnPhaseStarted;
    public event Action<GamePhase> OnPhaseEnded;
    public event Action<WordEntry, int, int> OnWordChanged;
    public event Action<bool> OnAnswerResult;
    public event Action<float, float> OnTimerUpdated;
    public event Action<bool> OnGameFinished;

    private GamePhase currentPhase = GamePhase.None;
    private IReadOnlyList<WordEntry> activeWords;
    private int wordIndex;
    private int correctCount;
    private float timeRemaining;
    private bool isRunning;
    private bool waitingForTransition;

    public GamePhase CurrentPhase => currentPhase;
    public float TimeRemaining => timeRemaining;
    public float PhaseDuration =>
        gameManager == null ? 60f :
        currentPhase == GamePhase.Phase1 ? gameManager.Phase1Duration : gameManager.Phase2Duration;

    private void Awake()
    {
        if (inputHandler != null)
            inputHandler.OnSubmitAttempt += ValidateAnswer;
    }

    private void OnDestroy()
    {
        if (inputHandler != null)
            inputHandler.OnSubmitAttempt -= ValidateAnswer;
    }

    public void StartGame()
    {
        wordManager.PrepareNewRound();
        BeginPhase(GamePhase.Phase1);
    }

    public void BeginPhase(GamePhase phase)
    {
        currentPhase = phase;
        wordIndex = 0;
        correctCount = 0;
        isRunning = false;
        waitingForTransition = false;

        activeWords = phase == GamePhase.Phase1 ? wordManager.Phase1Round : wordManager.Phase2Round;
        timeRemaining = gameManager == null ? 60f :
            phase == GamePhase.Phase1 ? gameManager.Phase1Duration : gameManager.Phase2Duration;

        OnPhaseStarted?.Invoke(currentPhase);
        ShowCurrentWord();
        inputHandler?.BeginInputRound();
        OnTimerUpdated?.Invoke(timeRemaining, PhaseDuration);
    }

    public void StartTimer()
    {
        if (isRunning) return;
        isRunning = true;
        StartCoroutine(TimerRoutine());
    }

    public void ContinueToPhase2()
    {
        BeginPhase(GamePhase.Phase2);
    }

    public void StopPhase()
    {
        isRunning = false;
        StopAllCoroutines();
        inputHandler?.EndInputRound();
    }

    private void ShowCurrentWord()
    {
        if (activeWords == null || activeWords.Count == 0) return;
        int clampedIndex = Mathf.Clamp(wordIndex, 0, activeWords.Count - 1);
        inputHandler?.ClearInput();
        OnWordChanged?.Invoke(activeWords[clampedIndex], clampedIndex + 1, activeWords.Count);
    }

    private void ValidateAnswer(string answer)
    {
        if (!isRunning || waitingForTransition || activeWords == null || activeWords.Count == 0) return;

        WordEntry current = activeWords[Mathf.Clamp(wordIndex, 0, activeWords.Count - 1)];
        bool isCorrect = string.Equals(answer, current.correct, StringComparison.OrdinalIgnoreCase);

        if (!isCorrect)
        {
            if (activeWords.Count == 1)
            {
                OnAnswerResult?.Invoke(false);
                inputHandler?.ClearInput();
                return;
            }

            inputHandler?.ClearInput();
            wordIndex++;
            AdvancePastCurrentWord();
            return;
        }

        OnAnswerResult?.Invoke(true);
        correctCount++;
        wordIndex++;
        AdvancePastCurrentWord();
    }

    private void AdvancePastCurrentWord()
    {
        if (wordIndex >= activeWords.Count)
        {
            // Phase 1 and Phase 2: keep timer running until time is up.
            inputHandler?.SetInteractable(false);
            inputHandler?.EndInputRound();
            return;
        }

        ShowCurrentWord();
    }

    private IEnumerator TimerRoutine()
    {
        while (isRunning && timeRemaining > 0f)
        {
            timeRemaining -= Time.deltaTime;
            OnTimerUpdated?.Invoke(timeRemaining, PhaseDuration);
            yield return null;
        }

        if (isRunning)
            EndCurrentPhase(timerExpired: true);
    }

    private void EndCurrentPhase(bool timerExpired)
    {
        isRunning = false;
        StopAllCoroutines();
        inputHandler?.EndInputRound();
        OnPhaseEnded?.Invoke(currentPhase);

        if (currentPhase == GamePhase.Phase1)
        {
            waitingForTransition = true;
            return;
        }

        bool won = activeWords != null && activeWords.Count > 0 && correctCount >= activeWords.Count;
        OnGameFinished?.Invoke(won);
    }

    public void ResumeAfterTransition()
    {
        waitingForTransition = false;
    }
}
