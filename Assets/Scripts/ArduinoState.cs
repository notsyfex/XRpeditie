using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

public struct ArduinoState : IInputStateTypeInfo
{
    public FourCC format
    {
        get { return new FourCC('A', 'R', 'D', 'U'); }
    }

    // Each control uses one bit of this number
    [InputControl(name = "button1", layout = "Button", bit = 0, displayName = "Button 1")]
    [InputControl(name = "button2", layout = "Button", bit = 1, displayName = "Button 2")]
    [InputControl(name = "button3", layout = "Button", bit = 2, displayName = "Button 3")]
    [InputControl(name = "button4", layout = "Button", bit = 3, displayName = "Button 4")]
    [InputControl(name = "lightSwitch1", layout = "Button", bit = 4, displayName = "Light Switch 1")]
    public uint Buttons;
}