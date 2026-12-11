using System.Globalization;
using SectorSystem.Models;

namespace SectorSystem.Services;

internal sealed record BatchRenameRow(FileEntry Item, string NewName, string? Problem = null, RenameFileIdentity? Identity = null)
{
    public string CurrentName => Item.Name;
    public bool Changes => !string.Equals(CurrentName, NewName, StringComparison.Ordinal);
    public string Status => Problem ?? (Changes ? "Ready" : "Unchanged");
    public string Description => $"{CurrentName} to {NewName}. {Status}.";
}

internal sealed record BatchRenameResult(BatchRenameRow[] Rows, ILookup<string, string> FolderNames,
    IReadOnlyList<BatchRenameRow> Applied, string? Error)
{
    public int Completed => Applied.Count;
}

internal static class BatchRename
{
    public static ILookup<string, string> ReadNames(string folder) =>
        Directory.EnumerateFileSystemEntries(folder)
            .Select(path => Path.GetFileName(path))
            .ToLookup(name => name, StringComparer.OrdinalIgnoreCase);

    public static BatchRenameRow[] Preview(string folder, IReadOnlyList<FileEntry> items,
        ILookup<string, string> names, bool numbered, string findOrBase, string replacement)
    {
        int digits = Math.Max(2, items.Count.ToString(CultureInfo.InvariantCulture).Length);
        var proposed = items.Select((item, index) =>
        {
            string extension = item.IsDirectory ? "" : Path.GetExtension(item.Name);
            if (extension.Length == item.Name.Length) extension = "";
            string stem = item.Name[..(item.Name.Length - extension.Length)];

            if (string.IsNullOrEmpty(findOrBase)) return new BatchRenameRow(item, item.Name);
            string name = numbered
                ? $"{findOrBase} {(index + 1).ToString($"D{digits}", CultureInfo.InvariantCulture)}"
                : stem.Replace(findOrBase, replacement, StringComparison.Ordinal);
            return new BatchRenameRow(item, name + extension);
        });
        return Validate(folder, proposed, names);
    }

    public static BatchRenameResult Apply(string folder, IReadOnlyList<BatchRenameRow> approved)
    {
        var names = ReadNames(folder);
        var rows = Validate(folder, approved, names);
        if (rows.FirstOrDefault(row => row.Problem is not null) is { } blocked)
            return new(rows, names, [], $"\"{blocked.CurrentName}\" to \"{blocked.NewName}\": {blocked.Problem}.");

        var completed = new List<BatchRenameRow>();
        foreach (var row in rows.Where(row => row.Changes))
        {
            try
            {
                string source = row.Item.FullPath;
                string target = Path.Combine(folder, row.NewName);
                if (row.Identity is { } expected)
                {
                    RenameFileIdentity.MoveVerified(source, target, expected);
                    completed.Add(row);
                    continue;
                }

                var attributes = File.GetAttributes(source);
                if (((attributes & FileAttributes.Directory) != 0) != row.Item.IsDirectory)
                    throw new IOException("The item type changed.");
                var identity = RenameFileIdentity.Read(source);
                ItemOperations.MoveWithoutOverwrite(source, target, row.Item.IsDirectory);
                completed.Add(row with { Identity = identity == RenameFileIdentity.Read(target) ? identity : null });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return new(rows, names, completed, $"Could not rename \"{row.CurrentName}\": {ex.Message}");
            }
        }
        return new(rows, names, completed, null);
    }

    private static BatchRenameRow[] Validate(string folder, IEnumerable<BatchRenameRow> proposed, ILookup<string, string> names)
    {
        var rows = proposed.ToArray();
        var duplicates = rows.ToLookup(row => row.NewName, StringComparer.OrdinalIgnoreCase);
        var sources = rows.ToLookup(row => row.Item.FullPath, StringComparer.Ordinal);
        return rows.Select(row =>
        {
            string? problem = null;
            if (!string.Equals(Path.GetDirectoryName(row.Item.FullPath), folder, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(Path.GetFileName(row.Item.FullPath), row.CurrentName, StringComparison.Ordinal) ||
                sources[row.Item.FullPath].Skip(1).Any())
                problem = "Invalid source";
            else if (!names[row.CurrentName].Contains(row.CurrentName, StringComparer.Ordinal))
                problem = "Item is missing";
            else if (row.Changes)
            {
                if (!ItemOperations.IsValidWindowsName(row.NewName))
                    problem = "Invalid Windows name";
                else if (duplicates[row.NewName].Skip(1).Any())
                    problem = "Duplicate proposed name";
                else if (names[row.NewName].Any(name => !string.Equals(name, row.CurrentName, StringComparison.Ordinal)))
                    problem = "Name already exists";
                else if (row.Identity is { } identity && RenameFileIdentity.Read(row.Item.FullPath) != identity)
                    problem = "Original item has changed or is unavailable";
            }
            return row with { Problem = problem };
        }).ToArray();
    }
}
