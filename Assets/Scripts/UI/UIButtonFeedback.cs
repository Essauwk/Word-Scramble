using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Press squash + click punch on any UI Button. Add automatically via UIAnim.EnsureButtonFeedback.
/// </summary>
[RequireComponent(typeof(Button))]
public class UIButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private float pressedScale = 0.92f;
    [SerializeField] private float pressDuration = 0.08f;
    [SerializeField] private bool playClickPunch = true;

    private Button button;
    private Vector3 baseScale;
    private Coroutine scaleRoutine;
    private Coroutine punchRoutine;
    private bool pointerDown;

    private void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
        button.onClick.AddListener(OnButtonClicked);
    }

    private void OnEnable()
    {
        transform.localScale = baseScale;
    }

    private void OnDisable()
    {
        pointerDown = false;
        transform.localScale = baseScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!button.interactable) return;
        pointerDown = true;
        AnimateTo(baseScale * pressedScale, pressDuration);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!pointerDown) return;
        pointerDown = false;
        AnimateTo(baseScale, pressDuration * 1.2f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!pointerDown) return;
        pointerDown = false;
        AnimateTo(baseScale, pressDuration);
    }

    private void OnButtonClicked()
    {
        if (!playClickPunch || !isActiveAndEnabled) return;

        if (punchRoutine != null)
            StopCoroutine(punchRoutine);
        punchRoutine = StartCoroutine(ClickPunchRoutine());
    }

    private IEnumerator ClickPunchRoutine()
    {
        yield return UIAnim.ButtonPunch(transform, 0.22f);
        punchRoutine = null;
    }

    private void AnimateTo(Vector3 target, float duration)
    {
        if (scaleRoutine != null)
            StopCoroutine(scaleRoutine);
        scaleRoutine = StartCoroutine(ScaleRoutine(target, duration));
    }

    private IEnumerator ScaleRoutine(Vector3 target, float duration)
    {
        Vector3 from = transform.localScale;
        if (duration <= 0f)
        {
            transform.localScale = target;
            scaleRoutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = UIAnim.EaseOutCubic(Mathf.Clamp01(elapsed / duration));
            transform.localScale = Vector3.LerpUnclamped(from, target, t);
            yield return null;
        }

        transform.localScale = target;
        scaleRoutine = null;
    }
}
