using System.Text;
using MouseButtonControl.Core.Native;

namespace MouseButtonControl.Core.Services;

/// <summary>
/// Provides information about the current foreground application
/// </summary>
public class ForegroundAppInfo
{
    public uint ProcessId { get; init; }
    public string ProcessName { get; init; } = string.Empty;
    public string WindowTitle { get; init; } = string.Empty;
    public string WindowClass { get; init; } = string.Empty;
    public string ExecutablePath { get; init; } = string.Empty;
    public IntPtr WindowHandle { get; init; }
}

/// <summary>
/// Detects and caches information about the foreground application
/// </summary>
public class ApplicationDetector
{
    private ForegroundAppInfo? _cachedInfo;
    private IntPtr _cachedWindowHandle;
    private DateTime _lastUpdate = DateTime.MinValue;
    private readonly TimeSpan _cacheExpiry = TimeSpan.FromMilliseconds(100);
    
    /// <summary>
    /// Get information about the current foreground application
    /// </summary>
    public ForegroundAppInfo GetForegroundApp()
    {
        var hWnd = NativeMethods.GetForegroundWindow();
        
        // Return cached info if window hasn't changed and cache is fresh
        if (_cachedInfo != null && 
            _cachedWindowHandle == hWnd && 
            DateTime.Now - _lastUpdate < _cacheExpiry)
        {
            return _cachedInfo;
        }
        
        _cachedWindowHandle = hWnd;
        _cachedInfo = GetAppInfo(hWnd);
        _lastUpdate = DateTime.Now;
        
        return _cachedInfo;
    }
    
    private static ForegroundAppInfo GetAppInfo(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
        {
            return new ForegroundAppInfo();
        }
        
        // Get process ID
        NativeMethods.GetWindowThreadProcessId(hWnd, out uint processId);
        
        // Get window title
        var titleBuilder = new StringBuilder(256);
        NativeMethods.GetWindowText(hWnd, titleBuilder, titleBuilder.Capacity);
        
        // Get window class
        var classBuilder = new StringBuilder(256);
        NativeMethods.GetClassName(hWnd, classBuilder, classBuilder.Capacity);
        
        // Get process name and executable path
        string processName = string.Empty;
        string executablePath = string.Empty;
        
        try
        {
            var hProcess = NativeMethods.OpenProcess(
                NativeMethods.PROCESS_QUERY_INFORMATION | NativeMethods.PROCESS_VM_READ,
                false,
                processId);
            
            if (hProcess != IntPtr.Zero)
            {
                try
                {
                    var pathBuilder = new StringBuilder(1024);
                    if (NativeMethods.GetModuleFileNameEx(hProcess, IntPtr.Zero, pathBuilder, pathBuilder.Capacity) > 0)
                    {
                        executablePath = pathBuilder.ToString();
                        processName = Path.GetFileName(executablePath);
                    }
                }
                finally
                {
                    NativeMethods.CloseHandle(hProcess);
                }
            }
        }
        catch
        {
            // If we can't get process info, try using Process class
            try
            {
                using var process = System.Diagnostics.Process.GetProcessById((int)processId);
                processName = process.ProcessName + ".exe";
            }
            catch
            {
                // Ignore - process may have exited
            }
        }
        
        return new ForegroundAppInfo
        {
            ProcessId = processId,
            ProcessName = processName,
            WindowTitle = titleBuilder.ToString(),
            WindowClass = classBuilder.ToString(),
            ExecutablePath = executablePath,
            WindowHandle = hWnd
        };
    }
    
    /// <summary>
    /// Clear the cached information
    /// </summary>
    public void ClearCache()
    {
        _cachedInfo = null;
        _cachedWindowHandle = IntPtr.Zero;
        _lastUpdate = DateTime.MinValue;
    }
}
