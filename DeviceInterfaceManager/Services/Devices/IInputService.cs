using System;
using DeviceInterfaceManager.Models.Devices;

namespace DeviceInterfaceManager.Services.Devices;

public interface IInputService
{
    public IInputs? Inputs { get; }
    
    public event EventHandler<SwitchPositionChangedEventArgs> SwitchPositionChanged;
    public event EventHandler<AnalogValueChangedEventArgs> AnalogValueChanged;
}

public class SwitchPositionChangedEventArgs(int position, bool isPressed) : EventArgs
{
    public readonly int Position = position;
    public readonly bool IsPressed = isPressed;
}

public class AnalogValueChangedEventArgs(int position, int value) : EventArgs
{
    public readonly int Position = position;
    public readonly int Value = value;
}