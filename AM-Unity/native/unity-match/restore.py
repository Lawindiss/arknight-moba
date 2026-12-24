"""Restore PuerTS 3.0.5 and build the thin Match bridge before opening Unity."""
import argparse
from pathlib import Path
import os
import shutil
import subprocess
import sys
import tarfile
import tempfile
import urllib.error
import urllib.request

import build

VERSION = "3.0.5"
RELEASE = f"https://github.com/Tencent/puerts/releases/download/Unity_v{VERSION}/"
# Pin both the archives and the exact files used by Unity. Extract no other members.
ARCHIVES = {
    "Core": "e03a587c114343b524e31e2640d376b4a242a8c3b6af9a3c4d9e74962351b8f5",
    "V8": "8a9899bfa623b4f2e4cce11a452fdaa3a10bfe5efe9f0e9c5c6ded7f96306b05",
}
NOTICE = "ca54331da944453e714d3e69a056290bde7572550b7d7e099ac7fb7d2ad28e01"
HEADER = "30f34da035e1060dad9af3b7d67197ad65f7f2b39651d9fe0ebc588299f94e0a"
LIBRARIES = {
    "windows": {
        "Core": ("PuertsCore.dll", "8d701e9f3635d96e732e18e7ce0a6024e9b66f17d2b1b36a284aea8a28045203"),
        "V8": ("PapiV8.dll", "5b0426eb7b58d54126477a5235fbff30e2bd9112dee9ac98ecb6fb60660034c4"),
    },
    "android": {
        "Core": ("libPuertsCore.so", "f075f3aa34038c9d00435624957e4315140dfc5980732b17cbb8dc6eebb7306b"),
        "V8": ("libPapiV8.so", "84abcdda2c101996db741244e8a17c667745b627a876d3dc3d64edb5ca981d2e"),
    },
}


def check(path, expected):
    if not path.is_file() or build.digest(path) != expected:
        raise ValueError(f"Missing or mismatched {path} (expected SHA-256 {expected})")


def archive(kind, cache, offline):
    name = f"PuerTS_{kind}_{VERSION}.tar.gz"
    target = cache / name
    for candidate in (target, cache / ("api-" + name)):
        if candidate.is_file() and build.digest(candidate) == ARCHIVES[kind]:
            return candidate
    if offline:
        raise ValueError(f"Place {name} ({ARCHIVES[kind]}) in {cache}")
    cache.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=cache) as folder:
        temp = Path(folder) / name
        print("Downloading", RELEASE + name, flush=True)
        try:
            with urllib.request.urlopen(RELEASE + name, timeout=120) as response, temp.open("wb") as out:
                shutil.copyfileobj(response, out)
        except urllib.error.URLError:
            # Some embedded Python installations do not use the system CA store.
            # Keep TLS validation enabled and require the same pinned archive.
            curl = shutil.which("curl.exe") if os.name == "nt" else shutil.which("curl")
            if not curl:
                raise
            subprocess.run([curl, "--disable", "--fail", "--location", "--silent", "--show-error",
                            "--proto", "=https", "--proto-redir", "=https", "--max-time", "240",
                            "--retry", "2", "--output", str(temp), RELEASE + name], check=True)
        check(temp, ARCHIVES[kind])
        temp.replace(target)
    return target


def restore(kind, platforms, args):
    with tarfile.open(archive(kind, args.cache, args.offline), "r:gz") as source:
        for platform in platforms:
            name, checksum = LIBRARIES[platform][kind]
            target = build.DESTINATION[platform].with_name(name)
            if target.is_file() and build.digest(target) == checksum:
                continue
            folder = "x86_64" if platform == "windows" else "Android/libs/arm64-v8a"
            item = source.getmember(f"{kind.lower()}/Plugins/{folder}/{name}")
            if not item.isfile():
                raise ValueError("Unexpected archive member " + item.name)
            cache = build.receipt(platform).parent
            cache.mkdir(parents=True, exist_ok=True)
            with tempfile.TemporaryDirectory(dir=cache) as directory:
                temp = Path(directory) / name
                with source.extractfile(item) as stream, temp.open("wb") as out:
                    shutil.copyfileobj(stream, out)
                check(temp, checksum)
                target.parent.mkdir(parents=True, exist_ok=True)
                temp.replace(target)


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--platform", choices=["windows", "android", "all"], default="windows")
    cli.add_argument("--cache", type=Path, default=build.ROOT / ".local/unity-v8")
    cli.add_argument("--offline", action="store_true", help="Only use cached release archives")
    cli.add_argument("--verify-only", action="store_true", help="No downloads, builds or writes")
    cli.add_argument("--windows-compiler", default=os.environ.get("ASH_MINGW_GCC", "gcc"))
    cli.add_argument("--android-compiler", default=os.environ.get("ASH_NDK_CLANG"))
    cli.add_argument("--editor", type=Path, help="Unity.exe to locate its bundled Android NDK")
    args = cli.parse_args()
    platforms = list(LIBRARIES) if args.platform == "all" else [args.platform]
    check(build.HERE / "pesapi.h", HEADER)
    for kind in ARCHIVES:
        check(build.PLUGINS.parent / f"StreamingAssets/PuerTS-{kind}-LICENSE.txt", NOTICE)
    if not args.verify_only:
        clang = args.android_compiler
        if not clang and args.editor:
            clang = (args.editor.parent / "Data/PlaybackEngines/AndroidPlayer/NDK/toolchains"
                     / "llvm/prebuilt/windows-x86_64/bin/clang.exe")
        if "android" in platforms and not clang:
            cli.error("For Android specify --editor <Unity.exe> or --android-compiler <clang>")
        for kind in ARCHIVES:
            restore(kind, platforms, args)
        for platform in platforms:
            build.build(platform, args.windows_compiler if platform == "windows" else clang)
    for platform in platforms:
        for name, checksum in LIBRARIES[platform].values():
            check(build.DESTINATION[platform].with_name(name), checksum)
        build.verify(platform)
        print(f"PASS {platform} PuerTS {VERSION}, PESAPI header, licences and ashmatch")


if __name__ == "__main__":
    try:
        main()
    except (ValueError, KeyError, OSError, tarfile.TarError, subprocess.CalledProcessError) as error:
        sys.exit(str(error))
