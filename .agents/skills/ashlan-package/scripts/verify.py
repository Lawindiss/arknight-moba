"""Read-only verification of AshLAN ten-player release artifacts."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
from zipfile import ZipFile, BadZipFile


def require(condition, message):
    if not condition:
        raise ValueError(message)


def field(pattern, text):
    match = re.search(pattern, text, re.MULTILINE)
    require(match, f"Missing field: {pattern}")
    return match.group(1)


def digest(stream):
    result = hashlib.sha256()
    for chunk in iter(lambda: stream.read(1024 * 1024), b""):
        result.update(chunk)
    return result.hexdigest()


def relay_hashes():
    manifest = Path(__file__).resolve().parents[4] / "tools/room-relay-sha256.json"
    hashes = json.loads(manifest.read_text(encoding="utf-8"))
    require(set(hashes) == {"AshRoomHost.exe", "frpc.exe"}, "Invalid relay manifest")
    return hashes


def verify_room_relay(directory):
    expected = relay_hashes()
    require({p.name for p in directory.iterdir()} == set(expected), "Unexpected RoomRelay contents")
    for name, checksum in expected.items():
        path = directory / name
        require(path.is_file() and not path.is_symlink(), f"Expected regular file: {name}")
        with path.open("rb") as stream:
            require(digest(stream) == checksum, f"Unexpected prebuilt binary: {name}")
    print("OK prebuilt RoomRelay")


def verify_windows(archive, version, directory):
    names = set(archive.namelist())
    for name in names:
        require(name.startswith("AshLAN/") and ".." not in name.split("/") and "\\" not in name
                and ":" not in name, f"Unexpected ZIP path: {name}")
    data = "AshLAN/AshLAN_Data/"
    relay = {n for n in names if "roomrelay" in n.casefold().split("/") and not n.endswith("/")}
    for name in names:
        require(name.casefold().split("/")[-1] not in {"am-tunnel.id", "am-relay.port", "sakuraroomhost.exe",
                "sakurafrp.ini", "frpc.ini", "frpc.toml", "amrelay.txt"}, f"Local relay file: {name}")
    require(relay == {"AshLAN/RoomRelay/AshRoomHost.exe", "AshLAN/RoomRelay/frpc.exe"},
            "Missing or unexpected RoomRelay files")
    with archive.open("AshLAN/RoomRelay/frpc.exe") as client:
        require(digest(client) == relay_hashes()["frpc.exe"], "Unexpected packaged frpc.exe")
    # Framework csc regenerates the module ID when compiling from source.
    host = archive.read("AshLAN/RoomRelay/AshRoomHost.exe")
    require(host.startswith(b"MZ") and b"AshRoomHost" in host and b"SakuraRoomHost" in host,
            "Invalid room host assembly")
    required = {"AshLAN/AshLAN.exe", "AshLAN/UnityPlayer.dll", data + "Managed/Assembly-CSharp.dll"}
    required.update(data + "Plugins/x86_64/" + dll + ".dll" for dll in ("ashmatch", "PuertsCore", "PapiV8"))
    for name in required | relay:
        require(archive.getinfo(name).file_size, f"Empty file: {name}")
    require(version.encode() + b"\0" in archive.read(data + "globalgamemanagers"),
            f"Expected Unity version string {version} missing, confirm ASH_CLIENT in player log")
    if directory:
        files = {"AshLAN/" + p.relative_to(directory).as_posix(): p
                 for p in directory.rglob("*") if p.is_file()}
        require(set(files) == {n for n in names if not n.endswith("/")}, "Windows file list differs")
        for name, path in files.items():
            with archive.open(name) as packed, path.open("rb") as source:
                require(digest(packed) == digest(source), f"Content differs: {name}")
    else:
        require(archive.testzip() is None, "ZIP integrity failure")


def run(*args):
    return subprocess.check_output(args, encoding="utf-8", errors="replace")


def verify_android(archive, args, version, settings):
    code = max(9, int(field(r"^  AndroidBundleVersionCode: (\d+)", settings)))
    app = field(r"^  applicationIdentifier:\s*\n    Android: (\S+)", settings)
    meta = run(args.tools / "aapt.exe", "dump", "badging", args.apk)
    expected = f"package: name='{app}' versionCode='{code}' versionName='{version}'"
    require(meta.startswith(expected), f"Expected {expected}, got {meta.splitlines()[:1]}")
    require("native-code: 'arm64-v8a'" in meta, "Missing ARM64 ABI")
    for lib in ("ashmatch", "PapiV8", "PuertsCore", "il2cpp", "unity"):
        path = f"lib/arm64-v8a/lib{lib}.so"
        require(archive.getinfo(path).file_size, f"Empty library: {path}")
    run(args.tools / "zipalign.exe", "-c", "4", args.apk)

    def signers(path):
        report = run(args.java, "-jar", args.tools / "lib/apksigner.jar",
                     "verify", "--print-certs", "--verbose", path)
        ids = set(re.findall(r"^Signer #\d+ certificate SHA-256 digest: (\w+)", report, re.M))
        require(ids, "Missing APK certificate")
        return ids

    current = signers(args.apk)
    if args.previous_apk:
        require(current == signers(args.previous_apk), "Signing certificate changed")
    require(archive.testzip() is None, "APK integrity failure")
    print(expected)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for option in ("windows", "pc-dir", "apk", "tools", "previous-apk"):
        parser.add_argument("--" + option, type=Path)
    parser.add_argument("--room-relay", type=Path, help="Check the pinned prebuilt RoomRelay directory")
    parser.add_argument("--java", default="java")
    args = parser.parse_args()
    if not (args.windows or args.apk or args.room_relay) or (args.pc_dir and not args.windows):
        parser.error("Supply --room-relay, --windows or --apk. Use --pc-dir only with --windows")
    if args.windows and args.apk and args.windows.resolve() == args.apk.resolve():
        parser.error("Specify distinct ZIP and APK files")
    if (args.apk and not args.tools) or (args.previous_apk and not args.apk):
        parser.error("APK checks require --apk and --tools")
    if args.room_relay:
        verify_room_relay(args.room_relay)
        if not (args.windows or args.apk):
            return
    settings = Path("AM-Unity/unity/ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8")
    version = field(r"^  bundleVersion: (\S+)", settings)
    for path in (args.windows, args.apk):
        if not path:
            continue
        with ZipFile(path) as archive:
            names = archive.namelist()
            require(len(set(names)) == len(names), "Duplicate archive entry")
            if path == args.windows:
                verify_windows(archive, version, args.pc_dir)
            else:
                verify_android(archive, args, version, settings)
        with path.open("rb") as stream:
            print(f"OK {version} SHA256 {digest(stream)}  {path.name}")


if __name__ == "__main__":
    try:
        main()
    except (ValueError, KeyError, OSError, BadZipFile, subprocess.CalledProcessError) as error:
        raise SystemExit(f"Verification failed: {error}")
