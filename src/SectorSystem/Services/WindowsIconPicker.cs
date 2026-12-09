using System.Runtime.InteropServices;
using System.Text;
namespace SectorSystem.Services;
public static class WindowsIconPicker
{
    public static string? Choose(nint owner, string current)
    {
        var parts = current.Split('|');
        var library = parts.Length == 2 ? parts[0] : Path.Combine(Environment.SystemDirectory, "imageres.dll");
        var index = parts.Length == 2 && int.TryParse(parts[1], out var parsed) ? parsed : 3;
        var path = new StringBuilder(library, 1024);
        return PickIconDlg(owner, path, path.Capacity, ref index) != 0 ? path + "|" + index : null;
    }
    [DllImport("shell32.dll", EntryPoint = "#62", CharSet = CharSet.Unicode)]
    private static extern int PickIconDlg(nint owner, StringBuilder path, int characters, ref int index);
}
