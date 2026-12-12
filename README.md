# Defkey Keyboard Shortcut Disabler

Download page title **Keyboard Shortcut Disabler for Windows | Defkey**

Build and run on Windows with the .NET 10 Windows Desktop runtime and a .NET SDK that can target .NET 10.

```powershell
dotnet build DefkeyKeyboardShortcutDisabler.sln
dotnet run --project DefkeyKeyboardShortcutDisabler
```

Choose one or more modifiers and a key, then select **Block shortcut**. The shortcut matches the selected modifiers exactly. Use **Pause blocking** to let it through temporarily, **Resume blocking** to block it again, or **Restore shortcut** to clear the active block.

Closing the settings window leaves **Shortcut Disabler** running in the Windows notification area. Double-click its icon to reopen settings, or right-click for pause, restore, and exit. The selection lasts for the current app session.

Blocking applies to the current Windows desktop. Windows handles some system shortcuts separately, including Ctrl+Alt+Delete. Modifier keys themselves still pass through, so releasing Alt or Win can still activate a menu or Start.
