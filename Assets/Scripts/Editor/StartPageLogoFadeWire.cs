#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class StartPageLogoFadeWire
{
    [MenuItem("Word Scramble/Wire Start Page Logo Fade")]
    public static void Wire()
    {
        var startPage = Object.FindFirstObjectByType<StartPageUI>(FindObjectsInactive.Include);
        if (startPage == null)
        {
            Debug.LogError("StartPageUI not found in open scene.");
            return;
        }

        Transform root = startPage.transform;
        RawImage logo = root.Find("logo")?.GetComponent<RawImage>();
        if (logo == null)
            logo = root.Find("LogoImage")?.GetComponent<RawImage>();

        if (logo == null)
        {
            foreach (RawImage raw in root.GetComponentsInChildren<RawImage>(true))
            {
                if (raw.transform.parent == root && (raw.name == "logo" || raw.name == "LogoImage"))
                {
                    logo = raw;
                    break;
                }
            }
        }

        if (logo == null)
        {
            Debug.LogError("Logo RawImage (child named logo or LogoImage) not found under StartPagePanel.");
            return;
        }

        var logoGroup = logo.GetComponent<CanvasGroup>();
        if (logoGroup != null)
            Object.DestroyImmediate(logoGroup);

        var so = new SerializedObject(startPage);
        so.FindProperty("logoImage").objectReferenceValue = logo;
        so.FindProperty("logoMinAlpha").floatValue = 0f;
        so.FindProperty("logoMaxAlpha").floatValue = 1f;
        so.ApplyModifiedPropertiesWithoutUndo();

        var panelGroup = root.GetComponent<CanvasGroup>();
        if (panelGroup != null)
            panelGroup.alpha = 1f;

        EditorUtility.SetDirty(startPage);
        EditorSceneManager.MarkSceneDirty(startPage.gameObject.scene);
        Debug.Log($"Wired logo fade to '{logo.name}' only. Panel CanvasGroup alpha locked to 1.");
    }
}
#endif
