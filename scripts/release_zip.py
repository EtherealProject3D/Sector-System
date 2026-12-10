"""Create and verify portable Sector System archives with standard ZIP records."""

import argparse
from hashlib import file_digest
from pathlib import Path
from struct import Struct
from zipfile import BadZipFile, ZIP_DEFLATED, ZipFile

REQUIRED = {
    "SectorSystem.exe", "SectorSystem.dll", "SectorSystem.runtimeconfig.json",
    "SectorSystem.deps.json", "SectorSystem.pri", "App.xbf", "MainWindow.xbf",
    "Views/BrowserPane.xbf", "Views/SidebarPanel.xbf", "Assets/SectorLogo.png",
    "Assets/SectorFolder.png", "hostfxr.dll", "hostpolicy.dll", "coreclr.dll",
    "Microsoft.UI.Xaml.dll", "Microsoft.WindowsAppRuntime.dll",
}
LOCAL = Struct("<4s5H3I2H")
END = Struct("<4s4H2IH")


def digest(path):
    with path.open("rb") as stream:
        return file_digest(stream, "sha256").hexdigest()


def validate(archive):
    with archive.open("rb") as stream, ZipFile(stream) as zip_file:
        entries = zip_file.infolist()
        stream.seek(-END.size, 2)
        end_offset = stream.tell()
        magic, disk, central_disk, disk_count, count, size, start, comment = END.unpack(stream.read(END.size))
        if (magic != b"PK\x05\x06" or disk or central_disk or comment or
                disk_count != count or count != len(entries) or
                start + size != end_offset):
            raise BadZipFile("Expected one conventional central directory with no ZIP64 records or comment.")

        names = set()
        next_offset = 0
        for entry in entries:
            name = entry.filename
            if (entry.orig_filename != name or entry.is_dir() or
                    any(part in ("", ".", "..") or part[-1] in ". " for part in name.split("/")) or
                    any(char in name for char in '\\:*?"<>|') or
                    any(ord(char) < 32 for char in name) or name.casefold() in names):
                raise BadZipFile(f"Noncanonical or duplicate Windows path: {name!r}")
            names.add(name.casefold())
            if (entry.compress_type != ZIP_DEFLATED or entry.extract_version != 20 or
                    entry.flag_bits & ~0x800 or entry.extra or entry.comment):
                raise BadZipFile(f"Unsupported compression, flags, or metadata for {name}")

            stream.seek(entry.header_offset)
            signature, version, flags, method, _, _, crc, compressed, raw, name_size, extra_size = LOCAL.unpack(stream.read(LOCAL.size))
            encoding = "utf-8" if flags & 0x800 else "ascii"
            if (entry.header_offset != next_offset or signature != b"PK\x03\x04" or
                    (version, flags, method, crc, compressed, raw) !=
                    (entry.extract_version, entry.flag_bits, entry.compress_type, entry.CRC,
                     entry.compress_size, entry.file_size) or extra_size or
                    stream.read(name_size).decode(encoding) != name):
                raise BadZipFile(f"Local header does not match the central directory for {name}")
            next_offset = stream.tell() + compressed

        missing = {name for name in REQUIRED if name.casefold() not in names}
        if missing or next_offset != start:
            raise BadZipFile(f"Incomplete package or incorrect data boundary. Missing: {sorted(missing)}")
        failed = zip_file.testzip()
        if failed:
            raise BadZipFile(f"CRC validation failed for {failed}")
    print(f"Conventional Deflate ZIP, {len(entries)} files, all local headers and CRCs passed.")


def verify_files(archive, folder, exclude_symbols=False):
    files = {p.relative_to(folder).as_posix(): p for p in folder.rglob("*")
             if p.is_file() and not (exclude_symbols and p == folder / "SectorSystem.pdb")}
    with ZipFile(archive) as zip_file:
        if set(zip_file.namelist()) != set(files):
            raise BadZipFile("The archive and directory contain different files.")
        for name, path in files.items():
            with zip_file.open(name) as stream:
                if file_digest(stream, "sha256").hexdigest() != digest(path):
                    raise BadZipFile(f"File contents differ: {name}")
    print(f"All {len(files)} files match {folder}.")


def create(archive, source):
    if not source.is_dir() or archive.is_relative_to(source):
        raise ValueError("Use an existing build directory and a ZIP outside that directory.")
    with ZipFile(archive, "x", compression=ZIP_DEFLATED, allowZip64=False) as zip_file:
        for file in sorted(source.rglob("*")):
            if file.is_file() and file != source / "SectorSystem.pdb":
                zip_file.write(file, file.relative_to(source).as_posix())
    validate(archive)
    verify_files(archive, source, exclude_symbols=True)
    checksum = digest(archive)
    with archive.with_suffix(".zip.sha256").open("x", encoding="ascii") as sidecar:
        sidecar.write(f"{checksum}  {archive.name}\n")
    print(f"SHA-256 {checksum}  {archive.name}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--create-from", type=Path, metavar="BUILD")
    mode.add_argument("--extracted", type=Path, metavar="FOLDER")
    parser.add_argument("--sha256", help="Expected hash of an existing archive")
    args = parser.parse_args()
    if args.create_from:
        if args.sha256:
            parser.error("--sha256 verifies an existing archive")
        create(args.archive.resolve(), args.create_from.resolve())
        return
    actual = digest(args.archive)
    if args.sha256 and actual.casefold() != args.sha256.casefold():
        raise ValueError("The archive SHA-256 differs from the expected checksum.")
    validate(args.archive)
    if args.extracted:
        verify_files(args.archive, args.extracted)
    print(f"SHA-256 {actual}  {args.archive.name}")


if __name__ == "__main__":
    main()
