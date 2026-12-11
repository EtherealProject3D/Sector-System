using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using SectorSystem.Models;
using SectorSystem.Services;

namespace SectorSystem.Views;

internal sealed class BatchRenameDialog : ContentDialog
{
    private readonly string folder;
    private readonly FileEntry[] items;
    private ILookup<string, string> names;
    private BatchRenameRow[] rows = [];
    private bool working;

    private readonly ComboBox method = new() { Header = "Method", HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBox findOrBase = new() { IsSpellCheckEnabled = false, IsTextPredictionEnabled = false };
    private readonly TextBox replacement = new() { Header = "Replace with", IsSpellCheckEnabled = false, IsTextPredictionEnabled = false };
    private readonly ListView preview = new()
    {
        MaxHeight = 260,
        SelectionMode = ListViewSelectionMode.None,
        HorizontalContentAlignment = HorizontalAlignment.Stretch
    };
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };

    public BatchRenameDialog(string folder, FileEntry[] items, ILookup<string, string> names, DataTemplate template, double availableWidth)
    {
        this.folder = folder;
        this.items = items;
        this.names = names;
        Title = $"Rename {items.Length} items";
        PrimaryButtonText = "Apply renames";
        SecondaryButtonText = "Refresh preview";
        CloseButtonText = "Cancel";
        DefaultButton = ContentDialogButton.Close;
        IsPrimaryButtonEnabled = false;

        method.Items.Add("Find and replace");
        method.Items.Add("Sequential numbering");
        method.SelectedIndex = 0;

        AutomationProperties.SetName(preview, "Rename preview");
        AutomationProperties.SetLiveSetting(status, Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        preview.ItemTemplate = template;
        preview.ItemContainerStyle = new Style(typeof(ListViewItem))
        {
            Setters =
            {
                new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch),
                new Setter(PaddingProperty, new Thickness(0))
            }
        };

        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new() { Width = new GridLength(130) });
        foreach (var (label, column) in new[] { ("Current name", 0), ("New name", 1), ("Status", 2) })
        {
            var heading = new TextBlock { Text = label, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
            Grid.SetColumn(heading, column);
            header.Children.Add(heading);
        }

        var panel = new StackPanel { Spacing = 8, Width = Math.Clamp(availableWidth - 100, 260, 490) };
        panel.Children.Add(method);
        panel.Children.Add(findOrBase);
        panel.Children.Add(replacement);
        panel.Children.Add(header);
        panel.Children.Add(preview);
        panel.Children.Add(status);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        DialogAccent.Apply(this);
        DialogAccent.Apply(findOrBase);
        DialogAccent.Apply(replacement);

        method.SelectionChanged += (_, _) => UpdateMethod();
        findOrBase.TextChanged += (_, _) => UpdatePreview();
        replacement.TextChanged += (_, _) => UpdatePreview();
        Opened += (_, _) => findOrBase.Focus(FocusState.Programmatic);
        Closing += (_, args) => args.Cancel = working;
        PrimaryButtonClick += ApplyAsync;
        SecondaryButtonClick += RefreshAsync;
        UpdateMethod();
    }

    public BatchRenameResult? Outcome { get; private set; }

    private void UpdateMethod()
    {
        bool numbered = method.SelectedIndex == 1;
        findOrBase.Header = numbered ? "Base name" : "Find text";
        replacement.Visibility = numbered ? Visibility.Collapsed : Visibility.Visible;
        findOrBase.Text = "";
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        ShowRows(BatchRename.Preview(folder, items, names, method.SelectedIndex == 1, findOrBase.Text, replacement.Text));
    }

    private void ShowRows(BatchRenameRow[] updated, string? error = null)
    {
        rows = updated;
        preview.ItemsSource = rows;
        int blocked = rows.Count(row => row.Problem is not null);
        int changes = rows.Count(row => row.Changes);
        status.Text = error ?? (blocked > 0
            ? $"{blocked} {(blocked == 1 ? "item needs" : "items need")} review before applying."
            : changes > 0 ? $"{changes} {(changes == 1 ? "item" : "items")} will be renamed."
            : "Enter a rename rule to preview changes.");
        IsPrimaryButtonEnabled = !working && changes > 0 && blocked == 0;
    }

    private void SetWorking(bool value)
    {
        working = value;
        method.IsEnabled = findOrBase.IsEnabled = replacement.IsEnabled = IsSecondaryButtonEnabled = !value;
        if (value) IsPrimaryButtonEnabled = false;
    }

    private async void RefreshAsync(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        args.Cancel = true;
        var deferral = args.GetDeferral();
        SetWorking(true);
        try
        {
            names = await Task.Run(() => BatchRename.ReadNames(folder));
            SetWorking(false);
            UpdatePreview();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            SetWorking(false);
            ShowRows(rows, ex.Message);
            IsPrimaryButtonEnabled = false;
        }
        finally { deferral.Complete(); }
    }

    private async void ApplyAsync(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        var approved = rows;
        var deferral = args.GetDeferral();
        SetWorking(true);
        try
        {
            Outcome = await Task.Run(() => BatchRename.Apply(folder, approved));
            names = Outcome.FolderNames;
            SetWorking(false);
            if (Outcome.Error is not null && Outcome.Completed == 0)
            {
                args.Cancel = true;
                ShowRows(Outcome.Rows, Outcome.Error);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            args.Cancel = true;
            SetWorking(false);
            ShowRows(approved, ex.Message);
        }
        finally { deferral.Complete(); }
    }
}
