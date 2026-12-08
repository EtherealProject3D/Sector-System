using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
namespace SectorSystem.Views;
internal sealed class AppearanceSettingsPage : StackPanel
{
    public AppearanceSettingsPage(AppearanceSettings current, Action<AppearanceSettings> preview)
    {
        var theme=new ComboBox { Header="Theme",ItemsSource=new[]{"Follow Windows","Light","Dark"},SelectedIndex=(int)current.Theme };
        var values=new[]{current.Accent,current.Background,current.Sidebar,current.Text};
        var labels=new[]{"Accent","Window background","Sidebar background","Text"};
        var swatches=new SolidColorBrush[4];
        Windows.UI.Color Default(int role) {
            var dark=theme.SelectedIndex==2 || (theme.SelectedIndex==0 && ActualTheme==ElementTheme.Dark);
            return role==0 ? new Windows.UI.ViewManagement.UISettings().GetColorValue(Windows.UI.ViewManagement.UIColorType.Accent)
                : Parse(role==1 ? dark?"#202020":"#FAFAFA" : role==2 ? dark?"#191919":"#F0F0F0" : dark?"#F3F3F3":"#202020");
        }
        void Update() { for(var i=0;i<4;i++) if(swatches[i] is not null) swatches[i].Color=values[i]==""?Default(i):Parse(values[i]); }
        Spacing = 14;
        MaxWidth = 480;
        HorizontalAlignment = HorizontalAlignment.Left;
        Children.Add(theme);
        var blue=new CheckBox { Content="Use Sector blue for ordinary folders",IsChecked=current.BlueFolders };
        var photos=new CheckBox { Content="Show photo thumbnails",IsChecked=current.PhotoThumbnails };
        for(var index=0;index<4;index++) {
            var i=index;
            var row=new Grid { ColumnSpacing=16 };
            row.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});row.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
            row.Children.Add(new TextBlock { Text=labels[i],VerticalAlignment=VerticalAlignment.Center });
            swatches[i]=new SolidColorBrush();
            var button=new Button { Content=new Border { Width=48,Height=24,CornerRadius=new CornerRadius(3),Background=swatches[i] },Padding=new Thickness(5) };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button,labels[i]+" color");
            ToolTipService.SetToolTip(button,"Choose "+labels[i].ToLowerInvariant()+" color");
            Grid.SetColumn(button,1); row.Children.Add(button);Children.Add(row);
            var picker=new ColorPicker { IsAlphaEnabled=false,MaxWidth=360 };
            var defaults=new Button { Content="Use theme default" };
            var flyoutPanel=new StackPanel { Spacing=10 };flyoutPanel.Children.Add(picker);flyoutPanel.Children.Add(defaults);
            var flyout=new Flyout { Content=flyoutPanel };button.Flyout=flyout;
            var editing = false;
            flyout.Opening+=(_,_)=>{picker.Color = swatches[i].Color; editing = true;};
            flyout.Closed += (_, _) => editing = false;
            picker.ColorChanged+=(_,e)=>{if(editing){values[i]=$"#{e.NewColor.R:X2}{e.NewColor.G:X2}{e.NewColor.B:X2}";Changed();}};
            defaults.Click+=(_,_)=>{values[i]="";Changed();flyout.Hide();};
        }
        var reset=new Button { Content="Reset all colors" };reset.Click+=(_,_)=>{for(var i=0;i<4;i++)values[i]="";Changed();};
        Children.Add(reset);
        Children.Add(blue);
        Children.Add(photos);
        theme.SelectionChanged += (_, _) => Changed();
        blue.Checked += (_, _) => Changed();
        blue.Unchecked += (_, _) => Changed();
        photos.Checked += (_, _) => Changed();
        photos.Unchecked += (_, _) => Changed();
        ActualThemeChanged += (_, _) => Update();
        Update();

        void Changed()
        {
            current.Theme = (ThemeMode)theme.SelectedIndex;
            current.Accent = values[0];
            current.Background = values[1];
            current.Sidebar = values[2];
            current.Text = values[3];
            current.BlueFolders = blue.IsChecked == true;
            current.PhotoThumbnails = photos.IsChecked == true;
            preview(current);
            Update();
        }
    }

    internal static Windows.UI.Color Parse(string color) => Windows.UI.Color.FromArgb(255,
        Convert.ToByte(color.Substring(1, 2), 16),
        Convert.ToByte(color.Substring(3, 2), 16),
        Convert.ToByte(color.Substring(5, 2), 16));
}
