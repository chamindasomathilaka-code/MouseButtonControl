using System.Text.Json.Serialization;

namespace MouseButtonControl.Models;

/// <summary>
/// Defines a button mapping configuration
/// </summary>
public class ButtonMapping
{
    /// <summary>
    /// The source mouse button to intercept
    /// </summary>
    public MouseButton SourceButton { get; set; } = MouseButton.None;
    
    /// <summary>
    /// Modifier keys required for this mapping to activate
    /// </summary>
    public ModifierKeys RequiredModifiers { get; set; } = ModifierKeys.None;
    
    /// <summary>
    /// The type of action to perform
    /// </summary>
    public ActionType ActionType { get; set; } = ActionType.Passthrough;
    
    /// <summary>
    /// Target mouse button (when ActionType is RemapToButton)
    /// </summary>
    public MouseButton TargetButton { get; set; } = MouseButton.None;
    
    /// <summary>
    /// Key to send (when ActionType is SendKey)
    /// Virtual key code or key name
    /// </summary>
    public string? KeyToSend { get; set; }
    
    /// <summary>
    /// Modifier keys to apply with the key
    /// </summary>
    public ModifierKeys KeyModifiers { get; set; } = ModifierKeys.None;
    
    /// <summary>
    /// Command to run (when ActionType is RunCommand)
    /// </summary>
    public string? Command { get; set; }
    
    /// <summary>
    /// URL to open (when ActionType is OpenUrl)
    /// </summary>
    public string? Url { get; set; }
    
    /// <summary>
    /// Media action (when ActionType is MediaControl)
    /// </summary>
    public MediaAction MediaAction { get; set; } = MediaAction.PlayPause;
    
    /// <summary>
    /// Whether this mapping is enabled
    /// </summary>
    public bool IsEnabled { get; set; } = true;
    
    /// <summary>
    /// Description of this mapping for UI display
    /// </summary>
    public string? Description { get; set; }
    
    public override string ToString()
    {
        return ActionType switch
        {
            ActionType.Disabled => $"{SourceButton} → Disabled",
            ActionType.RemapToButton => $"{SourceButton} → {TargetButton}",
            ActionType.SendKey => $"{SourceButton} → Key: {KeyToSend}",
            ActionType.RunCommand => $"{SourceButton} → Run: {Command}",
            ActionType.OpenUrl => $"{SourceButton} → URL: {Url}",
            ActionType.MediaControl => $"{SourceButton} → Media: {MediaAction}",
            _ => $"{SourceButton} → Passthrough"
        };
    }
}
