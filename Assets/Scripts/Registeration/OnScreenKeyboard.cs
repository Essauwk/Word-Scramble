using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class OnScreenKeyboard : MonoBehaviour
{
    [Header("Keyboard Root")]
    [SerializeField] private GameObject keyboardPanel;

    [Header("Keys - assign all letter/number buttons here")]
    [SerializeField] private Button[] keyButtons;

    [Header("Special Keys")]
    [SerializeField] private Button backspaceButton;
    [SerializeField] private Button spaceButton;
    [SerializeField] private Button doneButton;

    [Header("Input Fields (Registration)")]
    [SerializeField] private TMP_InputField playerOneInput;
    [SerializeField] private TMP_InputField playerTwoInput;

    private TMP_InputField _activeInput;
    private bool _isShowing;
    private CanvasGroup _visibilityGroup;
    private bool _hideWithCanvasGroup;

    public bool IsVisible
    {
        get
        {
            if (_hideWithCanvasGroup && _visibilityGroup != null)
                return _visibilityGroup.alpha > 0.05f && gameObject.activeInHierarchy;
            return keyboardPanel != null && keyboardPanel.activeInHierarchy;
        }
    }

    private void Awake()
    {
        if (keyboardPanel == null || keyboardPanel == gameObject)
        {
            _hideWithCanvasGroup = true;
            _visibilityGroup = GetComponent<CanvasGroup>();
            if (_visibilityGroup == null)
                _visibilityGroup = gameObject.AddComponent<CanvasGroup>();
        }

        ApplyHiddenState();
    }

    private void Start()
    {
        if (keyButtons != null)
        {
            foreach (Button btn in keyButtons)
            {
                if (btn == null) continue;
                UIAnim.EnsureButtonFeedback(btn);
                string key = btn.GetComponentInChildren<TMP_Text>()?.text ?? "";
                btn.onClick.AddListener(() => TypeKey(key));
            }
        }

        if (backspaceButton != null)
        {
            UIAnim.EnsureButtonFeedback(backspaceButton);
            backspaceButton.onClick.AddListener(Backspace);
        }

        if (spaceButton != null)
        {
            UIAnim.EnsureButtonFeedback(spaceButton);
            spaceButton.onClick.AddListener(TypeSpace);
        }

        if (doneButton != null)
            UIAnim.EnsureButtonFeedback(doneButton);
    }

    public void OpenKeyboard(GameObject inputFieldGO)
    {
        TMP_InputField field = inputFieldGO.GetComponent<TMP_InputField>();
        if (field == null) field = inputFieldGO.GetComponentInParent<TMP_InputField>();
        if (field == null) return;

        if (_isShowing && _activeInput == field && IsVisible)
            return;

        _isShowing = true;
        _activeInput = field;

        if (!gameObject.activeInHierarchy)
            gameObject.SetActive(true);

        if (_hideWithCanvasGroup && _visibilityGroup != null)
        {
            _visibilityGroup.alpha = 1f;
            _visibilityGroup.blocksRaycasts = true;
            _visibilityGroup.interactable = true;
        }
        else if (keyboardPanel != null)
            keyboardPanel.SetActive(true);
    }

    public void HideKeyboard()
    {
        _isShowing = false;
        _activeInput = null;
        ApplyHiddenState();

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void ApplyHiddenState()
    {
        if (_hideWithCanvasGroup && _visibilityGroup != null)
        {
            _visibilityGroup.alpha = 0f;
            _visibilityGroup.blocksRaycasts = false;
            _visibilityGroup.interactable = false;
            return;
        }

        if (keyboardPanel != null)
            keyboardPanel.SetActive(false);
    }

    private void TypeKey(string key)
    {
        if (_activeInput == null) return;
        _activeInput.text += key;
        _activeInput.caretPosition = _activeInput.text.Length;
    }

    private void Backspace()
    {
        if (_activeInput == null || _activeInput.text.Length == 0) return;
        _activeInput.text = _activeInput.text[..^1];
        _activeInput.caretPosition = _activeInput.text.Length;
    }

    private void TypeSpace()
    {
        TypeKey(" ");
    }
}
