using System.ComponentModel;
using System.Text.Json;

namespace DefkeyKeyboardShortcutDisabler;

internal sealed class ShortcutDisablerForm : Form
{
    public const string AppName = "Defkey Keyboard Shortcut Disabler";
    private const string TrayLabel = "Shortcut Disabler";

    private readonly ShortcutSettings _settings;
    private readonly Font _bodyFont = new(SystemFonts.MessageBoxFont!.Name, 10.5f);
    private readonly Font _headingFont = new(SystemFonts.MessageBoxFont!.Name, 12f, FontStyle.Bold);
    private readonly KeyboardBlocker _blocker = new();
    private readonly ContextMenuStrip _trayMenuTrigger = new();
    private readonly NotifyIcon _trayIcon;
    private readonly ContextMenuStrip _presetsMenu = new() { RenderMode = ToolStripRenderMode.System };
    private readonly BlockingStatusIcon _idleIcon = new("BlockingIdle");
    private readonly BlockingStatusIcon _pausedIcon = new("BlockingPaused");
    private readonly BlockingStatusIcon _activeIcon = new("BlockingActive");
    private BlockingStatusIcon? _displayedIcon;
    private Bitmap? _githubIcon;
    private readonly ShortcutPanel _statusCard = new();
    private readonly PictureBox _statusGlyph = new()
    {
        Size = new Size(32, 32),
        SizeMode = PictureBoxSizeMode.Zoom,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(0, 0, 11, 0)
    };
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
    private readonly Label _footer = new() { AutoSize = true, Text = "Your shortcut list is saved on this PC." };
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
        Text = $"{AppName} {typeof(ShortcutDisablerForm).Assembly.GetName().Version?.ToString(2)}";
        StartPosition = FormStartPosition.CenterScreen;
        Font = _bodyFont;
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(650, 450);
        MinimumSize = new Size(600, 430);
        BackColor = SystemColors.Window;

        BuildLayout();
        LoadRules();
        RebuildList();

        _trayMenuTrigger.Opening += (_, args) =>
        {
            args.Cancel = true;
            BeginInvoke(ShowTrayMenu);
        };
        _trayIcon = new NotifyIcon
        {
            Text = TrayLabel,
            ContextMenuStrip = _trayMenuTrigger
        };
        _trayIcon.MouseDoubleClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
                OpenSettings();
        };
        UpdateStatus();
        _trayIcon.Visible = true;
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
            _trayMenuTrigger.Dispose();
            _presetsMenu.Dispose();
        }

        base.Dispose(disposing);
        if (disposing)
        {
            _idleIcon.Dispose();
            _pausedIcon.Dispose();
            _activeIcon.Dispose();
            _headingFont.Dispose();
            _bodyFont.Dispose();
            _githubIcon?.Dispose();
        }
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

        _statusCard.AutoSize = true;
        _statusCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _statusCard.Dock = DockStyle.Fill;
        _statusCard.Padding = new Padding(12);
        _statusCard.Margin = new Padding(0, 0, 0, 17);
        _statusCard.ColumnCount = 3;
        _statusCard.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _statusCard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _statusCard.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _status.Font = _headingFont;
        _status.Margin = new Padding(0, 2, 8, 3);
        _statusDetail.Margin = new Padding(0, 0, 8, 2);
        _pause.Anchor = AnchorStyles.Right;
        _pause.Click += (_, _) => TogglePause();
        _statusCard.Controls.Add(_statusGlyph, 0, 0);
        _statusCard.SetRowSpan(_statusGlyph, 2);
        _statusCard.Controls.Add(_status, 1, 0);
        _statusCard.Controls.Add(_statusDetail, 1, 1);
        _statusCard.Controls.Add(_pause, 2, 0);
        _statusCard.SetRowSpan(_pause, 2);
        layout.Controls.Add(_statusCard, 0, 0);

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
        var presetButton = new ShortcutButton("Add from presets") { Anchor = AnchorStyles.Left };
        var presetItems = new List<(Shortcut Shortcut, ToolStripMenuItem Item)>();
        ToolStripMenuItem CreatePreset(Shortcut shortcut)
        {
            var item = new ToolStripMenuItem(shortcut.ToString());
            item.Click += (_, _) => AddShortcut(shortcut);
            presetItems.Add((shortcut, item));
            return item;
        }

        var windowsPreset = CreatePreset(Shortcut.WindowsKeyAlone);
        windowsPreset.ToolTipText = "Prevent Start from opening when you tap either Windows key.";
        _presetsMenu.Items.AddRange(
        [
            windowsPreset,
            new ToolStripSeparator(),
            new ToolStripLabel("Media"),
            CreatePreset(new Shortcut(ShortcutModifiers.None, Keys.MediaPlayPause)),
            CreatePreset(new Shortcut(ShortcutModifiers.None, Keys.MediaNextTrack)),
            CreatePreset(new Shortcut(ShortcutModifiers.None, Keys.MediaPreviousTrack)),
            new ToolStripSeparator(),
            new ToolStripLabel("Volume"),
            CreatePreset(new Shortcut(ShortcutModifiers.None, Keys.VolumeMute)),
            CreatePreset(new Shortcut(ShortcutModifiers.None, Keys.VolumeUp)),
            CreatePreset(new Shortcut(ShortcutModifiers.None, Keys.VolumeDown)),
            new ToolStripSeparator(),
            new ToolStripLabel("Lock keys"),
            CreatePreset(new Shortcut(ShortcutModifiers.None, Keys.CapsLock)),
            CreatePreset(new Shortcut(ShortcutModifiers.None, Keys.NumLock))
        ]);
        presetButton.Click += (_, _) =>
        {
            foreach (var (shortcut, item) in presetItems)
                item.Enabled = !_rules.Any(rule => rule.Shortcut == shortcut);
            _presetsMenu.Show(presetButton, new Point(0, presetButton.Height));
        };
        var headerActions = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Anchor = AnchorStyles.Right,
            Margin = Padding.Empty
        };
        presetButton.Margin = new Padding(0, 0, 8, 0);
        headerActions.Controls.AddRange([presetButton, _record]);
        header.Controls.Add(headerActions, 1, 0);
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
        _add.Click += (_, _) =>
        {
            if (_draft is { } shortcut)
                AddShortcut(shortcut);
        };
        recordActions.Controls.Add(cancel);
        recordActions.Controls.Add(_add);
        _recorder.Padding = new Padding(10);
        _recorder.Margin = new Padding(0, 4, 0, 6);
        _recorder.Controls.Add(_recordHint, 0, 0);
        _recorder.Controls.Add(_capturedShortcut, 0, 1);
        var limitsLink = new LinkLabel
        {
            Text = "Shortcut limits",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = Padding.Empty
        };
        var limitsNote = new Label
        {
            Text = "Windows handles some shortcuts itself, including Ctrl+Alt+Delete.\n" +
                "Shortcut Disabler can’t block every system shortcut.\n" +
                "Alt+Tab may still switch windows even when its shortcut is checked.",
            AutoSize = true,
            Margin = new Padding(0, 6, 0, 0),
            Visible = false
        };
        limitsLink.LinkClicked += (_, _) =>
        {
            limitsNote.Visible = !limitsNote.Visible;
            limitsLink.Text = limitsNote.Visible ? "Hide shortcut limits" : "Shortcut limits";
        };
        _recorder.Controls.Add(limitsLink, 0, 2);
        _recorder.Controls.Add(recordActions, 1, 2);
        _recorder.Controls.Add(limitsNote, 0, 3);
        _recorder.SetColumnSpan(_recordHint, 2);
        _recorder.SetColumnSpan(_capturedShortcut, 2);
        _recorder.SetColumnSpan(limitsNote, 2);
        _recorder.Visible = false;
        layout.Controls.Add(_recorder, 0, 2);

        _listScroll.Controls.Add(_list);
        layout.Controls.Add(_listScroll, 0, 3);
        _footer.ForeColor = ShortcutAppearance.MutedText;
        var footer = CreateSection(Color.Empty);
        footer.Margin = new Padding(0, 14, 0, 0);
        _footer.Margin = new Padding(0, 0, 12, 0);
        _footer.Anchor = AnchorStyles.Left;
        var website = new LinkLabel
        {
            Text = "Defkey website",
            AutoSize = true,
            Anchor = AnchorStyles.Right,
            Margin = Padding.Empty
        };
        website.LinkClicked += (_, _) => OpenWebsite("https://defkey.com/tools/keyboard-shortcut-disabler", "Defkey website");
        footer.Controls.Add(_footer, 0, 0);
        var github = new LinkLabel
        {
            Text = "GitHub",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = Padding.Empty
        };
        github.LinkClicked += (_, _) => OpenWebsite(
            "https://github.com/zeynelozturk/defkey-shortcut-disabler", "GitHub repository");
        using var stream = typeof(ShortcutDisablerForm).Assembly.GetManifestResourceStream("Defkey.GitHub.png")
            ?? throw new InvalidOperationException("The GitHub icon resource is missing.");
        using var image = new Bitmap(stream);
        _githubIcon = new Bitmap(image);
        var githubIcon = new PictureBox
        {
            Image = _githubIcon,
            Size = new Size(16, 16),
            SizeMode = PictureBoxSizeMode.Zoom,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(12, 0, 4, 0)
        };
        var footerLinks = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Anchor = AnchorStyles.Right,
            Margin = Padding.Empty
        };
        footerLinks.Controls.AddRange([website, githubIcon, github]);
        footer.Controls.Add(footerLinks, 1, 0);
        layout.Controls.Add(footer, 0, 4);
        Controls.Add(layout);
    }

    private void OpenWebsite(string url, string siteName)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url)
            {
                UseShellExecute = true
            });
        }
        catch (Win32Exception ex)
        {
            ShowError($"The {siteName} could not be opened.", ex);
        }
    }

    private void ShowTrayMenu()
    {
        if (IsDisposed)
            return;

        switch (NativeTrayMenu.Show(Handle, Cursor.Position, _pause.Text, _pause.Enabled, _status.Text))
        {
            case TrayCommand.TogglePause:
                TogglePause();
                break;
            case TrayCommand.OpenSettings:
                OpenSettings();
                break;
            case TrayCommand.Exit:
                _exiting = true;
                Close();
                break;
        }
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
            _footer.Text = "Changes apply to this session only.";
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
        _recordHint.Text = "Press a shortcut or a special key, such as Caps Lock.";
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

    private void AddShortcut(Shortcut shortcut)
    {
        if (_rules.Any(rule => rule.Shortcut == shortcut))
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
        if (!_pause.Enabled)
            return;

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
        _statusDetail.Text = selected switch
        {
            0 when _rules.Count == 0 => "Record a shortcut to get started.",
            0 when _paused => "Check a shortcut to resume blocking.",
            0 => "Check a shortcut to block it.",
            _ when _paused => "All shortcuts work while paused.",
            _ => "Only checked shortcuts are blocked, in any app."
        };
        _trayIcon.Text = $"{TrayLabel}\n{_status.Text}";
        _pause.Enabled = selected > 0;
        _pause.Text = _paused ? "Resume blocking" : "Pause all blocking";

        bool active = !_paused && selected > 0;
        _statusCard.BackColor = active ? ShortcutAppearance.ActiveSurface : ShortcutAppearance.RowSurface;
        _statusCard.SetEmphasis(active);

        var icon = active ? _activeIcon : _paused ? _pausedIcon : _idleIcon;
        if (_displayedIcon != icon)
        {
            Icon = icon.Window;
            _trayIcon.Icon = icon.Tray;
            _statusGlyph.Image = icon.Banner;
            _displayedIcon = icon;
        }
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
