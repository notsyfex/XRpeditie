using UnityEngine;
using UnityEngine.InputSystem;

public class ArduinoInputLogger : MonoBehaviour
{
    private const string LightSwitchName = "lightSwitch1";

    private readonly string[] _controlNames =
    {
        "button1",
        "button2",
        "button3",
        "button4",
        LightSwitchName
    };

    private InputAction[] _actions;

    private void Awake()
    {
        _actions = new InputAction[_controlNames.Length];

        for (int i = 0; i < _controlNames.Length; i++)
        {
            string controlName = _controlNames[i];

            InputAction action = new InputAction(
                controlName,
                InputActionType.Button,
                $"<ArduinoDevice>/{controlName}");

            if (controlName == LightSwitchName)
            {
                action.performed += context => Debug.Log($"{controlName}: ON");
                action.canceled += context => Debug.Log($"{controlName}: OFF");
            }
            else
            {
                action.performed += context => Debug.Log($"{controlName}: clicked");
            }

            _actions[i] = action;
        }
    }

    private void OnEnable()
    {
        foreach (InputAction action in _actions)
        {
            action.Enable();
        }
    }

    private void OnDisable()
    {
        foreach (InputAction action in _actions)
        {
            action.Disable();
        }
    }

    private void OnDestroy()
    {
        foreach (InputAction action in _actions)
        {
            action.Dispose();
        }
    }
}