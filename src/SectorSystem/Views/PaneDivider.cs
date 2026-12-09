using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;
namespace SectorSystem.Views;

// One divider per tab; changing layout never replaces either browser or sidebar.
public sealed class PaneDivider : UserControl
{
    private readonly Grid layout;
    private readonly Func<double> leftSidebarWidth;
    private bool dual;
    private double ratio=0.5;
    private double dragPosition;
    public PaneDivider(Grid layout, Func<double> leftSidebarWidth)
    {
        this.layout=layout;
        this.leftSidebarWidth = leftSidebarWidth;
        Width=8;IsTabStop=true;HorizontalAlignment=HorizontalAlignment.Stretch;VerticalAlignment=VerticalAlignment.Stretch;
        var thumb=new Thumb {Background=(Brush)Application.Current.Resources["SectorBorderBrush"],HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Stretch};
        Content=thumb;HorizontalContentAlignment=HorizontalAlignment.Stretch;VerticalContentAlignment=VerticalAlignment.Stretch;
        ProtectedCursor=Microsoft.UI.Input.InputSystemCursor.Create(Microsoft.UI.Input.InputSystemCursorShape.SizeWestEast);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(this,"Resize browsing panes");
        ToolTipService.SetToolTip(this,"Drag to resize; snaps at center. Double-click or Home to center.");
        thumb.DragStarted+=(_,_)=>dragPosition=layout.ColumnDefinitions[0].ActualWidth;
        thumb.DragDelta+=(_,args)=>{dragPosition+=args.HorizontalChange;ResizeTo(dragPosition);};
        DoubleTapped+=(_,args)=>{Center();args.Handled=true;};
        KeyDown+=(_,args)=>{if(args.Key==VirtualKey.Home){Center();args.Handled=true;}else if(args.Key is VirtualKey.Left or VirtualKey.Right){ResizeTo(layout.ColumnDefinitions[0].ActualWidth+(args.Key==VirtualKey.Left?-24:24));args.Handled=true;}};
        layout.SizeChanged+=(_,_)=>Apply();
    }
    // The left sidebar sits outside the tab content; include it when centering the complete panes.
    private double CenterPosition=>Math.Max(0,(layout.ActualWidth-leftSidebarWidth()-8)/2);
    public void Center(){ratio=0.5;Apply();}
    public void SetDual(bool enabled){dual=enabled;Visibility=enabled?Visibility.Visible:Visibility.Collapsed;Apply();}
    public void ResizeTo(double position)
    {
        if(!dual||layout.ActualWidth<=8)return;
        if(Math.Abs(position-CenterPosition)<=12)position=CenterPosition;
        var sidebar = leftSidebarWidth();
        ratio=(position+sidebar+4)/(layout.ActualWidth+sidebar);
        Apply();
    }
    private void Apply()
    {
        if(!dual){layout.ColumnDefinitions[0].Width=new GridLength(1,GridUnitType.Star);layout.ColumnDefinitions[1].Width=new GridLength(0);layout.ColumnDefinitions[2].Width=new GridLength(0);return;}
        var available=Math.Max(0,layout.ActualWidth-8);
        if(available<=0)return;
        // Keep a usable browser and sidebar; gracefully relax limits on very narrow windows.
        var minimumLeft=Math.Min(240,available*0.35);var minimumRight=Math.Min(420,available*0.55);
        var sidebar = leftSidebarWidth();
        var left=Math.Clamp((layout.ActualWidth+sidebar)*ratio-sidebar-4,minimumLeft,available-minimumRight);
        layout.ColumnDefinitions[0].Width=new GridLength(left);
        layout.ColumnDefinitions[1].Width=new GridLength(8);
        layout.ColumnDefinitions[2].Width=new GridLength(1,GridUnitType.Star);
    }
    public bool VerifyResize()
    {
        var saved=ratio;
        try
        {
            ResizeTo(CenterPosition+5);layout.UpdateLayout();var centered=layout.ColumnDefinitions[0].ActualWidth;
            if(layout.ActualWidth>900&&Math.Abs(centered-CenterPosition)>1)return false;
            ResizeTo(centered-80);layout.UpdateLayout();var moved=layout.ColumnDefinitions[0].ActualWidth;
            ResizeTo(-10000);layout.UpdateLayout();if(layout.ColumnDefinitions[0].ActualWidth<=0)return false;
            ResizeTo(10000);layout.UpdateLayout();if(layout.ColumnDefinitions[2].ActualWidth<=0)return false;
            Center();layout.UpdateLayout();return layout.ActualWidth<=900||moved<centered-20;
        }
        finally{ratio=saved;Apply();}
    }
}
