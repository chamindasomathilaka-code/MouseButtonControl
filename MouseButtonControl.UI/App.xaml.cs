using System.Windows;
using System.Windows.Controls;
using H.NotifyIcon;
using MouseButtonControl.Core.Services;
using MouseButtonControl.Models;

namespace MouseButtonControl.UI;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private TaskbarIcon? _trayIcon;
    private RemapEngine? _remapEngine;
    private SettingsManager? _settingsManager;
    private AppSettings? _settings;
    private MainWindow? _mainWindow;
    private MenuItem? _enableMenuItem;
    
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        try
        {
            // Set up global exception handling
            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                MessageBox.Show($"Unhandled exception: {args.ExceptionObject}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            };
            
            DispatcherUnhandledException += (s, args) =>
            {
                MessageBox.Show($"UI Exception: {args.Exception.Message}\n\n{args.Exception.StackTrace}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };
            
            // Load settings
            _settingsManager = new SettingsManager();
            _settings = _settingsManager.Load();
            
            // Create remap engine
            _remapEngine = new RemapEngine(_settings);
            _remapEngine.ActiveProfileChanged += OnActiveProfileChanged;
            _remapEngine.RemapEvent += OnRemapEvent;
            
            // Create TaskbarIcon programmatically
            CreateTrayIcon();
            
            // Start the remap engine if enabled
            if (_settings.HooksEnabled)
            {
                _remapEngine.Start();
            }
            
            // Always show main window on first startup for now
            ShowMainWindow();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Startup error: {ex.Message}\n\n{ex.StackTrace}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
    
    private void CreateTrayIcon()
    {
        // Create context menu programmatically
        var contextMenu = new ContextMenu();
        
        var openItem = new MenuItem { Header = "Open Settings", FontWeight = FontWeights.Bold };
        openItem.Click += (s, e) => ShowMainWindow();
        contextMenu.Items.Add(openItem);
        
        contextMenu.Items.Add(new Separator());
        
        _enableMenuItem = new MenuItem { Header = "Enable Hooks", IsCheckable = true, IsChecked = _settings?.HooksEnabled ?? true };
        _enableMenuItem.Click += EnableHooks_Click;
        contextMenu.Items.Add(_enableMenuItem);
        
        contextMenu.Items.Add(new Separator());
        
        var exitItem = new MenuItem { Header = "Exit" };
        exitItem.Click += (s, e) => ExitApplication();
        contextMenu.Items.Add(exitItem);
        
        // Create tray icon
        _trayIcon = new TaskbarIcon
        {
            ToolTipText = "Mouse Button Control",
            ContextMenu = contextMenu,
            Icon = GenerateIcon()
        };
        
        _trayIcon.TrayLeftMouseDown += (s, args) => ShowMainWindow();
        
        // Force the icon to appear
        _trayIcon.ForceCreate();
    }
    
    private System.Drawing.Icon GenerateIcon()
    {
        // Create a simple 32x32 icon with a mouse symbol
        using var bitmap = new System.Drawing.Bitmap(32, 32);
        using var g = System.Drawing.Graphics.FromImage(bitmap);
        
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(System.Drawing.Color.Transparent);
        
        // Draw a simple mouse shape
        using var brush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(65, 105, 225)); // Royal blue
        using var pen = new System.Drawing.Pen(System.Drawing.Color.White, 2);
        
        // Mouse body
        g.FillEllipse(brush, 4, 6, 24, 20);
        g.DrawEllipse(pen, 4, 6, 24, 20);
        
        // Center line dividing buttons
        g.DrawLine(pen, 16, 6, 16, 16);
        
        // Scroll wheel
        g.FillEllipse(System.Drawing.Brushes.White, 13, 8, 6, 6);
        g.DrawEllipse(new System.Drawing.Pen(System.Drawing.Color.Gray, 1), 13, 8, 6, 6);
        
        var handle = bitmap.GetHicon();
        return System.Drawing.Icon.FromHandle(handle);
    }
    
    private void ShowMainWindow()
    {
        Dispatcher.Invoke(() =>
        {
            if (_mainWindow == null)
            {
                _mainWindow = new MainWindow(_settings!, _settingsManager!, _remapEngine!);
                _mainWindow.Closed += (s, e) => _mainWindow = null;
            }
            
            _mainWindow.Show();
            _mainWindow.Activate();
            _mainWindow.Topmost = true;  // Bring to front
            _mainWindow.Topmost = false; // Allow other windows to be on top again
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Focus();
        });
    }
    
    private void OnActiveProfileChanged(object? sender, Profile? profile)
    {
        if (_settings?.NotifyOnProfileChange == true && _trayIcon != null && profile != null)
        {
            Dispatcher.Invoke(() =>
            {
                _trayIcon.ToolTipText = $"Mouse Button Control - {profile.Name}";
            });
        }
    }
    
    private void OnRemapEvent(object? sender, string message)
    {
        if (_settings?.DebugLogging == true)
        {
            System.Diagnostics.Debug.WriteLine($"[Remap] {message}");
        }
    }
    
    private void EnableHooks_Click(object sender, RoutedEventArgs e)
    {
        if (_remapEngine == null || _settings == null) return;
        
        if (_enableMenuItem?.IsChecked == true)
        {
            _remapEngine.Start();
            _settings.HooksEnabled = true;
        }
        else
        {
            _remapEngine.Stop();
            _settings.HooksEnabled = false;
        }
        
        _settingsManager?.Save(_settings);
    }
    
    private void ExitApplication()
    {
        // Stop remap engine
        _remapEngine?.Stop();
        _remapEngine?.Dispose();
        
        // Save settings
        if (_settings != null)
            _settingsManager?.Save(_settings);
        
        // Dispose tray icon
        _trayIcon?.Dispose();
        
        // Shutdown application
        Shutdown();
    }
    
    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        _remapEngine?.Dispose();
        base.OnExit(e);
    }
}

