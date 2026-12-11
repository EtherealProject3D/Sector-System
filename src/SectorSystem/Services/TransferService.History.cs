using System.Runtime.InteropServices;

namespace SectorSystem.Services;

internal enum TransferKind { Copy, Move, Delete }

internal sealed record TransferChange(TransferKind Kind, string Source, string? Destination,
    RenameFileIdentity? Identity, byte[]? RecycleItem = null);

internal sealed record TransferOutcome(bool Completed, IReadOnlyList<TransferChange> Changes);

public static partial class TransferService
{
    internal static void VerifyRecycled(TransferChange change)
    {
        var pointers = new List<nint>();
        try
        {
            var item = OpenRecycleItem(change.RecycleItem ?? throw new IOException("The Recycle Bin entry is unavailable."), pointers);
            var path = FileSystemPath(item);
            if (path is null || change.Identity is null || RenameFileIdentity.Read(path) != change.Identity)
                throw new IOException("The original Recycle Bin entry is unavailable.");
        }
        finally { foreach (var pointer in pointers) Marshal.Release(pointer); }
    }

    internal static TransferChange RecycleTracked(string path, RenameFileIdentity identity, nint owner, bool quiet)
    {
        var changes = new List<TransferChange>();
        Run([path], null, false, owner, quiet, changes, requiredIdentity: identity);
        var removed = changes.SingleOrDefault();
        if (removed?.RecycleItem is null || removed.Identity is null)
            throw new IOException("Windows did not return a recoverable Recycle Bin entry.");
        return removed;
    }

    internal static TransferChange MoveTracked(string source, string destination, RenameFileIdentity identity,
        nint owner, bool quiet)
    {
        var changes = new List<TransferChange>();
        Run([source], Path.GetDirectoryName(destination), true, owner, quiet, changes,
            exactName: Path.GetFileName(destination), requiredIdentity: identity);
        var moved = changes.SingleOrDefault();
        if (moved?.Destination is null) throw new IOException("Windows could not move the item.");
        return moved;
    }

    internal static TransferChange RestoreRecycled(TransferChange change, string path, nint owner, bool quiet)
    {
        var changes = new List<TransferChange>();
        Run([path], Path.GetDirectoryName(path), true, owner, quiet, changes,
            change.RecycleItem ?? throw new IOException("The exact Recycle Bin entry is unavailable."),
            Path.GetFileName(path), change.Identity);
        var restored = changes.SingleOrDefault();
        if (restored?.Destination is null) throw new IOException("Windows could not restore the Recycle Bin entry.");
        return restored;
    }

    private static nint CaptureChange(string source, nint item, string? target, bool move,
        List<TransferChange> changes, List<nint> pointers, RenameFileIdentity? requiredIdentity)
    {
        var kind = target is null ? TransferKind.Delete : move ? TransferKind.Move : TransferKind.Copy;
        var sink = new TransferProgress(source, FileSystemPath(item), kind, changes, requiredIdentity);
        var pointer = Marshal.GetComInterfaceForObject(sink, typeof(ITransferProgress));
        pointers.Add(pointer);
        return pointer;
    }

    private static string? FileSystemPath(nint item)
    {
        if (item == 0) return null;
        var shellItem = (IShellTransferItem)Marshal.GetObjectForIUnknown(item);
        try
        {
            if (shellItem.GetDisplayName(0x80058000u, out var name) < 0) return null; // SIGDN_FILESYSPATH
            try { return Marshal.PtrToStringUni(name); }
            finally { Marshal.FreeCoTaskMem(name); }
        }
        finally { Marshal.ReleaseComObject(shellItem); }
    }

    private static byte[]? CopyItemId(nint item)
    {
        if (item == 0 || SHGetIDListFromObject(item, out var pidl) < 0 || pidl == 0) return null;
        try
        {
            var bytes = new byte[ILGetSize(pidl)];
            Marshal.Copy(pidl, bytes, 0, bytes.Length);
            return bytes;
        }
        finally { Marshal.FreeCoTaskMem(pidl); }
    }

    private static nint OpenRecycleItem(byte[] id, List<nint> pointers)
    {
        var iid = typeof(IShellTransferItem).GUID;
        Marshal.ThrowExceptionForHR(SHCreateItemFromIDList(id, in iid, out var item));
        pointers.Add(item);
        return item;
    }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    private sealed class TransferProgress(string source, string? shellSource, TransferKind kind,
        List<TransferChange> changes, RenameFileIdentity? requiredIdentity) : ITransferProgress
    {
        private bool recorded;

        private int Record(TransferKind operation, nint item, int result, nint created)
        {
            if (recorded || operation != kind || result < 0) return 0;
            try
            {
                var actualSource = FileSystemPath(item);
                if (shellSource is not null && !string.Equals(actualSource, shellSource, StringComparison.OrdinalIgnoreCase))
                    return 0;
                var actualPath = FileSystemPath(created);
                if (kind != TransferKind.Delete && actualPath is null) return 0;
                var identity = actualPath is null ? null : RenameFileIdentity.Read(actualPath);
                if (kind == TransferKind.Delete)
                    changes.Add(new(kind, source, null, identity, CopyItemId(created)));
                else
                    changes.Add(new(kind, source, actualPath, identity));
                recorded = true;
            }
            catch (Exception error) when (error is IOException or ArgumentException or COMException or InvalidCastException)
            {
                // Shell owns the operation. Missing callback metadata leaves this operation unverifiable.
            }
            return 0;
        }

        private int VerifySource(nint item)
        {
            if (requiredIdentity is null) return 0;
            try
            {
                var path = FileSystemPath(item);
                if (path is not null && !string.Equals(path, shellSource, StringComparison.OrdinalIgnoreCase)) return 0;
                return path is not null && RenameFileIdentity.Read(path) == requiredIdentity ? 0 : unchecked((int)0x800704C7);
            }
            catch (Exception error) when (error is IOException or ArgumentException or COMException or InvalidCastException)
            {
                return unchecked((int)0x800704C7); // Cancel if the required identity cannot be verified.
            }
        }

        public int StartOperations() => 0;
        public int FinishOperations(int result) => 0;
        public int PreRenameItem(uint flags, nint item, nint name) => 0;
        public int PostRenameItem(uint flags, nint item, nint name, int result, nint created) => 0;
        public int PreMoveItem(uint flags, nint item, nint destination, nint name) => VerifySource(item);
        public int PostMoveItem(uint flags, nint item, nint destination, nint name, int result, nint created) =>
            Record(TransferKind.Move, item, result, created);
        public int PreCopyItem(uint flags, nint item, nint destination, nint name) => 0;
        public int PostCopyItem(uint flags, nint item, nint destination, nint name, int result, nint created) =>
            Record(TransferKind.Copy, item, result, created);
        public int PreDeleteItem(uint flags, nint item) => VerifySource(item);
        public int PostDeleteItem(uint flags, nint item, int result, nint created) =>
            Record(TransferKind.Delete, item, result, created);
        public int PreNewItem(uint flags, nint destination, nint name) => 0;
        public int PostNewItem(uint flags, nint destination, nint name, nint template, uint attributes, int result, nint created) => 0;
        public int UpdateProgress(uint total, uint current) => 0;
        public int ResetTimer() => 0;
        public int PauseTimer() => 0;
        public int ResumeTimer() => 0;
    }

    // Native vtable signatures. String pointers are unused by the callback.
    [ComVisible(true), Guid("04B0F1A7-9490-44BC-96E1-4296A31252E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ITransferProgress
    {
        [PreserveSig] int StartOperations();
        [PreserveSig] int FinishOperations(int result);
        [PreserveSig] int PreRenameItem(uint flags, nint item, nint name);
        [PreserveSig] int PostRenameItem(uint flags, nint item, nint name, int result, nint created);
        [PreserveSig] int PreMoveItem(uint flags, nint item, nint destination, nint name);
        [PreserveSig] int PostMoveItem(uint flags, nint item, nint destination, nint name, int result, nint created);
        [PreserveSig] int PreCopyItem(uint flags, nint item, nint destination, nint name);
        [PreserveSig] int PostCopyItem(uint flags, nint item, nint destination, nint name, int result, nint created);
        [PreserveSig] int PreDeleteItem(uint flags, nint item);
        [PreserveSig] int PostDeleteItem(uint flags, nint item, int result, nint created);
        [PreserveSig] int PreNewItem(uint flags, nint destination, nint name);
        [PreserveSig] int PostNewItem(uint flags, nint destination, nint name, nint template, uint attributes, int result, nint created);
        [PreserveSig] int UpdateProgress(uint total, uint current);
        [PreserveSig] int ResetTimer();
        [PreserveSig] int PauseTimer();
        [PreserveSig] int ResumeTimer();
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellTransferItem
    {
        [PreserveSig] int BindToHandler(nint context, in Guid handler, in Guid iid, out nint result);
        [PreserveSig] int GetParent(out nint result);
        [PreserveSig] int GetDisplayName(uint type, out nint result);
    }

    [DllImport("shell32.dll")] private static extern int SHGetIDListFromObject(nint item, out nint id);
    [DllImport("shell32.dll")] private static extern int ILGetSize(nint id);
    [DllImport("shell32.dll")] private static extern int SHCreateItemFromIDList(byte[] id, in Guid iid, out nint item);
}
