using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace SectorSystem.Services;

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct RenameFileIdentity(ulong Volume, ulong FileIdLow, ulong FileIdHigh)
{
    private const uint ReadAttributes = 0x80;
    private const uint DeleteAccess = 0x10000;
    private const uint ShareReadWrite = 0x3;
    private const uint ShareDelete = 0x4;
    private const uint OpenExisting = 3;
    private const uint OpenLinkOrDirectory = 0x02200000; // Backup semantics and open reparse point.
    private const int FileIdInfo = 18;
    private const int FileRenameInfo = 3;

    public static RenameFileIdentity? Read(string path)
    {
        if (!OperatingSystem.IsWindows()) return null;
        using var handle = CreateFileW(path, ReadAttributes, ShareReadWrite | ShareDelete, 0,
            OpenExisting, OpenLinkOrDirectory, 0);
        return Read(handle);
    }

    public static void MoveVerified(string source, string destination, RenameFileIdentity expected)
    {
        // Rename through the handle whose ID was checked, even if the source path changes concurrently.
        using var handle = CreateFileW(source, ReadAttributes | DeleteAccess, ShareReadWrite, 0,
            OpenExisting, OpenLinkOrDirectory, 0);
        if (handle.IsInvalid) throw LastError();
        if (Read(handle) != expected)
            throw new IOException("The original item has changed or is unavailable.");

        var name = (destination + '\0').ToCharArray();
        int nameLength = (name.Length - 1) * sizeof(char);
        int lengthOffset = Marshal.OffsetOf<RenameInfoHeader>(nameof(RenameInfoHeader.NameLength)).ToInt32();
        int nameOffset = Marshal.OffsetOf<RenameInfoHeader>(nameof(RenameInfoHeader.FirstCharacter)).ToInt32();
        int size = Math.Max(Marshal.SizeOf<RenameInfoHeader>(), nameOffset + nameLength + sizeof(char));
        nint buffer = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(new RenameInfoHeader(), buffer, false);
            Marshal.WriteInt32(buffer, lengthOffset, nameLength);
            Marshal.Copy(name, 0, buffer + nameOffset, name.Length);
            if (!SetFileInformationByHandle(handle, FileRenameInfo, buffer, (uint)size))
                throw LastError();
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static RenameFileIdentity? Read(SafeFileHandle handle) =>
        !handle.IsInvalid && GetFileInformationByHandleEx(handle, FileIdInfo, out var value, (uint)Marshal.SizeOf<RenameFileIdentity>()) &&
        (value.FileIdLow != 0 || value.FileIdHigh != 0) ? value : null;

    private static IOException LastError() => new(new Win32Exception(Marshal.GetLastWin32Error()).Message);

    [StructLayout(LayoutKind.Sequential)]
    private struct RenameInfoHeader
    {
        public uint Flags; // Zero leaves replacement disabled.
        public nint RootDirectory;
        public uint NameLength;
        public ushort FirstCharacter;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security,
        uint creation, uint flags, nint template);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandleEx(SafeFileHandle handle, int infoClass,
        out RenameFileIdentity result, uint size);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle handle, int infoClass, nint info, uint size);
}
