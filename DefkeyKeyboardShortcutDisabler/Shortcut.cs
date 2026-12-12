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
