using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Start page UI. Logo fades on RawImage alpha only; panel animates on enter/exit transitions.
/// </summary>
public class StartPageUI : MonoBehaviour
{
    [FormerlySerializedAs("canvasGroup")]
    [HideInInspector]
    [SerializeField] private CanvasGroup legacyPanelGroup;

    [SerializeField] private RawImage logoImage;
    [SerializeField] private Texture logoTexture;
    [SerializeField] private Button startButton;
    [SerializeField] private ScreenSaverManager manager;

    [Header("Logo fade — logo RawImage only")]
    [SerializeField] private float fadeInDuration = 0.85f;
    [SerializeField] private float visibleDuration = 1.2f;
    [SerializeField] private float fadeOutDuration = 0.85f;
    [SerializeField] private float pauseDuration = 0.25f;
    [SerializeField] private float logoMinAlpha;
    [SerializeField] private float logoMaxAlpha = 1f;

    [Header("Transitions")]
    [SerializeField] private float exitDuration = 0.55f;
    [SerializeField] private float cutDuration = 0.28f;

    public event Action OnStartClicked;

    private CanvasGroup panelGroup;
    private Coroutine logoRoutine;
    private Coroutine transitionRoutine;
    private bool isExiting;
    private Canvas rootCanvas;

    private Canvas GetCanvas()
    {
        if (rootCanvas == null)
            rootCanvas = GetComponentInParent<Canvas>();
        return rootCanvas;
    }

    private void Awake()
    {
        panelGroup = GetComponent<CanvasGroup>();
        BindLogoImage();
        KeepPanelFullyVisible();

        if (startButton != null)
        {
            startButton.onClick.AddListener(HandleStartClicked);
            UIAnim.EnsureButtonFeedback(startButton);
        }
    }

    private void OnEnable()
    {
        KeepPanelFullyVisible();
        if (!isExiting && gameObject.activeInHierarchy)
            RestartLogoLoop();
    }

    private void OnDisable()
    {
        StopLogoLoop();
    }

    public void Show(bool animate = true)
    {
        isExiting = false;
        gameObject.SetActive(true);
        KeepPanelFullyVisible();

        if (panelGroup != null)
            panelGroup.blocksRaycasts = true;

        if (startButton != null)
        {
            startButton.gameObject.SetActive(true);
            startButton.interactable = true;
        }

        BindLogoImage();
        SetLogoAlpha(logoMinAlpha);

        if (animate)
            PlayEnterTransition();
        else
            RestartLogoLoop();
    }

    public void Hide()
    {
        StopLogoLoop();
        StopTransition();

        if (panelGroup != null)
            panelGroup.blocksRaycasts = false;

        ResetPanelTransform();
        gameObject.SetActive(false);
    }

    public void PlayExitTransition(Action onComplete)
    {
        if (isExiting)
        {
            onComplete?.Invoke();
            return;
        }

        StopTransition();
        transitionRoutine = StartCoroutine(ExitRoutine(onComplete));
    }

    public void NotifyActivity()
    {
        manager?.ResetStartPageIdleTimer();
    }

    private IEnumerator ExitRoutine(Action onComplete)
    {
        isExiting = true;
        StopLogoLoop();

        if (startButton != null)
            startButton.interactable = false;

        if (panelGroup != null)
            panelGroup.blocksRaycasts = false;

        // 1. Button punch feedback
        if (startButton != null)
            yield return UIAnim.ButtonPunch(startButton.transform, 0.22f);

        // 2. Logo burst fade-out simultaneously with curtain swipe
        Canvas canvas = GetCanvas();
        if (canvas != null)
        {
            // Curtain swipe from left (runs async)
            var curtainRoutine = StartCoroutine(
                UITransitionVfx.CurtainSwipe(canvas, new Color(0.08f, 0.15f, 0.35f, 0.9f),
                    fromLeft: true, duration: 0.38f, bandWidth: 600f));

            // Simultaneously: scale-pop the whole panel down
            yield return UIAnim.ExplodeOut(transform, 0.32f, 0f, 8f);

            // Brief white flash to punctuate the cut
            yield return UITransitionVfx.ScreenFlash(canvas, new Color(1f, 1f, 1f, 0.55f),
                fadeIn: 0.06f, hold: 0.03f, fadeOut: 0.18f);
        }
        else
        {
            yield return UIAnim.ExplodeOut(transform, 0.45f, 0f, 10f);
        }

        isExiting = false;
        transitionRoutine = null;
        onComplete?.Invoke();
    }

    private IEnumerator LogoExitBurst(float duration)
    {
        if (logoImage == null)
            yield break;

        float fromA = logoImage.color.a;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = UIAnim.EaseOutCubic(Mathf.Clamp01(elapsed / duration));
            SetLogoAlpha(Mathf.Lerp(fromA, 0f, p));
            yield return null;
        }

        SetLogoAlpha(0f);
    }

    private void PlayEnterTransition()
    {
        StopTransition();
        transitionRoutine = StartCoroutine(EnterRoutine());
    }

    private IEnumerator EnterRoutine()
    {
        StopLogoLoop();
        ResetPanelTransform();
        KeepPanelFullyVisible();

        if (panelGroup != null)
            panelGroup.blocksRaycasts = true;

        BindLogoImage();
        SetLogoAlpha(logoMinAlpha);

        yield return UIAnim.ElasticPopIn(transform, 0.65f, 0.2f);

        RestartLogoLoop();
        transitionRoutine = null;
    }

    private void BindLogoImage()
    {
        if (logoImage != null && logoImage.transform.IsChildOf(transform) && logoImage.transform != transform)
        {
            PrepareLogoGraphic();
            return;
        }

        logoImage = null;

        Transform logoTransform = transform.Find("logo");
        if (logoTransform == null)
            logoTransform = transform.Find("LogoImage");

        if (logoTransform != null)
            logoImage = logoTransform.GetComponent<RawImage>();

        if (logoImage == null)
        {
            foreach (RawImage raw in GetComponentsInChildren<RawImage>(true))
            {
                if (raw.transform.parent != transform)
                    continue;

                if (raw.name == "logo" || raw.name == "LogoImage")
                {
                    logoImage = raw;
                    break;
                }
            }
        }

        PrepareLogoGraphic();
    }

    private void PrepareLogoGraphic()
    {
        if (logoImage == null) return;

        if (logoTexture != null)
            logoImage.texture = logoTexture;

        logoImage.raycastTarget = false;

        var logoCanvasGroup = logoImage.GetComponent<CanvasGroup>();
        if (logoCanvasGroup != null)
        {
            logoCanvasGroup.alpha = 1f;
            logoCanvasGroup.interactable = false;
            logoCanvasGroup.blocksRaycasts = false;
        }

        if (logoImage.texture is Texture2D tex2d && tex2d.height > 0)
        {
            var fitter = logoImage.transform.parent?.GetComponent<AspectRatioFitter>();
            if (fitter != null)
                fitter.aspectRatio = (float)tex2d.width / tex2d.height;
        }
    }

    private void KeepPanelFullyVisible()
    {
        if (panelGroup == null)
            panelGroup = GetComponent<CanvasGroup>();

        if (panelGroup != null && !isExiting)
            panelGroup.alpha = 1f;
    }

    private void HandleStartClicked()
    {
        if (isExiting) return;
        NotifyActivity();
        OnStartClicked?.Invoke();
        manager?.NotifyStartPressed();
    }

    private void RestartLogoLoop()
    {
        StopLogoLoop();
        BindLogoImage();
        if (logoImage == null || isExiting)
            return;

        KeepPanelFullyVisible();
        logoRoutine = StartCoroutine(LogoFadeLoop());
    }

    private void StopLogoLoop()
    {
        if (logoRoutine == null) return;
        StopCoroutine(logoRoutine);
        logoRoutine = null;
    }

    private void StopTransition()
    {
        if (transitionRoutine == null) return;
        StopCoroutine(transitionRoutine);
        transitionRoutine = null;
        ResetPanelTransform();
        KeepPanelFullyVisible();
    }

    private void ResetPanelTransform()
    {
        transform.localScale = Vector3.one;
        transform.localRotation = Quaternion.identity;
        KeepPanelFullyVisible();
    }

    private IEnumerator LogoFadeLoop()
    {
        while (!isExiting && logoImage != null)
        {
            KeepPanelFullyVisible();

            yield return FadeLogo(logoMinAlpha, logoMaxAlpha, fadeInDuration);
            if (isExiting) yield break;

            yield return new WaitForSeconds(visibleDuration);
            if (isExiting) yield break;

            yield return FadeLogo(logoMaxAlpha, logoMinAlpha, fadeOutDuration);
            if (isExiting) yield break;

            yield return new WaitForSeconds(pauseDuration);
        }
    }

    private IEnumerator FadeLogo(float from, float to, float duration)
    {
        float elapsed = 0f;
        float dur = Mathf.Max(0.05f, duration);
        SetLogoAlpha(from);

        while (elapsed < dur)
        {
            if (isExiting) yield break;

            KeepPanelFullyVisible();
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / dur);
            SetLogoAlpha(Mathf.Lerp(from, to, t));
            yield return null;
        }

        SetLogoAlpha(to);
    }

    private void SetLogoAlpha(float alpha)
    {
        if (logoImage == null) return;

        Color c = logoImage.color;
        c.a = Mathf.Clamp01(alpha);
        logoImage.color = c;
    }
}
