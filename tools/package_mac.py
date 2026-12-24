"""Package the Unity ARM64 .app on Windows or macOS with Unix executable bits."""
import argparse
import hashlib
from pathlib import Path
import plistlib
import stat
import struct
import zipfile


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate_binary(path):
    with path.open("rb") as stream:
        magic, cpu, _, kind, count, *_ = struct.unpack("<8I", stream.read(32))
        require((magic, cpu) == (0xfeedfacf, 0x0100000c), f"Expected arm64 Mach-O: {path}")
        require(kind in (2, 6), f"Expected executable or dylib: {path}")
        for _ in range(count):
            cmd, size = struct.unpack("<II", stream.read(8))
            require(size >= 8, "Invalid load command")
            if cmd == 0x1d:  # LC_CODE_SIGNATURE, presence only. Use codesign on macOS for verification.
                offset, length = struct.unpack("<II", stream.read(8))
                require(length and offset + length <= path.stat().st_size, f"Bad signature range: {path}")
                return
            stream.seek(size - 8, 1)
    raise ValueError(f"No embedded signature: {path}")


def package(app, output):
    contents = app / "Contents"
    info = plistlib.loads((contents / "Info.plist").read_bytes())
    version = info["CFBundleShortVersionString"]
    require(info["CFBundleIdentifier"] == "com.mopch.cardboarddungeon", "Unexpected app identifier")
    require(info["CFBundlePackageType"] == "APPL", "Expected macOS application")
    executable = contents / "MacOS" / info["CFBundleExecutable"]
    native = {executable, *(contents / "Frameworks").glob("*.dylib")}
    require((contents / "Frameworks/UnityPlayer.dylib") in native, "Missing Unity player")
    for path in native:
        validate_binary(path)
    resources = contents / "Resources"
    for filename in (info["CFBundleIconFile"], "Data/Managed/Assembly-CSharp.dll",
                     "Data/level0", "Data/resources.assets", "Data/globalgamemanagers"):
        require((resources / filename).stat().st_size > 0, f"Missing {filename}")
    sealed = plistlib.loads((contents / "_CodeSignature/CodeResources").read_bytes())["files2"]
    hashes = 0
    for name, metadata in sealed.items():
        path = contents / name
        require(path.is_file(), f"Missing {name}")
        if "hash2" in metadata:
            require(hashlib.sha256(path.read_bytes()).digest() == metadata["hash2"], f"Changed {name}")
            hashes += 1
    output.mkdir(parents=True, exist_ok=True)
    target = output / f"CardboardDungeon-{version}-macOS-arm64.zip"
    files = {}
    with zipfile.ZipFile(target, "w", compression=zipfile.ZIP_DEFLATED) as archive:
        for path in sorted(app.rglob("*")):
            require(not path.is_symlink(), f"Unexpected symlink in Unity Mono package: {path}")
            if not path.is_file() or path.name == ".DS_Store":
                continue
            name = path.relative_to(app.parent).as_posix()
            entry = zipfile.ZipInfo.from_file(path, name)
            entry.create_system = 3
            mode = 0o755 if path in native else 0o644
            entry.external_attr = (stat.S_IFREG | mode) << 16
            data = path.read_bytes()
            files[name] = (mode, hashlib.sha256(data).digest())
            archive.writestr(entry, data, compress_type=zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(target) as archive:
        require(set(archive.namelist()) == files.keys(), "Incomplete zip")
        for entry in archive.infolist():
            mode = stat.S_IMODE(entry.external_attr >> 16)
            digest = hashlib.sha256(archive.read(entry)).digest()
            require((mode, digest) == files[entry.filename], f"ZIP mismatch: {entry.filename}")
    print(f"macOS {info['LSMinimumSystemVersion']}+, {len(native)} arm64 binaries, "
          f"{hashes} sealed resources, {len(files)} verified ZIP entries")
    print(target.name, target.stat().st_size, hashlib.sha256(target.read_bytes()).hexdigest())


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--app", type=Path, default=Path("Build/Mac/CardboardDungeon.app"))
    parser.add_argument("--out", type=Path, default=Path("dist"))
    args = parser.parse_args()
    package(args.app, args.out)
