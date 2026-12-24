using System.Diagnostics;
using SectorSystem.Models;
using SectorSystem.Services;

namespace SectorSystem.Views;

public sealed partial class BrowserPane
{
    // Exercise changed selections near the end of a listing. The first-menu
    // fixture intentionally measures a different case: one already selected row.
    internal async Task<object> MeasureInteractionsAsync()
    {
        ViewModel.View = ItemView.Details;
        var list = ActiveList;
        int last = ViewModel.Entries.Count - 1;
        if (last < 2) throw new InvalidOperationException("The interaction fixture needs three folders.");
        await Task.Delay(300);
        for (int attempt = 0; attempt < 10 && list.ContainerFromIndex(last) is null; attempt++)
        {
            list.UpdateLayout();
            list.ScrollIntoView(ViewModel.Entries[last]);
            await Task.Delay(100);
        }
        await Task.Delay(200);
        if (list.ContainerFromIndex(last) is null || list.ContainerFromIndex(last - 1) is null)
            throw new InvalidOperationException("The last two rows were not realized.");

        var samples = new List<object>();
        for (int i = 0; i < 12; i++)
        {
            var timer = Stopwatch.StartNew();
            list.SelectedIndex = last - 1;
            double selection = timer.Elapsed.TotalMilliseconds;
            await PerformanceBaseline.NextFrameAsync();
            double frame = timer.Elapsed.TotalMilliseconds;
            if (list.SelectedIndex != last - 1 || list.SelectedItems.Count != 1)
                throw new InvalidOperationException("Selection failed.");

            var entry = ViewModel.Entries[last];
            timer.Restart();
            if (!IsContextTarget(list, entry)) throw new InvalidOperationException("Folder target disappeared.");
            int commands = 0;
            await ShowShellMenuAsync(list, entry, new Windows.Foundation.Point(10, 10), false,
                count => { timer.Stop(); commands = count; });
            if (commands <= 0 || list.SelectedIndex != last || list.SelectedItems.Count != 1)
                throw new InvalidOperationException("The folder menu did not target the replacement selection.");
            samples.Add(new { SelectionMs = selection, NextFrameMs = frame, ChangedMenuMs = timer.Elapsed.TotalMilliseconds });
            await Task.Delay(60);
        }
        return samples;
    }
}
