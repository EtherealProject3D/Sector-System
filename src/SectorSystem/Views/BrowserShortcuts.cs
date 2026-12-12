using Windows.System;

namespace SectorSystem.Views;

internal static class BrowserShortcuts
{
    public static readonly (string Id, string Label, string DefaultBinding)[] Commands =
    [
        ("Settings", "Settings", "Ctrl+,"),
        ("Address", "Edit address", "Ctrl+L"),
        ("Search", "Search", "Ctrl+F"),
        ("NewTab", "Open tab", "Ctrl+T"),
        ("CloseTab", "Close tab", "Ctrl+W"),
        ("Back", "Back", "Alt+Left"),
        ("Forward", "Forward", "Alt+Right"),
        ("Parent", "Parent folder", "Alt+Up"),
        ("Refresh", "Refresh", "F5"),
        ("NewFolder", "New folder", "Ctrl+Shift+N"),
        ("UndoTransfer", "Undo copy, move, or delete", ""),
        ("RedoTransfer", "Redo copy, move, or delete", "")
    ];

    public static string Caption(Dictionary<string, string>? settings, string id, string? label = null)
    {
        var command = Commands.First(item => item.Id == id);
        var text = settings?.GetValueOrDefault(id) ?? command.DefaultBinding;
        if (!Parse(text, out _)) text = command.DefaultBinding;
        label ??= command.Label;
        return text.Length == 0 ? label : $"{label} ({text})";
    }

    public static (VirtualKey, VirtualKeyModifiers)? Resolve(Dictionary<string, string>? settings, string id)
    {
        string standard = Commands.First(command => command.Id == id).DefaultBinding;
        return Parse(settings?.GetValueOrDefault(id) ?? standard, out var binding) ? binding :
            Parse(standard, out binding) ? binding : null;
    }

    public static void Validate(Dictionary<string, string> settings)
    {
        var used = new HashSet<(VirtualKey, VirtualKeyModifiers)>();
        foreach (var (id, label, standard) in Commands)
        {
            if (!Parse(settings.GetValueOrDefault(id) ?? standard, out var binding))
                throw new ArgumentException($"Choose a supported shortcut for {label}.");
            if (binding is { } shortcut && !used.Add(shortcut))
                throw new ArgumentException($"The shortcut for {label} is already assigned.");
        }
    }

    private static bool Parse(string value, out (VirtualKey, VirtualKeyModifiers)? result)
    {
        result = null;
        if (value.Length == 0) return true;
        var parts = value.Split('+', StringSplitOptions.TrimEntries);
        var modifiers = VirtualKeyModifiers.None;
        foreach (var part in parts[..^1])
        {
            var flag = part.ToUpperInvariant() switch
            {
                "CTRL" => VirtualKeyModifiers.Control,
                "ALT" => VirtualKeyModifiers.Menu,
                "SHIFT" => VirtualKeyModifiers.Shift,
                _ => VirtualKeyModifiers.None
            };
            if (flag == VirtualKeyModifiers.None || modifiers.HasFlag(flag)) return false;
            modifiers |= flag;
        }

        var name = parts[^1].ToUpperInvariant();
        VirtualKey key;
        if (name is ",") key = (VirtualKey)0xBC;
        else if (name.Length == 1 && char.IsAsciiLetterOrDigit(name[0])) key = (VirtualKey)name[0];
        else if (!Enum.TryParse(name, true, out key) || !Enum.IsDefined(key) ||
                 char.IsAsciiDigit(name.FirstOrDefault())) return false;

        bool function = key is >= VirtualKey.F1 and <= VirtualKey.F12;
        bool plainKey = (int)key is >= 48 and <= 57 or >= 65 and <= 90 or 0xBC;
        bool arrow = key is VirtualKey.Up or VirtualKey.Down or VirtualKey.Left or VirtualKey.Right;
        if ((!function && !plainKey && !arrow) || key is VirtualKey.F2 or VirtualKey.F10 or VirtualKey.F11 ||
            !function && (modifiers & (VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu)) == 0 ||
            modifiers == VirtualKeyModifiers.Control && key is VirtualKey.A or VirtualKey.C or VirtualKey.V
                or VirtualKey.X or VirtualKey.Z or VirtualKey.Y or VirtualKey.Insert)
            return false;
        result = (key, modifiers);
        return true;
    }
}
