#!/usr/bin/env python3

import collections
import json
import os
import shutil
import sys
import urllib.request
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PACK_DIR = os.path.join(ROOT, "pack")
META_DIR = os.path.join(PACK_DIR, "bepinexpack")

PACK_NAME = "BepInExPack_DS98"
PACK_VERSION = "6.0.697"
WEBSITE_URL = "https://github.com/ostia27/bepinex-ds98"
DESCRIPTION = "BepInEx 6 CoreCLR pack for Desktop Survivors 98 with native d3d11.dll shim and mod manager profile support."

BEPINEX_ZIP = os.path.join(ROOT, "third_party", "BepInEx-NET.CoreCLR-net6.0-win-x64-6.0.0-pre.2.zip")
BEPINEX_URL = ("https://github.com/BepInEx/BepInEx/releases/download/v6.0.0-pre.2/"
               "BepInEx-NET.CoreCLR-net6.0-win-x64-6.0.0-pre.2.zip")

HOOK_URL = os.environ.get(
    "MOD98_HOOK_URL",
    "https://github.com/ostia27/bepinex-ds98/releases/download/v6.0.0-be.697-ds98.2/BepInEx.NET.CoreCLR.dll",
)
LOCAL_HOOK = os.path.join(
    ROOT, "..", "bepinex-ds98", "Runtimes", "NET", "BepInEx.NET.CoreCLR",
    "bin", "NET.CoreCLR", "net6.0", "BepInEx.NET.CoreCLR.dll")

SHIM_URL = os.environ.get(
    "MOD98_SHIM_URL",
    "https://github.com/ostia27/bepinex-ds98/releases/download/v6.0.0-be.697-ds98.2/d3d11.dll",
)
LOCAL_SHIM = os.path.join(
    ROOT, "..", "bepinex-ds98", "Native", "DS98.D3D11Shim",
    "target", "release", "d3d11.dll")

DIST = os.path.join(ROOT, "dist")
STAGE = os.path.join(DIST, PACK_NAME)

EXPECTED_FILES = {
    "BepInExPack/BepInEx/core/0Harmony.dll",
    "BepInExPack/BepInEx/core/BepInEx.Core.dll",
    "BepInExPack/BepInEx/core/BepInEx.Core.xml",
    "BepInExPack/BepInEx/core/BepInEx.NET.Common.dll",
    "BepInExPack/BepInEx/core/BepInEx.NET.Common.xml",
    "BepInExPack/BepInEx/core/BepInEx.NET.CoreCLR.dll",
    "BepInExPack/BepInEx/core/BepInEx.NET.CoreCLR.xml",
    "BepInExPack/BepInEx/core/BepInEx.Preloader.Core.dll",
    "BepInExPack/BepInEx/core/BepInEx.Preloader.Core.xml",
    "BepInExPack/BepInEx/core/Mono.Cecil.dll",
    "BepInExPack/BepInEx/core/Mono.Cecil.Mdb.dll",
    "BepInExPack/BepInEx/core/Mono.Cecil.Pdb.dll",
    "BepInExPack/BepInEx/core/Mono.Cecil.Rocks.dll",
    "BepInExPack/BepInEx/core/MonoMod.RuntimeDetour.dll",
    "BepInExPack/BepInEx/core/MonoMod.Utils.dll",
    "BepInExPack/BepInEx/core/SemanticVersioning.dll",
    "BepInExPack/d3d11.dll",
    "icon.png",
    "manifest.json",
    "README.md",
}


def fail(message):
    print(message, file=sys.stderr)
    raise SystemExit(1)


def verify(path):
    with zipfile.ZipFile(path) as archive:
        names = archive.namelist()
        corrupt = archive.testzip()

    if corrupt is not None:
        fail(f"{path}: corrupt archive at {corrupt}")

    counts = collections.Counter(names)
    duplicates = sorted(name for name, count in counts.items() if count > 1)
    extra = sorted(set(names) - EXPECTED_FILES)
    missing = sorted(EXPECTED_FILES - set(names))

    problems = [f"unexpected entry: {name}" for name in extra]
    problems += [f"missing entry: {name}" for name in missing]
    problems += [f"duplicate entry: {name}" for name in duplicates]
    if len(names) != len(EXPECTED_FILES):
        problems.append(f"expected {len(EXPECTED_FILES)} files, found {len(names)}")

    if problems:
        fail("BepInExPack archive rejected:\n  " + "\n  ".join(problems))

    return names


def main():
    icon = os.path.join(META_DIR, "icon.png")
    readme = os.path.join(META_DIR, "README.md")
    for req in (icon, readme):
        if not os.path.isfile(req):
            fail(f"missing metadata file: {req}")

    hook = os.environ.get("MOD98_HOOK") or LOCAL_HOOK
    if not os.path.isfile(hook):
        if not HOOK_URL:
            fail("no hook: set MOD98_HOOK, build ../bepinex-ds98, or set MOD98_HOOK_URL")
        os.makedirs(os.path.dirname(hook), exist_ok=True)
        urllib.request.urlretrieve(HOOK_URL, hook)

    shim = os.environ.get("MOD98_SHIM") or LOCAL_SHIM
    if not os.path.isfile(shim):
        if not SHIM_URL:
            fail("no shim: set MOD98_SHIM, build ../bepinex-ds98/Native/DS98.D3D11Shim, or set MOD98_SHIM_URL")
        os.makedirs(os.path.dirname(shim), exist_ok=True)
        urllib.request.urlretrieve(SHIM_URL, shim)

    if not os.path.isfile(BEPINEX_ZIP):
        os.makedirs(os.path.dirname(BEPINEX_ZIP), exist_ok=True)
        urllib.request.urlretrieve(BEPINEX_URL, BEPINEX_ZIP)

    shutil.rmtree(STAGE, ignore_errors=True)
    pack_root = os.path.join(STAGE, "BepInExPack")
    os.makedirs(os.path.join(pack_root, "BepInEx", "core"), exist_ok=True)

    with zipfile.ZipFile(BEPINEX_ZIP) as archive:
        archive.extractall(pack_root)

    for name in ("BepInEx.NET.CoreCLR.dll", "BepInEx.NET.CoreCLR.deps.json", "changelog.txt"):
        for path in (os.path.join(pack_root, name), os.path.join(pack_root, "BepInEx", "core", name)):
            if os.path.exists(path):
                os.chmod(path, 0o666)
                os.remove(path)

    root_hook_xml = os.path.join(pack_root, "BepInEx.NET.CoreCLR.xml")
    core_hook_xml = os.path.join(pack_root, "BepInEx", "core", "BepInEx.NET.CoreCLR.xml")
    if os.path.isfile(root_hook_xml):
        shutil.move(root_hook_xml, core_hook_xml)

    shutil.copy(hook, os.path.join(pack_root, "BepInEx", "core", "BepInEx.NET.CoreCLR.dll"))
    shutil.copy(shim, os.path.join(pack_root, "d3d11.dll"))
    shutil.copy(icon, os.path.join(STAGE, "icon.png"))
    shutil.copy(readme, os.path.join(STAGE, "README.md"))

    manifest = {
        "name": PACK_NAME,
        "version_number": PACK_VERSION,
        "website_url": WEBSITE_URL,
        "description": DESCRIPTION,
        "dependencies": [],
    }
    with open(os.path.join(STAGE, "manifest.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(manifest, f, indent=2)
        f.write("\n")

    os.makedirs(DIST, exist_ok=True)
    out = os.path.join(DIST, f"{PACK_NAME}-{PACK_VERSION}.zip")
    temp = out + ".tmp"

    try:
        with zipfile.ZipFile(temp, "w", zipfile.ZIP_DEFLATED) as archive:
            for dirpath, dirnames, files in os.walk(STAGE):
                dirnames.sort()
                for name in sorted(files):
                    path = os.path.join(dirpath, name)
                    rel = os.path.relpath(path, STAGE).replace(os.sep, "/")
                    archive.write(path, rel)
        names = verify(temp)
    except BaseException:
        if os.path.exists(temp):
            os.chmod(temp, 0o666)
            os.remove(temp)
        raise

    os.replace(temp, out)
    print(f"built: {out}")
    print(f"verified: {len(names)} files, {os.path.getsize(out)} bytes")


if __name__ == "__main__":
    main()
