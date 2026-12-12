using System.ComponentModel;

namespace DefkeyKeyboardShortcutDisabler;

internal sealed class ShortcutDisablerForm : Form
{
    public const string AppName = "Defkey Keyboard Shortcut Disabler";
    private const string TrayLabel = "Shortcut Disabler";

    private readonly KeyboardBlocker _blocker = new();
    private readonly ContextMenuStrip _trayMenu = new();
    private readonly NotifyIcon _trayIcon;
    private readonly ToolStripMenuItem _trayStatus = new() { Enabled = false };
    private readonly ToolStripMenuItem _trayPause = new("Pause blocking");
    private readonly ToolStripMenuItem _trayRestore = new("Restore shortcut");
    private readonly Label _status = new() { AutoSize = true };
    private readonly CheckBox _control = new() { Text = "Ctrl", AutoSize = true };
    private readonly CheckBox _alt = new() { Text = "Alt", AutoSize = true };
    private readonly CheckBox _shift = new() { Text = "Shift", AutoSize = true };
    private readonly CheckBox _windows = new() { Text = "Win", AutoSize = true };
    private readonly ComboBox _key = new()
    {
        AccessibleName = "Shortcut key",
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 130
    };
    private readonly Button _block = new() { Text = "Block shortcut", AutoSize = true };
    private readonly Button _pause = new() { Text = "Pause blocking", AutoSize = true };
    private readonly Button _restore = new() { Text = "Restore shortcut", AutoSize = true };
    private bool _exiting;

    public ShortcutDisablerForm()
    {
        Text = AppName;
        Icon = SystemIcons.Application;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.Font;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        foreach (Keys key in SelectableKeys())
            _key.Items.Add(new Shortcut(ShortcutModifiers.None, key));

        var layout = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 1
        };

        layout.Controls.Add(new Label { Text = "Choose one shortcut to block.", AutoSize = true });
        layout.Controls.Add(CreateRow(_control, _alt, _shift, _windows, _key));
        layout.Controls.Add(CreateRow(_block, _pause, _restore));
        layout.Controls.Add(_status);
        layout.Controls.Add(new Label
        {
            Text = "Close this window to keep running in the notification area.",
            AutoSize = true
        });
        Controls.Add(layout);

        var settings = new ToolStripMenuItem("Open settings");
        settings.Click += (_, _) => OpenSettings();
        _trayPause.Click += (_, _) => TogglePause();
        _trayRestore.Click += (_, _) => RestoreShortcut();
        var exit = new ToolStripMenuItem("Exit");
        exit.Click += (_, _) =>
        {
            _exiting = true;
            Close();
        };
        _trayMenu.Items.AddRange([settings, _trayStatus, new ToolStripSeparator(), _trayPause, _trayRestore, exit]);

        _trayIcon = new NotifyIcon
        {
            Text = TrayLabel,
            Icon = Icon,
            ContextMenuStrip = _trayMenu,
            Visible = true
        };
        _trayIcon.MouseDoubleClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
                OpenSettings();
        };

        _block.Click += (_, _) => BlockShortcut();
        _pause.Click += (_, _) => TogglePause();
        _restore.Click += (_, _) => RestoreShortcut();
        _control.CheckedChanged += (_, _) => UpdateState();
        _alt.CheckedChanged += (_, _) => UpdateState();
        _shift.CheckedChanged += (_, _) => UpdateState();
        _windows.CheckedChanged += (_, _) => UpdateState();
        _key.SelectedIndexChanged += (_, _) => UpdateState();
        UpdateState();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!_exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _blocker.Dispose();
            _trayIcon?.Dispose();
            _trayMenu.Dispose();
        }

        base.Dispose(disposing);
    }

    private void OpenSettings()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private Shortcut? ReadSelection()
    {
        var modifiers = ShortcutModifiers.None;
        if (_control.Checked) modifiers |= ShortcutModifiers.Control;
        if (_alt.Checked) modifiers |= ShortcutModifiers.Alt;
        if (_shift.Checked) modifiers |= ShortcutModifiers.Shift;
        if (_windows.Checked) modifiers |= ShortcutModifiers.Windows;

        if (modifiers == ShortcutModifiers.None || _key.SelectedItem is not Shortcut choice)
            return null;

        return new Shortcut(modifiers, choice.Key);
    }

    private void BlockShortcut()
    {
        if (ReadSelection() is not { } shortcut)
            return;

        try
        {
            _blocker.Block(shortcut);
            UpdateState();
        }
        catch (Win32Exception ex)
        {
            MessageBox.Show(this, $"Windows could not start shortcut blocking.\n\n{ex.Message}",
                AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void TogglePause()
    {
        _blocker.IsPaused = !_blocker.IsPaused;
        UpdateState();
    }

    private void RestoreShortcut()
    {
        _blocker.Restore();
        UpdateState();
    }

    private void UpdateState()
    {
        var active = _blocker.SelectedShortcut;
        bool paused = _blocker.IsPaused;
        _status.Text = active is { } shortcut
            ? paused ? $"Paused · {shortcut}" : $"Blocking {shortcut}"
            : "No shortcut blocked";
        _trayStatus.Text = _status.Text;
        _block.Enabled = ReadSelection() is { } selection && (selection != active || paused);
        _pause.Enabled = _trayPause.Enabled = active.HasValue;
        _restore.Enabled = _trayRestore.Enabled = active.HasValue;
        _pause.Text = _trayPause.Text = paused ? "Resume blocking" : "Pause blocking";
    }

    private static FlowLayoutPanel CreateRow(params Control[] controls)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        foreach (Control control in controls)
        {
            control.Anchor = AnchorStyles.Left;
            row.Controls.Add(control);
        }
        return row;
    }

    private static IEnumerable<Keys> SelectableKeys()
    {
        for (Keys key = Keys.A; key <= Keys.Z; key++) yield return key;
        for (Keys key = Keys.D0; key <= Keys.D9; key++) yield return key;
        for (Keys key = Keys.F1; key <= Keys.F24; key++) yield return key;

        yield return Keys.Space;
        yield return Keys.Tab;
        yield return Keys.Enter;
        yield return Keys.Escape;
        yield return Keys.Back;
        yield return Keys.Insert;
        yield return Keys.Delete;
        yield return Keys.Home;
        yield return Keys.End;
        yield return Keys.PageUp;
        yield return Keys.PageDown;
        yield return Keys.Left;
        yield return Keys.Up;
        yield return Keys.Right;
        yield return Keys.Down;
    }
}
