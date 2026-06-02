#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;

public static class GameSceneBuilder
{
    [MenuItem("Word Scramble/Setup Main Scene")]
    public static void SetupMainScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        ClearScene();

        var systems = CreateEmpty("GameSystems");
        systems.AddComponent<DisplayBootstrapper>();
        var wordManager = systems.AddComponent<WordManager>();
        var phaseManager = systems.AddComponent<PhaseManager>();
        var gameManager = systems.AddComponent<GameManager>();
        var screenSaverManager = systems.AddComponent<ScreenSaverManager>();
        var inputHandler = systems.AddComponent<InputHandler>();

        var display1Root = CreateEmpty("Display1");
        var camera1 = CreateCamera("Camera1", display1Root.transform, 0);
        var canvas1 = CreateCanvas("Canvas1", display1Root.transform, camera1, new Vector2(1920, 1080));

        var display2Root = CreateEmpty("Display2");
        var camera2 = CreateCamera("Camera2", display2Root.transform, 1);
        var canvas2 = CreateCanvas("Canvas2", display2Root.transform, camera2, new Vector2(3840, 1280));

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var ss1 = BuildStartPagePanel(canvas1.transform, "StartPagePanel");
        var gamePanel = BuildGamePanel(canvas1.transform, out var gameUI, out var messageUI, out var wordInput, out var keyboardDone);
        var ss2 = BuildScreenSaverPanel(canvas2.transform, "ScreenSaverPanel2", false);

        var videoManager = display2Root.AddComponent<VideoManager>();
        var videoPanel = BuildVideoPanel(canvas2.transform, out var players);

        var keyboardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/OnScreenKeyboard.prefab");
        if (keyboardPrefab == null)
        {
            Debug.LogError("OnScreenKeyboard.prefab not found at Assets/OnScreenKeyboard.prefab");
            return;
        }

        var keyboard = Object.Instantiate(keyboardPrefab, gamePanel.transform.Find("KeyboardPanel"));
        keyboard.name = "OnScreenKeyboard";
        Stretch(keyboard);

        var keyboardComponent = keyboard.GetComponent<OnScreenKeyboard>();
        var keyboardSo = new SerializedObject(keyboardComponent);
        keyboardDone = keyboardSo.FindProperty("doneButton").objectReferenceValue as Button;

        WireReferences(
            gameManager, wordManager, phaseManager, screenSaverManager, inputHandler,
            gameUI, messageUI, videoManager, ss1, ss2,
            wordInput, keyboardComponent, keyboardDone,
            videoPanel, players);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Word Scramble Main scene setup complete.");
    }

    private static void ClearScene()
    {
        var roots = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(go => go.transform.parent == null)
            .ToList();

        foreach (var root in roots)
            Object.DestroyImmediate(root);
    }

    private static GameObject CreateEmpty(string name)
    {
        return new GameObject(name);
    }

    private static Camera CreateCamera(string name, Transform parent, int targetDisplay)
    {
        var go = new GameObject(name, typeof(Camera));
        go.transform.SetParent(parent);
        var cam = go.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
        cam.targetDisplay = targetDisplay;
        return cam;
    }

    private static Canvas CreateCanvas(string name, Transform parent, Camera cam, Vector2 referenceResolution)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 100f;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static StartPageUI BuildStartPagePanel(Transform parent, string name)
    {
        var panel = CreateUIObject(name, parent);
        Stretch(panel);
        var group = panel.AddComponent<CanvasGroup>();
        var bg = CreateImage("Background", panel.transform, new Color(0.05f, 0.07f, 0.15f));
        Stretch(bg);

        var logoContainer = CreateUIObject("LogoContainer", panel.transform);
        SetAnchors(logoContainer, 0.3f, 0.35f, 0.7f, 0.75f, 400, 200);
        var logoGo = CreateUIObject("LogoImage", logoContainer.transform);
        var rawLogo = logoGo.AddComponent<RawImage>();
        rawLogo.color = Color.white;
        Stretch(logoGo);

        var startBtnGo = CreateUIObject("StartButton", panel.transform);
        SetAnchors(startBtnGo, 0.4f, 0.15f, 0.6f, 0.25f);
        var btnImg = startBtnGo.AddComponent<Image>();
        btnImg.color = new Color(0.2f, 0.6f, 1f);
        var startBtn = startBtnGo.AddComponent<Button>();
        startBtn.targetGraphic = btnImg;
        var btnText = CreateTMP("Text", startBtnGo.transform, "START", 36);
        Stretch(btnText.gameObject);
        btnText.alignment = TextAlignmentOptions.Center;

        var ui = panel.AddComponent<StartPageUI>();
        var so = new SerializedObject(ui);
        so.FindProperty("legacyPanelGroup").objectReferenceValue = group;
        so.FindProperty("logoImage").objectReferenceValue = rawLogo;
        so.FindProperty("startButton").objectReferenceValue = startBtn;
        so.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    private static ScreenSaverUI BuildScreenSaverPanel(Transform parent, string name, bool showTap)
    {
        var panel = CreateUIObject(name, parent);
        Stretch(panel);
        var group = panel.AddComponent<CanvasGroup>();
        var bg = CreateImage("Background", panel.transform, new Color(0.05f, 0.07f, 0.15f));
        Stretch(bg);

        var logoContainer = CreateUIObject("LogoContainer", panel.transform);
        SetAnchors(logoContainer, 0.5f, 0.55f, 0.5f, 0.55f, 400, 200);
        var logo = CreateImage("LogoImage", logoContainer.transform, new Color(0.3f, 0.6f, 1f));
        Stretch(logo);

        var tagline = CreateTMP("TaglineText", logoContainer.transform, "WORD SCRAMBLE", 36);
        Stretch(tagline.gameObject);
        tagline.alignment = TextAlignmentOptions.Center;

        TMP_Text tapText = null;
        Button tapButton = null;
        if (showTap)
        {
            tapText = CreateTMP("TapToStartText", panel.transform, "TAP TO START", 48);
            SetAnchors(tapText.gameObject, 0.5f, 0.15f, 0.5f, 0.15f, 600, 80);
            tapText.alignment = TextAlignmentOptions.Center;

            tapButton = panel.AddComponent<Button>();
            tapButton.targetGraphic = bg.GetComponent<Image>();
        }

        var ui = panel.AddComponent<ScreenSaverUI>();
        var so = new SerializedObject(ui);
        so.FindProperty("canvasGroup").objectReferenceValue = group;
        so.FindProperty("logoContainer").objectReferenceValue = logoContainer.GetComponent<RectTransform>();
        so.FindProperty("tapToStartText").objectReferenceValue = tapText;
        so.FindProperty("tapArea").objectReferenceValue = tapButton;
        so.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    private static GameObject BuildGamePanel(Transform parent, out GameUI gameUI, out MessageUI messageUI,
        out TMP_InputField wordInput, out Button keyboardDone)
    {
        var panel = CreateUIObject("GamePanel", parent);
        Stretch(panel);
        panel.AddComponent<CanvasGroup>();

        var bg = CreateImage("BackgroundImage", panel.transform, new Color(0.1f, 0.12f, 0.18f));
        Stretch(bg);

        var header = CreateUIObject("HeaderPanel", panel.transform);
        SetAnchors(header, 0, 0.85f, 1, 1);

        var phaseText = CreateTMP("PhaseText", header.transform, "PHASE 1", 42);
        SetAnchors(phaseText.gameObject, 0.05f, 0.2f, 0.45f, 0.8f);

        var timerPanel = CreateUIObject("TimerPanel", header.transform);
        SetAnchors(timerPanel, 0.5f, 0.15f, 0.95f, 0.85f);

        var timerBarGo = CreateImage("TimerBar", timerPanel.transform, new Color(0.2f, 0.7f, 1f));
        SetAnchors(timerBarGo, 0, 0.55f, 1, 0.85f);
        var timerBar = timerBarGo.GetComponent<Image>();
        timerBar.type = Image.Type.Filled;
        timerBar.fillMethod = Image.FillMethod.Horizontal;
        timerBar.fillAmount = 1f;

        var timerText = CreateTMP("TimerText", timerPanel.transform, "01:00", 28);
        SetAnchors(timerText.gameObject, 0, 0.05f, 1, 0.5f);
        timerText.alignment = TextAlignmentOptions.Center;

        var wordCard = CreateUIObject("WordCardPanel", panel.transform);
        SetAnchors(wordCard, 0.15f, 0.35f, 0.85f, 0.8f);
        var wordCardGroup = wordCard.AddComponent<CanvasGroup>();
        var cardBg = CreateImage("CardBackground", wordCard.transform, new Color(0.18f, 0.22f, 0.32f));
        Stretch(cardBg);

        CreateTMP("InstructionText", wordCard.transform, "What is the correct word?", 24);
        var instruction = wordCard.transform.Find("InstructionText").GetComponent<TextMeshProUGUI>();
        SetAnchors(instruction.gameObject, 0.05f, 0.7f, 0.95f, 0.95f);

        var scrambled = CreateTMP("ScrambledWordText", wordCard.transform, "Retyavitic", 56);
        SetAnchors(scrambled.gameObject, 0.05f, 0.35f, 0.95f, 0.7f);
        scrambled.alignment = TextAlignmentOptions.Center;

        var counter = CreateTMP("WordCounterText", wordCard.transform, "Word 1 of 5", 22);
        SetAnchors(counter.gameObject, 0.05f, 0.05f, 0.95f, 0.3f);
        counter.alignment = TextAlignmentOptions.Center;

        var inputPanel = CreateUIObject("InputPanel", panel.transform);
        SetAnchors(inputPanel, 0.15f, 0.2f, 0.85f, 0.35f);
        CreateImage("InputFieldBG", inputPanel.transform, new Color(0.14f, 0.16f, 0.22f));
        Stretch(inputPanel.transform.GetChild(0).gameObject);

        wordInput = CreateInputField("InputField", inputPanel.transform);
        var inputRt = wordInput.GetComponent<RectTransform>();
        inputRt.anchorMin = new Vector2(0.02f, 0.1f);
        inputRt.anchorMax = new Vector2(0.88f, 0.9f);
        inputRt.offsetMin = Vector2.zero;
        inputRt.offsetMax = Vector2.zero;

        var feedbackGo = CreateImage("SubmitFeedback", inputPanel.transform, Color.green);
        SetAnchors(feedbackGo, 0.92f, 0.15f, 0.98f, 0.85f);
        feedbackGo.SetActive(false);

        var keyboardPanel = CreateUIObject("KeyboardPanel", panel.transform);
        SetAnchors(keyboardPanel, 0, 0, 1, 0.22f);

        var messagePanel = BuildOverlay(panel.transform, "MessagePanel", out var messageCard, out var messageTmp, "Get Ready for Round 2!", includeButton: false);
        var resultPanel = BuildOverlay(panel.transform, "ResultPanel", out var resultCard, out var resultTmp, "Amazing!", includeButton: false);

        gameUI = panel.AddComponent<GameUI>();
        var guiSo = new SerializedObject(gameUI);
        guiSo.FindProperty("gamePanel").objectReferenceValue = panel;
        guiSo.FindProperty("gamePanelGroup").objectReferenceValue = panel.GetComponent<CanvasGroup>();
        guiSo.FindProperty("phaseText").objectReferenceValue = phaseText;
        guiSo.FindProperty("timerBar").objectReferenceValue = timerBar;
        guiSo.FindProperty("timerText").objectReferenceValue = timerText;
        guiSo.FindProperty("wordCardPanel").objectReferenceValue = wordCard.GetComponent<RectTransform>();
        guiSo.FindProperty("wordCardGroup").objectReferenceValue = wordCardGroup;
        guiSo.FindProperty("scrambledWordText").objectReferenceValue = scrambled;
        guiSo.FindProperty("wordCounterText").objectReferenceValue = counter;
        guiSo.FindProperty("cardBackground").objectReferenceValue = cardBg.GetComponent<Image>();
        guiSo.FindProperty("submitFeedback").objectReferenceValue = feedbackGo.GetComponent<Image>();
        guiSo.ApplyModifiedPropertiesWithoutUndo();

        messageUI = panel.AddComponent<MessageUI>();
        var msgSo = new SerializedObject(messageUI);
        msgSo.FindProperty("messagePanel").objectReferenceValue = messagePanel;
        msgSo.FindProperty("resultPanel").objectReferenceValue = resultPanel;
        msgSo.FindProperty("messageGroup").objectReferenceValue = messagePanel.GetComponent<CanvasGroup>();
        msgSo.FindProperty("resultGroup").objectReferenceValue = resultPanel.GetComponent<CanvasGroup>();
        msgSo.FindProperty("messageCard").objectReferenceValue = messageCard;
        msgSo.FindProperty("resultCard").objectReferenceValue = resultCard;
        msgSo.FindProperty("messageText").objectReferenceValue = messageTmp;
        msgSo.FindProperty("resultText").objectReferenceValue = resultTmp;
        msgSo.ApplyModifiedPropertiesWithoutUndo();

        messagePanel.SetActive(false);
        resultPanel.SetActive(false);
        panel.SetActive(false);

        keyboardDone = null;
        return panel;
    }

    private static GameObject BuildOverlay(Transform parent, string name, out RectTransform card, out TMP_Text text,
        string message, bool includeButton)
    {
        var panel = CreateUIObject(name, parent);
        Stretch(panel);
        panel.AddComponent<CanvasGroup>();

        var cardGo = CreateUIObject(name == "MessagePanel" ? "MessageCard" : "ResultCard", panel.transform);
        Stretch(cardGo);
        card = cardGo.GetComponent<RectTransform>();
        CreateImage("CardBG", cardGo.transform, new Color(0.18f, 0.22f, 0.32f));
        Stretch(cardGo.transform.GetChild(0).gameObject);

        text = CreateTMP(name == "MessagePanel" ? "MessageText" : "ResultText", cardGo.transform, message, 54);
        SetAnchors(text.gameObject, 0.1f, 0.3f, 0.9f, 0.7f);
        text.alignment = TextAlignmentOptions.Center;

        return panel;
    }

    private static GameObject BuildVideoPanel(Transform parent, out VideoPlayer[] players)
    {
        var panel = CreateUIObject("VideoPanel", parent);
        Stretch(panel);
        panel.SetActive(false);

        players = new VideoPlayer[3];
        for (int i = 0; i < 3; i++)
        {
            float minX = i / 3f;
            float maxX = (i + 1) / 3f;
            var slot = CreateUIObject($"VideoSlot{i + 1}", panel.transform);
            SetAnchors(slot, minX, 0, maxX, 1);
            var raw = slot.AddComponent<RawImage>();
            raw.color = new Color(0.15f + i * 0.1f, 0.2f, 0.3f);

            var rt = new RenderTexture(1280, 720, 0);
            rt.Create();
            raw.texture = rt;

            var playerGo = new GameObject($"VideoPlayer{i + 1}", typeof(VideoPlayer));
            playerGo.transform.SetParent(slot.transform, false);
            var vp = playerGo.GetComponent<VideoPlayer>();
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = rt;
            vp.isLooping = true;
            vp.playOnAwake = false;

            string videoPath = $"Assets/Videos/Video{i + 1}.mp4";
            var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(videoPath);
            if (clip != null) vp.clip = clip;

            players[i] = vp;
        }

        return panel;
    }

    private static void WireReferences(
        GameManager gameManager, WordManager wordManager, PhaseManager phaseManager,
        ScreenSaverManager screenSaverManager, InputHandler inputHandler,
        GameUI gameUI, MessageUI messageUI, VideoManager videoManager,
        StartPageUI ss1, ScreenSaverUI ss2,
        TMP_InputField wordInput, OnScreenKeyboard keyboard, Button keyboardDone,
        GameObject videoPanel, VideoPlayer[] players)
    {
        SetField(phaseManager, "gameManager", gameManager);
        SetField(phaseManager, "wordManager", wordManager);
        SetField(phaseManager, "inputHandler", inputHandler);
        SetField(gameManager, "phaseManager", phaseManager);
        SetField(gameManager, "screenSaverManager", screenSaverManager);
        SetField(gameManager, "videoManager", videoManager);
        SetField(gameManager, "gameUI", gameUI);
        SetField(gameManager, "messageUI", messageUI);
        SetField(wordManager, "gameManager", gameManager);
        SetField(screenSaverManager, "gameManager", gameManager);
        SetField(screenSaverManager, "startPage", ss1);
        SetField(screenSaverManager, "display2ScreenSaver", ss2);
        SetField(screenSaverManager, "videoManager", videoManager);
        SetField(inputHandler, "inputField", wordInput);
        SetField(inputHandler, "keyboard", keyboard);
        SetField(inputHandler, "keyboardDoneButton", keyboardDone);
        SetField(inputHandler, "screenSaverManager", screenSaverManager);
        SetField(gameUI, "inputHandler", inputHandler);

        var ss1So = new SerializedObject(ss1);
        ss1So.FindProperty("manager").objectReferenceValue = screenSaverManager;
        ss1So.ApplyModifiedPropertiesWithoutUndo();

        SetField(videoManager, "videoPlayers", players);
        SetField(videoManager, "videoPanel", videoPanel);
        SetField(videoManager, "screenSaverPanel", ss2.gameObject);
    }

    private static void SetField(Object target, string fieldName, object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(fieldName);
        if (prop == null) return;

        switch (value)
        {
            case Button btn:
                prop.objectReferenceValue = btn;
                break;
            case Object obj:
                prop.objectReferenceValue = obj;
                break;
            case ScreenSaverUI[] arr:
                prop.arraySize = arr.Length;
                for (int i = 0; i < arr.Length; i++)
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = arr[i];
                break;
            case VideoPlayer[] vArr:
                prop.arraySize = vArr.Length;
                for (int i = 0; i < vArr.Length; i++)
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = vArr[i];
                break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static GameObject CreateImage(string name, Transform parent, Color color)
    {
        var go = CreateUIObject(name, parent);
        var img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    private static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size)
    {
        var go = CreateUIObject(name, parent);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = Color.white;
        return tmp;
    }

    private static TMP_InputField CreateInputField(string name, Transform parent)
    {
        var go = CreateUIObject(name, parent);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.12f, 0.14f, 0.2f);

        var textArea = CreateUIObject("Text Area", go.transform);
        Stretch(textArea);
        textArea.AddComponent<RectMask2D>();

        var placeholder = CreateTMP("Placeholder", textArea.transform, "Type here...", 28);
        placeholder.color = new Color(1, 1, 1, 0.4f);
        Stretch(placeholder.gameObject);

        var text = CreateTMP("Text", textArea.transform, "", 28);
        Stretch(text.gameObject);

        var input = go.AddComponent<TMP_InputField>();
        input.textComponent = text;
        input.placeholder = placeholder;
        input.targetGraphic = img;
        return input;
    }

    private static void Stretch(GameObject go)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetAnchors(GameObject go, float minX, float minY, float maxX, float maxY, float width = 0, float height = 0)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(minX, minY);
        rt.anchorMax = new Vector2(maxX, maxY);
        if (width > 0 || height > 0)
            rt.sizeDelta = new Vector2(width, height);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
#endif
