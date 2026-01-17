using System.Runtime.InteropServices;
using System.Security.Cryptography;
using MouseButtonControl.Core.Native;
using MouseButtonControl.Models;

namespace MouseButtonControl.Core.Input;

/// <summary>
/// Injects mouse and keyboard input events
/// </summary>
public static class InputInjector
{
    // Security: Use a cryptographically random marker that changes each session
    // This prevents attackers from spoofing our injected events
    private static readonly IntPtr InjectedMarker;
    
    static InputInjector()
    {
        // Generate a random 32-bit value for this session
        byte[] randomBytes = new byte[4];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(randomBytes);
        }
        InjectedMarker = new IntPtr(BitConverter.ToInt32(randomBytes, 0));
    }
    
    /// <summary>
    /// Check if an event was injected by us
    /// </summary>
    public static bool IsInjectedEvent(IntPtr extraInfo)
    {
        return extraInfo == InjectedMarker;
    }
    
    /// <summary>
    /// Send a mouse button down event
    /// </summary>
    public static void SendMouseButtonDown(MouseButton button)
    {
        var input = CreateMouseInput(button, true);
        if (input.HasValue)
        {
            var inputs = new NativeMethods.INPUT[] { input.Value };
            NativeMethods.SendInput(1, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
        }
    }
    
    /// <summary>
    /// Send a mouse button up event
    /// </summary>
    public static void SendMouseButtonUp(MouseButton button)
    {
        var input = CreateMouseInput(button, false);
        if (input.HasValue)
        {
            var inputs = new NativeMethods.INPUT[] { input.Value };
            NativeMethods.SendInput(1, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
        }
    }
    
    /// <summary>
    /// Send a mouse button click (down + up)
    /// </summary>
    public static void SendMouseClick(MouseButton button)
    {
        SendMouseButtonDown(button);
        SendMouseButtonUp(button);
    }
    
    /// <summary>
    /// Send a keyboard key press
    /// </summary>
    public static void SendKeyDown(ushort virtualKeyCode)
    {
        var input = new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_KEYBOARD,
            ki = new NativeMethods.KEYBDINPUT
            {
                wVk = virtualKeyCode,
                wScan = 0,
                dwFlags = NativeMethods.KEYEVENTF_KEYDOWN,
                time = 0,
                dwExtraInfo = InjectedMarker
            }
        };
        
        var inputs = new NativeMethods.INPUT[] { input };
        NativeMethods.SendInput(1, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
    }
    
    /// <summary>
    /// Send a keyboard key release
    /// </summary>
    public static void SendKeyUp(ushort virtualKeyCode)
    {
        var input = new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_KEYBOARD,
            ki = new NativeMethods.KEYBDINPUT
            {
                wVk = virtualKeyCode,
                wScan = 0,
                dwFlags = NativeMethods.KEYEVENTF_KEYUP,
                time = 0,
                dwExtraInfo = InjectedMarker
            }
        };
        
        var inputs = new NativeMethods.INPUT[] { input };
        NativeMethods.SendInput(1, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
    }
    
    /// <summary>
    /// Send a keyboard key tap (down + up)
    /// </summary>
    public static void SendKeyTap(ushort virtualKeyCode)
    {
        SendKeyDown(virtualKeyCode);
        SendKeyUp(virtualKeyCode);
    }
    
    /// <summary>
    /// Send a key combination with modifiers
    /// </summary>
    public static void SendKeyWithModifiers(ushort virtualKeyCode, ModifierKeys modifiers)
    {
        // Press modifiers
        if (modifiers.HasFlag(ModifierKeys.Ctrl))
            SendKeyDown(NativeMethods.VK_CONTROL);
        if (modifiers.HasFlag(ModifierKeys.Shift))
            SendKeyDown(NativeMethods.VK_SHIFT);
        if (modifiers.HasFlag(ModifierKeys.Alt))
            SendKeyDown(NativeMethods.VK_MENU);
        if (modifiers.HasFlag(ModifierKeys.Win))
            SendKeyDown(NativeMethods.VK_LWIN);
        
        // Send the key
        SendKeyTap(virtualKeyCode);
        
        // Release modifiers (in reverse order)
        if (modifiers.HasFlag(ModifierKeys.Win))
            SendKeyUp(NativeMethods.VK_LWIN);
        if (modifiers.HasFlag(ModifierKeys.Alt))
            SendKeyUp(NativeMethods.VK_MENU);
        if (modifiers.HasFlag(ModifierKeys.Shift))
            SendKeyUp(NativeMethods.VK_SHIFT);
        if (modifiers.HasFlag(ModifierKeys.Ctrl))
            SendKeyUp(NativeMethods.VK_CONTROL);
    }
    
    /// <summary>
    /// Send a media key
    /// </summary>
    public static void SendMediaKey(MediaAction action)
    {
        ushort vk = action switch
        {
            MediaAction.PlayPause => NativeMethods.VK_MEDIA_PLAY_PAUSE,
            MediaAction.Stop => NativeMethods.VK_MEDIA_STOP,
            MediaAction.NextTrack => NativeMethods.VK_MEDIA_NEXT_TRACK,
            MediaAction.PreviousTrack => NativeMethods.VK_MEDIA_PREV_TRACK,
            MediaAction.VolumeUp => NativeMethods.VK_VOLUME_UP,
            MediaAction.VolumeDown => NativeMethods.VK_VOLUME_DOWN,
            MediaAction.Mute => NativeMethods.VK_VOLUME_MUTE,
            _ => 0
        };
        
        if (vk != 0)
            SendKeyTap(vk);
    }
    
    private static NativeMethods.INPUT? CreateMouseInput(MouseButton button, bool isDown)
    {
        uint flags = 0;
        uint mouseData = 0;
        
        switch (button)
        {
            case MouseButton.Left:
                flags = isDown ? NativeMethods.MOUSEEVENTF_LEFTDOWN : NativeMethods.MOUSEEVENTF_LEFTUP;
                break;
            case MouseButton.Right:
                flags = isDown ? NativeMethods.MOUSEEVENTF_RIGHTDOWN : NativeMethods.MOUSEEVENTF_RIGHTUP;
                break;
            case MouseButton.Middle:
                flags = isDown ? NativeMethods.MOUSEEVENTF_MIDDLEDOWN : NativeMethods.MOUSEEVENTF_MIDDLEUP;
                break;
            case MouseButton.XButton1:
                flags = isDown ? NativeMethods.MOUSEEVENTF_XDOWN : NativeMethods.MOUSEEVENTF_XUP;
                mouseData = NativeMethods.XBUTTON1;
                break;
            case MouseButton.XButton2:
                flags = isDown ? NativeMethods.MOUSEEVENTF_XDOWN : NativeMethods.MOUSEEVENTF_XUP;
                mouseData = NativeMethods.XBUTTON2;
                break;
            case MouseButton.WheelUp:
                flags = NativeMethods.MOUSEEVENTF_WHEEL;
                mouseData = 120; // WHEEL_DELTA
                break;
            case MouseButton.WheelDown:
                flags = NativeMethods.MOUSEEVENTF_WHEEL;
                mouseData = unchecked((uint)-120);
                break;
            case MouseButton.WheelLeft:
                flags = NativeMethods.MOUSEEVENTF_HWHEEL;
                mouseData = unchecked((uint)-120);
                break;
            case MouseButton.WheelRight:
                flags = NativeMethods.MOUSEEVENTF_HWHEEL;
                mouseData = 120;
                break;
            default:
                return null;
        }
        
        return new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_MOUSE,
            mi = new NativeMethods.MOUSEINPUT
            {
                dx = 0,
                dy = 0,
                mouseData = mouseData,
                dwFlags = flags,
                time = 0,
                dwExtraInfo = InjectedMarker
            }
        };
    }
}
