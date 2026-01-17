using System.Runtime.InteropServices;
using MouseButtonControl.Core.Native;
using MouseButtonControl.Models;

namespace MouseButtonControl.Core.Hooks;

/// <summary>
/// Event arguments for mouse hook events
/// </summary>
public class MouseHookEventArgs : EventArgs
{
    public MouseButton Button { get; init; }
    public bool IsButtonDown { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public int WheelDelta { get; init; }
    public bool Handled { get; set; }
    public uint Time { get; init; }
    public IntPtr ExtraInfo { get; init; }
}

/// <summary>
/// Manages low-level mouse hooks for intercepting mouse events
/// </summary>
public class MouseHookManager : IDisposable
{
    private IntPtr _hookHandle = IntPtr.Zero;
    private NativeMethods.LowLevelMouseProc? _hookProc;
    private bool _disposed;
    private readonly object _lockObject = new object(); // Thread safety
    
    /// <summary>
    /// Fired when a mouse button event is intercepted
    /// </summary>
    public event EventHandler<MouseHookEventArgs>? MouseAction;
    
    /// <summary>
    /// Whether the hook is currently installed
    /// </summary>
    public bool IsHookInstalled => _hookHandle != IntPtr.Zero;
    
    /// <summary>
    /// Install the low-level mouse hook
    /// </summary>
    public bool InstallHook()
    {
        lock (_lockObject)
        {
            if (_hookHandle != IntPtr.Zero)
                return true; // Already installed
            
            // Keep a reference to prevent GC
            _hookProc = HookCallback;
            
            using var curProcess = System.Diagnostics.Process.GetCurrentProcess();
            using var curModule = curProcess.MainModule;
            
            if (curModule == null)
                return false;
            
            _hookHandle = NativeMethods.SetWindowsHookEx(
                NativeMethods.WH_MOUSE_LL,
                _hookProc,
                NativeMethods.GetModuleHandle(curModule.ModuleName),
                0);
            
            return _hookHandle != IntPtr.Zero;
        }
    }
    
    /// <summary>
    /// Uninstall the mouse hook
    /// </summary>
    public void UninstallHook()
    {
        lock (_lockObject)
        {
            if (_hookHandle != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hookHandle);
                _hookHandle = IntPtr.Zero;
                _hookProc = null;
            }
        }
    }
    
    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var hookStruct = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
            var args = CreateEventArgs((int)wParam, hookStruct);
            
            if (args != null)
            {
                MouseAction?.Invoke(this, args);
                
                if (args.Handled)
                {
                    // Block the original input
                    return (IntPtr)1;
                }
            }
        }
        
        return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }
    
    private MouseHookEventArgs? CreateEventArgs(int wParam, NativeMethods.MSLLHOOKSTRUCT hookStruct)
    {
        MouseButton button;
        bool isDown;
        int wheelDelta = 0;
        
        switch (wParam)
        {
            case NativeMethods.WM_LBUTTONDOWN:
                button = MouseButton.Left;
                isDown = true;
                break;
            case NativeMethods.WM_LBUTTONUP:
                button = MouseButton.Left;
                isDown = false;
                break;
            case NativeMethods.WM_RBUTTONDOWN:
                button = MouseButton.Right;
                isDown = true;
                break;
            case NativeMethods.WM_RBUTTONUP:
                button = MouseButton.Right;
                isDown = false;
                break;
            case NativeMethods.WM_MBUTTONDOWN:
                button = MouseButton.Middle;
                isDown = true;
                break;
            case NativeMethods.WM_MBUTTONUP:
                button = MouseButton.Middle;
                isDown = false;
                break;
            case NativeMethods.WM_XBUTTONDOWN:
                var xButton = NativeMethods.GetXButton(hookStruct.mouseData);
                button = xButton == NativeMethods.XBUTTON1 ? MouseButton.XButton1 : MouseButton.XButton2;
                isDown = true;
                break;
            case NativeMethods.WM_XBUTTONUP:
                xButton = NativeMethods.GetXButton(hookStruct.mouseData);
                button = xButton == NativeMethods.XBUTTON1 ? MouseButton.XButton1 : MouseButton.XButton2;
                isDown = false;
                break;
            case NativeMethods.WM_MOUSEWHEEL:
                wheelDelta = NativeMethods.GetWheelDelta(hookStruct.mouseData);
                button = wheelDelta > 0 ? MouseButton.WheelUp : MouseButton.WheelDown;
                isDown = true; // Wheel events are treated as "button down" only
                break;
            case NativeMethods.WM_MOUSEHWHEEL:
                wheelDelta = NativeMethods.GetWheelDelta(hookStruct.mouseData);
                button = wheelDelta > 0 ? MouseButton.WheelRight : MouseButton.WheelLeft;
                isDown = true;
                break;
            default:
                return null; // Mouse move or other unhandled event
        }
        
        return new MouseHookEventArgs
        {
            Button = button,
            IsButtonDown = isDown,
            X = hookStruct.pt.X,
            Y = hookStruct.pt.Y,
            WheelDelta = wheelDelta,
            Time = hookStruct.time,
            ExtraInfo = hookStruct.dwExtraInfo,
            Handled = false
        };
    }
    
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            UninstallHook();
            _disposed = true;
        }
    }
    
    ~MouseHookManager()
    {
        Dispose(false);
    }
}
