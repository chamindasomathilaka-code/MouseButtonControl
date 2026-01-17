using System.Text.Json.Serialization;

namespace MouseButtonControl.Models;

/// <summary>
/// A profile containing button mappings, optionally for a specific application
/// </summary>
public class Profile
{
    /// <summary>
    /// Unique identifier for this profile
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();
    
    /// <summary>
    /// Display name for this profile
    /// </summary>
    public string Name { get; set; } = "New Profile";
    
    /// <summary>
    /// Description of this profile
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// Whether this profile is enabled
    /// </summary>
    public bool IsEnabled { get; set; } = true;
    
    /// <summary>
    /// If true, this profile applies globally (when no app-specific profile matches)
    /// </summary>
    public bool IsDefault { get; set; }
    
    /// <summary>
    /// Process name to match (e.g., "notepad.exe")
    /// If null/empty, profile must be the default profile or manually activated
    /// </summary>
    public string? ProcessName { get; set; }
    
    /// <summary>
    /// Window class name to match (optional, for more specific matching)
    /// </summary>
    public string? WindowClass { get; set; }
    
    /// <summary>
    /// Window title pattern to match (supports wildcards)
    /// </summary>
    public string? WindowTitlePattern { get; set; }
    
    /// <summary>
    /// The button mappings for this profile
    /// </summary>
    public List<ButtonMapping> Mappings { get; set; } = new();
    
    /// <summary>
    /// Priority for profile matching (higher = checked first)
    /// </summary>
    public int Priority { get; set; } = 0;
    
    /// <summary>
    /// Date this profile was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    
    /// <summary>
    /// Date this profile was last modified
    /// </summary>
    public DateTime ModifiedAt { get; set; } = DateTime.Now;
    
    public override string ToString() => Name;
}
