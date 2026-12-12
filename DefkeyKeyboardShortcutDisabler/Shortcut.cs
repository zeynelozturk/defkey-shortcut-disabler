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
    public bool IsSupported()
    {
        const ShortcutModifiers allModifiers = ShortcutModifiers.Control | ShortcutModifiers.Alt |
            ShortcutModifiers.Shift | ShortcutModifiers.Windows;
        return Modifiers != ShortcutModifiers.None && (Modifiers & ~allModifiers) == 0 &&
            Key is >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9 or >= Keys.F1 and <= Keys.F24 or
                Keys.Space or Keys.Tab or Keys.Enter or Keys.Escape or Keys.Back or Keys.Insert or Keys.Delete or
                Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown or Keys.Left or Keys.Up or Keys.Right or Keys.Down;
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(ShortcutModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(ShortcutModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(ShortcutModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(ShortcutModifiers.Windows)) parts.Add("Win");
        parts.Add(Key is >= Keys.D0 and <= Keys.D9
            ? ((int)(Key - Keys.D0)).ToString()
            : Key == Keys.Space ? "Space" : Key.ToString());
        return string.Join(" + ", parts);
    }
}
