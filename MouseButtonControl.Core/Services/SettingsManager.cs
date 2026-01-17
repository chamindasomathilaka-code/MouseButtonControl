using System.Text.Json;
using System.Text.Json.Serialization;
using MouseButtonControl.Models;

namespace MouseButtonControl.Core.Services;

/// <summary>
/// Manages loading and saving application settings
/// </summary>
public class SettingsManager
{
    private readonly string _settingsPath;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };
    
    public SettingsManager()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var settingsFolder = Path.Combine(appData, "MouseButtonControl");
        Directory.CreateDirectory(settingsFolder);
        _settingsPath = Path.Combine(settingsFolder, "settings.json");
    }
    
    public SettingsManager(string settingsPath)
    {
        _settingsPath = settingsPath;
        var folder = Path.GetDirectoryName(settingsPath);
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);
    }
    
    /// <summary>
    /// Load settings from disk, or create default settings if none exist
    /// </summary>
    public AppSettings Load()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                // Security: Limit file size to prevent DoS
                var fileInfo = new FileInfo(_settingsPath);
                if (fileInfo.Length > 1_000_000) // 1 MB max
                {
                    Console.WriteLine("Settings file too large, using defaults");
                    return CreateDefaultSettings();
                }
                
                var json = File.ReadAllText(_settingsPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (settings != null)
                {
                    // Security: Validate and sanitize loaded settings
                    SanitizeSettings(settings);
                    return settings;
                }
            }
        }
        catch (JsonException)
        {
            // Security: Don't expose internal details in error messages
            Console.WriteLine($"Error parsing settings file: Invalid JSON format");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading settings: {ex.Message}");
        }
        
        // Create default settings
        return CreateDefaultSettings();
    }
    
    /// <summary>
    /// Security: Sanitize loaded settings to prevent injection attacks
    /// </summary>
    private static void SanitizeSettings(AppSettings settings)
    {
        // Limit number of profiles to prevent memory exhaustion
        const int MaxProfiles = 100;
        if (settings.Profiles.Count > MaxProfiles)
        {
            settings.Profiles = settings.Profiles.Take(MaxProfiles).ToList();
        }
        
        foreach (var profile in settings.Profiles)
        {
            // Limit mappings per profile
            const int MaxMappingsPerProfile = 50;
            if (profile.Mappings.Count > MaxMappingsPerProfile)
            {
                profile.Mappings = profile.Mappings.Take(MaxMappingsPerProfile).ToList();
            }
            
            // Sanitize string lengths to prevent buffer attacks
            profile.Name = TruncateString(profile.Name, 100);
            profile.Description = TruncateString(profile.Description, 500);
            profile.ProcessName = TruncateString(profile.ProcessName, 260);
            profile.WindowClass = TruncateString(profile.WindowClass, 256);
            profile.WindowTitlePattern = TruncateString(profile.WindowTitlePattern, 500);
            
            foreach (var mapping in profile.Mappings)
            {
                mapping.Description = TruncateString(mapping.Description, 200);
                mapping.KeyToSend = TruncateString(mapping.KeyToSend, 50);
                mapping.Command = TruncateString(mapping.Command, 260);
                mapping.Url = TruncateString(mapping.Url, 2048);
            }
        }
    }
    
    private static string TruncateString(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
            return value ?? string.Empty;
        return value.Length > maxLength ? value.Substring(0, maxLength) : value;
    }
    
    /// <summary>
    /// Save settings to disk
    /// </summary>
    public void Save(AppSettings settings)
    {
        try
        {
            // Security: Sanitize before saving
            SanitizeSettings(settings);
            
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            
            // Security: Write to temp file first, then atomic move
            var tempPath = _settingsPath + ".tmp";
            File.WriteAllText(tempPath, json);
            
            // Atomic replace
            if (File.Exists(_settingsPath))
            {
                File.Replace(tempPath, _settingsPath, null);
            }
            else
            {
                File.Move(tempPath, _settingsPath);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error saving settings: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Create default settings with a sample profile
    /// </summary>
    public static AppSettings CreateDefaultSettings()
    {
        var settings = new AppSettings();
        
        // Create a default profile with some example mappings
        var defaultProfile = new Profile
        {
            Name = "Default",
            Description = "Default profile - applies to all applications",
            IsDefault = true,
            IsEnabled = true,
            Mappings = new List<ButtonMapping>
            {
                // Example: XButton1 (Back) -> Browser Back
                new ButtonMapping
                {
                    SourceButton = MouseButton.XButton1,
                    ActionType = ActionType.SendKey,
                    KeyToSend = "Left",
                    KeyModifiers = ModifierKeys.Alt,
                    Description = "Browser Back",
                    IsEnabled = true
                },
                // Example: XButton2 (Forward) -> Browser Forward
                new ButtonMapping
                {
                    SourceButton = MouseButton.XButton2,
                    ActionType = ActionType.SendKey,
                    KeyToSend = "Right",
                    KeyModifiers = ModifierKeys.Alt,
                    Description = "Browser Forward",
                    IsEnabled = true
                }
            }
        };
        
        settings.Profiles.Add(defaultProfile);
        return settings;
    }
    
    /// <summary>
    /// Get the settings file path
    /// </summary>
    public string SettingsPath => _settingsPath;
}
