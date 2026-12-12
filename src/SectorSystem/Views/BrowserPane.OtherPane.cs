using Microsoft.UI.Xaml;
using SectorSystem.Services;

namespace SectorSystem.Views;

public sealed partial class BrowserPane
{
    private BrowserPane? otherPane;

    internal void PairWith(BrowserPane partner)
    {
        otherPane = partner;
        CopyToOtherPane.Click += async (_, _) => await TransferToOtherPaneAsync(move: false);
        MoveToOtherPane.Click += async (_, _) => await TransferToOtherPaneAsync(move: true);
    }

    internal void SetOtherPaneVisible(bool visible)
    {
        otherPaneAvailable = visible;
        OtherPaneButton.Visibility = visible && !IsCommandHidden(OtherPaneButton) ? Visibility.Visible : Visibility.Collapsed;
        UpdateOtherPaneCommands();
    }

    private string? OtherPaneDestination
    {
        get
        {
            if (OtherPaneButton.Visibility != Visibility.Visible || otherPane is not { } target ||
                !CanChooseFolderView || !ViewModel.CanRefresh || creatingOrTransferring ||
                !target.CanChooseFolderView || !target.ViewModel.CanRefresh || target.creatingOrTransferring)
                return null;

            var destination = target.ViewModel.Location;
            return string.Equals(Path.TrimEndingDirectorySeparator(ViewModel.Location),
                Path.TrimEndingDirectorySeparator(destination), StringComparison.OrdinalIgnoreCase) ? null : destination;
        }
    }

    internal void UpdateOtherPaneCommands()
    {
        OtherPaneButton.IsEnabled = CopyToOtherPane.IsEnabled = MoveToOtherPane.IsEnabled =
            OtherPaneDestination is not null && ActiveList.SelectedItems.Count > 0;
    }

    internal async Task VerifyOtherPaneTransferAsync(BrowserPane partner)
    {
        var oldSource = ViewModel.Location;
        var oldDestination = partner.ViewModel.Location;
        var fixture = Path.Combine(Path.GetTempPath(), "SectorSystem-PaneTransfer-" + Guid.NewGuid().ToString("N"));
        var source = Directory.CreateDirectory(Path.Combine(fixture, "left")).FullName;
        var destination = Directory.CreateDirectory(Path.Combine(fixture, "right")).FullName;
        const string first = "first.txt", second = "second.txt";
        File.WriteAllText(Path.Combine(source, first), "copy this");
        File.WriteAllText(Path.Combine(source, second), "copy this too");
        File.WriteAllText(Path.Combine(destination, first), "original");
        async Task WaitForListingsAsync()
        {
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (!ViewModel.CanRefresh || !partner.ViewModel.CanRefresh)
            {
                if (DateTime.UtcNow >= deadline) throw new InvalidOperationException("The pane listings did not finish refreshing.");
                await Task.Delay(20);
            }
        }

        try
        {
            await ViewModel.NavigateAsync(source);
            await partner.ViewModel.NavigateAsync(source);
            foreach (var entry in ViewModel.Entries) ActiveList.SelectedItems.Add(entry);
            if (CopyToOtherPane.IsEnabled || MoveToOtherPane.IsEnabled)
                throw new InvalidOperationException("The commands enabled for two panes on the same folder.");

            await partner.ViewModel.NavigateAsync(FileSystemBrowser.ThisPc);
            if (CopyToOtherPane.IsEnabled || MoveToOtherPane.IsEnabled)
                throw new InvalidOperationException("This PC incorrectly accepted an other-pane transfer.");

            await partner.ViewModel.NavigateAsync(destination);
            await Task.Delay(80);
            if (!OtherPaneButton.IsEnabled || !CopyToOtherPane.IsEnabled || !MoveToOtherPane.IsEnabled ||
                (OtherPaneButton.IsInOverflow && !FileCommands.HasVisibleOverflow))
                throw new InvalidOperationException("Other-pane commands were not reachable from the dual-pane command bar.");
            SetOtherPaneVisible(false);
            try
            {
                if (CopyToOtherPane.IsEnabled || OtherPaneButton.Visibility != Visibility.Collapsed)
                    throw new InvalidOperationException("Other-pane commands remained available with the partner hidden.");
            }
            finally { SetOtherPaneVisible(true); }

            await TransferToOtherPaneAsync(move: false, quiet: true);
            var copies = Directory.GetFiles(destination);
            if (copies.Length != 3 || File.ReadAllText(Path.Combine(destination, first)) != "original" ||
                File.ReadAllText(Path.Combine(destination, second)) != "copy this too" ||
                !copies.Any(path => File.ReadAllText(path) == "copy this") || Directory.GetFiles(source).Length != 2)
                throw new InvalidOperationException("Other-pane copy did not retain the originals and copy both selected files.");

            await WaitForListingsAsync();
            var back = partner.ViewModel.Entries.Single(entry => File.ReadAllText(entry.FullPath) == "copy this");
            partner.ActiveList.SelectedItem = back;
            if (!partner.MoveToOtherPane.IsEnabled) throw new InvalidOperationException("The reverse transfer command did not enable.");
            await partner.TransferToOtherPaneAsync(move: true, quiet: true);
            await WaitForListingsAsync();
            if (File.Exists(back.FullPath) || !File.Exists(Path.Combine(source, back.Name)) ||
                partner.ViewModel.Entries.Any(entry => entry.FullPath == back.FullPath) ||
                !ViewModel.Entries.Any(entry => entry.Name == back.Name))
                throw new InvalidOperationException("Other-pane move did not move the file back and refresh both listings.");
        }
        finally
        {
            await ViewModel.NavigateAsync(oldSource);
            await partner.ViewModel.NavigateAsync(oldDestination);
            Directory.Delete(fixture, recursive: true);
        }
    }

    private async Task TransferToOtherPaneAsync(bool move, bool quiet = false)
    {
        if (OtherPaneDestination is not { } destination) return;
        var paths = Selection.Select(item => item.FullPath).ToArray();
        if (paths.Length == 0) return;
        var folder = ViewModel.Location;

        await RunFileCommand(async () =>
        {
            var plan = await Task.Run(() => TransferService.Prepare(paths, destination, move));
            if (quiet)
                return TransferService.Execute(plan, owner, quiet) ? "Transfer complete" : "Transfer stopped";
            var outcome = TransferService.ExecuteTracked(plan, owner);
            return TransferStatus(outcome, move ? "Move" : "Copy", Transfers.Record(folder, outcome, paths.Length));
        });
    }
}
