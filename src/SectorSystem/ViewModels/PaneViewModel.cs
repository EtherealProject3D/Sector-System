using System.Collections.ObjectModel;
using SectorSystem.Models;
namespace SectorSystem.ViewModels;
public sealed class PaneViewModel : ObservableObject
{
    private string location = "";
    private string message = "";
    private long request;
    public string Location { get => location; private set => Set(ref location, value); }
    public string Message { get => message; private set => Set(ref message, value); }
    public ObservableCollection<FileEntry> Entries { get; } = [];
    public async Task NavigateAsync(string path)
    {
        var current = Interlocked.Increment(ref request);
        Message = "Loading…";
        try
        {
            var fullPath = Path.GetFullPath(path);
            var entries = await Task.Run(() => Directory.EnumerateFileSystemEntries(fullPath)
                .Select(p => new FileEntry(Path.GetFileName(p), p, Directory.Exists(p), Directory.Exists(p) ? "Folder" : Path.GetExtension(p)))
                .OrderByDescending(e => e.IsDirectory).ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToList());
            if (current != request) return;
            Entries.Clear();
            foreach (var entry in entries) Entries.Add(entry);
            Location = fullPath;
            Message = entries.Count == 0 ? "This folder is empty." : $"{entries.Count} items";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            if (current == request) Message = ex.Message;
        }
    }
    public Task UpAsync()
    {
        var parent = Directory.GetParent(Location);
        return parent is null ? Task.CompletedTask : NavigateAsync(parent.FullName);
    }
}
public sealed class TabViewModel
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Title { get; set; } = "Files";
    public PaneViewModel Left { get; } = new();
    public PaneViewModel Right { get; } = new();
    public bool DualPane { get; set; }
}
