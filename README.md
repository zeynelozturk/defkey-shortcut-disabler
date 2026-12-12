# Defkey Keyboard Shortcut Disabler

Block keyboard shortcuts you keep hitting by accident.

![Defkey Keyboard Shortcut Disabler showing two blocked shortcuts and the Pause all blocking button](docs/screenshot.png)

## Download

Get the Windows x64 ZIP from [GitHub Releases](https://github.com/zeynelozturk/defkey-shortcut-disabler/releases). Unzip it, then open **DefkeyKeyboardShortcutDisabler.exe**. No installer is needed.

## Use it

1. Select **Record shortcut**, press the shortcut, and select **Add shortcut**.
2. Uncheck a shortcut to let it through. Select **Pause all blocking** to let every shortcut through.
3. When you reopen the app, select **Resume blocking** to block your saved, checked shortcuts again.

Use **Add from presets** for the Windows key on its own, media and volume buttons, Caps Lock, or Num Lock.

Closing the window keeps the app running in the Windows notification area. Double-click its icon to reopen it, or right-click and choose **Exit** to stop it.

## Shortcut limits

Blocking applies to the current Windows desktop. Windows handles some system shortcuts separately, including Ctrl+Alt+Delete. Modifier keys themselves still pass through, so releasing Alt or Win can still activate a menu or Start.

- Windows reserves **Win+L** for locking the PC. Shortcut Disabler can’t block it.
- **Alt+Tab** may still switch windows even when its shortcut is checked.
- The recorder doesn’t yet support punctuation shortcuts such as **Ctrl+/** or **Ctrl+-**.
- Browser, Calculator, and other special buttons can be recorded if the keyboard sends a standard Windows key event. Some keyboards handle these buttons in their own software.

## License

[MIT](LICENSE)
