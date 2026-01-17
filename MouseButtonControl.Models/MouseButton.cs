namespace MouseButtonControl.Models;

/// <summary>
/// Represents mouse buttons that can be remapped
/// </summary>
public enum MouseButton
{
    None = 0,
    Left = 1,
    Right = 2,
    Middle = 3,
    XButton1 = 4,  // Back/Side button
    XButton2 = 5,  // Forward/Side button
    WheelUp = 6,
    WheelDown = 7,
    WheelLeft = 8,
    WheelRight = 9
}

/// <summary>
/// Represents keyboard modifier keys
/// </summary>
[Flags]
public enum ModifierKeys
{
    None = 0,
    Ctrl = 1,
    Shift = 2,
    Alt = 4,
    Win = 8
}

/// <summary>
/// Represents the type of action to perform
/// </summary>
public enum ActionType
{
    /// <summary>Perform no action (disable button)</summary>
    Disabled,
    
    /// <summary>Remap to another mouse button</summary>
    RemapToButton,
    
    /// <summary>Send a keyboard key or shortcut</summary>
    SendKey,
    
    /// <summary>Execute a command or open a file</summary>
    RunCommand,
    
    /// <summary>Simulate the original button (passthrough)</summary>
    Passthrough,
    
    /// <summary>Open a specific URL</summary>
    OpenUrl,
    
    /// <summary>Media control (play/pause, next, previous, etc.)</summary>
    MediaControl
}

/// <summary>
/// Media control actions
/// </summary>
public enum MediaAction
{
    PlayPause,
    Stop,
    NextTrack,
    PreviousTrack,
    VolumeUp,
    VolumeDown,
    Mute
}
