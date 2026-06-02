#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class RoundTimerSceneFix
{
    private const string SliderPrefabPath = "Assets/Slider.prefab";

    [MenuItem("Word Scramble/Wire Round Timer (Circle Slider)")]
    public static void ApplyMenu()
    {
        ApplyToOpenScene();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Round timer slider wired to GameUI.");
    }

    public static void ApplyToOpenScene()
    {
        GameUI gameUI = Object.FindFirstObjectByType<GameUI>(FindObjectsInactive.Include);
        if (gameUI == null)
        {
            Debug.LogWarning("GameUI not found in scene.");
            return;
        }

        Transform timerPanel = FindTimerPanel(gameUI.transform);
        if (timerPanel == null)
        {
            Debug.LogWarning("TimerPanel not found under GameUI.");
            return;
        }

        Image legacyBar = FindLegacyTimerBar(timerPanel);
        RadialTimer radial = timerPanel.GetComponentInChildren<RadialTimer>(true);

        if (radial == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SliderPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"Missing prefab: {SliderPrefabPath}");
                return;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, timerPanel);
            instance.name = "RoundTimer";
            RectTransform rt = instance.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(220f, 220f);
            rt.anchoredPosition = Vector2.zero;

            radial = instance.GetComponent<RadialTimer>();
            if (radial == null)
                radial = instance.AddComponent<RadialTimer>();
        }

        if (legacyBar != null)
            legacyBar.gameObject.SetActive(false);

        SerializedObject so = new SerializedObject(gameUI);
        so.FindProperty("radialTimer").objectReferenceValue = radial;
        so.FindProperty("legacyTimerBar").objectReferenceValue = legacyBar;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Transform FindTimerPanel(Transform gameUiRoot)
    {
        Transform header = gameUiRoot.Find("HeaderPanel");
        if (header != null)
        {
            Transform panel = header.Find("TimerPanel");
            if (panel != null) return panel;
        }

        foreach (Transform child in gameUiRoot.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "TimerPanel")
                return child;
        }

        return null;
    }

    private static Image FindLegacyTimerBar(Transform timerPanel)
    {
        Transform bar = timerPanel.Find("TimerBar");
        if (bar != null)
            return bar.GetComponent<Image>();

        return null;
    }
}
#endif
