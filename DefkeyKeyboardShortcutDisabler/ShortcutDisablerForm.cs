using System.ComponentModel;
using System.Text.Json;

namespace DefkeyKeyboardShortcutDisabler;

internal sealed class ShortcutDisablerForm : Form
{
    public const string AppName = "Defkey Keyboard Shortcut Disabler";
    private const string TrayLabel = "Shortcut Disabler";

    private readonly ShortcutSettings _settings;
    private readonly Font _headingFont = new(SystemFonts.MessageBoxFont!, FontStyle.Bold);
    private readonly KeyboardBlocker _blocker = new();
    private readonly ContextMenuStrip _trayMenu = new();
    private readonly NotifyIcon _trayIcon;
    private readonly Icon _windowIcon = LoadAppIcon(SystemInformation.IconSize);
    private readonly Icon _trayImage = LoadAppIcon(SystemInformation.SmallIconSize);
    private readonly ToolStripMenuItem _trayStatus = new() { Enabled = false };
    private readonly ToolStripMenuItem _trayPause = new();
    private readonly Label _status = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label _statusDetail = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Button _pause = new ShortcutButton("");
    private readonly Button _record = new ShortcutButton("Record shortcut", primary: true);
    private readonly Button _add = new ShortcutButton("Add shortcut", primary: true);
    private readonly TableLayoutPanel _recorder = CreateSection(ShortcutAppearance.RowSurface, rounded: true);
    private readonly Label _recordHint = new() { AutoSize = true };
    private readonly TextBox _capturedShortcut = new()
    {
        ReadOnly = true,
        AccessibleName = "Recorded shortcut",
        Dock = DockStyle.Fill
    };
    private readonly TableLayoutPanel _list = new() { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 1 };
    private readonly Panel _listScroll = new() { AutoScroll = true, Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly Label _footer = new() { AutoSize = true, Text = "All apps  ·  Saved on this device" };
    private List<ShortcutRule> _rules = [];
    private Shortcut? _draft;
    private bool _paused;
    private bool _listening;
    private bool _canSave = true;
    private bool _exiting;

    public ShortcutDisablerForm() : this(new ShortcutSettings())
    {
    }

    internal ShortcutDisablerForm(ShortcutSettings settings)
    {
        _settings = settings;
        Text = AppName;
        Icon = _windowIcon;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(580, 412);
        MinimumSize = new Size(520, 410);
        Font = SystemFonts.MessageBoxFont;
        BackColor = SystemColors.Window;

        BuildLayout();
        LoadRules();
        RebuildList();

        var open = new ToolStripMenuItem("Open settings");
        open.Click += (_, _) => OpenSettings();
        _trayPause.Click += (_, _) => TogglePause();
        var exit = new ToolStripMenuItem("Exit");
        exit.Click += (_, _) =>
        {
            _exiting = true;
            Close();
        };
        _trayMenu.Items.AddRange([_trayPause, _trayStatus, new ToolStripSeparator(), open, exit]);
        _trayIcon = new NotifyIcon
        {
            Text = TrayLabel,
            Icon = _trayImage,
            ContextMenuStrip = _trayMenu,
            Visible = true
        };
        _trayIcon.MouseDoubleClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
                OpenSettings();
        };
        UpdateStatus();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_recorder.Visible && keyData == Keys.Escape)
        {
            CloseRecorder();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (_listening)
            CloseRecorder();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!_exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            CloseRecorder();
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
            _headingFont.Dispose();
        }

        base.Dispose(disposing);
        if (disposing)
        {
            _windowIcon.Dispose();
            _trayImage.Dispose();
        }
    }

    private static Icon LoadAppIcon(Size size)
    {
        using var stream = typeof(ShortcutDisablerForm).Assembly.GetManifestResourceStream("Defkey.ShortcutDisabler.ico")
            ?? throw new InvalidOperationException("The app icon resource is missing.");
        using var icon = new Icon(stream, size);
        return (Icon)icon.Clone();
    }

    private void BuildLayout()
    {
        var layout = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 5,
            Dock = DockStyle.Fill,
            Padding = new Padding(22)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var statusCard = CreateSection(ShortcutAppearance.StatusSurface, rounded: true);
        _status.Font = _headingFont;
        _status.Margin = new Padding(0, 2, 8, 3);
        _statusDetail.Margin = new Padding(0, 0, 8, 2);
        _pause.Anchor = AnchorStyles.Right;
        _pause.Click += (_, _) => TogglePause();
        statusCard.Controls.Add(_status, 0, 0);
        statusCard.Controls.Add(_statusDetail, 0, 1);
        statusCard.Controls.Add(_pause, 1, 0);
        statusCard.SetRowSpan(_pause, 2);
        statusCard.Margin = new Padding(0, 0, 0, 17);
        layout.Controls.Add(statusCard, 0, 0);

        var header = CreateSection(Color.Empty);
        var heading = new Label
        {
            Text = "Shortcuts",
            Font = _status.Font,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = Padding.Empty
        };
        _record.Anchor = AnchorStyles.Right;
        _record.Click += (_, _) => StartRecording();
        header.Controls.Add(heading, 0, 0);
        header.Controls.Add(_record, 1, 0);
        layout.Controls.Add(header, 0, 1);

        _recordHint.Margin = new Padding(0, 0, 0, 6);
        _capturedShortcut.Margin = new Padding(0, 0, 0, 6);
        var recordActions = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Anchor = AnchorStyles.Right,
            Margin = Padding.Empty
        };
        var cancel = new ShortcutButton("Cancel");
        cancel.Click += (_, _) => CloseRecorder();
        _add.Click += (_, _) => AddShortcut();
        recordActions.Controls.Add(cancel);
        recordActions.Controls.Add(_add);
        _recorder.Padding = new Padding(10);
        _recorder.Margin = new Padding(0, 4, 0, 6);
        _recorder.Controls.Add(_recordHint, 0, 0);
        _recorder.Controls.Add(_capturedShortcut, 0, 1);
        _recorder.Controls.Add(recordActions, 0, 2);
        _recorder.SetColumnSpan(_recordHint, 2);
        _recorder.SetColumnSpan(_capturedShortcut, 2);
        _recorder.SetColumnSpan(recordActions, 2);
        _recorder.Visible = false;
        layout.Controls.Add(_recorder, 0, 2);

        _listScroll.Controls.Add(_list);
        layout.Controls.Add(_listScroll, 0, 3);
        _footer.Margin = new Padding(0, 14, 0, 0);
        _footer.ForeColor = ShortcutAppearance.MutedText;
        layout.Controls.Add(_footer, 0, 4);
        Controls.Add(layout);
    }

    private void OpenSettings()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void LoadRules()
    {
        try
        {
            _rules = _settings.Load();
            _paused = _rules.Any(rule => rule.IsChecked);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _canSave = false;
            _footer.Text = "All apps  ·  Changes apply to this session only";
            Shown += (_, _) => ShowError("The saved shortcut list could not be opened. Changes made in this session will be temporary.", ex);
        }
    }

    private void StartRecording()
    {
        try
        {
            _blocker.StartRecording(shortcut => BeginInvoke(() =>
            {
                if (_listening)
                    ShowRecordedShortcut(shortcut);
            }));
        }
        catch (Win32Exception ex)
        {
            ShowError("Windows could not start shortcut recording.", ex);
            return;
        }

        _draft = null;
        _listening = true;
        _recordHint.Text = "Press a modifier and a key, such as Ctrl + Shift + K.";
        _capturedShortcut.Clear();
        _add.Enabled = false;
        _recorder.Show();
        _capturedShortcut.Focus();
    }

    private void ShowRecordedShortcut(Shortcut shortcut)
    {
        _listening = false;
        _draft = shortcut;
        _capturedShortcut.Text = shortcut.ToString();
        bool duplicate = _rules.Any(rule => rule.Shortcut == shortcut);
        _add.Enabled = !duplicate;
        _recordHint.Text = duplicate ? "This shortcut is already in your list." : "Add this shortcut to the list?";
        if (duplicate)
            _record.Focus();
        else
            _add.Focus();
    }

    private void CloseRecorder()
    {
        _blocker.CancelRecording();
        _listening = false;
        _draft = null;
        _recorder.Hide();
        if (Visible && ContainsFocus)
            _record.Focus();
    }

    private void AddShortcut()
    {
        if (_draft is not { } shortcut || _rules.Any(rule => rule.Shortcut == shortcut))
            return;

        if (TrySaveRules([.. _rules, new ShortcutRule(shortcut, true)]))
        {
            CloseRecorder();
            RebuildList();
        }
    }

    private void SetChecked(Shortcut shortcut, CheckBox check)
    {
        int index = _rules.FindIndex(rule => rule.Shortcut == shortcut);
        var rule = _rules[index];
        if (rule.IsChecked == check.Checked)
            return;

        List<ShortcutRule> updated = [.. _rules];
        updated[index] = rule with { IsChecked = check.Checked };
        if (!TrySaveRules(updated))
            check.Checked = rule.IsChecked;
    }

    private void RemoveShortcut(Shortcut shortcut)
    {
        if (TrySaveRules(_rules.Where(rule => rule.Shortcut != shortcut).ToList()))
        {
            RebuildList();
            _record.Focus();
        }
    }

    private bool TrySaveRules(List<ShortcutRule> updated)
    {
        try
        {
            ConfigureBlocking(updated, _paused);
            if (_canSave)
                _settings.Save(updated);
        }
        catch (Win32Exception ex)
        {
            ShowError("Windows could not start shortcut blocking.", ex);
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ConfigureBlocking(_rules, _paused);
            ShowError("The shortcut list could not be saved.", ex);
            return false;
        }

        _rules = updated;
        UpdateStatus();
        return true;
    }

    private void TogglePause()
    {
        bool pause = !_paused;
        try
        {
            ConfigureBlocking(_rules, pause);
            _paused = pause;
            UpdateStatus();
        }
        catch (Win32Exception ex)
        {
            ShowError("Windows could not start shortcut blocking.", ex);
        }
    }

    private void ConfigureBlocking(List<ShortcutRule> rules, bool paused) =>
        _blocker.Configure(rules.Where(rule => rule.IsChecked).Select(rule => rule.Shortcut), paused);

    private void UpdateStatus()
    {
        int selected = _rules.Count(rule => rule.IsChecked);
        _status.Text = _paused ? "Blocking paused" : selected switch
        {
            0 => "No shortcuts blocked",
            1 => "Blocking 1 shortcut",
            _ => $"Blocking {selected} shortcuts"
        };
        _statusDetail.Text = _paused ? "Shortcuts work while blocking is paused." : selected switch
        {
            0 when _rules.Count == 0 => "Record a shortcut to get started.",
            0 => "Check a shortcut to block it.",
            _ => "Only checked shortcuts are blocked."
        };
        _trayStatus.Text = _status.Text;
        _pause.Enabled = _trayPause.Enabled = _paused || selected > 0;
        _pause.Text = _trayPause.Text = _paused ? "Resume blocking" : "Pause all blocking";
    }

    private void RebuildList()
    {
        _list.SuspendLayout();
        while (_list.Controls.Count > 0)
            _list.Controls[0].Dispose();

        if (_rules.Count == 0)
        {
            _list.Controls.Add(new Label { Text = "No shortcuts saved.", AutoSize = true, Margin = new Padding(0, 8, 0, 0) });
        }

        foreach (ShortcutRule rule in _rules)
        {
            string display = rule.Shortcut.ToString();
            var row = CreateSection(ShortcutAppearance.RowSurface, rounded: true);
            row.Padding = new Padding(12, 5, 8, 5);
            row.Margin = new Padding(0, 6, 0, 0);
            var check = new CheckBox
            {
                Text = display,
                AccessibleName = $"Block {display}",
                Checked = rule.IsChecked,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty
            };
            check.CheckedChanged += (_, _) => SetChecked(rule.Shortcut, check);
            var remove = new ShortcutButton("Remove", quiet: true);
            remove.AccessibleName = $"Remove {display}";
            remove.Click += (_, _) => RemoveShortcut(rule.Shortcut);
            row.Controls.Add(check, 0, 0);
            row.Controls.Add(remove, 1, 0);
            _list.Controls.Add(row);
        }

        _list.ResumeLayout();
    }

    private void ShowError(string message, Exception exception) =>
        MessageBox.Show(this, $"{message}\n\n{exception.Message}", AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);

    private static TableLayoutPanel CreateSection(Color background, bool rounded = false)
    {
        TableLayoutPanel panel = rounded ? new ShortcutPanel() : new TableLayoutPanel();
        panel.AutoSize = true;
        panel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        panel.Dock = DockStyle.Fill;
        panel.ColumnCount = 2;
        panel.Margin = Padding.Empty;
        panel.BackColor = background;
        if (!background.IsEmpty)
            panel.Padding = new Padding(12);
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        return panel;
    }
}
