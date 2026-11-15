#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
UNINSTALL=0
GAME_DIR=""

for arg in "$@"; do
    case "$arg" in
        --uninstall|-u) UNINSTALL=1 ;;
        *) GAME_DIR="$arg" ;;
    esac
done

exec python3 - "$SCRIPT_DIR" "$UNINSTALL" "$GAME_DIR" <<'PY'
import json
import os
import re
import shutil
import sys

script_dir, uninstall_flag, requested_dir = sys.argv[1], sys.argv[2] == "1", sys.argv[3]
config_name = "Desktop Survivors 98.runtimeconfig.json"
backup_suffix = ".mod98.bak"
hook_rel = os.path.join("BepInEx", "core", "BepInEx.NET.CoreCLR.dll")

def resolve_game_dir(req):
    candidates = [req] if req else [
        script_dir,
        os.environ.get("DS98_GAME_DIR", ""),
        os.path.expanduser("~/.local/share/Steam/steamapps/common/Desktop Survivors 98"),
        os.path.expanduser("~/.steam/steam/steamapps/common/Desktop Survivors 98"),
        os.path.expanduser("~/.var/app/com.valvesoftware.Steam/.local/share/Steam/steamapps/common/Desktop Survivors 98"),
    ]
    for d in candidates:
        if d and os.path.isfile(os.path.join(d, config_name)):
            return os.path.realpath(d)
    sys.exit(f"Could not find '{config_name}'. Extract the Mod98 zip into your Desktop Survivors 98 folder or pass the path as an argument.")

def is_bepinex_hook(entry):
    return bool(re.search(r"(^|[\\/])BepInEx\.NET\.CoreCLR(\.dll)?$", entry, re.IGNORECASE))

def split_hooks(value):
    return [p.strip() for p in value.split(";") if p.strip()] if value else []

def to_proton_path(posix_path):
    return "Z:" + posix_path.replace("/", "\\")

game_dir = resolve_game_dir(requested_dir)
config_path = os.path.join(game_dir, config_name)
backup_path = config_path + backup_suffix
hook_posix = os.path.join(game_dir, hook_rel)
hook_proton = to_proton_path(hook_posix)

if uninstall_flag:
    if os.path.isfile(backup_path):
        shutil.copyfile(backup_path, config_path)
        os.remove(backup_path)
        print(f"Restored {config_name} from backup.")
    else:
        with open(config_path, encoding="utf-8") as f:
            cfg = json.load(f)
        props = cfg.get("runtimeOptions", {}).get("configProperties")
        if isinstance(props, dict) and "STARTUP_HOOKS" in props:
            remaining = [e for e in split_hooks(str(props["STARTUP_HOOKS"])) if not is_bepinex_hook(e)]
            if remaining:
                props["STARTUP_HOOKS"] = ";".join(remaining)
            else:
                del props["STARTUP_HOOKS"]
            tmp = config_path + ".mod98.tmp"
            with open(tmp, "w", encoding="utf-8", newline="\n") as f:
                json.dump(cfg, f, indent=2)
                f.write("\n")
            os.replace(tmp, config_path)
            print(f"Removed Mod98 startup hook from {config_name}.")
        else:
            print(f"Mod98 startup hook is not present in {config_name}.")
    print("Uninstall complete. You can also delete the 'BepInEx' folder and clear any Steam Launch Options.")
    sys.exit(0)

if not os.path.isfile(hook_posix):
    sys.exit(f"Missing '{hook_rel}' in '{game_dir}'. Extract the full Mod98 archive into the game folder first.")

with open(config_path, encoding="utf-8") as f:
    cfg = json.load(f)

opts = cfg.setdefault("runtimeOptions", {})
props = opts.setdefault("configProperties", {})
existing = split_hooks(str(props.get("STARTUP_HOOKS", "")))
has_bepinex = any(is_bepinex_hook(e) for e in existing)

if not os.path.isfile(backup_path) and not has_bepinex:
    shutil.copyfile(config_path, backup_path)
    print(f"Backed up original config to {os.path.basename(backup_path)}.")

others = [e for e in existing if not is_bepinex_hook(e)]
props["STARTUP_HOOKS"] = ";".join([hook_proton] + others)

tmp = config_path + ".mod98.tmp"
with open(tmp, "w", encoding="utf-8", newline="\n") as f:
    json.dump(cfg, f, indent=2)
    f.write("\n")
with open(tmp, encoding="utf-8") as f:
    json.load(f)
os.replace(tmp, config_path)

print(f"Installed Mod98 hook in: {config_path}")
print(f"Proton hook target: {hook_proton}")
print("")
print("If you run Console Mode (DS98_OpenGL.exe, single-file build), runtimeconfig.json is ignored by .NET.")
print("Set Steam Launch Options for Desktop Survivors 98 to:")
print(f'  DOTNET_STARTUP_HOOKS="{hook_proton}" %command%')
PY
