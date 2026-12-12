using System.Buffers.Binary;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace SectorSystem;

internal static class StartupDirectoryAlias
{
    internal static void Create(string alias, string directory)
    {
        const uint MountPointTag = 0xA0000003;
        const uint SetReparsePoint = 0x000900A4;
        const uint GenericWrite = 0x40000000;
        const uint OpenExisting = 3;
        const uint OpenReparsePointAndDirectory = 0x00200000 | 0x02000000;

        string target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        if (target.StartsWith(@"\\?\", StringComparison.Ordinal)) target = target[4..];
        if (target.Length < 3 || target[1] != ':' || target[2] != '\\')
            throw new IOException("A startup junction requires a local drive path.");

        byte[] substituteName = Encoding.Unicode.GetBytes(@"\??\" + target);
        byte[] printName = Encoding.Unicode.GetBytes(target);
        const int headerSize = 8;
        const int namesOffset = 16;
        const int terminatorSize = 2;
        int printOffset = substituteName.Length + terminatorSize;
        int bufferLength = namesOffset + printOffset + printName.Length + terminatorSize;
        if (bufferLength > 16 * 1024)
            throw new PathTooLongException("The startup junction target exceeds the Windows reparse data limit.");
        var buffer = new byte[bufferLength];

        // REPARSE_DATA_BUFFER with an IO_REPARSE_TAG_MOUNT_POINT and two null-terminated UTF-16 names.
        BinaryPrimitives.WriteUInt32LittleEndian(buffer, MountPointTag);
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(4), checked((ushort)(buffer.Length - headerSize)));
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(10), checked((ushort)substituteName.Length));
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(12), checked((ushort)printOffset));
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(14), checked((ushort)printName.Length));
        substituteName.CopyTo(buffer, namesOffset);
        printName.CopyTo(buffer, namesOffset + printOffset);

        Directory.CreateDirectory(alias);
        using var handle = CreateFileW(alias, GenericWrite, FileShare.ReadWrite | FileShare.Delete,
            0, OpenExisting, OpenReparsePointAndDirectory, 0);
        if (handle.IsInvalid || !DeviceIoControl(handle, SetReparsePoint, buffer, buffer.Length, 0, 0, out _, 0))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string filename, uint access, FileShare share,
        nint security, uint creation, uint flags, nint template);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint code, byte[] input,
        int inputSize, nint output, int outputSize, out int returned, nint overlapped);
}
