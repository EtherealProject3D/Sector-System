using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;

namespace SectorSystem.Services;

// The Shell delivers a shared memory handle. Consume it immediately, then
// coalesce a burst of events on the window dispatcher before refreshing.
internal sealed class AssociationWatcher : IDisposable
{
    private const int AssociationChanged = 0x08000000;
    private const int ShellLevel = 2, NewDelivery = 0x8000;
    private const uint Message = 0x8000 + 0x3A1;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private readonly SubclassProc callback;
    private readonly nint hwnd;
    private readonly uint registration;
    internal bool Registered => registration != 0;

    internal AssociationWatcher(nint hwnd, Action refresh)
    {
        this.hwnd = hwnd;
        timer.Tick += (_, _) => { timer.Stop(); refresh(); };
        callback = Receive;
        if (!SetWindowSubclass(hwnd, callback, Message, 0)) return;
        var entry = new ChangeEntry { Recursive = 1 };
        registration = SHChangeNotifyRegister(hwnd, ShellLevel | NewDelivery, AssociationChanged, Message, 1, ref entry);
        if (!Registered) RemoveWindowSubclass(hwnd, callback, Message);
    }

    private nint Receive(nint window, uint message, nuint wParam, nint lParam, nuint id, nuint data)
    {
        if (message != Message) return DefSubclassProc(window, message, wParam, lParam);
        var handle = SHChangeNotification_Lock((nint)wParam, (uint)lParam, out _, out var events);
        if (handle == 0) return 0;
        SHChangeNotification_Unlock(handle);
        if ((events & AssociationChanged) != 0)
        {
            try { Schedule(); }
            catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { }
        }
        return 0;
    }

    internal void Schedule()
    {
        timer.Stop();
        timer.Start();
    }

    public void Dispose()
    {
        timer.Stop();
        if (!Registered) return;
        SHChangeNotifyDeregister(registration);
        RemoveWindowSubclass(hwnd, callback, Message);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ChangeEntry { public nint Pidl; public int Recursive; }
    private delegate nint SubclassProc(nint window, uint message, nuint wParam, nint lParam, nuint id, nuint data);
    [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(nint hwnd, SubclassProc callback, nuint id, nuint data);
    [DllImport("comctl32.dll")] private static extern bool RemoveWindowSubclass(nint hwnd, SubclassProc callback, nuint id);
    [DllImport("comctl32.dll")] private static extern nint DefSubclassProc(nint hwnd, uint msg, nuint wp, nint lp);
    [DllImport("shell32.dll")] private static extern uint SHChangeNotifyRegister(nint hwnd, int sources, int events,
        uint message, int count, ref ChangeEntry entry);
    [DllImport("shell32.dll")] private static extern bool SHChangeNotifyDeregister(uint registration);
    [DllImport("shell32.dll")] private static extern nint SHChangeNotification_Lock(nint change, uint pid, out nint items, out int events);
    [DllImport("shell32.dll")] private static extern bool SHChangeNotification_Unlock(nint handle);
}
