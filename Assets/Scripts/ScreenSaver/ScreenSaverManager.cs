using System;
using System.Collections;
using UnityEngine;

public class ScreenSaverManager : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private ScreenSaverUI[] screenSaverPanels;

    public event Action OnDismissed;

    private float idleTimer;
    private bool isVisible = true;
    private bool awaitingDismiss;

    private void Update()
    {
        if (isVisible || !awaitingDismiss) return;

        idleTimer += Time.deltaTime;
        if (gameManager != null && idleTimer >= gameManager.IdleTimeout)
            gameManager?.OnIdleTimeout();
    }

    public void ShowScreenSaver()
    {
        isVisible = true;
        awaitingDismiss = false;
        idleTimer = 0f;

        if (screenSaverPanels == null) return;
        foreach (ScreenSaverUI panel in screenSaverPanels)
        {
            if (panel != null) panel.Show(true);
        }
    }

    public void HideScreenSaver()
    {
        if (!isVisible) return;
        isVisible = false;
        awaitingDismiss = true;
        idleTimer = 0f;

        if (screenSaverPanels == null) return;
        foreach (ScreenSaverUI panel in screenSaverPanels)
        {
            if (panel != null) panel.Hide();
        }
    }

    public void ResetIdleTimer()
    {
        idleTimer = 0f;
    }

    public void NotifyTapped()
    {
        if (!isVisible) return;
        OnDismissed?.Invoke();
    }
}
