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

    private void Start()
    {
        if (keyboardPanel != null) keyboardPanel.SetActive(false);

        if (keyButtons != null)
        {
            foreach (Button btn in keyButtons)
            {
                if (btn == null) continue;
                string key = btn.GetComponentInChildren<TMP_Text>()?.text ?? "";
                btn.onClick.AddListener(() => TypeKey(key));
            }
        }

        if (backspaceButton != null) backspaceButton.onClick.AddListener(Backspace);
        if (spaceButton != null)     spaceButton.onClick.AddListener(TypeSpace);
        if (doneButton != null)      doneButton.onClick.AddListener(HideKeyboard);
    }

    public void OpenKeyboard(GameObject inputFieldGO)
    {
        TMP_InputField field = inputFieldGO.GetComponent<TMP_InputField>();
        if (field == null) field = inputFieldGO.GetComponentInParent<TMP_InputField>();
        if (field == null) return;

        _isShowing   = true;
        _activeInput = field;

        if (keyboardPanel != null) keyboardPanel.SetActive(true);
    }

    public void HideKeyboard()
    {
        _isShowing   = false;
        _activeInput = null;

        if (keyboardPanel != null) keyboardPanel.SetActive(false);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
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
