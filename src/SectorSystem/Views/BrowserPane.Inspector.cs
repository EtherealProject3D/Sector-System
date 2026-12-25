using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SectorSystem.Models;
using SectorSystem.Services;
using System.Text;

namespace SectorSystem.Views;

public sealed partial class BrowserPane
{
    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".md", ".log", ".csv", ".tsv", ".json", ".xml", ".yaml", ".yml", ".ini", ".toml",
        ".cs", ".js", ".ts", ".py", ".ps1", ".cpp", ".h", ".html", ".css", ".sql", ".xaml"
    };

    private CancellationTokenSource? inspectorRequest;
    private FileEntry? inspectedEntry;
    private bool previewWasVisible;
    private bool otherPaneAvailable;

    private bool IsCommandHidden(AppBarButton button) => options.HiddenCommands?.Contains(button.Label) == true;

    private void ApplyCommandVisibility()
    {
        foreach (var button in FileCommands.PrimaryCommands.OfType<AppBarButton>())
            if (button != OtherPaneButton)
                button.Visibility = IsCommandHidden(button) ? Visibility.Collapsed : Visibility.Visible;
        SetOtherPaneVisible(otherPaneAvailable);
        var newFolder = Shown(CreateFolderButton);
        var clipboard = Shown(CutButton) || Shown(CopyButton) || Shown(PasteButton);
        var edit = Shown(RenameButton) || Shown(DeleteButton);
        var view = Shown(SortButton) || Shown(ViewButton) || Shown(FilterButton) || Shown(OtherPaneButton);
        ClipboardSeparator.Visibility = newFolder && clipboard ? Visibility.Visible : Visibility.Collapsed;
        EditSeparator.Visibility = (newFolder || clipboard) && edit ? Visibility.Visible : Visibility.Collapsed;
        ViewSeparator.Visibility = (newFolder || clipboard || edit) && view ? Visibility.Visible : Visibility.Collapsed;
    }

    private static bool Shown(AppBarButton button) => button.Visibility == Visibility.Visible;

    private void SizeInspector()
    {
        Inspector.Width = Math.Clamp(PaneLayout.ActualWidth * .33, 84, 260);
    }

    private async void UpdateInspector()
    {
        if (Inspector is null) return;
        bool preview = options.ShowPreviewPane;
        bool details = options.ShowMetadataPane;
        Inspector.Visibility = preview || details ? Visibility.Visible : Visibility.Collapsed;
        if (preview || details) SizeInspector();
        PreviewSection.Visibility = preview ? Visibility.Visible : Visibility.Collapsed;
        MetadataSection.Visibility = details ? Visibility.Visible : Visibility.Collapsed;
        var selection = !preview && !details ? [] :
            SearchResultsView.Visibility == Visibility.Visible
                ? SearchResultsView.SelectedItems.OfType<FileEntry>().ToArray()
                : Selection;
        var entry = selection.Length == 1 ? selection[0] : null;
        var summary = selection.Length == 0 ? "Select an item." : $"{selection.Length:N0} items selected";
        if (details)
        {
            InspectorDetails.Text = entry is null ? summary :
                string.Join(Environment.NewLine + Environment.NewLine, new[]
                {
                    entry.Name, entry.Kind, entry.Bytes is { } bytes ? $"{bytes:N0} bytes" : null,
                    entry.Modified is { } modified ? $"Modified {modified:g}" : null,
                    entry.Attributes != 0 ? $"Attributes {entry.Attributes}" : null, entry.FullPath
                }.Where(line => !string.IsNullOrEmpty(line)));
        }

        if (ReferenceEquals(entry, inspectedEntry) && previewWasVisible == preview && entry is not null) return;
        inspectedEntry = entry;
        previewWasVisible = preview;
        inspectorRequest?.Cancel();
        InspectorImage.Source = null;
        InspectorImage.Visibility = Visibility.Collapsed;
        InspectorPreview.Text = entry is null ? summary : "Preview unavailable.";
        const uint unavailable = 0x441000; // Offline, recall on open or recall on data access.
        if (!preview || entry is null || entry.IsDirectory || entry.IsDrive ||
            ((uint)entry.Attributes & (unavailable | (uint)FileAttributes.ReparsePoint)) != 0) return;

        bool photo = AppearanceSettings.IsPhoto(entry.FullPath);
        if (!photo && !TextExtensions.Contains(Path.GetExtension(entry.FullPath))) return;

        using var request = new CancellationTokenSource();
        inspectorRequest = request;
        try
        {
            await Task.Delay(100, request.Token);
            var attributes = await Task.Run(() => File.GetAttributes(entry.FullPath), request.Token);
            if (((uint)attributes & (unavailable | (uint)FileAttributes.ReparsePoint | (uint)FileAttributes.Directory)) != 0)
                return;
            if (photo)
            {
                var image = await PreviewService.GetAsync(entry.FullPath, photo: true, pixels: 384,
                    cancellationToken: request.Token);
                request.Token.ThrowIfCancellationRequested();
                if (image is null) return;
                InspectorImage.Source = image;
                InspectorImage.Visibility = Visibility.Visible;
                InspectorPreview.Text = "";
            }
            else
            {
                var content = await Task.Run(() => ReadPreview(entry.FullPath), request.Token);
                request.Token.ThrowIfCancellationRequested();
                InspectorPreview.Text = content;
            }
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception error) when (ImageErrors.IsRecoverable(error)) { }
        finally
        {
            if (ReferenceEquals(inspectorRequest, request)) inspectorRequest = null;
        }
    }

    internal async Task VerifyInspectorAsync(string textPath, string imagePath)
    {
        if (Inspector.Visibility != Visibility.Collapsed || !Shown(CopyButton))
            throw new InvalidOperationException("Default folder commands or inspector visibility changed.");
        options.HiddenCommands = ["Copy", "Paste"];
        options.KeyboardShortcuts["Refresh"] = "F6";
        var bindings = BrowserShortcuts.Resolve(options.KeyboardShortcuts, "Refresh");
        if (bindings != (Windows.System.VirtualKey.F6, Windows.System.VirtualKeyModifiers.None))
            throw new InvalidOperationException("The configured refresh key did not resolve.");
        options.KeyboardShortcuts["NewTab"] = "F6";
        bool rejected = false;
        try { BrowserShortcuts.Validate(options.KeyboardShortcuts); }
        catch (ArgumentException) { rejected = true; }
        if (!rejected) throw new InvalidOperationException("Two commands accepted the same shortcut.");
        options.KeyboardShortcuts.Remove("NewTab");

        options.ShowPreviewPane = options.ShowMetadataPane = true;
        RefreshOptions();
        if (Shown(CopyButton) || Shown(PasteButton) || !Shown(CreateFolderButton) ||
            !Equals(ToolTipService.GetToolTip(RefreshButton), "Refresh (F6)"))
            throw new InvalidOperationException("Custom folder commands or the remapped tooltip did not apply.");

        ActiveList.SelectedItem = ViewModel.Entries.Single(item => item.FullPath == textPath);
        await WaitForInspectorAsync(() => InspectorPreview.Text == "Sector text preview");
        if (!InspectorDetails.Text.Contains(textPath, StringComparison.Ordinal) ||
            !InspectorDetails.Text.Contains("19 bytes", StringComparison.Ordinal) || Inspector.Width > Width / 2)
            throw new InvalidOperationException("The selected item's metadata or narrow inspector sizing was incorrect.");

        ActiveList.SelectedItem = ViewModel.Entries.Single(item => item.FullPath == imagePath);
        await WaitForInspectorAsync(() => InspectorImage.Source is not null);
        if (InspectorPreview.Text.Length != 0 || !InspectorDetails.Text.Contains(imagePath, StringComparison.Ordinal))
            throw new InvalidOperationException("Photo preview or selection metadata was stale.");

        options.ShowPreviewPane = false;
        RefreshOptions();
        if (PreviewSection.Visibility != Visibility.Collapsed || MetadataSection.Visibility != Visibility.Visible ||
            InspectorImage.Source is not null)
            throw new InvalidOperationException("The preview and details switches did not operate independently.");
        options.ShowMetadataPane = false;
        options.HiddenCommands = [];
        RefreshOptions();
        if (Inspector.Visibility != Visibility.Collapsed || !Shown(CopyButton) || !Shown(PasteButton))
            throw new InvalidOperationException("Closing the inspector or restoring commands did not restore the folder pane.");
    }

    private static async Task WaitForInspectorAsync(Func<bool> usable)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!usable())
        {
            if (DateTime.UtcNow >= deadline) throw new InvalidOperationException("The selection preview did not finish.");
            await Task.Delay(30);
        }
    }

    private static string ReadPreview(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var bytes = new byte[8193];
        int length = stream.ReadAtLeast(bytes, bytes.Length, false);
        using var window = new MemoryStream(bytes, 0, Math.Min(8192, length));
        using var reader = new StreamReader(window, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var text = reader.ReadToEnd();
        if (text.Contains('\0')) return "Preview unavailable.";
        if (text.Length == 0) return "Empty file.";
        return length > 8192 ? text + Environment.NewLine + "Preview limited to the first 8 KB." : text;
    }
}
