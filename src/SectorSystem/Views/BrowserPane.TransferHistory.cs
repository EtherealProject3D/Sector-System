using Microsoft.UI.Xaml;
using SectorSystem.Services;

namespace SectorSystem.Views;

public sealed partial class BrowserPane
{
    internal TransferHistory Transfers { get; init; } = new();

    internal void UpdateTransferHistoryCommands()
    {
        UndoTransferButton.IsEnabled = CanReplayTransfer(true);
        RedoTransferButton.IsEnabled = CanReplayTransfer(false);
    }

    private bool CanReplayTransfer(bool undo) => CanChooseFolderView && ViewModel.CanRefresh &&
        !creatingOrTransferring && Transfers.CanReplay(ViewModel.Location, undo);

    private async void UndoTransfer_Click(object sender, RoutedEventArgs e) => await ReplayTransferAsync(true);
    private async void RedoTransfer_Click(object sender, RoutedEventArgs e) => await ReplayTransferAsync(false);

    internal Task ReplayTransferAsync(bool undo)
    {
        if (!CanReplayTransfer(undo)) return Task.CompletedTask;
        var folder = ViewModel.Location;
        return RunFileCommand(() => Task.FromResult(Transfers.Replay(folder, undo, owner)));
    }

    internal static string TransferStatus(TransferOutcome outcome, string action, bool tracked)
    {
        string status = outcome.Completed ? $"{action} complete." : $"{action} stopped.";
        return tracked || (!outcome.Completed && outcome.Changes.Count == 0) ? status :
            status + " Undo is available only for items Windows verified and can recover.";
    }
}
