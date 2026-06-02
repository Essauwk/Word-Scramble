using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shared UI motion: easing, panel pop, button punch, fades.
/// </summary>
public static class UIAnim
{
    public static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    public static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

    public static float EaseInOutCubic(float t) =>
        t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;

    /// <summary>Locks a panel CanvasGroup to fully visible. Use instead of fading parent groups.</summary>
    public static void SnapGroupVisible(CanvasGroup group, bool interactable = true)
    {
        if (group == null) return;
        group.alpha = 1f;
        group.blocksRaycasts = interactable;
        group.interactable = interactable;
    }

    /// <summary>Fade overlay group; always snaps to final alpha so nothing stays invisible.</summary>
    public static IEnumerator FadeGroupSafe(
        CanvasGroup group,
        float from,
        float to,
        float duration,
        bool interactableWhenDone = true)
    {
        if (group == null)
            yield break;

        group.alpha = from;
        yield return FadeCanvasGroup(group, from, to, duration);
        group.alpha = to;

        if (to >= 0.99f)
            SnapGroupVisible(group, interactableWhenDone);
        else
        {
            group.blocksRaycasts = false;
            group.interactable = false;
        }
    }

    /// <summary>Soft color pulse on TMP — no transform / layout changes.</summary>
    public static IEnumerator TextColorPulse(TMPro.TMP_Text label, Color highlight, float duration)
    {
        if (label == null || duration <= 0f)
            yield break;

        Color baseColor = label.color;
        float half = duration * 0.5f;
        float elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = EaseOutCubic(Mathf.Clamp01(elapsed / half));
            label.color = Color.Lerp(baseColor, highlight, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = EaseOutCubic(Mathf.Clamp01(elapsed / half));
            label.color = Color.Lerp(highlight, baseColor, t);
            yield return null;
        }

        label.color = baseColor;
    }

    public static IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null)
            yield break;

        if (duration <= 0f)
        {
            group.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = EaseOutCubic(Mathf.Clamp01(elapsed / duration));
            group.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }

        group.alpha = to;
    }

    public static IEnumerator ScaleLocal(
        Transform target,
        Vector3 from,
        Vector3 to,
        float duration,
        bool easeOutBack = true)
    {
        if (target == null)
            yield break;

        if (duration <= 0f)
        {
            target.localScale = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = easeOutBack ? EaseOutBack(t) : EaseOutCubic(t);
            target.localScale = Vector3.LerpUnclamped(from, to, eased);
            yield return null;
        }

        target.localScale = to;
    }

    /// <summary>Scale pop only — never changes CanvasGroup.alpha (avoids invisible panels).</summary>
    public static IEnumerator PanelPopIn(
        Transform scaleTarget,
        float duration = 0.5f,
        float startScale = 0.82f)
    {
        SnapGroupVisible(scaleTarget != null ? scaleTarget.GetComponent<CanvasGroup>() : null);

        if (scaleTarget == null)
            yield break;

        if (duration <= 0f)
        {
            scaleTarget.localScale = Vector3.one;
            yield break;
        }

        scaleTarget.localScale = Vector3.one * startScale;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = EaseOutBack(Mathf.Clamp01(elapsed / duration));
            scaleTarget.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, t);
            yield return null;
        }

        scaleTarget.localScale = Vector3.one;
    }

    /// <summary>Scale pop out only — never changes CanvasGroup.alpha.</summary>
    public static IEnumerator PanelPopOut(
        Transform scaleTarget,
        float duration = 0.32f,
        float endScale = 0.88f)
    {
        SnapGroupVisible(scaleTarget != null ? scaleTarget.GetComponent<CanvasGroup>() : null);

        if (scaleTarget == null)
            yield break;

        Vector3 startScaleVec = scaleTarget.localScale;

        if (duration <= 0f)
        {
            scaleTarget.localScale = Vector3.one * endScale;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = EaseInOutCubic(Mathf.Clamp01(elapsed / duration));
            scaleTarget.localScale = Vector3.LerpUnclamped(startScaleVec, Vector3.one * endScale, t);
            yield return null;
        }

        scaleTarget.localScale = Vector3.one * endScale;
    }

    public static IEnumerator ZoomRotate(
        Transform scaleTarget,
        float fromScale,
        float toScale,
        float zDegrees,
        float duration)
    {
        if (scaleTarget == null)
            yield break;

        SnapGroupVisible(scaleTarget.GetComponent<CanvasGroup>());

        if (duration <= 0f)
        {
            scaleTarget.localScale = Vector3.one * toScale;
            scaleTarget.localRotation = Quaternion.Euler(0f, 0f, zDegrees);
            yield break;
        }

        Quaternion startRot = scaleTarget.localRotation;
        Quaternion endRot = Quaternion.Euler(0f, 0f, zDegrees);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = EaseInOutCubic(Mathf.Clamp01(elapsed / duration));
            float s = Mathf.LerpUnclamped(fromScale, toScale, t);
            scaleTarget.localScale = Vector3.one * s;
            scaleTarget.localRotation = Quaternion.Slerp(startRot, endRot, t);
            yield return null;
        }

        scaleTarget.localScale = Vector3.one * toScale;
        scaleTarget.localRotation = endRot;
    }

    public static IEnumerator ButtonPunch(Transform target, float duration = 0.24f)
    {
        if (target == null)
            yield break;

        Vector3 baseScale = target.localScale;
        float half = duration * 0.35f;
        float mid = duration * 0.35f;
        float end = duration - half - mid;

        yield return ScaleLocal(target, baseScale, baseScale * 0.88f, half, easeOutBack: false);
        yield return ScaleLocal(target, baseScale * 0.88f, baseScale * 1.1f, mid, easeOutBack: true);
        yield return ScaleLocal(target, baseScale * 1.1f, baseScale, Mathf.Max(0.05f, end), easeOutBack: true);
    }

    public static IEnumerator StaggerPopIn(Transform[] targets, float delay = 0.06f, float eachDuration = 0.38f)
    {
        if (targets == null) yield break;

        foreach (Transform t in targets)
        {
            if (t == null) continue;
            t.localScale = Vector3.one * 0.7f;
        }

        for (int i = 0; i < targets.Length; i++)
        {
            Transform t = targets[i];
            if (t == null) continue;

            float elapsed = 0f;
            Vector3 from = Vector3.one * 0.7f;
            while (elapsed < eachDuration)
            {
                elapsed += Time.deltaTime;
                float progress = EaseOutBack(Mathf.Clamp01(elapsed / eachDuration));
                t.localScale = Vector3.LerpUnclamped(from, Vector3.one, progress);
                yield return null;
            }

            t.localScale = Vector3.one;
            if (i < targets.Length - 1 && delay > 0f)
                yield return new WaitForSeconds(delay);
        }
    }

    public static void EnsureButtonFeedback(Button button)
    {
        if (button == null) return;
        if (button.GetComponent<UIButtonFeedback>() == null)
            button.gameObject.AddComponent<UIButtonFeedback>();
    }

    public static bool ShouldSkipByName(string objectName, params string[] skipNames)
    {
        if (string.IsNullOrEmpty(objectName) || skipNames == null)
            return false;

        foreach (string skip in skipNames)
        {
            if (string.IsNullOrEmpty(skip))
                continue;
            if (objectName.Equals(skip, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    public static bool ShouldSkipLayoutAnim(Transform child, params string[] skipNames)
    {
        if (child == null) return true;
        if (ShouldSkipByName(child.name, skipNames)) return true;
        if (child.GetComponent<TMPro.TMP_Text>() != null) return true;
        return false;
    }

    public static List<Transform> CollectChildTargets(Transform parent, params string[] skipNames)
    {
        var list = new List<Transform>();
        if (parent == null)
            return list;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (!child.gameObject.activeInHierarchy && !child.gameObject.activeSelf)
                continue;
            if (ShouldSkipLayoutAnim(child, skipNames))
                continue;
            list.Add(child);
        }

        return list;
    }

    public static IEnumerator SlideAnchored(
        RectTransform rect,
        Vector2 fromOffset,
        Vector2 toOffset,
        float duration,
        bool easeOutBack = true)
    {
        if (rect == null)
            yield break;

        Vector2 basePos = rect.anchoredPosition;
        if (duration <= 0f)
        {
            rect.anchoredPosition = basePos + toOffset;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = easeOutBack ? EaseOutBack(t) : EaseOutCubic(t);
            rect.anchoredPosition = basePos + Vector2.LerpUnclamped(fromOffset, toOffset, eased);
            yield return null;
        }

        rect.anchoredPosition = basePos + toOffset;
    }

    public static IEnumerator SettleChildrenIn(
        Transform parent,
        float staggerDelay = 0.07f,
        float eachDuration = 0.42f,
        float risePixels = 72f,
        float startScale = 0.65f,
        params string[] skipNames)
    {
        List<Transform> targets = CollectChildTargets(parent, skipNames);
        if (targets.Count == 0)
            yield break;

        var basePositions = new Vector2[targets.Count];
        var baseScales = new Vector3[targets.Count];

        for (int i = 0; i < targets.Count; i++)
        {
            Transform t = targets[i];
            RectTransform rt = t as RectTransform;
            baseScales[i] = t.localScale;
            if (rt != null)
            {
                basePositions[i] = rt.anchoredPosition;
                rt.anchoredPosition = basePositions[i] + Vector2.down * risePixels;
            }

            t.localScale = Vector3.one * startScale;
        }

        for (int i = 0; i < targets.Count; i++)
        {
            Transform t = targets[i];
            RectTransform rt = t as RectTransform;
            Vector3 fromScale = Vector3.one * startScale;
            Vector3 toScale = baseScales[i];
            Vector2 fromPos = rt != null ? basePositions[i] + Vector2.down * risePixels : Vector2.zero;
            Vector2 toPos = rt != null ? basePositions[i] : Vector2.zero;

            float elapsed = 0f;
            while (elapsed < eachDuration)
            {
                elapsed += Time.deltaTime;
                float progress = EaseOutBack(Mathf.Clamp01(elapsed / eachDuration));
                t.localScale = Vector3.LerpUnclamped(fromScale, toScale, progress);
                if (rt != null)
                    rt.anchoredPosition = Vector2.LerpUnclamped(fromPos, toPos, progress);
                yield return null;
            }

            t.localScale = toScale;
            if (rt != null)
                rt.anchoredPosition = toPos;

            if (i < targets.Count - 1 && staggerDelay > 0f)
                yield return new WaitForSeconds(staggerDelay);
        }
    }

    public static IEnumerator SettleChildrenOut(
        Transform parent,
        float staggerDelay = 0.05f,
        float eachDuration = 0.28f,
        float dropPixels = 48f,
        float endScale = 0.75f,
        bool restoreLayoutAfter = false,
        params string[] skipNames)
    {
        List<Transform> targets = CollectChildTargets(parent, skipNames);
        if (targets.Count == 0)
            yield break;

        var basePositions = new Vector2[targets.Count];
        var baseScales = new Vector3[targets.Count];
        var groups = new CanvasGroup[targets.Count];

        for (int i = 0; i < targets.Count; i++)
        {
            Transform t = targets[i];
            baseScales[i] = t.localScale;
            if (t.TryGetComponent(out RectTransform rt))
                basePositions[i] = rt.anchoredPosition;

            groups[i] = t.GetComponent<CanvasGroup>();
            if (groups[i] == null)
                groups[i] = t.gameObject.AddComponent<CanvasGroup>();
        }

        for (int i = targets.Count - 1; i >= 0; i--)
        {
            Transform t = targets[i];
            RectTransform rt = t as RectTransform;
            CanvasGroup cg = groups[i];

            Vector3 fromScale = baseScales[i];
            Vector3 toScale = Vector3.one * endScale;
            Vector2 fromPos = rt != null ? basePositions[i] : Vector2.zero;
            Vector2 toPos = rt != null ? fromPos + Vector2.down * dropPixels : Vector2.zero;
            float fromAlpha = cg != null ? cg.alpha : 1f;

            float elapsed = 0f;
            while (elapsed < eachDuration)
            {
                elapsed += Time.deltaTime;
                float progress = EaseInOutCubic(Mathf.Clamp01(elapsed / eachDuration));
                t.localScale = Vector3.LerpUnclamped(fromScale, toScale, progress);
                if (rt != null)
                    rt.anchoredPosition = Vector2.LerpUnclamped(fromPos, toPos, progress);
                if (cg != null)
                    cg.alpha = Mathf.Lerp(fromAlpha, 0f, progress);
                yield return null;
            }

            if (restoreLayoutAfter)
            {
                t.localScale = baseScales[i];
                if (rt != null)
                    rt.anchoredPosition = basePositions[i];
                // Leave cg.alpha at 0f so it remains hidden until CascadeChildrenIn
            }
            else
            {
                t.localScale = toScale;
                if (rt != null)
                    rt.anchoredPosition = toPos;
                if (cg != null)
                    cg.alpha = 0f;
            }

            if (i > 0 && staggerDelay > 0f)
                yield return new WaitForSeconds(staggerDelay);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  PREMIUM EASINGS
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>Springy overshoot — panels feel alive with this easing.</summary>
    public static float EaseOutElastic(float t)
    {
        const float c4 = (2f * Mathf.PI) / 3f;
        if (t <= 0f) return 0f;
        if (t >= 1f) return 1f;
        return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
    }

    /// <summary>Suck-back anticipation before the big move — ideal for dramatic exits.</summary>
    public static float EaseInBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return c3 * t * t * t - c1 * t * t;
    }

    public static float EaseOutBounce(float t)
    {
        const float n1 = 7.5625f;
        const float d1 = 2.75f;
        if (t < 1f / d1)       return n1 * t * t;
        else if (t < 2f / d1)  { t -= 1.5f / d1;  return n1 * t * t + 0.75f;    }
        else if (t < 2.5f / d1){ t -= 2.25f / d1; return n1 * t * t + 0.9375f;  }
        else                   { t -= 2.625f / d1; return n1 * t * t + 0.984375f;}
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  PREMIUM ANIMATION PRIMITIVES
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>Spring pop-in: scale from startScale → 1 with EaseOutElastic overshoot.</summary>
    public static IEnumerator ElasticPopIn(Transform target, float duration = 0.65f, float startScale = 0f)
    {
        if (target == null) yield break;
        SnapGroupVisible(target.GetComponent<CanvasGroup>());
        target.localScale = Vector3.one * startScale;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float eased = EaseOutElastic(Mathf.Clamp01(elapsed / duration));
            target.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, eased);
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    /// <summary>
    /// Slide in from <paramref name="offsetY"/> pixels offset + rotate from <paramref name="fromRotZ"/> degrees.
    /// Reads rect.anchoredPosition at call time as the rest (destination) position.
    /// </summary>
    public static IEnumerator RotateSlideIn(
        RectTransform rect,
        float offsetY,
        float fromRotZ,
        float fromScale,
        float duration = 0.60f)
    {
        if (rect == null) yield break;
        SnapGroupVisible(rect.GetComponent<CanvasGroup>());

        Vector2 restPos       = rect.anchoredPosition;
        rect.anchoredPosition = restPos + new Vector2(0f, offsetY);
        rect.localScale       = Vector3.one * fromScale;
        rect.localRotation    = Quaternion.Euler(0f, 0f, fromRotZ);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = EaseOutBack(Mathf.Clamp01(elapsed / duration));
            rect.anchoredPosition = Vector2.LerpUnclamped(
                restPos + new Vector2(0f, offsetY), restPos, t);
            rect.localScale    = Vector3.LerpUnclamped(Vector3.one * fromScale, Vector3.one, t);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(fromRotZ, 0f, t));
            yield return null;
        }

        rect.anchoredPosition = restPos;
        rect.localScale       = Vector3.one;
        rect.localRotation    = Quaternion.identity;
    }

    /// <summary>
    /// Anticipation-swell then implosion: panel briefly grows before collapsing to endScale.
    /// EaseInBack on scale produces a brief "swell" that makes exits feel weighty.
    /// </summary>
    public static IEnumerator ExplodeOut(
        Transform target,
        float duration    = 0.40f,
        float endScale    = 0f,
        float rotationDeg = 10f)
    {
        if (target == null) yield break;

        Vector3    fromScale = target.localScale;
        Quaternion fromRot   = target.localRotation;
        Quaternion toRot     = Quaternion.Euler(0f, 0f, rotationDeg);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float rawT   = Mathf.Clamp01(elapsed / duration);
            float scaleT = EaseInBack(rawT);      // brief swell (>1) before collapse
            float rotT   = EaseInOutCubic(rawT);
            target.localScale    = Vector3.LerpUnclamped(fromScale, Vector3.one * endScale, scaleT);
            target.localRotation = Quaternion.Slerp(fromRot, toRot, rotT);
            yield return null;
        }

        target.localScale    = Vector3.one * endScale;
        target.localRotation = toRot;
    }

    /// <summary>Decaying position shake in local anchoredPosition space.</summary>
    public static IEnumerator ShakeRect(
        RectTransform rect,
        float duration,
        float magnitude,
        float frequency = 28f)
    {
        if (rect == null) yield break;
        Vector2 basePos = rect.anchoredPosition;
        float elapsed   = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float decay = 1f - Mathf.Clamp01(elapsed / duration);
            float x = Mathf.Sin(elapsed * frequency * Mathf.PI)          * magnitude        * decay;
            float y = Mathf.Cos(elapsed * frequency * 1.37f * Mathf.PI)  * magnitude * 0.4f * decay;
            rect.anchoredPosition = basePos + new Vector2(x, y);
            yield return null;
        }

        rect.anchoredPosition = basePos;
    }

    /// <summary>Scale up to peakScale× then spring back to original scale.</summary>
    public static IEnumerator ScalePulse(Transform target, float peakScale, float duration)
    {
        if (target == null) yield break;
        Vector3 baseScale = target.localScale;
        float half    = duration * 0.5f;
        float elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = EaseOutCubic(Mathf.Clamp01(elapsed / half));
            target.localScale = Vector3.LerpUnclamped(baseScale, baseScale * peakScale, t);
            yield return null;
        }
        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = EaseOutBack(Mathf.Clamp01(elapsed / half));
            target.localScale = Vector3.LerpUnclamped(baseScale * peakScale, baseScale, t);
            yield return null;
        }
        target.localScale = baseScale;
    }

    /// <summary>
    /// Stagger direct children in from below with spring scale + position + alpha.
    /// Children must be at their final rest positions at call time.
    /// Skips TMP_Text components and named exceptions.
    /// </summary>
    public static IEnumerator CascadeChildrenIn(
        Transform parent,
        float staggerDelay = 0.07f,
        float eachDuration = 0.48f,
        float risePixels   = 96f,
        float startScale   = 0.55f,
        params string[] skipNames)
    {
        List<Transform> targets = CollectChildTargets(parent, skipNames);
        if (targets.Count == 0) yield break;

        var basePositions = new Vector2[targets.Count];
        var groups        = new CanvasGroup[targets.Count];

        for (int i = 0; i < targets.Count; i++)
        {
            Transform t = targets[i];
            var rt      = t as RectTransform;
            groups[i]   = t.GetComponent<CanvasGroup>();

            if (rt != null) basePositions[i] = rt.anchoredPosition;
            t.localScale = Vector3.one * startScale;
            if (rt != null) rt.anchoredPosition = basePositions[i] + Vector2.down * risePixels;
            if (groups[i] != null) groups[i].alpha = 0f;
        }

        for (int i = 0; i < targets.Count; i++)
        {
            Transform   t  = targets[i];
            var         rt = t as RectTransform;
            CanvasGroup cg = groups[i];
            Vector2 from   = rt != null ? basePositions[i] + Vector2.down * risePixels : Vector2.zero;
            Vector2 to     = rt != null ? basePositions[i] : Vector2.zero;

            float elapsed = 0f;
            while (elapsed < eachDuration)
            {
                elapsed += Time.deltaTime;
                float rawT   = Mathf.Clamp01(elapsed / eachDuration);
                float smooth = EaseOutBack(rawT); // Smoother premium settle instead of bouncy elastic

                t.localScale = Vector3.LerpUnclamped(Vector3.one * startScale, Vector3.one, smooth);
                if (rt != null) rt.anchoredPosition = Vector2.LerpUnclamped(from, to, smooth);
                if (cg != null) cg.alpha = Mathf.Clamp01(rawT * 3f);
                yield return null;
            }

            t.localScale = Vector3.one;
            if (rt != null) rt.anchoredPosition = to;
            if (cg != null)
            {
                cg.alpha          = 1f;
                cg.blocksRaycasts = true;
                cg.interactable   = true;
            }

            if (i < targets.Count - 1 && staggerDelay > 0f)
                yield return new WaitForSeconds(staggerDelay);
        }
    }

}
