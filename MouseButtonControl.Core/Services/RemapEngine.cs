using System.Diagnostics;
using System.Text.RegularExpressions;
using MouseButtonControl.Core.Hooks;
using MouseButtonControl.Core.Input;
using MouseButtonControl.Core.Native;
using MouseButtonControl.Models;

namespace MouseButtonControl.Core.Services;

/// <summary>
/// The main remapping engine that processes mouse events and applies button mappings
/// </summary>
public class RemapEngine : IDisposable
{
    private readonly MouseHookManager _hookManager;
    private readonly ApplicationDetector _appDetector;
    private AppSettings _settings;
    private bool _disposed;
    
    /// <summary>
    /// Event fired when the active profile changes
    /// </summary>
    public event EventHandler<Profile?>? ActiveProfileChanged;
    
    /// <summary>
    /// Event fired when remapping occurs (for logging/debugging)
    /// </summary>
    public event EventHandler<string>? RemapEvent;
    
    /// <summary>
    /// The currently active profile
    /// </summary>
    public Profile? CurrentProfile { get; private set; }
    
    /// <summary>
    /// Whether the remap engine is currently enabled
    /// </summary>
    public bool IsEnabled { get; private set; }
    
    public RemapEngine(AppSettings settings)
    {
        _settings = settings;
        _hookManager = new MouseHookManager();
        _appDetector = new ApplicationDetector();
        _hookManager.MouseAction += OnMouseAction;
    }
    
    /// <summary>
    /// Update settings (e.g., when profiles change)
    /// </summary>
    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
    }
    
    /// <summary>
    /// Start the remap engine
    /// </summary>
    public bool Start()
    {
        if (IsEnabled)
            return true;
        
        var result = _hookManager.InstallHook();
        IsEnabled = result;
        return result;
    }
    
    /// <summary>
    /// Stop the remap engine
    /// </summary>
    public void Stop()
    {
        _hookManager.UninstallHook();
        IsEnabled = false;
    }
    
    private void OnMouseAction(object? sender, MouseHookEventArgs e)
    {
        // Skip our own injected events
        if (InputInjector.IsInjectedEvent(e.ExtraInfo))
            return;
        
        // Find matching profile
        var profile = FindMatchingProfile();
        
        if (profile != CurrentProfile)
        {
            CurrentProfile = profile;
            ActiveProfileChanged?.Invoke(this, profile);
        }
        
        if (profile == null)
            return;
        
        // Find matching mapping
        var mapping = FindMatchingMapping(profile, e);
        
        if (mapping == null || !mapping.IsEnabled)
            return;
        
        // Handle the mapping
        ProcessMapping(mapping, e);
    }
    
    private Profile? FindMatchingProfile()
    {
        // Check for manual override
        if (_settings.ActiveProfileOverride.HasValue)
        {
            var overrideProfile = _settings.Profiles
                .FirstOrDefault(p => p.Id == _settings.ActiveProfileOverride.Value && p.IsEnabled);
            if (overrideProfile != null)
                return overrideProfile;
        }
        
        // Get foreground app info
        var appInfo = _appDetector.GetForegroundApp();
        
        // Find app-specific profile (sorted by priority)
        var matchingProfile = _settings.Profiles
            .Where(p => p.IsEnabled && !p.IsDefault && !string.IsNullOrEmpty(p.ProcessName))
            .OrderByDescending(p => p.Priority)
            .FirstOrDefault(p => MatchesApplication(p, appInfo));
        
        if (matchingProfile != null)
            return matchingProfile;
        
        // Fall back to default profile
        return _settings.Profiles.FirstOrDefault(p => p.IsEnabled && p.IsDefault);
    }
    
    private static bool MatchesApplication(Profile profile, ForegroundAppInfo appInfo)
    {
        // Match process name
        if (!string.IsNullOrEmpty(profile.ProcessName))
        {
            if (!string.Equals(profile.ProcessName, appInfo.ProcessName, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        
        // Match window class (optional)
        if (!string.IsNullOrEmpty(profile.WindowClass))
        {
            if (!string.Equals(profile.WindowClass, appInfo.WindowClass, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        
        // Match window title pattern (optional)
        if (!string.IsNullOrEmpty(profile.WindowTitlePattern))
        {
            var pattern = WildcardToRegex(profile.WindowTitlePattern);
            if (!Regex.IsMatch(appInfo.WindowTitle, pattern, RegexOptions.IgnoreCase))
                return false;
        }
        
        return true;
    }
    
    private static string WildcardToRegex(string pattern)
    {
        // Security: Limit pattern length to prevent ReDoS
        if (pattern.Length > 200)
            pattern = pattern.Substring(0, 200);
        
        // Use non-greedy matching to reduce backtracking
        return "^" + Regex.Escape(pattern).Replace("\\*", ".*?").Replace("\\?", ".") + "$";
    }
    
    private static readonly Regex SafeRegex = new Regex(@".*", RegexOptions.Compiled, TimeSpan.FromMilliseconds(100));
    
    private ButtonMapping? FindMatchingMapping(Profile profile, MouseHookEventArgs e)
    {
        var currentModifiers = GetCurrentModifiers();
        
        return profile.Mappings
            .Where(m => m.IsEnabled && m.SourceButton == e.Button)
            .FirstOrDefault(m => m.RequiredModifiers == currentModifiers || 
                                  (m.RequiredModifiers == ModifierKeys.None && currentModifiers == ModifierKeys.None));
    }
    
    private static ModifierKeys GetCurrentModifiers()
    {
        var modifiers = ModifierKeys.None;
        
        if (NativeMethods.IsKeyPressed(NativeMethods.VK_CONTROL))
            modifiers |= ModifierKeys.Ctrl;
        if (NativeMethods.IsKeyPressed(NativeMethods.VK_SHIFT))
            modifiers |= ModifierKeys.Shift;
        if (NativeMethods.IsKeyPressed(NativeMethods.VK_MENU))
            modifiers |= ModifierKeys.Alt;
        if (NativeMethods.IsKeyPressed(NativeMethods.VK_LWIN) || NativeMethods.IsKeyPressed(NativeMethods.VK_RWIN))
            modifiers |= ModifierKeys.Win;
        
        return modifiers;
    }
    
    private void ProcessMapping(ButtonMapping mapping, MouseHookEventArgs e)
    {
        RemapEvent?.Invoke(this, $"Processing: {mapping}");
        
        switch (mapping.ActionType)
        {
            case ActionType.Disabled:
                // Block the input
                e.Handled = true;
                break;
                
            case ActionType.RemapToButton:
                e.Handled = true;
                if (e.IsButtonDown)
                    InputInjector.SendMouseButtonDown(mapping.TargetButton);
                else
                    InputInjector.SendMouseButtonUp(mapping.TargetButton);
                break;
                
            case ActionType.SendKey:
                if (e.IsButtonDown && !string.IsNullOrEmpty(mapping.KeyToSend))
                {
                    e.Handled = true;
                    var vk = ParseVirtualKey(mapping.KeyToSend);
                    if (vk > 0)
                    {
                        InputInjector.SendKeyWithModifiers(vk, mapping.KeyModifiers);
                    }
                }
                else if (!e.IsButtonDown)
                {
                    e.Handled = true; // Also block the button up
                }
                break;
                
            case ActionType.RunCommand:
                if (e.IsButtonDown && !string.IsNullOrEmpty(mapping.Command))
                {
                    e.Handled = true;
                    try
                    {
                        // Security: Validate command before execution
                        var sanitizedCommand = SanitizeCommand(mapping.Command);
                        if (sanitizedCommand != null)
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = sanitizedCommand,
                                UseShellExecute = true,
                                Arguments = "" // Prevent argument injection
                            });
                        }
                        else
                        {
                            RemapEvent?.Invoke(this, $"Blocked potentially dangerous command: {mapping.Command}");
                        }
                    }
                    catch (Exception ex)
                    {
                        RemapEvent?.Invoke(this, $"Error running command: {ex.Message}");
                    }
                }
                break;
                
            case ActionType.OpenUrl:
                if (e.IsButtonDown && !string.IsNullOrEmpty(mapping.Url))
                {
                    e.Handled = true;
                    try
                    {
                        // Security: Validate URL to only allow safe schemes
                        if (IsValidUrl(mapping.Url))
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = mapping.Url,
                                UseShellExecute = true
                            });
                        }
                        else
                        {
                            RemapEvent?.Invoke(this, $"Blocked invalid or dangerous URL: {mapping.Url}");
                        }
                    }
                    catch (Exception ex)
                    {
                        RemapEvent?.Invoke(this, $"Error opening URL: {ex.Message}");
                    }
                }
                break;
                
            case ActionType.MediaControl:
                if (e.IsButtonDown)
                {
                    e.Handled = true;
                    InputInjector.SendMediaKey(mapping.MediaAction);
                }
                break;
                
            case ActionType.Passthrough:
            default:
                // Do nothing, let the original event pass through
                break;
        }
    }
    
    private static ushort ParseVirtualKey(string keyName)
    {
        // Try to parse as a number (virtual key code)
        if (ushort.TryParse(keyName, out ushort vk))
            return vk;
        
        // Try to parse as hex
        if (keyName.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            if (ushort.TryParse(keyName.Substring(2), System.Globalization.NumberStyles.HexNumber, null, out vk))
                return vk;
        }
        
        // Map common key names
        return keyName.ToUpperInvariant() switch
        {
            "A" => 0x41, "B" => 0x42, "C" => 0x43, "D" => 0x44, "E" => 0x45,
            "F" => 0x46, "G" => 0x47, "H" => 0x48, "I" => 0x49, "J" => 0x4A,
            "K" => 0x4B, "L" => 0x4C, "M" => 0x4D, "N" => 0x4E, "O" => 0x4F,
            "P" => 0x50, "Q" => 0x51, "R" => 0x52, "S" => 0x53, "T" => 0x54,
            "U" => 0x55, "V" => 0x56, "W" => 0x57, "X" => 0x58, "Y" => 0x59,
            "Z" => 0x5A,
            "0" => 0x30, "1" => 0x31, "2" => 0x32, "3" => 0x33, "4" => 0x34,
            "5" => 0x35, "6" => 0x36, "7" => 0x37, "8" => 0x38, "9" => 0x39,
            "F1" => 0x70, "F2" => 0x71, "F3" => 0x72, "F4" => 0x73,
            "F5" => 0x74, "F6" => 0x75, "F7" => 0x76, "F8" => 0x77,
            "F9" => 0x78, "F10" => 0x79, "F11" => 0x7A, "F12" => 0x7B,
            "ENTER" or "RETURN" => 0x0D,
            "ESCAPE" or "ESC" => 0x1B,
            "SPACE" => 0x20,
            "TAB" => 0x09,
            "BACKSPACE" or "BACK" => 0x08,
            "DELETE" or "DEL" => 0x2E,
            "INSERT" or "INS" => 0x2D,
            "HOME" => 0x24,
            "END" => 0x23,
            "PAGEUP" or "PGUP" => 0x21,
            "PAGEDOWN" or "PGDN" => 0x22,
            "LEFT" => 0x25,
            "UP" => 0x26,
            "RIGHT" => 0x27,
            "DOWN" => 0x28,
            "PRINTSCREEN" or "PRTSC" => 0x2C,
            "PAUSE" => 0x13,
            "CAPSLOCK" => 0x14,
            "NUMLOCK" => 0x90,
            "SCROLLLOCK" => 0x91,
            "COPY" => 0x43, // Will need Ctrl modifier
            "PASTE" => 0x56, // Will need Ctrl modifier
            "CUT" => 0x58, // Will need Ctrl modifier
            "UNDO" => 0x5A, // Will need Ctrl modifier
            _ => 0
        };
    }
    
    #region Security Validation Methods
    
    /// <summary>
    /// Dangerous command patterns that should never be executed
    /// </summary>
    private static readonly string[] DangerousCommandPatterns = new[]
    {
        "cmd", "cmd.exe", "powershell", "powershell.exe", "pwsh", "pwsh.exe",
        "wscript", "wscript.exe", "cscript", "cscript.exe",
        "mshta", "mshta.exe", "regsvr32", "regsvr32.exe",
        "rundll32", "rundll32.exe", "certutil", "certutil.exe",
        "bitsadmin", "bitsadmin.exe", "msiexec", "msiexec.exe",
        "net", "net.exe", "netsh", "netsh.exe", "sc", "sc.exe",
        "schtasks", "schtasks.exe", "reg", "reg.exe", "regedit", "regedit.exe",
        "taskkill", "taskkill.exe", "shutdown", "shutdown.exe",
        "format", "format.com", "del", "erase", "rmdir", "rd"
    };
    
    /// <summary>
    /// Validates and sanitizes a command before execution
    /// </summary>
    private static string? SanitizeCommand(string command)
    {
        if (string.IsNullOrWhiteSpace(command))
            return null;
        
        // Limit command length to prevent buffer overflow attacks
        if (command.Length > 260)
            return null;
        
        // Get just the filename/command part (not arguments)
        var commandLower = command.Trim().ToLowerInvariant();
        var commandFileName = Path.GetFileName(commandLower);
        
        // Block dangerous shell interpreters and system commands
        foreach (var dangerous in DangerousCommandPatterns)
        {
            if (commandFileName.Equals(dangerous, StringComparison.OrdinalIgnoreCase) ||
                commandFileName.StartsWith(dangerous + " ", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
        }
        
        // Block commands with special shell characters that could enable injection
        if (command.Contains('|') || command.Contains('&') || 
            command.Contains(';') || command.Contains('`') ||
            command.Contains("$(") || command.Contains("${") ||
            command.Contains(">>") || command.Contains("<<"))
        {
            return null;
        }
        
        // Block UNC paths that could access network resources
        if (command.StartsWith(@"\\"))
            return null;
        
        // If it's a path, verify it exists and is an executable
        if (command.Contains(Path.DirectorySeparatorChar) || command.Contains(Path.AltDirectorySeparatorChar))
        {
            if (!File.Exists(command))
                return null;
            
            var extension = Path.GetExtension(command).ToLowerInvariant();
            var allowedExtensions = new[] { ".exe", ".lnk", ".msc" };
            if (!allowedExtensions.Contains(extension))
                return null;
        }
        
        return command;
    }
    
    /// <summary>
    /// Allowed URL schemes for security
    /// </summary>
    private static readonly string[] AllowedUrlSchemes = new[] { "http", "https" };
    
    /// <summary>
    /// Validates that a URL is safe to open
    /// </summary>
    private static bool IsValidUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return false;
        
        // Limit URL length
        if (url.Length > 2048)
            return false;
        
        // Must be a valid URI with allowed scheme
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return false;
        
        // Only allow http and https schemes
        // Blocks: javascript:, file:, data:, vbscript:, etc.
        return AllowedUrlSchemes.Contains(uri.Scheme.ToLowerInvariant());
    }
    
    #endregion
    
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                Stop();
                _hookManager.Dispose();
            }
            _disposed = true;
        }
    }
}
