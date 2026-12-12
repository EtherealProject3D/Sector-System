using System.Runtime.InteropServices;
namespace SectorSystem.Services;
public sealed record TransferPlan(string[] Sources,string Destination,bool Move);
public static partial class TransferService
{
    public static bool DefaultMove(IEnumerable<string> sources,string destination) => sources.All(path=>string.Equals(Path.GetPathRoot(path),Path.GetPathRoot(destination),StringComparison.OrdinalIgnoreCase));
    public static TransferPlan Prepare(IEnumerable<string> sources,string destination,bool move)
    {
        destination=Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination));
        if(!Directory.Exists(destination))throw new DirectoryNotFoundException("Choose an available destination folder.");
        CheckAncestors(destination);
        var paths=sources.Select(Path.GetFullPath).Select(Path.TrimEndingDirectorySeparator).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if(paths.Length==0)throw new ArgumentException("No filesystem items were supplied.");
        foreach(var path in paths)
        {
            CheckAncestors(path);
            if(Path.GetDirectoryName(path) is null)throw new ArgumentException("Drive roots cannot be dragged as items.");
            if(move&&string.Equals(Path.GetDirectoryName(path),destination,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("These items are already in that folder.");
            if(Directory.Exists(path)&&(string.Equals(path,destination,StringComparison.OrdinalIgnoreCase)||destination.StartsWith(path+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)))throw new ArgumentException("A folder cannot be transferred into itself.");
            if(paths.Any(other=>other!=path&&path.StartsWith(other+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)))throw new ArgumentException("Select a folder or its contents, rather than both.");
            var pending=new Stack<string>();pending.Push(path);
            while(pending.Count>0)
            {
                var item=pending.Pop();var attributes=File.GetAttributes(item);
                if((attributes&FileAttributes.ReparsePoint)!=0||((uint)attributes&0x441000)!=0)throw new IOException("A selected folder contains a link or unavailable cloud item. Transfer it separately after reviewing its target.");
                if((attributes&FileAttributes.Directory)!=0)foreach(var child in Directory.EnumerateFileSystemEntries(item))pending.Push(child);
            }
        }
        return new(paths,destination,move);
    }
    internal static void CheckAncestors(string path)
    {
        for(string? current=path;current is not null;current=Path.GetDirectoryName(current))
            if((File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)throw new IOException("Transfer through junctions or symbolic links requires separate review.");
    }
    // Call on the owning UI/STA thread. Windows supplies progress/cancel UI and collision renaming.
    public static bool Execute(TransferPlan plan,nint owner=0,bool quiet=false)
        => Run(plan.Sources, plan.Destination, plan.Move, owner, quiet);

    public static bool Delete(IEnumerable<string> paths, nint owner) => DeleteCore(paths, owner, null);

    private static bool DeleteCore(IEnumerable<string> paths, nint owner, List<TransferChange>? changes, bool quiet = false)
    {
        var sources = paths.Select(Path.GetFullPath).Select(Path.TrimEndingDirectorySeparator).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (sources.Length == 0 || sources.Any(path => Path.GetDirectoryName(path) is null))
            throw new ArgumentException("Select files or folders to delete.");
        foreach (var source in sources) CheckAncestors(source);
        return Run(sources, null, false, owner, quiet, changes);
    }

    internal static TransferOutcome ExecuteTracked(TransferPlan plan, nint owner, bool quiet = false)
    {
        var changes = new List<TransferChange>();
        var completed = Run(plan.Sources, plan.Destination, plan.Move, owner, quiet, changes);
        return new(completed, changes);
    }

    internal static TransferOutcome DeleteTracked(IEnumerable<string> sources, nint owner, bool quiet = false)
    {
        var changes = new List<TransferChange>();
        var completed = DeleteCore(sources, owner, changes, quiet);
        return new(completed, changes);
    }

    private static bool Run(string[] sources, string? target, bool move, nint owner, bool quiet,
        List<TransferChange>? changes = null, byte[]? recycleItem = null, string? exactName = null,
        RenameFileIdentity? requiredIdentity = null)
    {
        if(!OperatingSystem.IsWindows())throw new PlatformNotSupportedException();
        IFileOperation? operation=null;var pointers=new List<nint>();var com=CoInitializeEx(0,2);
        try
        {
            operation=(IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09"),true)!)!;
            // Request recycling, retain undo information and let Windows warn before permanent deletion.
            const uint recycle = 0x00080000, warnPermanent = 0x4000, allowUndo = 0x40, addUndo = 0x20000000;
            var flags = target is null ? recycle | warnPermanent | allowUndo | (quiet ? 0x4u : addUndo)
                : 0x8u | 0x00200000u | (quiet ? 0x4u | 0x400u : addUndo | allowUndo);
            Marshal.ThrowExceptionForHR(operation.SetOperationFlags(flags));
            Marshal.ThrowExceptionForHR(operation.SetOwnerWindow(owner));
            nint Item(string path){var id=new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(path,0,ref id,out var item));pointers.Add(item);return item;}
            var destination = target is null ? 0 : Item(target);
            foreach (var source in sources)
            {
                var item = recycleItem is null ? Item(source) : OpenRecycleItem(recycleItem, pointers);
                var sink = changes is null ? 0 : CaptureChange(source, item, target, move, changes, pointers, requiredIdentity);
                var result = target is null ? operation.DeleteItem(item, sink)
                    : move ? operation.MoveItem(item, destination, exactName, sink)
                    : operation.CopyItem(item, destination, exactName, sink);
                Marshal.ThrowExceptionForHR(result);
            }
            int performed = operation.PerformOperations();
            Marshal.ThrowExceptionForHR(operation.GetAnyOperationsAborted(out var aborted));
            if (performed < 0 && changes?.Count is not > 0) Marshal.ThrowExceptionForHR(performed);
            return performed >= 0 && !aborted;
        }
        finally{foreach(var pointer in pointers)Marshal.Release(pointer);if(operation is not null)Marshal.ReleaseComObject(operation);if(com>=0)CoUninitialize();}
    }
    [ComImport,Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOperation
    {
        [PreserveSig]int Advise(nint sink,out uint cookie);
        [PreserveSig]int Unadvise(uint cookie);
        [PreserveSig]int SetOperationFlags(uint flags);
        [PreserveSig]int SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)]string message);
        [PreserveSig]int SetProgressDialog(nint dialog);
        [PreserveSig]int SetProperties(nint properties);
        [PreserveSig]int SetOwnerWindow(nint hwnd);
        [PreserveSig]int ApplyPropertiesToItem(nint item);
        [PreserveSig]int ApplyPropertiesToItems(nint items);
        [PreserveSig]int RenameItem(nint item,[MarshalAs(UnmanagedType.LPWStr)]string name,nint sink);
        [PreserveSig]int RenameItems(nint items,[MarshalAs(UnmanagedType.LPWStr)]string name);
        [PreserveSig]int MoveItem(nint item,nint destination,[MarshalAs(UnmanagedType.LPWStr)]string? name,nint sink);
        [PreserveSig]int MoveItems(nint items,nint destination);
        [PreserveSig]int CopyItem(nint item,nint destination,[MarshalAs(UnmanagedType.LPWStr)]string? name,nint sink);
        [PreserveSig]int CopyItems(nint items,nint destination);
        [PreserveSig]int DeleteItem(nint item,nint sink);
        [PreserveSig]int DeleteItems(nint items);
        [PreserveSig]int NewItem(nint destination,uint attributes,[MarshalAs(UnmanagedType.LPWStr)]string name,[MarshalAs(UnmanagedType.LPWStr)]string template,nint sink);
        [PreserveSig]int PerformOperations();
        [PreserveSig]int GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)]out bool aborted);
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]private static extern int SHCreateItemFromParsingName(string path,nint bind,ref Guid iid,out nint item);
    [DllImport("ole32.dll")]private static extern int CoInitializeEx(nint reserved,uint mode);
    [DllImport("ole32.dll")]private static extern void CoUninitialize();
}
