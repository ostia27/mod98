#!/usr/bin/env python3
"""Builds the published Mod98 archive from the installed game and the built plugin.

    python pack/build.py [game-path]
"""
import json
import os
import re
import shutil
import sys
import urllib.request
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GAME = sys.argv[1] if len(sys.argv) > 1 else os.environ.get(
    "DS98_GAME_DIR", r"C:\Program Files (x86)\Steam\steamapps\common\Desktop Survivors 98")

BEPINEX_ZIP = os.path.join(ROOT, "third_party", "BepInEx-NET.CoreCLR-net6.0-win-x64-6.0.0-pre.2.zip")
BEPINEX_URL = ("https://github.com/BepInEx/BepInEx/releases/download/v6.0.0-pre.2/"
               "BepInEx-NET.CoreCLR-net6.0-win-x64-6.0.0-pre.2.zip")
# Set once the fork is published; the release asset is the canonical hook.
HOOK_URL = os.environ.get("MOD98_HOOK_URL", "")
LOCAL_HOOK = os.path.join(
    ROOT, "..", "bepinex-ds98", "bepinex", "Runtimes", "NET", "BepInEx.NET.CoreCLR",
    "bin", "NET.CoreCLR", "net6.0", "BepInEx.NET.CoreCLR.dll")
PLUGIN = os.path.join(ROOT, "src", "Mod98", "bin", "Release", "net6.0", "Mod98.dll")
STAGE = os.path.join(ROOT, "dist", "Mod98")


def fail(message):
    print(message, file=sys.stderr)
    raise SystemExit(1)


def version():
    text = open(os.path.join(ROOT, "src", "Mod98", "Api.cs"), encoding="utf-8").read()
    match = re.search(r'Version = "([^"]+)"', text)
    return match.group(1) if match else fail("cannot read Api.Version")


def require_startup_hook(game):
    path = os.path.join(game, "Desktop Survivors 98.runtimeconfig.json")
    if not os.path.isfile(path):
        fail(f"game runtimeconfig.json not found: {path}")

    with open(path, encoding="utf-8") as file:
        config = json.load(file)

    hooks = config.get("runtimeOptions", {}).get("configProperties", {}).get("STARTUP_HOOKS", "")
    if "BepInEx.NET.CoreCLR" not in hooks:
        fail("game runtimeconfig.json has no STARTUP_HOOKS=BepInEx.NET.CoreCLR; "
             "the pack would install but never load the hook")


def main():
    if not os.path.isdir(GAME):
        fail(f"game folder not found: {GAME}")
    if not os.path.isfile(PLUGIN):
        fail("build the plugin first: dotnet build src/Mod98/Mod98.csproj -c Release")

    require_startup_hook(GAME)

    hook = os.environ.get("MOD98_HOOK") or LOCAL_HOOK
    if not os.path.isfile(hook):
        if not HOOK_URL:
            fail("no hook: set MOD98_HOOK, build ../bepinex-ds98, or set MOD98_HOOK_URL")
        print("downloading the fork hook")
        os.makedirs(os.path.dirname(hook), exist_ok=True)
        urllib.request.urlretrieve(HOOK_URL, hook)

    if not os.path.isfile(BEPINEX_ZIP):
        print("downloading BepInEx release")
        os.makedirs(os.path.dirname(BEPINEX_ZIP), exist_ok=True)
        urllib.request.urlretrieve(BEPINEX_URL, BEPINEX_ZIP)

    shutil.rmtree(os.path.join(ROOT, "dist"), ignore_errors=True)
    os.makedirs(os.path.join(STAGE, "BepInEx"))

    with zipfile.ZipFile(BEPINEX_ZIP) as archive:
        archive.extractall(STAGE)

    # the release hook is replaced by our fork
    for name in ("BepInEx.NET.CoreCLR.dll", "BepInEx.NET.CoreCLR.deps.json"):
        for path in (os.path.join(STAGE, name), os.path.join(STAGE, "BepInEx", "core", name)):
            if os.path.exists(path):
                os.chmod(path, 0o666)
                os.remove(path)

    shutil.copy(hook, os.path.join(STAGE, "BepInEx.NET.CoreCLR.dll"))
    shutil.copy(PLUGIN, os.path.join(STAGE, "BepInEx", "plugins"))
    docs = os.path.splitext(PLUGIN)[0] + ".xml"
    if os.path.isfile(docs):
        shutil.copy(docs, os.path.join(STAGE, "BepInEx", "plugins"))

    for name in ("Desktop Survivors 98.deps.json", "Desktop Survivors 98.runtimeconfig.json"):
        shutil.copy(os.path.join(GAME, name), STAGE)

    shutil.copy(os.path.join(ROOT, "README.md"), STAGE)
    # changelog.txt belongs to BepInEx and has nothing to do with the mod
    for junk in ("changelog.txt",):
        path = os.path.join(STAGE, junk)
        if os.path.exists(path):
            os.remove(path)

    out = os.path.join(ROOT, "dist", f"Mod98-{version()}.zip")
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as archive:
        for dirpath, _, files in os.walk(STAGE):
            for name in files:
                path = os.path.join(dirpath, name)
                archive.write(path, os.path.relpath(path, STAGE))

    print(f"built: {out}")


if __name__ == "__main__":
    main()
