using System.Runtime.InteropServices;
using SectorSystem.Models;
namespace SectorSystem.Services;
public sealed class KnownFolderService
{
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetKnownFolderPath(in Guid id, uint flags, nint token, out nint path);
    public string Resolve(KnownFolder folder)
    {
        if (folder.Mode == FolderLocationMode.Custom)
            return Path.GetFullPath(folder.CustomPath);
        if (folder.Mode == FolderLocationMode.OriginalLocal)
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), folder.LocalRelativePath);
        var result = SHGetKnownFolderPath(folder.Id, 0, 0, out var pointer);
        if (result < 0) Marshal.ThrowExceptionForHR(result);
        try { return Marshal.PtrToStringUni(pointer) ?? throw new IOException("Windows returned an empty folder path."); }
        finally { Marshal.FreeCoTaskMem(pointer); }
    }
    public static List<KnownFolder> Defaults() =>
    [
        new() { Name = "Desktop", Id = new("B4BFCC3A-DB2C-424C-B029-7FE99A87C641"), LocalRelativePath = "Desktop" },
        new() { Name = "Documents", Id = new("FDD39AD0-238F-46AF-ADB4-6C85480369C7"), LocalRelativePath = "Documents" },
        new() { Name = "Downloads", Id = new("374DE290-123F-4565-9164-39C4925E467B"), LocalRelativePath = "Downloads" },
        new() { Name = "Pictures", Id = new("33E28130-4E1E-4676-835A-98395C3BC3BB"), LocalRelativePath = "Pictures" },
        new() { Name = "Music", Id = new("4BD8D571-6D19-48D3-BE97-422220080E43"), LocalRelativePath = "Music" },
        new() { Name = "Videos", Id = new("18989B1D-99B5-455B-841C-AB7C74E4DDFC"), LocalRelativePath = "Videos" },
        new() { Name = "Screenshots", Id = new("B7BEDE81-DF94-4682-A7D8-57A52620B86F"), LocalRelativePath = @"Pictures\Screenshots", Visible = false },
        new() { Name = "AppData", Id = new("3EB685DB-65F9-4CF6-A03A-E3EF65729F3D"), LocalRelativePath = @"AppData\Roaming", Visible = false }
    ];
}
