using System.Runtime.InteropServices;

namespace DefkeyKeyboardShortcutDisabler;

internal enum TrayCommand : uint
{
    TogglePause = 1,
    OpenSettings = 2,
    Exit = 3
}

internal static class NativeTrayMenu
{
    public static TrayCommand Show(nint owner, Point position, string pauseLabel, bool canPause, string status)
    {
        const uint grayed = 0x0001;
        const uint separator = 0x0800;
        const uint rightButton = 0x0002;
        const uint returnCommand = 0x0100;
        const uint noNotify = 0x0080;

        nint menu = CreatePopupMenu();
        if (menu == 0)
            return default;

        try
        {
            if (!AppendMenu(menu, canPause ? 0 : grayed, (nuint)TrayCommand.TogglePause, pauseLabel) ||
                !AppendMenu(menu, grayed, 0, status) ||
                !AppendMenu(menu, separator, 0, null) ||
                !AppendMenu(menu, 0, (nuint)TrayCommand.OpenSettings, "Open settings") ||
                !AppendMenu(menu, 0, (nuint)TrayCommand.Exit, "Exit"))
            {
                return default;
            }

            SetForegroundWindow(owner);
            uint command = TrackPopupMenu(menu, rightButton | returnCommand | noNotify,
                position.X, position.Y, 0, owner, 0);
            // Complete the foreground-window handoff so the next tray invocation works.
            PostMessage(owner, 0, 0, 0);
            return (TrayCommand)command;
        }
        finally
        {
            DestroyMenu(menu);
        }
    }

    [DllImport("user32.dll")]
    private static extern nint CreatePopupMenu();

    [DllImport("user32.dll", EntryPoint = "AppendMenuW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AppendMenu(nint menu, uint flags, nuint id, string? label);

    [DllImport("user32.dll")]
    private static extern uint TrackPopupMenu(nint menu, uint flags, int x, int y, int reserved, nint owner, nint bounds);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyMenu(nint menu);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(nint window);

    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(nint window, uint message, nuint wParam, nint lParam);
}
