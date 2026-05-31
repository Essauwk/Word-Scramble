using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InputHandler : MonoBehaviour
{
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private OnScreenKeyboard keyboard;
    [SerializeField] private Button keyboardDoneButton;
    [SerializeField] private ScreenSaverManager screenSaverManager;

    public event Action<string> OnSubmitAttempt;

    private void Awake()
    {
        if (inputField != null)
        {
            inputField.onSelect.AddListener(_ => OpenKeyboard());
            inputField.onSubmit.AddListener(HandleSubmit);
        }

        if (keyboardDoneButton != null)
            keyboardDoneButton.onClick.AddListener(SubmitCurrent);
    }

    public void BindInputField(TMP_InputField field)
    {
        inputField = field;
        if (inputField != null)
        {
            inputField.onSelect.AddListener(_ => OpenKeyboard());
            inputField.onSubmit.AddListener(HandleSubmit);
        }
    }

    public void OpenKeyboard()
    {
        screenSaverManager?.ResetIdleTimer();
        if (keyboard == null || inputField == null) return;
        keyboard.OpenKeyboard(inputField.gameObject);
    }

    public void ClearInput()
    {
        if (inputField == null) return;
        inputField.text = string.Empty;
        inputField.ActivateInputField();
    }

    public string CurrentText => inputField != null ? inputField.text.Trim() : string.Empty;

    public void SetInteractable(bool interactable)
    {
        if (inputField != null) inputField.interactable = interactable;
    }

    public void SubmitCurrent()
    {
        HandleSubmit(CurrentText);
    }

    private void HandleSubmit(string text)
    {
        screenSaverManager?.ResetIdleTimer();
        OnSubmitAttempt?.Invoke(text.Trim());
    }

    public void HideKeyboard()
    {
        if (keyboard != null) keyboard.HideKeyboard();
    }
}
