using System.Windows;
using System.Windows.Controls;
using MouseButtonControl.Core.Services;
using MouseButtonControl.Models;

namespace MouseButtonControl.UI;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly SettingsManager _settingsManager;
    private readonly RemapEngine _remapEngine;
    private readonly ApplicationDetector _appDetector;
    private Profile? _selectedProfile;
    private bool _isLoading;
    private bool _hasUnsavedChanges;
    
    public MainWindow(AppSettings settings, SettingsManager settingsManager, RemapEngine remapEngine)
    {
        InitializeComponent();
        
        _settings = settings;
        _settingsManager = settingsManager;
        _remapEngine = remapEngine;
        _appDetector = new ApplicationDetector();
        
        // Set up combo box item sources for DataGrid
        SetupDataGridComboBoxes();
        
        // Subscribe to profile changes
        _remapEngine.ActiveProfileChanged += OnActiveProfileChanged;
        
        // Load initial state
        LoadProfiles();
        UpdateStatus();
        
        // Restore window position
        if (_settings.WindowX > 0 && _settings.WindowY > 0)
        {
            Left = _settings.WindowX;
            Top = _settings.WindowY;
        }
        if (_settings.WindowWidth > 0 && _settings.WindowHeight > 0)
        {
            Width = _settings.WindowWidth;
            Height = _settings.WindowHeight;
        }
    }
    
    private void SetupDataGridComboBoxes()
    {
        var sourceButtonColumn = (DataGridComboBoxColumn)MappingsGrid.Columns[1];
        sourceButtonColumn.ItemsSource = Enum.GetValues<MouseButton>();
        
        var actionTypeColumn = (DataGridComboBoxColumn)MappingsGrid.Columns[2];
        actionTypeColumn.ItemsSource = Enum.GetValues<ActionType>();
        
        var targetButtonColumn = (DataGridComboBoxColumn)MappingsGrid.Columns[3];
        targetButtonColumn.ItemsSource = Enum.GetValues<MouseButton>();
    }
    
    private void LoadProfiles()
    {
        _isLoading = true;
        ProfilesList.ItemsSource = null;
        ProfilesList.ItemsSource = _settings.Profiles;
        
        if (_settings.Profiles.Count > 0)
        {
            ProfilesList.SelectedIndex = 0;
        }
        _isLoading = false;
    }
    
    private void LoadProfile(Profile profile)
    {
        _isLoading = true;
        _selectedProfile = profile;
        
        ProfileName.Text = profile.Name;
        ProfileDescription.Text = profile.Description ?? "";
        ProfileProcessName.Text = profile.ProcessName ?? "";
        ProfileIsDefault.IsChecked = profile.IsDefault;
        ProfileIsEnabled.IsChecked = profile.IsEnabled;
        
        MappingsGrid.ItemsSource = null;
        MappingsGrid.ItemsSource = profile.Mappings;
        
        ProfileEditor.IsEnabled = true;
        
        // Show/hide panels
        WelcomePanel.Visibility = Visibility.Collapsed;
        ProfileSettingsPanel.Visibility = Visibility.Visible;
        
        _isLoading = false;
    }
    
    private void SaveCurrentProfile()
    {
        if (_selectedProfile == null) return;
        
        _selectedProfile.Name = ProfileName.Text;
        _selectedProfile.Description = ProfileDescription.Text;
        _selectedProfile.ProcessName = string.IsNullOrWhiteSpace(ProfileProcessName.Text) ? null : ProfileProcessName.Text;
        _selectedProfile.IsDefault = ProfileIsDefault.IsChecked == true;
        _selectedProfile.IsEnabled = ProfileIsEnabled.IsChecked == true;
        _selectedProfile.ModifiedAt = DateTime.Now;
        
        // If this is set as default, unset other defaults
        if (_selectedProfile.IsDefault)
        {
            foreach (var p in _settings.Profiles.Where(p => p.Id != _selectedProfile.Id))
            {
                p.IsDefault = false;
            }
        }
        
        _hasUnsavedChanges = true;
    }
    
    private void UpdateStatus()
    {
        EnableToggle.IsChecked = _remapEngine.IsEnabled;
        StatusText.Text = _remapEngine.IsEnabled ? "Active" : "Disabled";
        StatusBadge.Background = _remapEngine.IsEnabled ? 
            new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(39, 174, 96)) : 
            new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(149, 165, 166));
        
        var activeProfile = _remapEngine.CurrentProfile;
        ActiveProfileText.Text = activeProfile != null ? 
            $"Active Profile: {activeProfile.Name}" : "Active Profile: None";
    }
    
    private void OnActiveProfileChanged(object? sender, Profile? profile)
    {
        Dispatcher.Invoke(() =>
        {
            ActiveProfileText.Text = profile != null ? 
                $"Active Profile: {profile.Name}" : "Active Profile: None";
        });
    }
    
    #region Event Handlers
    
    private void ProfilesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoading) return;
        
        if (ProfilesList.SelectedItem is Profile profile)
        {
            LoadProfile(profile);
        }
        else
        {
            ProfileEditor.IsEnabled = false;
            _selectedProfile = null;
            // Show welcome panel when no profile selected
            WelcomePanel.Visibility = Visibility.Visible;
            ProfileSettingsPanel.Visibility = Visibility.Collapsed;
        }
    }
    
    private void ProfileChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoading) return;
        SaveCurrentProfile();
        
        // Refresh the list display
        var selectedIndex = ProfilesList.SelectedIndex;
        ProfilesList.ItemsSource = null;
        ProfilesList.ItemsSource = _settings.Profiles;
        ProfilesList.SelectedIndex = selectedIndex;
    }
    
    private void ProfileChanged(object sender, TextChangedEventArgs e)
    {
        if (_isLoading) return;
        SaveCurrentProfile();
        
        // Refresh the list display
        var selectedIndex = ProfilesList.SelectedIndex;
        ProfilesList.ItemsSource = null;
        ProfilesList.ItemsSource = _settings.Profiles;
        ProfilesList.SelectedIndex = selectedIndex;
    }
    
    private void AddProfile_Click(object sender, RoutedEventArgs e)
    {
        var newProfile = new Profile
        {
            Name = "New Profile",
            IsEnabled = true
        };
        _settings.Profiles.Add(newProfile);
        LoadProfiles();
        ProfilesList.SelectedItem = newProfile;
        _hasUnsavedChanges = true;
    }
    
    private void RemoveProfile_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedProfile == null) return;
        
        var result = MessageBox.Show(
            $"Are you sure you want to delete the profile '{_selectedProfile.Name}'?",
            "Confirm Delete",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        
        if (result == MessageBoxResult.Yes)
        {
            _settings.Profiles.Remove(_selectedProfile);
            LoadProfiles();
            _hasUnsavedChanges = true;
        }
    }
    
    private void CopyProfile_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedProfile == null) return;
        
        var copiedProfile = new Profile
        {
            Name = _selectedProfile.Name + " (Copy)",
            Description = _selectedProfile.Description,
            ProcessName = _selectedProfile.ProcessName,
            WindowClass = _selectedProfile.WindowClass,
            WindowTitlePattern = _selectedProfile.WindowTitlePattern,
            IsDefault = false,
            IsEnabled = true,
            Priority = _selectedProfile.Priority,
            Mappings = _selectedProfile.Mappings.Select(m => new ButtonMapping
            {
                SourceButton = m.SourceButton,
                RequiredModifiers = m.RequiredModifiers,
                ActionType = m.ActionType,
                TargetButton = m.TargetButton,
                KeyToSend = m.KeyToSend,
                KeyModifiers = m.KeyModifiers,
                Command = m.Command,
                Url = m.Url,
                MediaAction = m.MediaAction,
                IsEnabled = m.IsEnabled,
                Description = m.Description
            }).ToList()
        };
        
        _settings.Profiles.Add(copiedProfile);
        LoadProfiles();
        ProfilesList.SelectedItem = copiedProfile;
        _hasUnsavedChanges = true;
    }
    
    private void AddMapping_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedProfile == null) return;
        
        var newMapping = new ButtonMapping
        {
            SourceButton = MouseButton.XButton1,
            ActionType = ActionType.Passthrough,
            IsEnabled = true,
            Description = "New Mapping"
        };
        
        _selectedProfile.Mappings.Add(newMapping);
        MappingsGrid.ItemsSource = null;
        MappingsGrid.ItemsSource = _selectedProfile.Mappings;
        MappingsGrid.SelectedItem = newMapping;
        _hasUnsavedChanges = true;
    }
    
    private void RemoveMapping_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedProfile == null) return;
        if (MappingsGrid.SelectedItem is not ButtonMapping mapping) return;
        
        _selectedProfile.Mappings.Remove(mapping);
        MappingsGrid.ItemsSource = null;
        MappingsGrid.ItemsSource = _selectedProfile.Mappings;
        _hasUnsavedChanges = true;
    }
    
    private void MappingsGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        _hasUnsavedChanges = true;
    }
    
    private void DetectProcess_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            "Click on the window of the application you want to detect.\n\nThe process name will be captured in 3 seconds.",
            "Detect Process",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
        
        // Start a timer to detect after 3 seconds
        var timer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(3)
        };
        timer.Tick += (s, args) =>
        {
            timer.Stop();
            _appDetector.ClearCache();
            var appInfo = _appDetector.GetForegroundApp();
            
            if (!string.IsNullOrEmpty(appInfo.ProcessName))
            {
                ProfileProcessName.Text = appInfo.ProcessName;
                MessageBox.Show($"Detected: {appInfo.ProcessName}\nWindow: {appInfo.WindowTitle}",
                    "Process Detected", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Could not detect process. Please try again.",
                    "Detection Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };
        timer.Start();
    }
    
    private void EnableToggle_Click(object sender, RoutedEventArgs e)
    {
        if (EnableToggle.IsChecked == true)
        {
            _remapEngine.Start();
        }
        else
        {
            _remapEngine.Stop();
        }
        _settings.HooksEnabled = _remapEngine.IsEnabled;
        UpdateStatus();
        _hasUnsavedChanges = true;
    }
    
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        SaveCurrentProfile();
        _settingsManager.Save(_settings);
        _remapEngine.UpdateSettings(_settings);
        _hasUnsavedChanges = false;
        MessageBox.Show("Settings saved successfully!", "Saved", MessageBoxButton.OK, MessageBoxImage.Information);
    }
    
    private void MinimizeToTray_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }
    
    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_hasUnsavedChanges)
        {
            var result = MessageBox.Show(
                "You have unsaved changes. Do you want to save before closing?",
                "Unsaved Changes",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                SaveCurrentProfile();
                _settingsManager.Save(_settings);
                _remapEngine.UpdateSettings(_settings);
            }
            else if (result == MessageBoxResult.Cancel)
            {
                e.Cancel = true;
                return;
            }
        }
        
        // Save window position
        _settings.WindowX = Left;
        _settings.WindowY = Top;
        _settings.WindowWidth = Width;
        _settings.WindowHeight = Height;
        _settingsManager.Save(_settings);
        
        // Hide instead of close (keep running in tray)
        e.Cancel = true;
        Hide();
    }
    
    #endregion
}