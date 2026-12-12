namespace DefkeyKeyboardShortcutDisabler;

[Flags]
internal enum ShortcutModifiers
{
    None = 0,
    Control = 1,
    Alt = 2,
    Shift = 4,
    Windows = 8
}

internal readonly record struct Shortcut(ShortcutModifiers Modifiers, Keys Key)
{
    public static Shortcut WindowsKeyAlone { get; } = new(ShortcutModifiers.None, Keys.LWin);

    public bool CanRecord() => IsSupported() &&
        (Modifiers != ShortcutModifiers.None || Key is Keys.CapsLock or Keys.NumLock || LaunchKeyName(Key) is not null);

    public bool IsSupported()
    {
        if (Modifiers == ShortcutModifiers.None)
            return StandaloneName(Key) is not null;

        const ShortcutModifiers allModifiers = ShortcutModifiers.Control | ShortcutModifiers.Alt |
            ShortcutModifiers.Shift | ShortcutModifiers.Windows;
        return (Modifiers & ~allModifiers) == 0 &&
            (LaunchKeyName(Key) is not null || Key is >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9 or >= Keys.F1 and <= Keys.F24 or
                Keys.Space or Keys.Tab or Keys.Enter or Keys.Escape or Keys.Back or Keys.Insert or Keys.Delete or
                Keys.CapsLock or Keys.NumLock or
                Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown or Keys.Left or Keys.Up or Keys.Right or Keys.Down);
    }

    public override string ToString()
    {
        if (Modifiers == ShortcutModifiers.None && StandaloneName(Key) is { } name)
            return name;

        var parts = new List<string>();
        if (Modifiers.HasFlag(ShortcutModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(ShortcutModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(ShortcutModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(ShortcutModifiers.Windows)) parts.Add("Win");
        parts.Add(Key is >= Keys.D0 and <= Keys.D9
            ? ((int)(Key - Keys.D0)).ToString()
            : StandaloneName(Key) ?? Key.ToString());
        return string.Join(" + ", parts);
    }

    private static string? StandaloneName(Keys key) => key switch
    {
        Keys.LWin => "Windows key alone",
        Keys.MediaPlayPause => "Play/Pause",
        Keys.MediaNextTrack => "Next track",
        Keys.MediaPreviousTrack => "Previous track",
        Keys.VolumeMute => "Mute",
        Keys.VolumeUp => "Volume up",
        Keys.VolumeDown => "Volume down",
        Keys.CapsLock => "Caps Lock",
        Keys.NumLock => "Num Lock",
        _ => LaunchKeyName(key)
    };

    private static string? LaunchKeyName(Keys key) => key switch
    {
        Keys.BrowserBack => "Browser Back",
        Keys.BrowserForward => "Browser Forward",
        Keys.BrowserRefresh => "Browser Refresh",
        Keys.BrowserStop => "Browser Stop",
        Keys.BrowserSearch => "Browser Search",
        Keys.BrowserFavorites => "Browser Favorites",
        Keys.BrowserHome => "Browser Home",
        Keys.LaunchMail => "Launch Mail",
        Keys.SelectMedia => "Launch Media",
        Keys.LaunchApplication1 => "Launch App 1",
        Keys.LaunchApplication2 => "Launch App 2",
        _ => null
    };
}
