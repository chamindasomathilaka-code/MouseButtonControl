using System.Text.Json.Serialization;

namespace MouseButtonControl.Models;

/// <summary>
/// Application-wide settings
/// </summary>
public class AppSettings
{
    /// <summary>
    /// Whether the application should start with Windows
    /// </summary>
    public bool StartWithWindows { get; set; } = false;
    
    /// <summary>
    /// Whether to start minimized to system tray
    /// </summary>
    public bool StartMinimized { get; set; } = false;
    
    /// <summary>
    /// Whether mouse hooks are currently active
    /// </summary>
    public bool HooksEnabled { get; set; } = true;
    
    /// <summary>
    /// Whether to show notifications
    /// </summary>
    public bool ShowNotifications { get; set; } = true;
    
    /// <summary>
    /// Whether to show a notification when profile changes
    /// </summary>
    public bool NotifyOnProfileChange { get; set; } = true;
    
    /// <summary>
    /// Hotkey to toggle hooks on/off (e.g., "Ctrl+Shift+M")
    /// </summary>
    public string? ToggleHotkey { get; set; } = "Ctrl+Shift+F12";
    
    /// <summary>
    /// Enable debug logging
    /// </summary>
    public bool DebugLogging { get; set; } = false;
    
    /// <summary>
    /// All configured profiles
    /// </summary>
    public List<Profile> Profiles { get; set; } = new();
    
    /// <summary>
    /// ID of the currently active manual profile override (null = auto-detect)
    /// </summary>
    public Guid? ActiveProfileOverride { get; set; }
    
    /// <summary>
    /// Last window position X
    /// </summary>
    public double WindowX { get; set; } = 100;
    
    /// <summary>
    /// Last window position Y
    /// </summary>
    public double WindowY { get; set; } = 100;
    
    /// <summary>
    /// Last window width
    /// </summary>
    public double WindowWidth { get; set; } = 800;
    
    /// <summary>
    /// Last window height
    /// </summary>
    public double WindowHeight { get; set; } = 600;
}
