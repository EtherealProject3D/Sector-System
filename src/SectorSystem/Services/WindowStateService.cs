using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using SectorSystem.Models;
using Windows.Graphics;

namespace SectorSystem.Services;

public sealed class WindowStateService : IDisposable
{
    private readonly AppWindow appWindow;
    private readonly nint hwnd;
    private readonly Func<WindowPlacement?> read;
    private readonly Action<WindowPlacement?> write;
    private readonly Func<bool> remember;
    private readonly Action save;
    private readonly Action<string> warning;
    private WindowPlacement? normal;
    private bool adjusting;
    private bool disposed;

    public WindowStateService(Window window, AppSettings settings, Action save, Action<string> warning)
        : this(window, () => settings.Window, value => settings.Window = value,
            () => settings.RememberWindow, save, warning) { }

    public WindowStateService(Window window, Func<WindowPlacement?> read, Action<WindowPlacement?> write,
        Func<bool> remember, Action save, Action<string> warning)
    {
        appWindow = window.AppWindow;
        hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
        this.read = read; this.write = write; this.remember = remember;
        this.save = save; this.warning = warning;
        Restore();
        appWindow.Changed += Window_Changed;
        appWindow.Closing += Window_Closing;
    }
    private double Scale => Math.Max(96u, GetDpiForWindow(hwnd)) / 96d;
    private static bool Expected(Exception ex) => ex is Win32Exception or ArgumentException
        or System.Runtime.InteropServices.COMException or InvalidOperationException or OverflowException;
    private void Restore()
    {
        try
        {
            var saved = remember() ? read() : null;
            if (!WindowLayout.IsUsable(saved)) saved = null;
            nint currentMonitor = MonitorFromWindow(hwnd, 2);
            nint targetMonitor = saved is { } placement ? MonitorForBounds(placement.Bounds) : currentMonitor;
            var work = WorkArea(targetMonitor);
            adjusting = true;
            // Query the target DPI after moving to another monitor. The current monitor already has the correct DPI.
            if (targetMonitor != currentMonitor)
                appWindow.MoveAndResize(new RectInt32(work.X, work.Y, Math.Min(640, work.Width), Math.Min(480, work.Height)));
            var scale = Scale;
            var bounds = WindowLayout.Restore(saved, work, scale);
            appWindow.MoveAndResize(new RectInt32(bounds.X, bounds.Y, bounds.Width, bounds.Height));
            normal = new(bounds, work, scale);
            if (saved?.Maximized == true && appWindow.Presenter is OverlappedPresenter presenter)
            { presenter.Maximize(); normal = normal with { Maximized = true }; }
            write(remember() ? normal : null);
        }
        catch (Exception ex) when (Expected(ex)) { warning("Window placement could not be restored: " + ex.Message); }
        finally { adjusting = false; }
    }
    private ScreenRect WorkArea() => WorkArea(MonitorFromWindow(hwnd, 2));

    private static nint MonitorForBounds(ScreenRect bounds)
    {
        var rectangle = new NativeRect { Left = bounds.X, Top = bounds.Y,
            Right = checked(bounds.X + bounds.Width), Bottom = checked(bounds.Y + bounds.Height) };
        return MonitorFromRect(ref rectangle, 2);
    }

    private static ScreenRect WorkArea(nint monitor)
    {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == 0 || !GetMonitorInfo(monitor, ref info)) throw new Win32Exception(Marshal.GetLastWin32Error());
        return new(info.Work.Left, info.Work.Top, info.Work.Right - info.Work.Left, info.Work.Bottom - info.Work.Top);
    }
    public void Capture()
    {
        if (disposed || adjusting || appWindow.Presenter is not OverlappedPresenter presenter) return;
        if (presenter.State == OverlappedPresenterState.Restored)
        {
            var position = appWindow.Position;
            var size = appWindow.Size;
            if (size.Width > 0 && size.Height > 0)
                normal = new(new(position.X, position.Y, size.Width, size.Height), WorkArea(), Scale);
        }
        else if (presenter.State == OverlappedPresenterState.Maximized && normal is not null)
        {
            var work = WorkArea();
            var scale = Scale;
            // A maximized window can move between monitors without a normal-state transition.
            normal = new(WindowLayout.Restore(normal, work, scale), work, scale, true);
        }
        // Minimize does not replace restore bounds or the last normal/maximized choice.
        write(remember() ? normal : null);
    }
    public void CaptureSafely()
    {
        try { Capture(); }
        catch (Exception ex) when (Expected(ex)) { warning("Window placement could not be saved: " + ex.Message); }
    }
    private void Window_Changed(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (disposed || adjusting || !(args.DidPositionChange || args.DidSizeChange || args.DidPresenterChange)) return;
        CaptureSafely();
    }
    private void Window_Closing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        CaptureSafely();
        save();
    }
    public void Dispose()
    {
        if (disposed) return;
        appWindow.Changed -= Window_Changed;
        appWindow.Closing -= Window_Closing;
        disposed = true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public NativeRect Monitor, Work; public uint Flags; }
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern nint MonitorFromWindow(nint hwnd, uint flags);
    [DllImport("user32.dll")] private static extern nint MonitorFromRect(ref NativeRect rectangle, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
}
