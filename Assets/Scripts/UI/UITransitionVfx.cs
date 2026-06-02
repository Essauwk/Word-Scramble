using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Transitions that never move layout or recolor branded UI.
/// Overlays use alpha only; motion uses scale on dedicated targets.
/// </summary>
public static class UITransitionVfx
{
    private const string FlashObjectName = "TransitionFlash";
    private const string CurtainObjectName = "TransitionCurtain";

    /// <summary>Neutral dip to black (alpha only) — no hue changes on game UI.</summary>
    public static IEnumerator SoftCut(Canvas canvas, float duration = 0.32f, float peakAlpha = 0.88f)
    {
        if (canvas == null || duration <= 0f)
            yield break;

        Image overlay = GetOrCreateFlash(canvas);
        overlay.color = Color.black;
        overlay.raycastTarget = false;
        overlay.gameObject.SetActive(true);
        overlay.transform.SetAsLastSibling();

        float half = duration * 0.5f;
        yield return FadeImage(overlay, 0f, peakAlpha, half);
        yield return FadeImage(overlay, peakAlpha, 0f, half);
        overlay.gameObject.SetActive(false);
    }

    /// <summary>Full-screen band sweeps across — motion on overlay only, layout untouched.</summary>
    public static IEnumerator CurtainSwipe(
        Canvas canvas,
        Color color,
        bool fromLeft = true,
        float duration = 0.42f,
        float bandWidth = 520f)
    {
        if (canvas == null || duration <= 0f)
            yield break;

        Image band = GetOrCreateCurtain(canvas);
        RectTransform rt = band.rectTransform;
        band.color = color;
        band.raycastTarget = false;
        band.gameObject.SetActive(true);
        band.transform.SetAsLastSibling();

        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(bandWidth, 0f);
        rt.anchoredPosition = Vector2.zero;

        float travel = Mathf.Max(2200f, ((RectTransform)canvas.transform).rect.width + bandWidth * 2f);
        Vector2 start = fromLeft ? new Vector2(-travel, 0f) : new Vector2(travel, 0f);
        Vector2 end = fromLeft ? new Vector2(travel, 0f) : new Vector2(-travel, 0f);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = EaseInOutCubic(Mathf.Clamp01(elapsed / duration));
            rt.anchoredPosition = Vector2.LerpUnclamped(start, end, t);
            yield return null;
        }

        band.gameObject.SetActive(false);
        rt.anchoredPosition = Vector2.zero;
    }

    public static IEnumerator ScreenFlash(
        Canvas canvas,
        Color color,
        float fadeIn = 0.1f,
        float hold = 0.04f,
        float fadeOut = 0.22f)
    {
        if (canvas == null)
            yield break;

        Image flash = GetOrCreateFlash(canvas);
        if (flash == null)
            yield break;

        flash.color = new Color(color.r, color.g, color.b, 0f);
        flash.gameObject.SetActive(true);
        flash.transform.SetAsLastSibling();

        yield return FadeImage(flash, 0f, color.a, fadeIn);

        if (hold > 0f)
            yield return new WaitForSeconds(hold);

        yield return FadeImage(flash, flash.color.a, 0f, fadeOut);
        flash.gameObject.SetActive(false);
    }

    public static IEnumerator ScreenFlashDouble(
        Canvas canvas,
        Color first,
        Color second,
        float fadeIn = 0.08f,
        float hold = 0.03f,
        float fadeOut = 0.18f,
        float gap = 0.05f)
    {
        yield return ScreenFlash(canvas, first, fadeIn, hold, fadeOut);
        if (gap > 0f)
            yield return new WaitForSeconds(gap);
        yield return ScreenFlash(canvas, second, fadeIn * 0.85f, hold * 0.8f, fadeOut * 1.1f);
    }

    public static IEnumerator TextRevealWave(TMPro.TMP_Text label, Color waveColor, float duration)
    {
        if (label == null || duration <= 0f)
            yield break;

        Color baseColor = label.color;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float wave = (Mathf.Sin(elapsed / duration * Mathf.PI * 4f) + 1f) * 0.5f;
            label.color = Color.Lerp(baseColor, waveColor, wave * 0.85f);
            yield return null;
        }

        label.color = baseColor;
    }

    public static IEnumerator ImageColorPulse(Image image, Color highlight, float duration)
    {
        if (image == null || duration <= 0f)
            yield break;

        Color baseColor = image.color;
        float half = duration * 0.5f;
        float elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = UIAnim.EaseOutCubic(Mathf.Clamp01(elapsed / half));
            image.color = Color.Lerp(baseColor, highlight, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = UIAnim.EaseOutCubic(Mathf.Clamp01(elapsed / half));
            image.color = Color.Lerp(highlight, baseColor, t);
            yield return null;
        }

        image.color = baseColor;
    }

    /// <summary>Horizontal wipe on an Image fill — layout stays fixed.</summary>
    public static IEnumerator HorizontalWipe(Image bar, float duration, Color flashColor)
    {
        if (bar == null)
            yield break;

        bar.type = Image.Type.Filled;
        bar.fillMethod = Image.FillMethod.Horizontal;
        bar.fillOrigin = (int)Image.OriginHorizontal.Left;

        Color original = bar.color;
        bar.color = flashColor;
        bar.gameObject.SetActive(true);
        bar.fillAmount = 0f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            bar.fillAmount = UIAnim.EaseOutCubic(Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        bar.fillAmount = 1f;
        yield return new WaitForSeconds(0.05f);

        elapsed = 0f;
        float outDur = duration * 0.55f;
        while (elapsed < outDur)
        {
            elapsed += Time.deltaTime;
            bar.fillAmount = 1f - UIAnim.EaseInOutCubic(Mathf.Clamp01(elapsed / outDur));
            yield return null;
        }

        bar.fillAmount = 0f;
        bar.color = original;
        bar.gameObject.SetActive(false);
    }

    public static IEnumerator ButtonGlow(Button button, Color glow, float duration)
    {
        if (button == null)
            yield break;

        Graphic graphic = button.targetGraphic;
        if (graphic == null)
            yield break;

        Color baseColor = graphic.color;
        float half = duration * 0.5f;
        float elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            graphic.color = Color.Lerp(baseColor, glow, UIAnim.EaseOutCubic(elapsed / half));
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            graphic.color = Color.Lerp(glow, baseColor, UIAnim.EaseOutCubic(elapsed / half));
            yield return null;
        }

        graphic.color = baseColor;
    }

    private static IEnumerator FadeImage(Image image, float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            Color c = image.color;
            c.a = to;
            image.color = c;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = UIAnim.EaseOutCubic(Mathf.Clamp01(elapsed / duration));
            Color c = image.color;
            c.a = Mathf.Lerp(from, to, t);
            image.color = c;
            yield return null;
        }

        Color end = image.color;
        end.a = to;
        image.color = end;
    }

    private static float EaseInOutCubic(float t) =>
        t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;

    private static Image GetOrCreateFlash(Canvas canvas)
    {
        Transform existing = canvas.transform.Find(FlashObjectName);
        if (existing != null && existing.TryGetComponent(out Image img))
            return img;

        var go = new GameObject(FlashObjectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(canvas.transform, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        image.color = new Color(1f, 1f, 1f, 0f);
        go.SetActive(false);
        return image;
    }

    private static Image GetOrCreateCurtain(Canvas canvas)
    {
        Transform existing = canvas.transform.Find(CurtainObjectName);
        if (existing != null && existing.TryGetComponent(out Image img))
            return img;

        var go = new GameObject(CurtainObjectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(canvas.transform, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(520f, 0f);

        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        image.color = new Color(1f, 0.85f, 0.35f, 0.75f);
        go.SetActive(false);
        return image;
    }
}
