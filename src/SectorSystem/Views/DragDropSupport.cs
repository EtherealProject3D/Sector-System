using Windows.ApplicationModel.DataTransfer.DragDrop;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
using SectorSystem.Services;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
namespace SectorSystem.Views;
public static class DragDropSupport
{
    public static string? Folder(object? source)
    {
        for(var node=source as DependencyObject;node is not null;node=VisualTreeHelper.GetParent(node))
            if(node is FrameworkElement {DataContext:FileEntry entry})return entry.IsDirectory?entry.FullPath:null;
        return null;
    }
    // WinUI owns the drag loop on this UI thread. Only a package bearing our
    // process marker may read the current drag. No paths are encoded in the marker.
    internal sealed record LocalDrag(string[] Paths, bool FoldersOnly, Guid? Pin = null)
    {
        public Action? Commit { get; set; }
    }

    private static readonly string LocalFormat = "Sector.LocalDrag." + Guid.NewGuid().ToString("N");
    [ThreadStatic] private static LocalDrag? active;

    internal static void Begin(DataPackage data, LocalDrag drag)
    {
        data.SetData(LocalFormat, "Sector");
        active = drag;
    }

    internal static LocalDrag? Local(DataPackageView data) =>
        active is not null && data.Contains(LocalFormat) ? active : null;

    internal static bool Complete(DataPackageOperation result, Microsoft.UI.Dispatching.DispatcherQueue queue)
    {
        var drag = active;
        active = null;
        if (drag?.Commit is not { } commit) return false;
        // Never replace the source/target rows inside WinUI's drag loop.
        if (result != DataPackageOperation.None) queue.TryEnqueue(() => commit());
        return true;
    }

    internal static void Starting(DragItemsStartingEventArgs args, Func<LocalDrag, bool>? quickDrop)
    {
        var entries = args.Items.OfType<FileEntry>().ToArray();
        var paths = entries.Select(e => e.FullPath).ToArray();
        if (paths.Length == 0 || paths.Length != args.Items.Count ||
            paths.Any(path => Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(path)) is null))
        {
            args.Cancel = true;
            return;
        }
        var drag = new LocalDrag(paths, entries.All(e => e.IsDirectory && !e.IsDrive));
        if (quickDrop?.Invoke(drag) == true) { args.Cancel = true; return; }
        Configure(args.Data, paths, DataPackageOperation.Copy | DataPackageOperation.Move | DataPackageOperation.Link);
        Begin(args.Data, drag);
    }
    internal static void Configure(DataPackage data,string[] paths,DataPackageOperation operation=DataPackageOperation.Copy|DataPackageOperation.Move)
    {
        data.RequestedOperation=operation;
        data.SetDataProvider(StandardDataFormats.StorageItems,async request=>
        {
            var deferral=request.GetDeferral();
            try
            {
                var items=new List<IStorageItem>();
                foreach(var path in paths)items.Add(Directory.Exists(path)?await StorageFolder.GetFolderFromPathAsync(path):await StorageFile.GetFileFromPathAsync(path));
                request.SetData(items.AsReadOnly());
            }
            catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){try{request.SetData(Array.Empty<IStorageItem>());}catch(Exception closed)when(ImageErrors.IsRecoverable(closed)) { }}
            finally{deferral.Complete();}
        });
    }
    public static async Task<bool> VerifyStorageDataAsync(string file)
    {
        // Local drag metadata must not leak into another package or cause a
        // canceled drag to commit. One delivered pin must only be applied once.
        var localPackage = new DataPackage();
        var other = new DataPackage();
        var queue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        int pins = 0;
        var applied = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var drag = new LocalDrag([Path.GetDirectoryName(file)!], true)
        {
            Commit = () => { pins++; applied.TrySetResult(); }
        };
        Begin(localPackage, drag);
        bool isolated = Local(localPackage.GetView()) == drag && Local(other.GetView()) is null;
        Complete(DataPackageOperation.None, queue);
        if (!isolated || Local(localPackage.GetView()) is not null) return false;
        Begin(new DataPackage(), drag);
        if (!Complete(DataPackageOperation.Link, queue) || Complete(DataPackageOperation.Link, queue)) return false;
        await applied.Task.WaitAsync(TimeSpan.FromSeconds(5));
        if (pins != 1) return false;

        var package = new DataPackage();
        Configure(package, new[] {file, Path.GetDirectoryName(file)!}, DataPackageOperation.Move);
        var view = package.GetView();
        var items = await view.GetStorageItemsAsync();
        // A standard Windows storage drop has no Sector-specific marker.
        var external = new DataPackage();
        external.SetStorageItems([items[1]]);
        var paths = await SidebarPanel.FolderPathsAsync(external.GetView());
        if (paths.Length != 1 || paths[0] != Path.GetDirectoryName(file)) return false;
        try { await SidebarPanel.FolderPathsAsync(view); return false; }
        catch (ArgumentException) { /* A mixed file/folder drop must not partially pin. */ }
        return view.RequestedOperation == DataPackageOperation.Move &&
            items.Count == 2 && items[0].Path == file && items[1].IsOfType(StorageItemTypes.Folder);
    }
    public static DataPackageOperation Operation(DragEventArgs args,IEnumerable<string>? sources=null,string? destination=null)
    {
        if((args.Modifiers&DragDropModifiers.Alt)!=0)return DataPackageOperation.None;
        if((args.Modifiers&DragDropModifiers.Control)!=0)return DataPackageOperation.Copy;
        if((args.Modifiers&DragDropModifiers.Shift)!=0)return DataPackageOperation.Move;
        return sources is not null&&destination is not null&&TransferService.DefaultMove(sources,destination)?DataPackageOperation.Move:DataPackageOperation.Copy;
    }
    // A drag can generate hundreds of Over events. Resolve an external data
    // view once, and never fetch Windows storage objects for a local hover.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DataPackageView, Task<string[]>> External = new();
    private static async Task<string[]> ReadPathsAsync(DataPackageView data) =>
        (await data.GetStorageItemsAsync()).Select(item => item.Path).ToArray();

    public static async void Over(DragEventArgs args, string? destination)
    {
        args.Handled = true;
        args.AcceptedOperation = DataPackageOperation.None;
        if (string.IsNullOrEmpty(destination) || destination == FileSystemBrowser.ThisPc ||
            !args.DataView.Contains(StandardDataFormats.StorageItems)) return;

        var local = Local(args.DataView);
        var deferral = local is null ? args.GetDeferral() : null;
        try
        {
            var paths = local?.Paths;
            if (paths is null)
            {
                paths = await External.GetValue(args.DataView, ReadPathsAsync);
            }
            if (paths.Length == 0) return;
            args.AcceptedOperation = Operation(args, paths, destination);
            if (args.AcceptedOperation == DataPackageOperation.None) return;
            var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(destination));
            args.DragUIOverride.Caption = (args.AcceptedOperation == DataPackageOperation.Move ? "Move to " : "Copy to ") +
                (name.Length == 0 ? destination : name);
            args.DragUIOverride.IsCaptionVisible = true;
        }
        catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { }
        finally { deferral?.Complete(); }
    }
    internal static async Task<bool> Drop(DragEventArgs args,string destination,nint owner,Action<bool>? modal,
        Action<TransferOutcome, bool, int> record)
    {
        if(!args.DataView.Contains(StandardDataFormats.StorageItems))return false;
        var items=await args.DataView.GetStorageItemsAsync();var paths=items.Select(item=>item.Path).ToArray();
        if(paths.Any(string.IsNullOrEmpty))throw new ArgumentException("Only filesystem items can be dropped here.");
        var operation=Operation(args,paths,destination);if(operation==DataPackageOperation.None)return false;
        var plan=await Task.Run(()=>TransferService.Prepare(paths,destination,operation==DataPackageOperation.Move));
        modal?.Invoke(true);
        try
        {
            var outcome = TransferService.ExecuteTracked(plan, owner);
            record(outcome, plan.Move, plan.Sources.Length);
            args.AcceptedOperation = outcome.Completed ? operation : DataPackageOperation.None;
            return outcome.Completed || outcome.Changes.Count > 0;
        }
        finally{modal?.Invoke(false);}
    }
}
