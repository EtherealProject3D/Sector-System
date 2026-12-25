using System.Collections.ObjectModel;
using SectorSystem.Models;
namespace SectorSystem.Services;

// Detached draft: only Commit may replace application preferences.
public sealed class SidebarEditor
{
    public ObservableCollection<KnownFolder> Items { get; }
    public SidebarEditor(IEnumerable<KnownFolder> folders) => Items = new(folders.Select(f => f.Clone()));
    public KnownFolder AddCustom(string name = "New shortcut", string path = "")
    {
        var folder = new KnownFolder
        {
            Id = Guid.NewGuid(), Name = name, CustomPath = path,
            IsCustomShortcut = true, Mode = FolderLocationMode.Custom
        };
        Items.Add(folder);
        return folder;
    }
    public int PinFolders(IEnumerable<string> paths, Guid? anchor = null, bool after = false)
    {
        // Use a saved identity rather than a row index. Hidden pins and expanded
        // tree children make display indices different from preference indices.
        if (anchor.HasValue && !Items.Any(item => item.Id == anchor && item.Visible))
            throw new ArgumentException("The target shortcut is no longer available.");
        var inputs = paths.Select(path => StartupPolicy.TryNormalizeFolder(path, out var full)
            ? full : throw new ArgumentException("Only filesystem folders can be pinned."))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var existing = new Dictionary<string, KnownFolder>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in Items.OrderByDescending(item => item.Visible))
            if (StartupPolicy.TryNormalizeFolder(item.ResolvedIconPath, out var path)) existing.TryAdd(path, item);

        int count = 0;
        foreach (string path in inputs)
        {
            if (existing.TryGetValue(path, out var pin))
            {
                if (pin.Visible) continue;
                pin.Visible = true;
            }
            else
            {
                var name = Path.GetFileName(path);
                pin = AddCustom(name.Length == 0 ? path : name, path);
            }
            if (anchor is { } target)
            {
                MovePin(pin.Id, target, after);
                anchor = pin.Id;
                after = true;
            }
            count++;
        }
        return count;
    }

    public bool MovePin(Guid source, Guid target, bool after)
    {
        var pin = Items.FirstOrDefault(item => item.Id == source && item.Visible);
        var anchor = Items.FirstOrDefault(item => item.Id == target && item.Visible);
        if (pin is null || anchor is null || pin == anchor) return false;
        int start = Items.IndexOf(pin), end = Items.IndexOf(anchor);
        if (start < end) end--;
        return Move(pin, end + (after ? 1 : 0) - start);
    }

    public bool Move(KnownFolder folder, int offset)
    {
        var index = Items.IndexOf(folder);
        if (index < 0) return false;
        var target = Math.Clamp((long)index + offset, 0, Items.Count - 1);
        if (target == index) return false;
        Items.Move(index, (int)target);
        return true;
    }
    public bool RemoveCustom(KnownFolder folder) => folder.IsCustomShortcut && Items.Remove(folder);
    public bool FollowWindows(KnownFolder folder)
    {
        if (folder.IsCustomShortcut || !Items.Contains(folder)) return false;
        folder.Mode = FolderLocationMode.FollowWindows;
        folder.CustomPath = "";
        return true;
    }
    public List<KnownFolder> Export()
    {
        var identities = new HashSet<Guid>();
        var result = new List<KnownFolder>();
        foreach (var entry in Items)
        {
            if (entry.Id == Guid.Empty || !identities.Add(entry.Id)) throw new ArgumentException("Folder shortcut identities must be unique.");
            if (string.IsNullOrWhiteSpace(entry.Name)) throw new ArgumentException("Enter a name for every folder shortcut.");
            if (!Enum.IsDefined(entry.Mode)) throw new ArgumentException($"Choose a location mode for '{entry.Name}'.");
            if (entry.IsCustomShortcut && entry.Mode != FolderLocationMode.Custom)
                throw new ArgumentException($"'{entry.Name}' is a custom shortcut and needs a custom folder path.");
            var copy = entry.Clone();
            copy.Name = copy.Name.Trim();
            copy.IconPath = AppearanceSettings.IconFile(copy.IconPath);
            if (copy.Mode == FolderLocationMode.Custom)
            {
                if (!StartupPolicy.TryNormalizeFolder(copy.CustomPath, out var normalized))
                    throw new ArgumentException($"Enter a full folder path for '{copy.Name}'. Missing or disconnected folders may be kept.");
                copy.CustomPath = normalized;
            }
            if (copy.Mode == FolderLocationMode.OriginalLocal) _ = new KnownFolderService().Resolve(copy);
            result.Add(copy);
        }
        return result;
    }
    public void Commit(AppSettings settings, Action<AppSettings> persist)
    {
        var replacement = Export();
        var previous = settings.Folders;
        settings.Folders = replacement;
        try { persist(settings); }
        catch { settings.Folders = previous; throw; }
    }
}
