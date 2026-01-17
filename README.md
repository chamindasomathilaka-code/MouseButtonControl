# Mouse Button Control

A Windows utility to remap mouse buttons and create per-application profiles, similar to X Mouse Button Control.

## Features

- **Button Remapping**: Remap any mouse button to another button, keyboard key, or action
- **Per-Application Profiles**: Create different button configurations for different applications
- **System Tray Integration**: Runs quietly in the background with easy access from the system tray
- **Multiple Action Types**:
  - Disable button
  - Remap to another mouse button
  - Send keyboard key/shortcut
  - Run command/program
  - Open URL
  - Media controls (play/pause, volume, etc.)
- **Modifier Key Support**: Configure mappings that only activate with Ctrl, Shift, Alt, or Win keys
- **Auto-Detection**: Automatically detect which application is in focus and switch profiles

## Supported Mouse Buttons

- Left, Right, Middle buttons
- XButton1 (Back/Side button)
- XButton2 (Forward/Side button)
- Wheel Up, Down, Left, Right

## System Requirements

- Windows 10/11 (64-bit)
- .NET 10 Runtime (or use the self-contained executable)

## Usage

1. **Launch the application** - It will appear in the system tray
2. **Create profiles** - Add profiles for specific applications or use the default profile
3. **Add button mappings** - Configure what each button should do
4. **Save your settings** - Settings are automatically saved to `%AppData%\MouseButtonControl\settings.json`

### Creating Per-Application Profiles

1. Click "Add" to create a new profile
2. Give it a name (e.g., "Web Browser")
3. Click "Detect" and then click on the target application window
4. The process name will be captured automatically
5. Add your button mappings for that application

### Example Mappings

| Source Button   | Action        | Target     | Description           |
| --------------- | ------------- | ---------- | --------------------- |
| XButton1        | Send Key      | Alt+Left   | Browser Back          |
| XButton2        | Send Key      | Alt+Right  | Browser Forward       |
| Middle          | Media Control | Play/Pause | Toggle media playback |
| XButton1 + Ctrl | Send Key      | Ctrl+Z     | Undo                  |

## Building from Source

### Prerequisites

- Visual Studio 2022 or later with .NET desktop development workload
- .NET 10 SDK

### Build Commands

```bash
# Clone and navigate to the project
cd MouseButtonControl

# Build the solution
dotnet build

# Run the application
dotnet run --project MouseButtonControl.UI

# Publish as self-contained executable
dotnet publish MouseButtonControl.UI -c Release -o ./publish
```

The published executable will be in the `./publish` folder.

## Configuration File Location

Settings are stored in JSON format at:

```
%AppData%\MouseButtonControl\settings.json
```

## Keyboard Key Names

When configuring "Send Key" actions, you can use:

- Letters: A-Z
- Numbers: 0-9
- Function keys: F1-F12
- Special keys: ENTER, ESCAPE, SPACE, TAB, BACKSPACE, DELETE, INSERT
- Navigation: HOME, END, PAGEUP, PAGEDOWN, LEFT, UP, RIGHT, DOWN
- Modifiers are applied separately (Ctrl, Shift, Alt, Win)

## Hotkeys

- **Ctrl+Shift+F12**: Toggle hooks on/off (default, configurable)

## Known Limitations

- Some games using DirectInput or RawInput may not respond to simulated input
- Elevated (admin) applications require the tool to also run as administrator
- Anti-cheat software may block input hooks

## License

Open source - MIT License

## Troubleshooting

### Buttons not being remapped

- Ensure the application is running (check system tray)
- Verify hooks are enabled (right-click tray icon)
- Check that the correct profile is active for the application

### Application not detected

- Try running as administrator
- Some system applications may be protected

### Settings not saving

- Ensure you have write access to the AppData folder
- Click "Save" before closing the window
