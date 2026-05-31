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
        isRunning = true;
        waitingForTransition = false;

        activeWords = phase == GamePhase.Phase1 ? wordManager.Phase1Round : wordManager.Phase2Round;
        timeRemaining = gameManager == null ? 60f :
            phase == GamePhase.Phase1 ? gameManager.Phase1Duration : gameManager.Phase2Duration;

        OnPhaseStarted?.Invoke(currentPhase);
        ShowCurrentWord();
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
    }

    private void ShowCurrentWord()
    {
        if (activeWords == null || activeWords.Count == 0) return;
        int clampedIndex = Mathf.Clamp(wordIndex, 0, activeWords.Count - 1);
        OnWordChanged?.Invoke(activeWords[clampedIndex], clampedIndex + 1, activeWords.Count);
        inputHandler?.ClearInput();
    }

    private void ValidateAnswer(string answer)
    {
        if (!isRunning || waitingForTransition || activeWords == null || activeWords.Count == 0) return;

        WordEntry current = activeWords[Mathf.Clamp(wordIndex, 0, activeWords.Count - 1)];
        bool isCorrect = string.Equals(answer, current.correct, StringComparison.OrdinalIgnoreCase);

        OnAnswerResult?.Invoke(isCorrect);

        if (!isCorrect)
        {
            inputHandler?.ClearInput();
            return;
        }

        correctCount++;
        wordIndex++;

        if (wordIndex >= activeWords.Count)
        {
            EndCurrentPhase(allWordsCompleted: true);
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
            EndCurrentPhase(allWordsCompleted: false);
    }

    private void EndCurrentPhase(bool allWordsCompleted)
    {
        isRunning = false;
        StopAllCoroutines();
        OnPhaseEnded?.Invoke(currentPhase);

        if (currentPhase == GamePhase.Phase1)
        {
            waitingForTransition = true;
            return;
        }

        bool won = allWordsCompleted && correctCount >= activeWords.Count;
        OnGameFinished?.Invoke(won);
    }

    public void ResumeAfterTransition()
    {
        waitingForTransition = false;
    }
}
