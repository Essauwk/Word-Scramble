using System.Collections;
using UnityEngine;

public enum GameState
{
    ScreenSaver,
    Game,
    Transition,
    Result
}

public class GameManager : MonoBehaviour
{
    [Header("Phase 1")]
    [Min(1)] [SerializeField] private int phase1WordCount = 5;
    [SerializeField] private float phase1Duration = 60f;
    [TextArea] [SerializeField] private string phase1Message = "";
    [SerializeField] private float phase1MessageDuration = 3f;

    [Header("Phase 2")]
    [Min(1)] [SerializeField] private int phase2WordCount = 5;
    [SerializeField] private float phase2Duration = 30f;
    [TextArea] [SerializeField] private string winMessage = "Amazing! You nailed it!";
    [TextArea] [SerializeField] private string loseMessage = "So close! Try again!";
    [SerializeField] private float resultMessageDuration = 4f;

    [Header("Transition")]
    [TextArea] [SerializeField] private string transitionMessage = "Get Ready for Round 2!";
    [SerializeField] private float transitionMessageDuration = 3f;

    [Header("Screen Saver")]
    [SerializeField] private float idleTimeout = 30f;

    [Header("JSON Sync (Read Only)")]
    [SerializeField] private int phase1AvailableWords;
    [SerializeField] private int phase2AvailableWords;

    [Header("References")]
    [SerializeField] private PhaseManager phaseManager;
    [SerializeField] private ScreenSaverManager screenSaverManager;
    [SerializeField] private VideoManager videoManager;
    [SerializeField] private GameUI gameUI;
    [SerializeField] private MessageUI messageUI;

    public int Phase1WordCount => phase1WordCount;
    public int Phase2WordCount => phase2WordCount;
    public float Phase1Duration => phase1Duration;
    public float Phase2Duration => phase2Duration;
    public string Phase1Message => phase1Message;
    public string TransitionMessage => transitionMessage;
    public string WinMessage => winMessage;
    public string LoseMessage => loseMessage;
    public float IdleTimeout => idleTimeout;
    public int Phase1AvailableWords => phase1AvailableWords;
    public int Phase2AvailableWords => phase2AvailableWords;

    private GameState currentState = GameState.ScreenSaver;
    private bool gameStarted;
    private Coroutine messageSequenceRoutine;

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
            screenSaverManager.OnDismissed += HandleScreenSaverDismissed;
    }

    private void Start()
    {
        EnterScreenSaver();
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
            screenSaverManager.OnDismissed -= HandleScreenSaverDismissed;
    }

    private void EnterScreenSaver()
    {
        StopMessageSequence();

        currentState = GameState.ScreenSaver;
        gameStarted = false;
        phaseManager?.StopPhase();
        videoManager?.StopVideos();
        gameUI?.SetVisible(false);
        messageUI?.HideAll();
        screenSaverManager?.ShowScreenSaver();
    }

    private void HandleScreenSaverDismissed()
    {
        if (gameStarted) return;
        gameStarted = true;
        screenSaverManager?.HideScreenSaver();
        videoManager?.PlayVideos();
        StartGame();
    }

    private void StartGame()
    {
        currentState = GameState.Game;
        gameUI?.SetVisible(true);
        messageUI?.HideAll();
        phaseManager?.StartGame();
    }

    private void HandlePhaseStarted(GamePhase phase)
    {
        gameUI?.ShowPhase(phase);
    }

    private void HandlePhaseEnded(GamePhase phase)
    {
        if (phase != GamePhase.Phase1) return;

        currentState = GameState.Transition;
        gameUI?.PlayPhaseExitAnimation();
        messageSequenceRoutine = StartCoroutine(RunPhaseTransitionMessages());
    }

    private IEnumerator RunPhaseTransitionMessages()
    {
        if (!string.IsNullOrWhiteSpace(phase1Message))
        {
            bool done = false;
            messageUI.ShowTimedMessage(phase1Message, phase1MessageDuration, () => done = true);
            yield return new WaitUntil(() => done);
        }

        if (!string.IsNullOrWhiteSpace(transitionMessage))
        {
            bool done = false;
            messageUI.ShowTimedMessage(transitionMessage, transitionMessageDuration, () => done = true);
            yield return new WaitUntil(() => done);
        }

        ProceedToPhase2();
        messageSequenceRoutine = null;
    }

    private void ProceedToPhase2()
    {
        currentState = GameState.Game;
        messageUI?.HideAll();
        phaseManager?.ResumeAfterTransition();
        phaseManager?.ContinueToPhase2();
    }

    private void HandleGameFinished(bool won)
    {
        messageSequenceRoutine = StartCoroutine(RunResultMessage(won));
    }

    private IEnumerator RunResultMessage(bool won)
    {
        currentState = GameState.Result;
        gameUI?.SetInteractable(false);
        screenSaverManager?.ResetIdleTimer();

        string message = won ? winMessage : loseMessage;
        bool done = false;
        messageUI.ShowTimedResult(message, won, resultMessageDuration, () => done = true);
        yield return new WaitUntil(() => done);

        RestartGame();
        messageSequenceRoutine = null;
    }

    private void RestartGame()
    {
        messageUI?.HideAll();
        gameUI?.SetInteractable(true);
        gameUI?.ResetUI();
        screenSaverManager?.ResetIdleTimer();
        StartGame();
    }

    private void HandleWordChanged(WordEntry word, int index, int total)
    {
        gameUI?.ShowWord(word, index, total);
    }

    private void HandleAnswerResult(bool isCorrect)
    {
        gameUI?.ShowAnswerFeedback(isCorrect);
    }

    private void HandleTimerUpdated(float remaining, float duration)
    {
        gameUI?.UpdateTimer(remaining, duration);
    }

    public void OnIdleTimeout()
    {
        if (currentState == GameState.ScreenSaver) return;
        EnterScreenSaver();
    }

    private void StopMessageSequence()
    {
        if (messageSequenceRoutine == null) return;
        StopCoroutine(messageSequenceRoutine);
        messageSequenceRoutine = null;
    }
}
