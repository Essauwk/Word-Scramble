using System.Collections;
using UnityEngine;

public enum GameState
{
    StartPage,
    Game,
    Transition,
    Result
}

public class GameManager : MonoBehaviour
{
    [Header("Phase 1")]
    [Min(1)] [SerializeField] private int phase1WordCount = 5;
    [SerializeField] private float phase1Duration = 60f;

    [Header("Phase 2")]
    [Min(1)] [SerializeField] private int phase2WordCount = 5;
    [SerializeField] private float phase2Duration = 30f;

    [Header("End Game (after Round 2)")]
    [Tooltip("How long ResultPanel stays visible before Display 2 burn + return to Start Page.")]
    [SerializeField] private float resultMessageDuration = 4f;

    [Header("Start Page")]
    [SerializeField] private float startPageIdleTimeout = 30f;

    [Header("In-Game Idle")]
    [SerializeField] private float idleTimeout = 30f;

    [Header("JSON Sync (Read Only)")]
    [SerializeField] private int phase1AvailableWords;
    [SerializeField] private int phase2AvailableWords;

    [Header("References")]
    [SerializeField] private PhaseManager phaseManager;
    [SerializeField] private ScreenSaverManager screenSaverManager;
    [SerializeField] private VideoManager videoManager;
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private GameUI gameUI;
    [SerializeField] private MessageUI messageUI;

    public int Phase1WordCount => phase1WordCount;
    public int Phase2WordCount => phase2WordCount;
    public float Phase1Duration => phase1Duration;
    public float Phase2Duration => phase2Duration;
    public float ResultMessageDuration => resultMessageDuration;
    public float StartPageIdleTimeout => startPageIdleTimeout;
    public float IdleTimeout => idleTimeout;

    private GameState currentState = GameState.StartPage;
    private Coroutine messageSequenceRoutine;
    private float inGameIdleTimer;

    public GameState CurrentState => currentState;

    public void SyncWordCountsFromDatabase(WordsDatabase database)
    {
        if (database == null) return;

        phase1AvailableWords = database.phase1?.words?.Count ?? 0;
        phase2AvailableWords = database.phase2?.words?.Count ?? 0;

        phase1WordCount = Mathf.Clamp(phase1WordCount, 1, Mathf.Max(1, phase1AvailableWords));
        phase2WordCount = Mathf.Clamp(phase2WordCount, 1, Mathf.Max(1, phase2AvailableWords));
    }

    private void Awake()
    {
        if (audioManager == null)
            audioManager = FindFirstObjectByType<AudioManager>(FindObjectsInactive.Include);

        if (phaseManager != null)
        {
            phaseManager.OnPhaseStarted += HandlePhaseStarted;
            phaseManager.OnPhaseEnded += HandlePhaseEnded;
            phaseManager.OnWordChanged += HandleWordChanged;
            phaseManager.OnAnswerResult += HandleAnswerResult;
            phaseManager.OnTimerUpdated += HandleTimerUpdated;
            phaseManager.OnGameFinished += HandleGameFinished;
        }

        if (screenSaverManager != null)
            screenSaverManager.OnGameStartRequested += HandleGameStartRequested;
    }

    private void Start()
    {
        EnterStartPage();
    }

    private void Update()
    {
        if (currentState == GameState.StartPage || currentState == GameState.Transition || currentState == GameState.Result)
            return;

        inGameIdleTimer += Time.deltaTime;
        if (inGameIdleTimer >= idleTimeout)
            EnterStartPage();
    }

    private void OnDestroy()
    {
        if (phaseManager != null)
        {
            phaseManager.OnPhaseStarted -= HandlePhaseStarted;
            phaseManager.OnPhaseEnded -= HandlePhaseEnded;
            phaseManager.OnWordChanged -= HandleWordChanged;
            phaseManager.OnAnswerResult -= HandleAnswerResult;
            phaseManager.OnTimerUpdated -= HandleTimerUpdated;
            phaseManager.OnGameFinished -= HandleGameFinished;
        }

        if (screenSaverManager != null)
            screenSaverManager.OnGameStartRequested -= HandleGameStartRequested;
    }

    private void EnterStartPage()
    {
        StopMessageSequence();

        currentState = GameState.StartPage;
        inGameIdleTimer = 0f;
        phaseManager?.StopPhase();
        videoManager?.StopVideos();
        audioManager?.StopAll();
        gameUI?.SetVisible(false);
        messageUI?.HideAll();
        screenSaverManager?.ShowStartPage();
    }

    private void HandleGameStartRequested()
    {
        if (currentState != GameState.StartPage) return;

        currentState = GameState.Game;
        inGameIdleTimer = 0f;
        videoManager?.PlayPhase1Videos();
        audioManager?.PlayPhase1();
        messageUI?.HideAll();
        gameUI?.EnsureGamePanelVisible();
        phaseManager?.StartGame();
        gameUI?.ShowWithEnterTransition(() =>
        {
            phaseManager?.StartTimer();
        });
    }

    private void HandlePhaseStarted(GamePhase phase)
    {
        ResetInGameIdle();
        gameUI?.SetInteractable(true);
        gameUI?.ShowPhase(phase);

        if (phase == GamePhase.Phase1)
            videoManager?.PreparePhase2InBackground();
    }

    private void HandlePhaseEnded(GamePhase phase)
    {
        if (phase != GamePhase.Phase1) return;

        currentState = GameState.Transition;
        gameUI?.EnsureGamePanelVisible();
        gameUI?.SetInteractable(false);

        gameUI?.PlayPhaseExitAnimation(() =>
        {
            messageUI?.ShowMessageWithButton(OnPhase1ContinuePressed);
        });
    }

    private void OnPhase1ContinuePressed()
    {
        gameUI?.PlayPhase2EnterAnimation(() =>
        {
            ProceedToPhase2();
            videoManager?.TransitionToPhase2(null);
        });
    }

    private void ProceedToPhase2()
    {
        currentState = GameState.Game;
        gameUI?.EnsureGamePanelVisible();
        gameUI?.SetInteractable(true);
        phaseManager?.ResumeAfterTransition();
        phaseManager?.ContinueToPhase2();
        phaseManager?.StartTimer();
        audioManager?.PlayPhase2();
    }

    private void HandleGameFinished(bool won)
    {
        messageSequenceRoutine = StartCoroutine(RunEndGameSequence(won));
    }

    private IEnumerator RunEndGameSequence(bool won)
    {
        currentState = GameState.Result;
        gameUI?.EnsureGamePanelVisible();
        gameUI?.SetInteractable(false);
        ResetInGameIdle();

        bool phaseExitDone = false;
        gameUI?.PlayPhaseExitAnimation(() => phaseExitDone = true);
        yield return new WaitUntil(() => phaseExitDone);

        bool resultDone = false;
        messageUI?.ShowTimedResult(won, resultMessageDuration, () => resultDone = true);
        yield return new WaitUntil(() => resultDone);

        messageUI?.HideAll();
        gameUI?.SetVisible(false);

        bool display2Done = false;
        videoManager?.TransitionToStartPage(() => display2Done = true);
        if (videoManager != null)
            yield return new WaitUntil(() => display2Done);

        EnterStartPage();
        messageSequenceRoutine = null;
    }

    private void HandleWordChanged(WordEntry word, int index, int total)
    {
        ResetInGameIdle();
        gameUI?.ShowWord(word, index, total);
    }

    private void HandleAnswerResult(bool isCorrect)
    {
        ResetInGameIdle();
        gameUI?.ShowAnswerFeedback(isCorrect);
    }

    private void HandleTimerUpdated(float remaining, float duration)
    {
        gameUI?.UpdateTimer(remaining, duration);
    }

    public void OnIdleTimeout()
    {
        EnterStartPage();
    }

    private void ResetInGameIdle()
    {
        inGameIdleTimer = 0f;
        screenSaverManager?.ResetIdleTimer();
    }

    private void StopMessageSequence()
    {
        if (messageSequenceRoutine == null) return;
        StopCoroutine(messageSequenceRoutine);
        messageSequenceRoutine = null;
    }
}
