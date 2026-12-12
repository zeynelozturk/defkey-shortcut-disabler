namespace DefkeyKeyboardShortcutDisabler;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var instance = new Mutex(true, @"Local\DefkeyKeyboardShortcutDisabler", out bool firstInstance);
        if (!firstInstance)
        {
            MessageBox.Show("Shortcut Disabler is already running in the notification area.",
                ShortcutDisablerForm.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        using var form = new ShortcutDisablerForm();
        Application.Run(form);
    }
}
