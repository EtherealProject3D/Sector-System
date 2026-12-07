using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using SectorSystem.Models;
using SectorSystem.Services;
using SectorSystem.ViewModels;
namespace SectorSystem.Views;
public sealed partial class BrowserPane : UserControl
{
    public PaneViewModel ViewModel { get; }
    public BrowserPane(PaneViewModel viewModel) { InitializeComponent(); ViewModel = viewModel; DataContext = viewModel; }
    public void FocusAddress() { Address.Focus(FocusState.Programmatic); Address.SelectAll(); }
    private async void Go_Click(object sender, RoutedEventArgs e) => await ViewModel.NavigateAsync(Address.Text);
    private async void Address_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter) { e.Handled = true; await ViewModel.NavigateAsync(Address.Text); }
    }
    private async void Back_Click(object sender, RoutedEventArgs e) => await ViewModel.BackAsync();
    private async void Forward_Click(object sender, RoutedEventArgs e) => await ViewModel.ForwardAsync();
    private async void Up_Click(object sender, RoutedEventArgs e) => await ViewModel.UpAsync();
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await ViewModel.RefreshAsync();
    private async void ThisPc_Click(object sender, RoutedEventArgs e) => await ViewModel.NavigateAsync(FileSystemBrowser.ThisPc);
    private async void Entry_Click(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is FileEntry { IsDirectory: true } entry) await ViewModel.NavigateAsync(entry.FullPath);
    }
}
