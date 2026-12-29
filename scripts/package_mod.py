#!/usr/bin/env python3
"""Package precisely the newly built HRWO assemblies and common assets."""
from pathlib import Path
import argparse
import zipfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
VERSIONS = ("1.6", "1.7")
ASSEMBLY = "MyRimWorldMod.dll"


def build_package(destination):
    metadata = ET.parse(ROOT / "About" / "About.xml").getroot()
    supported = [element.text for element in metadata.findall("supportedVersions/li")]
    if supported != list(VERSIONS):
        raise SystemExit(f"Unexpected supported versions: {supported}")
    roots = ET.parse(ROOT / "LoadFolders.xml").getroot()
    for version in VERSIONS:
        assert [node.text for node in roots.findall(f"v{version}/li")] == ["/", version]
    files = []
    for version in VERSIONS:
        dll = ROOT / version / "Assemblies" / ASSEMBLY
        if not dll.is_file() or dll.stat().st_size < 4096:
            raise SystemExit(f"Missing newly built {version} assembly: {dll}")
        with dll.open("rb") as stream:
            if stream.read(2) != b"MZ":
                raise SystemExit(f"Invalid PE assembly: {dll}")
        files.append(dll)
    files.extend(p for p in (ROOT / "About").rglob("*") if p.is_file())
    files.append(ROOT / "LoadFolders.xml")
    files.append(ROOT / "LICENSE.txt")
    common = ROOT / "Common"
    if common.exists():
        files.extend(p for p in common.rglob("*") if p.is_file())
    # No stale bundled Harmony, reference libraries, SDK files or arbitrary bin output.
    expected = {f"{v}/Assemblies/{ASSEMBLY}" for v in VERSIONS}
    dlls = {p.relative_to(ROOT).as_posix() for p in files if p.suffix.lower() == ".dll"}
    if dlls != expected:
        raise SystemExit(f"Unexpected assemblies in package: {dlls}")
    destination.parent.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(destination, "w", compression=zipfile.ZIP_DEFLATED) as archive:
        for path in sorted(files):
            archive.write(path, path.relative_to(ROOT))
    with zipfile.ZipFile(destination) as archive:
        assert archive.testzip() is None
        assert {n for n in archive.namelist() if n.endswith(".dll")} == expected
    print(f"Packaged both game versions: {destination}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    build_package(parser.parse_args().output.resolve())
