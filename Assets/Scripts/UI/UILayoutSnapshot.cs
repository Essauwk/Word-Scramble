using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stores RectTransform layout so animations can restore exact positions (e.g. KeyboardPanel).
/// </summary>
public class UILayoutSnapshot
{
    private readonly Dictionary<Transform, Vector2> positions = new();
    private readonly Dictionary<Transform, Vector3> scales = new();

    public void Capture(Transform root, bool includeInactive, params string[] skipNames)
    {
        positions.Clear();
        scales.Clear();
        if (root == null) return;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (!includeInactive && !child.gameObject.activeInHierarchy)
                continue;
            if (UIAnim.ShouldSkipLayoutAnim(child, skipNames))
                continue;

            scales[child] = child.localScale;
            if (child.TryGetComponent(out RectTransform rt))
                positions[child] = rt.anchoredPosition;
        }
    }

    public void Restore()
    {
        foreach (var kv in scales)
        {
            if (kv.Key != null)
                kv.Key.localScale = kv.Value;
        }

        foreach (var kv in positions)
        {
            if (kv.Key != null && kv.Key.TryGetComponent(out RectTransform rt))
                rt.anchoredPosition = kv.Value;
        }
    }

    public bool HasData => positions.Count > 0 || scales.Count > 0;
}
