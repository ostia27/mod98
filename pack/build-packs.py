#!/usr/bin/env python3

import os
import re
import sys
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PROJECT = os.path.join(ROOT, "src", "Mod98.Packs", "Mod98.Packs.csproj")
PLUGIN = os.path.join(ROOT, "src", "Mod98.Packs", "bin", "Release", "net6.0", "Mod98.Packs.dll")
README = os.path.join(ROOT, "src", "Mod98.Packs", "README.md")
DIST = os.path.join(ROOT, "dist")


ENTRIES = {
    "BepInEx/plugins/Mod98.Packs.dll": PLUGIN,
    "BepInEx/plugins/Mod98.Packs/README.md": README,
}


def fail(message):
    print(message, file=sys.stderr)
    raise SystemExit(1)


def version():
    with open(PROJECT, encoding="utf-8") as file:
        text = file.read()
    match = re.search(r"<Version(?:\s[^>]*)?>\s*([^<]+?)\s*</Version>", text)
    if not match:
        fail(f"no <Version> in {os.path.relpath(PROJECT, ROOT)}")
    return match.group(1)


def forbidden(name):

    base = name.rsplit("/", 1)[-1]
    if name == "BepInEx/core" or name.startswith("BepInEx/core/"):
        return "BepInEx core"
    if base.startswith("BepInEx.NET.CoreCLR"):
        return "startup hook"
    if base.startswith("Desktop Survivors 98."):
        return "replaced game file"
    if base.endswith(".runtimeconfig.json"):
        return "runtimeconfig"
    if base == "Mod98.dll":
        return "Mod98.dll"
    return None


def verify(path):
    with zipfile.ZipFile(path) as archive:
        names = archive.namelist()
        if archive.testzip() is not None:
            fail(f"{path}: corrupt archive")

    extra = sorted(set(names) - set(ENTRIES))
    missing = sorted(set(ENTRIES) - set(names))
    problems = [f"unexpected entry: {name}" for name in extra]
    problems += [f"missing entry: {name}" for name in missing]
    for name in names:
        reason = forbidden(name)
        if reason:
            problems.append(f"{reason} in the archive: {name}")

    if problems:
        fail("packs archive rejected:\n  " + "\n  ".join(problems))

    return names


def main():
    if not os.path.isfile(PROJECT):
        fail(f"project not found: {PROJECT}")
    if not os.path.isfile(PLUGIN):
        fail("build the plugin first: dotnet build src/Mod98.Packs/Mod98.Packs.csproj -c Release")
    if not os.path.isfile(README):
        fail(f"readme not found: {README}")

    out = os.path.join(DIST, f"Mod98.Packs-{version()}.zip")
    temp = out + ".tmp"
    os.makedirs(DIST, exist_ok=True)

    try:
        with zipfile.ZipFile(temp, "w", zipfile.ZIP_DEFLATED) as archive:
            for name, source in ENTRIES.items():
                archive.write(source, name)
        names = verify(temp)
    except BaseException:
        if os.path.exists(temp):
            os.chmod(temp, 0o666)
            os.remove(temp)
        raise

    os.replace(temp, out)

    with zipfile.ZipFile(out) as archive:
        sizes = {info.filename: info.file_size for info in archive.infolist()}

    print(f"built: {os.path.relpath(out, ROOT)}  "
          f"({len(names)} files, {os.path.getsize(out)} bytes)")
    for name in names:
        print(f"  {name}  ({sizes[name]} bytes)")


if __name__ == "__main__":
    main()
