using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class FixStartPageEditor
{
    [MenuItem("Word Scramble/Fix Start Page Now")]
    public static void FixIt()
    {
        GameObject canvas1 = GameObject.Find("Canvas1");
        if (canvas1 == null) {
            Debug.LogError("Canvas1 not found!");
            return;
        }

        Transform ssPanelTransform = canvas1.transform.Find("ScreenSaverPanel") ?? canvas1.transform.Find("StartPagePanel");
        if (ssPanelTransform == null) {
            Debug.LogError("ScreenSaverPanel not found under Canvas1!");
            return;
        }

        GameObject go = ssPanelTransform.gameObject;
        go.name = "StartPagePanel";

        // Remove old ScreenSaverUI
        var oldSS = go.GetComponent("ScreenSaverUI");
        if (oldSS != null) Object.DestroyImmediate(oldSS);

        // Background
        var bg = go.transform.Find("Background");
        if (bg == null) {
            var bgGo = new GameObject("Background");
            bg = bgGo.AddComponent<RectTransform>();
            bg.SetParent(go.transform, false);
            bg.SetAsFirstSibling();
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.07f, 0.15f);
            var bgRt = bg as RectTransform;
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
        }

        // Clean up old texts
        var oldTap = go.transform.Find("TapToStartText");
        if (oldTap != null) Object.DestroyImmediate(oldTap.gameObject);
        var oldTapArea = go.transform.Find("TapArea");
        if (oldTapArea != null) Object.DestroyImmediate(oldTapArea.gameObject);

        // Start Button
        Transform startBtn = go.transform.Find("StartButton");
        Button btnComp = null;
        if (startBtn == null) {
            var btnGo = new GameObject("StartButton");
            btnGo.transform.SetParent(go.transform, false);
            var rt = btnGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.4f, 0.15f);
            rt.anchorMax = new Vector2(0.6f, 0.25f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var btnImg = btnGo.AddComponent<Image>();
            btnImg.color = new Color(0.2f, 0.6f, 1f);
            btnComp = btnGo.AddComponent<Button>();
            btnComp.targetGraphic = btnImg;
            var txtGo = new GameObject("Text");
            txtGo.transform.SetParent(btnGo.transform, false);
            var txtRt = txtGo.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero; txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero; txtRt.offsetMax = Vector2.zero;
            var tmp = txtGo.AddComponent<TextMeshProUGUI>();
            tmp.text = "START";
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 48;
            startBtn = btnGo.transform;
        } else {
            btnComp = startBtn.GetComponent<Button>();
        }

        // Logo
        var logoContainer = go.transform.Find("LogoContainer");
        RawImage rawImg = null;
        if (logoContainer == null) {
            var lcGo = new GameObject("LogoContainer");
            logoContainer = lcGo.AddComponent<RectTransform>();
            logoContainer.SetParent(go.transform, false);
        }
        var lcRt = logoContainer as RectTransform;
        lcRt.anchorMin = new Vector2(0.3f, 0.4f);
        lcRt.anchorMax = new Vector2(0.7f, 0.8f);
        lcRt.offsetMin = Vector2.zero;
        lcRt.offsetMax = Vector2.zero;
        var logoImg = logoContainer.Find("LogoImage");
        if (logoImg == null) {
            var liGo = new GameObject("LogoImage");
            liGo.transform.SetParent(logoContainer, false);
            var liRt = liGo.AddComponent<RectTransform>();
            liRt.anchorMin = Vector2.zero; liRt.anchorMax = Vector2.one;
            liRt.offsetMin = Vector2.zero; liRt.offsetMax = Vector2.zero;
            logoImg = liGo.transform;
        }
        var oldImg = logoImg.GetComponent<Image>();
        if (oldImg != null) Object.DestroyImmediate(oldImg);
        rawImg = logoImg.GetComponent<RawImage>();
        if (rawImg == null) rawImg = logoImg.gameObject.AddComponent<RawImage>();
        rawImg.color = Color.white;

        var tagline = logoContainer.Find("TaglineText");
        if (tagline != null) Object.DestroyImmediate(tagline.gameObject);

        // Component setup
        var startPage = go.GetComponent<StartPageUI>();
        if (startPage == null) startPage = go.AddComponent<StartPageUI>();
        var cg = go.GetComponent<CanvasGroup>();
        if (cg == null) cg = go.AddComponent<CanvasGroup>();

        var so = new SerializedObject(startPage);
        so.FindProperty("startButton").objectReferenceValue = btnComp;
        so.FindProperty("logoImage").objectReferenceValue = rawImg;
        so.FindProperty("legacyPanelGroup").objectReferenceValue = cg;
        
        var mgr = Object.FindFirstObjectByType<ScreenSaverManager>();
        so.FindProperty("manager").objectReferenceValue = mgr;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (mgr != null) {
            var mgrSo = new SerializedObject(mgr);
            mgrSo.FindProperty("startPage").objectReferenceValue = startPage;
            mgrSo.ApplyModifiedPropertiesWithoutUndo();
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("Start Page successfully fixed!");
    }
}
