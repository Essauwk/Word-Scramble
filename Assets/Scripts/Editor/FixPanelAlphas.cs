#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class FixPanelAlphas
{
    [MenuItem("Word Scramble/Fix Stuck Panel Alphas (alpha = 1)")]
    public static void Fix()
    {
        int count = 0;
        foreach (CanvasGroup group in Object.FindObjectsByType<CanvasGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (group.alpha < 0.99f)
            {
                group.alpha = 1f;
                EditorUtility.SetDirty(group);
                count++;
            }
        }

        Debug.Log($"Reset alpha to 1 on {count} CanvasGroup(s). Save scene if needed.");
    }
}
#endif
