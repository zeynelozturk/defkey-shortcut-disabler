using System.Text.Json;

namespace DefkeyKeyboardShortcutDisabler;

internal sealed record ShortcutRule(Shortcut Shortcut, bool IsChecked);

internal sealed class ShortcutSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _path;

    public ShortcutSettings()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DefkeyKeyboardShortcutDisabler", "shortcuts.json"))
    {
    }

    public ShortcutSettings(string path) => _path = path;

    public List<ShortcutRule> Load()
    {
        using var file = OpenExisting();
        if (file is null)
            return [];

        var rules = JsonSerializer.Deserialize<List<ShortcutRule?>>(file)
            ?? throw new JsonException("The shortcut list is missing.");
        var seen = new HashSet<Shortcut>();
        var validRules = new List<ShortcutRule>();
        foreach (ShortcutRule? rule in rules)
        {
            if (rule is null || !rule.Shortcut.IsSupported() || !seen.Add(rule.Shortcut))
                throw new JsonException("The shortcut list contains an invalid or duplicate shortcut.");
            validRules.Add(rule);
        }

        return validRules;
    }

    public void Save(IReadOnlyList<ShortcutRule> rules)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temporaryPath = _path + ".tmp";
        using (var file = File.Create(temporaryPath))
            JsonSerializer.Serialize(file, rules, JsonOptions);
        File.Move(temporaryPath, _path, overwrite: true);
    }

    private FileStream? OpenExisting()
    {
        try
        {
            return File.OpenRead(_path);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }
}
