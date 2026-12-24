"""Rebuild the PESAPI v11 adapter and record which sources produced it."""
import argparse
from hashlib import sha256
import json
from pathlib import Path
import shutil
import subprocess
import tempfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
PLUGINS = ROOT / "unity/Assets/Plugins"
DESTINATION = {
    "windows": PLUGINS / "x86_64/ashmatch.dll",
    "android": PLUGINS / "Android/arm64-v8a/libashmatch.so",
}


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def receipt(platform):
    return ROOT / ".local/unity-match" / (platform + ".json")


def hashes(platform):
    return {p.name: digest(p) for p in
            [HERE / "bridge.c", HERE / "pesapi.h", HERE / "build.py", DESTINATION[platform]]}


def verify(platform):
    stamp = receipt(platform)
    if not stamp.is_file() or not DESTINATION[platform].is_file():
        raise ValueError(f"{platform}: missing bridge or build receipt; run restore.py")
    if json.loads(stamp.read_text(encoding="utf-8"))["sha256"] != hashes(platform):
        raise ValueError(f"{platform}: bridge or inputs changed; rebuild with restore.py")


def build(platform, compiler):
    compiler = shutil.which(str(compiler))
    if not compiler:
        raise ValueError(f"{platform}: supply an installed compiler")
    flags = ["-std=gnu11", "-O2", "-shared"]
    if platform == "windows":
        machine = subprocess.check_output([compiler, "-dumpmachine"], text=True).strip()
        if not machine.startswith("x86_64-") or "mingw" not in machine:
            raise ValueError("Use an x86_64 MinGW-w64 compiler, found " + machine)
        flags += ["-static", "-s", "-Wl,--no-insert-timestamp"]
    else:
        flags += ["--target=aarch64-linux-android22", "-fPIC", "-fvisibility=hidden",
                  "-Wl,-z,max-page-size=16384", "-Wl,-soname,libashmatch.so"]
    output = DESTINATION[platform]
    output.parent.mkdir(parents=True, exist_ok=True)
    stamp = receipt(platform)
    stamp.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=stamp.parent) as directory:
        temp = Path(directory) / output.name
        # MinGW's automatic PE image base depends on the output argument.
        # Present identical basenames even for different source/staging paths.
        for name in ("bridge.c", "pesapi.h"):
            shutil.copyfile(HERE / name, temp.parent / name)
        subprocess.run([compiler, *flags, "bridge.c", "-o", temp.name], check=True, cwd=temp.parent)
        if not output.exists() or digest(output) != digest(temp):
            temp.replace(output)
    version = subprocess.check_output([compiler, "--version"], text=True).splitlines()[0]
    provenance = {"compiler": version, "flags": flags, "output": output.name, "sha256": hashes(platform)}
    stamp.write_text(json.dumps(provenance, indent=2) + "\n", encoding="utf-8")
    verify(platform)
    print(f"Built {output.name} {digest(output)} ({version})")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("platform", choices=DESTINATION)
    parser.add_argument("--compiler", required=True)
    args = parser.parse_args()
    build(args.platform, args.compiler)
