using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
namespace SectorSystem.Views;
public sealed class AppearanceDialog : ContentDialog
{
    public AppearanceDialog(AppearanceSettings current, Action<AppearanceSettings> commit)
    {
        DialogAccent.Apply(this);
        Title="Appearance"; PrimaryButtonText="Save"; CloseButtonText="Cancel";
        var theme=new ComboBox { Header="Theme",ItemsSource=new[]{"Follow Windows","Light","Dark"},SelectedIndex=(int)current.Theme };
        var values=new[]{current.Accent,current.Background,current.Sidebar,current.Text};
        var labels=new[]{"Accent","Window background","Sidebar background","Text"};
        var swatches=new SolidColorBrush[4];
        Windows.UI.Color Default(int role) {
            var dark=theme.SelectedIndex==2 || (theme.SelectedIndex==0 && Application.Current.RequestedTheme==ApplicationTheme.Dark);
            return role==0 ? new Windows.UI.ViewManagement.UISettings().GetColorValue(Windows.UI.ViewManagement.UIColorType.Accent)
                : Parse(role==1 ? dark?"#202020":"#FAFAFA" : role==2 ? dark?"#191919":"#F0F0F0" : dark?"#F3F3F3":"#202020");
        }
        void Update() { for(var i=0;i<4;i++) if(swatches[i] is not null) swatches[i].Color=values[i]==""?Default(i):Parse(values[i]); }
        var panel=new StackPanel { Spacing=14,MinWidth=320,MaxWidth=440 }; panel.Children.Add(theme);
        for(var index=0;index<4;index++) {
            var i=index;
            var row=new Grid { ColumnSpacing=16 };
            row.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});row.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
            row.Children.Add(new TextBlock { Text=labels[i],VerticalAlignment=VerticalAlignment.Center });
            swatches[i]=new SolidColorBrush();
            var button=new Button { Content=new Border { Width=48,Height=24,CornerRadius=new CornerRadius(3),Background=swatches[i] },Padding=new Thickness(5) };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button,labels[i]+" color");
            ToolTipService.SetToolTip(button,"Choose "+labels[i].ToLowerInvariant()+" color");
            Grid.SetColumn(button,1); row.Children.Add(button);panel.Children.Add(row);
            var picker=new ColorPicker { IsAlphaEnabled=false,MaxWidth=360 };
            var defaults=new Button { Content="Use theme default" };
            var flyoutPanel=new StackPanel { Spacing=10 };flyoutPanel.Children.Add(picker);flyoutPanel.Children.Add(defaults);
            var flyout=new Flyout { Content=flyoutPanel };button.Flyout=flyout;
            var updating=false;
            flyout.Opening+=(_,_)=>{updating=true;picker.Color=swatches[i].Color;updating=false;};
            picker.ColorChanged+=(_,e)=>{if(!updating){values[i]=$"#{e.NewColor.R:X2}{e.NewColor.G:X2}{e.NewColor.B:X2}";Update();}};
            defaults.Click+=(_,_)=>{values[i]="";Update();flyout.Hide();};
        }
        theme.SelectionChanged+=(_,_)=>Update();
        var reset=new Button { Content="Reset all colors" };reset.Click+=(_,_)=>{for(var i=0;i<4;i++)values[i]="";Update();};
        var blue=new CheckBox { Content="Use Sector blue for ordinary folders",IsChecked=current.BlueFolders };
        var photos=new CheckBox { Content="Show photo thumbnails",IsChecked=current.PhotoThumbnails };
        var error=new TextBlock { TextWrapping=TextWrapping.Wrap };
        panel.Children.Add(reset);panel.Children.Add(blue);panel.Children.Add(photos);panel.Children.Add(error);
        Content=new ScrollViewer { Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto };Update();
        PrimaryButtonClick+=(_,args)=>{
            try {var copy=current.Clone();copy.Theme=(ThemeMode)theme.SelectedIndex;copy.Accent=values[0];copy.Background=values[1];copy.Sidebar=values[2];copy.Text=values[3];copy.BlueFolders=blue.IsChecked==true;copy.PhotoThumbnails=photos.IsChecked==true;commit(copy.Normalize());}
            catch(Exception ex) when(ex is ArgumentException or IOException or UnauthorizedAccessException){args.Cancel=true;error.Text=ex.Message;}
        };
    }
    internal static Windows.UI.Color Parse(string color)=>Windows.UI.Color.FromArgb(255,Convert.ToByte(color.Substring(1,2),16),Convert.ToByte(color.Substring(3,2),16),Convert.ToByte(color.Substring(5,2),16));
}
