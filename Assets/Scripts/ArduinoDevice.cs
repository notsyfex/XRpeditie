using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;

#if UNITY_EDITOR
[UnityEditor.InitializeOnLoad]
#endif
[InputControlLayout(stateType = typeof(ArduinoState), displayName = "Arduino")]
public class ArduinoDevice : InputDevice
{
    static ArduinoDevice()
    {
        InputSystem.RegisterLayout<ArduinoDevice>();
    }

    // Calling this makes sure the static constructor also runs in a build
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
    }
}