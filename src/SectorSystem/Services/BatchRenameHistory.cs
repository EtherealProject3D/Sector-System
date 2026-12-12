namespace SectorSystem.Services;

// History belongs to one browser window and is updated on its UI thread.
internal sealed class BatchRenameHistory
{
    private sealed class FolderHistory
    {
        public Stack<BatchRenameRow[]> Undo { get; } = new();
        public Stack<BatchRenameRow[]> Redo { get; } = new();
    }

    private readonly Dictionary<string, FolderHistory> folders = new(StringComparer.OrdinalIgnoreCase);
    private bool working;
    public event Action? Changed;

    public bool CanReplay(string folder, bool undo) => !working &&
        folders.TryGetValue(folder, out var history) && (undo ? history.Undo : history.Redo).Count > 0;

    public bool TryBeginBatch()
    {
        if (working) return false;
        working = true;
        Changed?.Invoke();
        return true;
    }

    public void EndBatch()
    {
        working = false;
        Changed?.Invoke();
    }

    public bool Record(string folder, BatchRenameResult result)
    {
        if (result.Completed == 0) return false;
        if (result.Applied.Any(row => row.Identity is null))
        {
            // An unverifiable change is a history boundary for this folder.
            folders.Remove(folder);
            Changed?.Invoke();
            return false;
        }

        if (!folders.TryGetValue(folder, out var history)) folders.Add(folder, history = new());
        history.Undo.Push(result.Applied.ToArray());
        history.Redo.Clear();
        Changed?.Invoke();
        return true;
    }

    public async Task<BatchRenameResult?> ReplayAsync(string folder, bool undo)
    {
        if (!CanReplay(folder, undo) || !TryBeginBatch()) return null;
        try
        {
            var history = folders[folder];
            var source = undo ? history.Undo : history.Redo;
            var destination = undo ? history.Redo : history.Undo;
            var batch = source.Peek();
            var operations = undo ? batch.Select(row => Reverse(folder, row)).ToArray() : batch;
            var result = await Task.Run(() => BatchRename.Apply(folder, operations));
            if (result.Completed > 0)
            {
                source.Pop();
                // Keep any unprocessed rows on this side so a retry can continue.
                if (result.Completed < batch.Length) source.Push(batch[result.Completed..]);
                destination.Push(batch[..result.Completed]);
            }
            return result;
        }
        finally { EndBatch(); }
    }

    private static BatchRenameRow Reverse(string folder, BatchRenameRow row) =>
        new(row.Item with { Name = row.NewName, FullPath = Path.Combine(folder, row.NewName) },
            row.CurrentName, Identity: row.Identity);
}
