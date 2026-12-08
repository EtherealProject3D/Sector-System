using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
using SectorSystem.Services;
using SectorSystem.ViewModels;
namespace SectorSystem.Views;
public sealed partial class BrowserPane : UserControl
{
    public PaneViewModel ViewModel { get; }
    private readonly nint owner;
    private readonly MenuFlyout views=new();
    private readonly Action<ItemView>? rememberView;
    private readonly Action<bool>? modal;
    private bool descending;
    private string sort="Name";
    private ItemView? appliedView;
    public BrowserPane(PaneViewModel model,nint owner=0,Action<ItemView>? rememberView=null,Action<bool>? modal=null)
    {
        InitializeComponent(); ViewModel=model;DataContext=model;this.owner=owner;this.rememberView=rememberView;this.modal=modal;
        var names=new[]{"Extra large icons","Large icons","Medium icons","Small icons","List","Details","Tiles","Content"};
        foreach(var value in Enum.GetValues<ItemView>()) {
            var item=new RadioMenuFlyoutItem {Text=names[(int)value],Tag=value,GroupName=model.GetHashCode().ToString()};
            item.Click+=(_,_)=>{model.View=value;ApplyView();rememberView?.Invoke(value);};views.Items.Add(item);
        }
        views.Items.Add(new MenuFlyoutSeparator());
        compact.Click += (_, _) =>
        {
            options.CompactSpacing = compact.IsChecked;
            OptionsChanged?.Invoke();
        };
        views.Items.Add(compact);
        ViewButton.Flyout=views;
        InitializeFileControls();
        IconGrid.LayoutUpdated+=(_,_)=>SizeIconPanel();
        model.PropertyChanged+=ModelChanged;
        Unloaded+=(_,_)=>model.PropertyChanged-=ModelChanged;
        Loaded+=(_,_)=>{model.PropertyChanged-=ModelChanged;model.PropertyChanged+=ModelChanged;ApplyView();UpdateBreadcrumbs();UpdateFileControls();};
    }
    public void VerifyTemplates() { var previous=ViewModel.View; try { foreach(var mode in Enum.GetValues<ItemView>()) { ViewModel.View=mode;ApplyView(); } } finally { ViewModel.View=previous;ApplyView(); } }
    public bool VerifyCompactRows()
    {
        IconGrid.UpdateLayout();
        if(IconGrid.ContainerFromIndex(0) is not GridViewItem row)return false;
        var presenter=Find<ContentPresenter>(row).FirstOrDefault();
        return row.ActualHeight>=32 && presenter is not null && presenter.DesiredSize.Height<=row.ActualHeight+0.5;
    }
    private static IEnumerable<T> Find<T>(DependencyObject root) where T:DependencyObject
    {
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){var child=VisualTreeHelper.GetChild(root,i);if(child is T value)yield return value;foreach(var nested in Find<T>(child))yield return nested;}
    }
    private void ModelChanged(object? sender,System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PaneViewModel.View)) ApplyView();
        if (e.PropertyName == nameof(PaneViewModel.Location)) UpdateBreadcrumbs();
        if (e.PropertyName == nameof(PaneViewModel.Message) && !ViewModel.IsThisPc &&
            !ViewModel.Message.StartsWith("Loading") && (sort != "Name" || descending))
            ViewModel.SortEntries(sort, descending);
        if (e.PropertyName is nameof(PaneViewModel.View) or nameof(PaneViewModel.Location) or nameof(PaneViewModel.Message) or nameof(PaneViewModel.CanRefresh))
            UpdateFileControls();
    }
    private void SizeIconPanel()
    {
        if(IconGrid.ItemsPanelRoot is not ItemsWrapGrid panel)return;
        var mode=ViewModel.View;var size=ViewMetrics.IconSize(mode);var compact=mode is ItemView.SmallIcons or ItemView.List;
        var orientation=mode==ItemView.List?Orientation.Vertical:Orientation.Horizontal;
        double width=compact?240:mode==ItemView.Tiles?288:size+40;
        double height=compact?(options.CompactSpacing?32:40):mode==ItemView.Tiles?88:size+64;
        if(panel.Orientation!=orientation)panel.Orientation=orientation;
        if(panel.ItemWidth!=width)panel.ItemWidth=width;
        if(panel.ItemHeight!=height)panel.ItemHeight=height;
    }
    private void ApplyView()
    {
        if(appliedView==ViewModel.View){SizeIconPanel();return;}
        appliedView=ViewModel.View;
        foreach(var item in views.Items.OfType<RadioMenuFlyoutItem>())item.IsChecked=(ItemView)item.Tag==ViewModel.View;
        var mode=ViewModel.View;var size=ViewMetrics.IconSize(mode);var compact=mode is ItemView.SmallIcons or ItemView.List;var tiles=mode==ItemView.Tiles;
        string name="<TextBlock Foreground='{ThemeResource SectorTextBrush}' Text='{Binding Name}' TextTrimming='CharacterEllipsis'";
        string icon=$"<local:ShellIcon Path='{{Binding FullPath}}' IsDirectory='{{Binding IsDirectory}}' PreviewPhotos='True' FallbackGlyph='{{Binding IconGlyph}}' Width='{size}' Height='{size}'/>";
        string body=compact?$"<StackPanel Orientation='Horizontal' Spacing='8' Width='220'>{icon}{name} Width='188' VerticalAlignment='Center'/></StackPanel>":tiles?$"<StackPanel Orientation='Horizontal' Spacing='10' Width='260'>{icon}<StackPanel Width='190'>{name}/><TextBlock Text='{{Binding Kind}}' Opacity='0.7'/><TextBlock Text='{{Binding SizeText}}' Opacity='0.7'/></StackPanel></StackPanel>":$"<StackPanel Width='{size+24}' Padding='6' Spacing='6'>{icon}{name} TextWrapping='Wrap' MaxLines='2' TextAlignment='Center'/></StackPanel>";
        IconGrid.ItemTemplate=Template(body);
        IconGrid.ItemContainerStyle=new Style(typeof(GridViewItem)) { Setters={new Setter(FrameworkElement.MinHeightProperty,0d),new Setter(Control.PaddingProperty,new Thickness(4)),new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch),new Setter(Control.VerticalContentAlignmentProperty,VerticalAlignment.Center)} };
        if(IconGrid.ItemsPanelRoot is ItemsWrapGrid panel){panel.Orientation=mode==ItemView.List?Orientation.Vertical:Orientation.Horizontal;panel.ItemWidth=compact?240:tiles?288:size+40;panel.ItemHeight=compact?(options.CompactSpacing?32:40):tiles?88:size+64;}
        ScrollViewer.SetHorizontalScrollMode(IconGrid,mode==ItemView.List?ScrollMode.Auto:ScrollMode.Disabled);
        ScrollViewer.SetHorizontalScrollBarVisibility(IconGrid,mode==ItemView.List?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollMode(IconGrid,mode==ItemView.List?ScrollMode.Disabled:ScrollMode.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(IconGrid,mode==ItemView.List?ScrollBarVisibility.Disabled:ScrollBarVisibility.Auto);
        string contentRow = "<StackPanel Orientation='Horizontal' Spacing='16' Padding='8'><local:ShellIcon Path='{Binding FullPath}' IsDirectory='{Binding IsDirectory}' PreviewPhotos='True' Width='48' Height='48'/><StackPanel><TextBlock Text='{Binding Name}' Foreground='{ThemeResource SectorTextBrush}'/><TextBlock Text='{Binding Kind}' Opacity='0.7'/><TextBlock Text='{Binding ModifiedText}' Opacity='0.7'/></StackPanel></StackPanel>";
        ItemsList.ItemTemplate = mode == ItemView.Content ? Template(contentRow) : (DataTemplate)Resources["DetailsRowTemplate"];
        ItemsList.Header = null;
        if (mode == ItemView.Details) BuildDetailsHeader();
    }
    private static DataTemplate Template(string body)=>(DataTemplate)XamlReader.Load("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:local='using:SectorSystem.Views'>"+body+"</DataTemplate>");
    private void IconGrid_Loaded(object sender,RoutedEventArgs e)=>ApplyView();
    public event Action? FilesTransferred;
    private void Items_DragCompleted(object sender,DragItemsCompletedEventArgs args){if(args.DropResult!=Windows.ApplicationModel.DataTransfer.DataPackageOperation.None){if(FilesTransferred is not null)FilesTransferred.Invoke();else _=ViewModel.RefreshAsync();}}
    private void Items_DragStarting(object sender,DragItemsStartingEventArgs args)=>DragDropSupport.Starting(sender,args);
    private void Items_DragOver(object sender,DragEventArgs args)=>DragDropSupport.Over(args,DragDropSupport.Folder(args.OriginalSource)??(ViewModel.IsThisPc?null:ViewModel.Location));
    private async void Items_Drop(object sender,DragEventArgs args)
    {
        args.Handled=true;var deferral=args.GetDeferral();
        try{var destination=DragDropSupport.Folder(args.OriginalSource)??ViewModel.Location;if(destination==FileSystemBrowser.ThisPc)return;await DragDropSupport.Drop(args,destination,owner,modal);if(FilesTransferred is not null)FilesTransferred.Invoke();else await ViewModel.RefreshAsync();}
        catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or ArgumentException or System.Runtime.InteropServices.COMException or InvalidOperationException){await Error(ex.Message);}
        finally{deferral.Complete();}
    }
    public void FocusAddress(){Breadcrumbs.Visibility=Visibility.Collapsed;Address.Visibility=Visibility.Visible;Address.Text=ViewModel.Location;Address.Focus(FocusState.Programmatic);Address.SelectAll();}
    private void DriveGrid_SizeChanged(object sender,SizeChangedEventArgs e)=>SizeDriveCards();
    private void DriveGrid_Loaded(object sender,RoutedEventArgs e)=>SizeDriveCards();
    private void SizeDriveCards(){if(DriveGrid.ActualWidth>32&&DriveGrid.ItemsPanelRoot is ItemsWrapGrid panel){var width=DriveGrid.ActualWidth-16;var target=Math.Floor(width/Math.Max(1,(int)(width/300)));if(panel.ItemWidth!=target)panel.ItemWidth=target;}}
    private void Go_Click(object sender,RoutedEventArgs e)=>FocusAddress();
    private async void Address_KeyDown(object sender,KeyRoutedEventArgs e)
    {
        if(e.Key is not (VirtualKey.Enter or VirtualKey.Escape)) return;
        e.Handled=true;
        var path=Address.Text;
        bool navigate=e.Key==VirtualKey.Enter;
        EndAddressEdit();
        if(navigate) await ViewModel.NavigateAsync(path);
        ActiveList.Focus(FocusState.Programmatic);
    }
    private async void Back_Click(object sender,RoutedEventArgs e)=>await ViewModel.BackAsync();
    private async void Forward_Click(object sender,RoutedEventArgs e)=>await ViewModel.ForwardAsync();
    private async void Up_Click(object sender,RoutedEventArgs e)=>await ViewModel.UpAsync();
    private async void Refresh_Click(object sender,RoutedEventArgs e){PreviewService.Clear();await ViewModel.RefreshAsync();}
    private async void Entry_Click(object sender,ItemClickEventArgs e){if(e.ClickedItem is FileEntry entry)await Open(entry);}
    private async Task Open(FileEntry entry){try{if(entry.IsDirectory)await ViewModel.NavigateAsync(entry.FullPath);else System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(entry.FullPath){UseShellExecute=true});}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception){await Error(ex.Message);}}
    private static FileEntry? Entry(object? source){for(var item=source as DependencyObject;item is not null;item=VisualTreeHelper.GetParent(item))if(item is FrameworkElement {DataContext:FileEntry entry})return entry;return null;}
    private async void Items_DoubleTapped(object sender,DoubleTappedRoutedEventArgs e){if(Entry(e.OriginalSource) is {} entry){e.Handled=true;await Open(entry);}}
    private async void Items_KeyDown(object sender,KeyRoutedEventArgs e){if(e.Key==Windows.System.VirtualKey.Enter && sender is ListViewBase {SelectedItem:FileEntry entry}){e.Handled=true;await Open(entry);}}
    private async void Items_ContextRequested(UIElement sender,ContextRequestedEventArgs e)
    {
        e.Handled=true;var entry=Entry(e.OriginalSource);
        if(entry is null && !e.TryGetPosition(sender,out _) && sender is ListViewBase {SelectedItem:FileEntry selected})entry=selected;
        if(entry is null)
        {
            var menu = new MenuFlyout();
            var create = new MenuFlyoutItem { Text = "New folder", IsEnabled = !ViewModel.IsThisPc && ViewModel.CanRefresh };
            create.Click += async (_, _) => await NewFolderAsync();
            menu.Items.Add(create);
            var changeView = new MenuFlyoutItem { Text = "View…" };
            changeView.Click += (_, _) => views.ShowAt(ViewButton);
            menu.Items.Add(changeView);
            ShowContextMenu(menu,(FrameworkElement)sender,e);
            return;
        }
        if(sender is ListViewBase list)list.SelectedItem=entry;
        modal?.Invoke(true);
        try{
            if(ShellContextMenu.Show(owner,entry.FullPath)){
                await RenameEntryAsync(entry);
            }
            PreviewService.Clear();await ViewModel.RefreshAsync();
        }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or ArgumentException or System.Runtime.InteropServices.COMException or InvalidOperationException){await Error(ex.Message);}
        finally {modal?.Invoke(false);}
    }
    internal static void ShowContextMenu(MenuFlyout menu,FrameworkElement target,ContextRequestedEventArgs args)
    {
        if(args.TryGetPosition(target,out var position))menu.ShowAt(target,new Microsoft.UI.Xaml.Controls.Primitives.FlyoutShowOptions {Position=position});
        else menu.ShowAt(target);
    }
    private async Task Error(string message) {modal?.Invoke(true);try {await new ContentDialog {Title="Sector System",Content=message,CloseButtonText="Close",XamlRoot=XamlRoot}.ShowAsync();}finally {modal?.Invoke(false);} }
}
