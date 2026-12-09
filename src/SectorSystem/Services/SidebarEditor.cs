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
