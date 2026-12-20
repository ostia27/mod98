#!/usr/bin/env python3

import collections
import os
import re
import shutil
import sys
import urllib.request
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PACK_DIR = os.path.join(ROOT, "pack")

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
PLUGIN = os.path.join(ROOT, "src", "Mod98", "bin", "Release", "net6.0", "Mod98.dll")
DIST = os.path.join(ROOT, "dist")
STAGE = os.path.join(DIST, "Mod98")

INSTALL_SCRIPTS = ("install.bat", "uninstall.bat", "install.ps1", "install.sh")

EXPECTED_FILES = {
    "BepInEx/core/0Harmony.dll",
    "BepInEx/core/BepInEx.Core.dll",
    "BepInEx/core/BepInEx.Core.xml",
    "BepInEx/core/BepInEx.NET.Common.dll",
    "BepInEx/core/BepInEx.NET.Common.xml",
    "BepInEx/core/BepInEx.NET.CoreCLR.dll",
    "BepInEx/core/BepInEx.NET.CoreCLR.xml",
    "BepInEx/core/BepInEx.Preloader.Core.dll",
    "BepInEx/core/BepInEx.Preloader.Core.xml",
    "BepInEx/core/Mono.Cecil.dll",
    "BepInEx/core/Mono.Cecil.Mdb.dll",
    "BepInEx/core/Mono.Cecil.Pdb.dll",
    "BepInEx/core/Mono.Cecil.Rocks.dll",
    "BepInEx/core/MonoMod.RuntimeDetour.dll",
    "BepInEx/core/MonoMod.Utils.dll",
    "BepInEx/core/SemanticVersioning.dll",
    "BepInEx/plugins/Mod98.dll",
    "BepInEx/plugins/Mod98.xml",
    "d3d11.dll",
    "install.bat",
    "uninstall.bat",
    "install.ps1",
    "install.sh",
    "README.md",
}


def fail(message):
    print(message, file=sys.stderr)
    raise SystemExit(1)


def version():
    text = open(os.path.join(ROOT, "src", "Mod98", "Api.cs"), encoding="utf-8").read()
    match = re.search(r'Version = "([^"]+)"', text)
    return match.group(1) if match else fail("cannot read Api.Version")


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
        fail("Mod98 archive rejected:\n  " + "\n  ".join(problems))

    return names


def main():
    if not os.path.isfile(PLUGIN):
        fail("build the plugin first: dotnet build src/Mod98/Mod98.csproj -c Release")

    hook = os.environ.get("MOD98_HOOK") or LOCAL_HOOK
    if not os.path.isfile(hook):
        if not HOOK_URL:
            fail("no hook: set MOD98_HOOK, build ../bepinex-ds98, or set MOD98_HOOK_URL")
        print("downloading the fork hook")
        os.makedirs(os.path.dirname(hook), exist_ok=True)
        urllib.request.urlretrieve(HOOK_URL, hook)

    shim = os.environ.get("MOD98_SHIM") or LOCAL_SHIM
    if not os.path.isfile(shim):
        if not SHIM_URL:
            fail("no shim: set MOD98_SHIM, build ../bepinex-ds98/Native/DS98.D3D11Shim, or set MOD98_SHIM_URL")
        print("downloading the d3d11 shim")
        os.makedirs(os.path.dirname(shim), exist_ok=True)
        urllib.request.urlretrieve(SHIM_URL, shim)

    if not os.path.isfile(BEPINEX_ZIP):
        print("downloading BepInEx release")
        os.makedirs(os.path.dirname(BEPINEX_ZIP), exist_ok=True)
        urllib.request.urlretrieve(BEPINEX_URL, BEPINEX_ZIP)


    shutil.rmtree(DIST, ignore_errors=True)
    os.makedirs(os.path.join(STAGE, "BepInEx", "core"), exist_ok=True)
    os.makedirs(os.path.join(STAGE, "BepInEx", "plugins"), exist_ok=True)

    with zipfile.ZipFile(BEPINEX_ZIP) as archive:
        archive.extractall(STAGE)


    for name in ("BepInEx.NET.CoreCLR.dll", "BepInEx.NET.CoreCLR.deps.json"):
        for path in (os.path.join(STAGE, name), os.path.join(STAGE, "BepInEx", "core", name)):
            if os.path.exists(path):
                os.chmod(path, 0o666)
                os.remove(path)


    root_hook_xml = os.path.join(STAGE, "BepInEx.NET.CoreCLR.xml")
    core_hook_xml = os.path.join(STAGE, "BepInEx", "core", "BepInEx.NET.CoreCLR.xml")
    if os.path.isfile(root_hook_xml):
        shutil.move(root_hook_xml, core_hook_xml)

    shutil.copy(hook, os.path.join(STAGE, "BepInEx", "core", "BepInEx.NET.CoreCLR.dll"))
    shutil.copy(shim, os.path.join(STAGE, "d3d11.dll"))
    shutil.copy(PLUGIN, os.path.join(STAGE, "BepInEx", "plugins"))
    docs = os.path.splitext(PLUGIN)[0] + ".xml"
    if os.path.isfile(docs):
        shutil.copy(docs, os.path.join(STAGE, "BepInEx", "plugins"))

    for script in INSTALL_SCRIPTS:
        source = os.path.join(PACK_DIR, script)
        if not os.path.isfile(source):
            fail(f"missing installer script: {source}")
        shutil.copy(source, STAGE)

    shutil.copy(os.path.join(ROOT, "README.md"), STAGE)

    for junk in ("changelog.txt",):
        path = os.path.join(STAGE, junk)
        if os.path.exists(path):
            os.remove(path)

    out = os.path.join(DIST, f"Mod98-{version()}.zip")
    temp = out + ".tmp"
    os.makedirs(DIST, exist_ok=True)

    try:
        with zipfile.ZipFile(temp, "w", zipfile.ZIP_DEFLATED) as archive:
            for dirpath, dirnames, files in os.walk(STAGE):
                dirnames.sort()
                for name in sorted(files):
                    path = os.path.join(dirpath, name)
                    rel = os.path.relpath(path, STAGE).replace(os.sep, "/")
                    if rel == "install.sh":
                        info = zipfile.ZipInfo(rel)
                        info.compress_type = zipfile.ZIP_DEFLATED
                        info.external_attr = 0o100755 << 16
                        with open(path, "rb") as f:
                            archive.writestr(info, f.read().replace(b"\r\n", b"\n"))
                    else:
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
