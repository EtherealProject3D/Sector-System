using System.Runtime.InteropServices;

namespace SectorSystem.Services;

internal sealed class TransferHistory
{
    private sealed class FolderHistory
    {
        public Stack<TransferChange[]> Undo { get; } = new();
        public Stack<TransferChange[]> Redo { get; } = new();
    }

    private readonly Dictionary<string, FolderHistory> folders = new(StringComparer.OrdinalIgnoreCase);
    private bool replaying;
    public event Action? Changed;

    public bool CanReplay(string folder, bool undo) => !replaying && StackFor(folder, undo)?.Count > 0;

    public bool Record(string folder, TransferOutcome outcome, int expected)
    {
        if (!folders.TryGetValue(folder, out var history)) folders.Add(folder, history = new());
        if (outcome.Changes.Count == 0 && !outcome.Completed) return false;
        history.Redo.Clear();
        var tracked = outcome.Changes.Where(change => change.Identity is not null &&
            (change.Kind != TransferKind.Delete || change.RecycleItem is not null)).ToArray();
        if (tracked.Length != 0) history.Undo.Push(tracked);
        Changed?.Invoke();
        return tracked.Length == expected;
    }

    public string Replay(string folder, bool undo, nint owner, bool quiet = false)
    {
        string action = undo ? "Undo" : "Redo";
        if (!CanReplay(folder, undo)) return $"{action} is unavailable in this folder.";
        var source = StackFor(folder, undo)!;
        var destination = StackFor(folder, !undo)!;
        var batch = source.Peek();
        var applied = new List<TransferChange>();
        string? problem = null;
        replaying = true;
        try
        {
            Changed?.Invoke();
            foreach (var change in batch) Check(change, undo);
            foreach (var change in batch)
            {
                var (updated, notice) = Apply(change, undo, owner, quiet);
                applied.Add(updated);
                if (notice is not null)
                {
                    problem = notice;
                    break;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or COMException)
        {
            problem = ex.Message;
        }
        finally
        {
            if (applied.Count > 0)
            {
                source.Pop();
                if (applied.Count < batch.Length) source.Push(batch[applied.Count..]);
                destination.Push(applied.ToArray());
            }
            replaying = false;
            Changed?.Invoke();
        }

        string operation = batch[0].Kind.ToString().ToLowerInvariant();
        return problem is null
            ? $"{(undo ? "Undid" : "Redid")} {operation} for {applied.Count} {(applied.Count == 1 ? "item" : "items")}."
            : $"{action} stopped after {applied.Count} {(applied.Count == 1 ? "item" : "items")}. {problem}";
    }

    private Stack<TransferChange[]>? StackFor(string folder, bool undo) =>
        folders.TryGetValue(folder, out var history) ? undo ? history.Undo : history.Redo : null;

    private static void Check(TransferChange change, bool undo)
    {
        if (change.Kind is TransferKind.Move)
        {
            VerifyPath(undo ? change.Destination! : change.Source, change.Identity);
            RequireFreePath(undo ? change.Source : change.Destination!);
        }
        else if (change.Kind == TransferKind.Delete ? undo : !undo)
        {
            TransferService.VerifyRecycled(change);
            RequireFreePath(change.Kind == TransferKind.Delete ? change.Source : change.Destination!);
        }
        else
        {
            VerifyPath(change.Kind == TransferKind.Delete ? change.Source : change.Destination!, change.Identity);
        }
    }

    private static (TransferChange Change, string? Notice) Apply(TransferChange change, bool undo, nint owner, bool quiet)
    {
        Check(change, undo);
        if (change.Kind is TransferKind.Move)
        {
            string source = undo ? change.Destination! : change.Source;
            string destination = undo ? change.Source : change.Destination!;
            var volume = RenameFileIdentity.Read(Path.GetDirectoryName(destination)!);
            if (volume?.Volume == change.Identity!.Value.Volume)
            {
                RenameFileIdentity.MoveVerified(source, destination, change.Identity.Value);
                return (change, null);
            }
            var moved = TransferService.MoveTracked(source, destination, change.Identity.Value, owner, quiet);
            return WithResult(change, moved, destination, undo, changeSource: undo);
        }

        string path = change.Kind == TransferKind.Delete ? change.Source : change.Destination!;
        if (change.Kind == TransferKind.Delete ? undo : !undo)
        {
            var restored = TransferService.RestoreRecycled(change, path, owner, quiet);
            return WithResult(change, restored, path, undo, changeSource: change.Kind == TransferKind.Delete);
        }

        var recycled = TransferService.RecycleTracked(path, change.Identity!.Value, owner, quiet);
        return (change with { RecycleItem = recycled.RecycleItem, Identity = recycled.Identity }, null);
    }

    private static (TransferChange Change, string? Notice) WithResult(TransferChange change, TransferChange result,
        string expected, bool undo, bool changeSource)
    {
        string actual = result.Destination!;
        string? notice = string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase) ? null :
            $"Windows kept both items. The {(undo ? "restored" : "moved")} item is at '{actual}'.";
        var updated = change with
        {
            Source = changeSource ? actual : change.Source,
            Destination = changeSource ? change.Destination : actual,
            Identity = result.Identity,
            RecycleItem = null
        };
        return (updated, notice ?? (updated.Identity is null ? "Windows could not verify the resulting item." : null));
    }

    private static void VerifyPath(string path, RenameFileIdentity? expected)
    {
        TransferService.CheckAncestors(path);
        if (expected is null || RenameFileIdentity.Read(path) != expected)
            throw new IOException($"The original item has changed or is unavailable: '{path}'.");
    }

    private static void RequireFreePath(string path)
    {
        string parent = Path.GetDirectoryName(path)!;
        TransferService.CheckAncestors(parent);
        if (!Directory.Exists(parent)) throw new DirectoryNotFoundException($"The destination folder is unavailable: '{parent}'.");
        try { File.GetAttributes(path); }
        catch (FileNotFoundException) { return; }
        throw new IOException($"An item already exists at '{path}'.");
    }
}
