# Defkey Keyboard Shortcut Disabler

Download page title **Keyboard Shortcut Disabler for Windows | Defkey**

Build and run on Windows with the .NET 10 Windows Desktop runtime and a .NET SDK that can target .NET 10.

```powershell
dotnet build DefkeyKeyboardShortcutDisabler.sln
dotnet run --project DefkeyKeyboardShortcutDisabler
```

Select **Record shortcut**, press a combination such as Ctrl+Shift+K, then select **Add shortcut**. Each shortcut needs at least one modifier. The shortcut matches the recorded modifiers exactly.

**Only checked shortcuts are blocked.** Uncheck a shortcut to restore it, or use **Pause all blocking** to let every shortcut through while keeping the list as it is. Use **Resume blocking** to start blocking the checked shortcuts again. The app saves the list locally and starts paused when you reopen it with checked shortcuts.

Closing the settings window leaves **Shortcut Disabler** running in the Windows notification area. Double-click its icon to reopen settings, or right-click for pause, resume, and exit.

Blocking applies to the current Windows desktop. Windows handles some system shortcuts separately, including Ctrl+Alt+Delete. Modifier keys themselves still pass through, so releasing Alt or Win can still activate a menu or Start.
