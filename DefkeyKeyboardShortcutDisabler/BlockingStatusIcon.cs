namespace DefkeyKeyboardShortcutDisabler;

internal sealed class BlockingStatusIcon : IDisposable
{
    public BlockingStatusIcon(string name)
    {
        using var stream = typeof(BlockingStatusIcon).Assembly.GetManifestResourceStream($"Defkey.{name}.ico")
            ?? throw new InvalidOperationException($"The {name} icon resource is missing.");
        using var window = new Icon(stream, SystemInformation.IconSize);
        stream.Position = 0;
        using var tray = new Icon(stream, SystemInformation.SmallIconSize);
        Window = (Icon)window.Clone();
        Tray = (Icon)tray.Clone();
        Banner = window.ToBitmap();
    }

    public Icon Window { get; }
    public Icon Tray { get; }
    public Bitmap Banner { get; }

    public void Dispose()
    {
        Banner.Dispose();
        Tray.Dispose();
        Window.Dispose();
    }
}
