using System;
using UnityEngine;

public class ScreenSaverManager : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private StartPageUI startPage;
    [SerializeField] private ScreenSaverUI display2ScreenSaver;
    [SerializeField] private VideoManager videoManager;

    public event Action OnGameStartRequested;

    private float startPageIdleTimer;
    private bool onStartPage;
    private bool display2SaverActive;
    private bool startTransitionRunning;

    private void Update()
    {
        if (!onStartPage || startTransitionRunning) return;

        startPageIdleTimer += Time.deltaTime;
        if (gameManager != null && startPageIdleTimer >= gameManager.StartPageIdleTimeout)
            ShowDisplay2ScreenSaver();
    }

    public void ShowStartPage()
    {
        onStartPage = true;
        startTransitionRunning = false;
        display2SaverActive = false;
        startPageIdleTimer = 0f;

        startPage?.Show(true);
        videoManager?.ShowDisplay2ScreenSaver(true);
        display2ScreenSaver?.Show(true);
    }

    public void HideStartPage()
    {
        onStartPage = false;
        startTransitionRunning = false;
        startPage?.Hide();
    }

    public void ShowDisplay2ScreenSaver()
    {
        if (display2SaverActive) return;
        display2SaverActive = true;
        videoManager?.ShowDisplay2ScreenSaver(true);
        display2ScreenSaver?.Show(true);
    }

    public void HideDisplay2ScreenSaver()
    {
        display2SaverActive = false;
        display2ScreenSaver?.Hide();
    }

    public void ResetStartPageIdleTimer()
    {
        startPageIdleTimer = 0f;
        if (display2SaverActive && onStartPage)
        {
            display2SaverActive = false;
            display2ScreenSaver?.Hide();
        }
    }

    public void ResetIdleTimer()
    {
        ResetStartPageIdleTimer();
    }

    public void NotifyStartPressed()
    {
        if (!onStartPage || startTransitionRunning) return;

        startTransitionRunning = true;
        onStartPage = false;
        HideDisplay2ScreenSaver();

        // Open game under start page immediately — avoids black frame
        OnGameStartRequested?.Invoke();

        if (startPage != null)
        {
            startPage.PlayExitTransition(() =>
            {
                startTransitionRunning = false;
                startPage.Hide();
            });
            return;
        }

        startTransitionRunning = false;
    }
}
