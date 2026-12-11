"""Author MSI components for every file in a verified Sector portable payload."""

import argparse
import hashlib
from pathlib import Path
import uuid
import xml.etree.ElementTree as ET


def identifier(prefix, relative):
    return prefix + hashlib.sha256(relative.casefold().encode("utf-8")).hexdigest()[:40]


def author(payload, output, family, registry_key):
    wix = ET.Element("Wix", xmlns="http://wixtoolset.org/schemas/v4/wxs")
    fragment = ET.SubElement(wix, "Fragment")
    install = ET.SubElement(fragment, "DirectoryRef", Id="INSTALLFOLDER")
    group = ET.SubElement(fragment, "ComponentGroup", Id="ApplicationPayload")
    directories = {Path("."): install}
    cleanup = None

    def directory(path):
        if path not in directories:
            directories[path] = ET.SubElement(
                directory(path.parent), "Directory", Id=identifier("dir_", path.as_posix()), Name=path.name
            )
        return directories[path]

    for file in sorted(p for p in payload.rglob("*") if p.is_file()):
        path = file.relative_to(payload)
        relative = path.as_posix()
        component_id = identifier("cmp_", relative)
        guid = str(uuid.uuid5(family, relative.casefold()))
        target = directory(path.parent)
        component = ET.SubElement(target, "Component", Id=component_id, Guid=guid, Bitness="always64")
        file_id = "SectorExecutable" if relative == "SectorSystem.exe" else identifier("file_", relative)
        ET.SubElement(component, "File", Id=file_id, Name=file.name, Source=str(file))
        # A per-user MSI uses HKCU key paths even for files under Local AppData.
        ET.SubElement(component, "RegistryValue", Root="HKCU", Key=registry_key, Name=component_id,
                      Type="integer", Value="1", KeyPath="yes")
        if relative == "SectorSystem.exe":
            cleanup = component
        ET.SubElement(group, "ComponentRef", Id=component_id)

    if cleanup is None:
        raise ValueError("The verified payload must include SectorSystem.exe.")
    for path, target in directories.items():
        ET.SubElement(cleanup, "RemoveFolder", Id=identifier("remove_", path.as_posix()),
                      Directory=target.attrib["Id"], On="uninstall")
    ET.indent(wix)
    ET.ElementTree(wix).write(output, encoding="utf-8", xml_declaration=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("payload", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("family", type=uuid.UUID)
    parser.add_argument("registry_key")
    args = parser.parse_args()
    author(args.payload.resolve(), args.output, args.family, args.registry_key)
