# Mod98

Modding API and BepInEx 6 loader pack for *Desktop Survivors 98* (`Mod98`, plugin GUID `mod98`).

- Docs: https://ostia27.github.io/mod98-docs/
- BepInEx CoreCLR patch: https://github.com/ostia27/bepinex-ds98
- DevTools plugin: https://github.com/ostia27/mod98-devtools
- Example mod: https://github.com/ostia27/mod98-testmod
- Docs source: https://github.com/ostia27/mod98-docs

## Install

### Windows

1. Close the game and grab the latest `Mod98-*.zip` from Releases.
2. Extract it into your *Desktop Survivors 98* folder (next to `DS98.exe`).
3. Run `install.bat`, then launch the game through Steam.

`install.bat` backs up `Desktop Survivors 98.runtimeconfig.json` and adds `STARTUP_HOOKS` pointing at `BepInEx\core\BepInEx.NET.CoreCLR.dll`.

### Linux / Steam Deck (Proton)

1. Extract the zip into the game folder next to `DS98.exe` and run `./install.sh` (needs `python3`). It patches `Desktop Survivors 98.runtimeconfig.json` with the Proton `Z:\...` path and prints a Steam Launch Options line.
2. If you use Console Mode (`DS98_OpenGL.exe`), .NET ignores the external `runtimeconfig.json` because that exe is a single-file bundle. Paste the line `install.sh` prints into Steam Launch Options:
   ```text
   DOTNET_STARTUP_HOOKS="Z:\path\to\Desktop Survivors 98\BepInEx\core\BepInEx.NET.CoreCLR.dll" %command%
   ```

After launching once, `BepInEx/LogOutput.log` should show `BepInEx 6.0.0-be.697` and `Loading [Mod98 0.10.0]`.

Put mod `.dll` files (and any asset folders they ship with) in `BepInEx/plugins/`.

## Uninstall

Run `uninstall.bat` on Windows or `./install.sh --uninstall` on Linux to restore `Desktop Survivors 98.runtimeconfig.json`, then delete `BepInEx/`, `install.bat`, `uninstall.bat`, `install.ps1`, `install.sh`, and `README.md` from the game folder. Clear `DOTNET_STARTUP_HOOKS` from Steam Launch Options if you added it.

## Writing a mod

Target `net6.0` and reference these assemblies with `Private=false`:

| Assembly | Location |
| --- | --- |
| `Mod98.dll` | `BepInEx/plugins/` |
| `DesktopSurvivors98.Shared.dll` | game folder |
| `MonoGame.Framework.dll` | game folder |
| `BepInEx.Core.dll`, `BepInEx.NET.Common.dll`, `0Harmony.dll` | `BepInEx/core/` |

```csharp
using BepInEx;
using BepInEx.NET.Common;
using Mod98;

[BepInPlugin("my.mod", "My Mod", "0.1.0")]
[BepInDependency("mod98")]
public sealed class MyPlugin : BasePlugin
{
    public override void Load()
    {
        Api.RegisterWeapon<MyWeapon>();
        Api.Events.EnemyKilled += () => Log.LogInfo("kill");
    }
}
```

A few things to keep in mind:

- Custom weapons, projectiles, passives, and drops need a public parameterless constructor because the game instantiates them with `Activator.CreateInstance`.
- Register content inside `Load()`. Icons (`RegisterWeaponIcon`, `RegisterPassiveIcon`, `RegisterZoneIcon`) and enemy sprites are baked into the game's atlases on first load, so registering them after the atlas is built fails.
- Register custom enemies before zones that reference them, and register zones before calling `RegisterRoom` or `RegisterWave`.
- `LoadTexture` needs `GraphicsDevice`, which does not exist during `Load()`. Call it inside `Api.WhenGameReady(...)` or a `GameReady` handler. `LoadSound` reads WAV files directly and works in `Load()`.
- `Player` is null during `Load()`, and `AddCurrency` expects the HUD to exist, so call run-state helpers from run events.

Full API reference, vanilla ID lists, and examples are on the docs site: https://ostia27.github.io/mod98-docs/

## Asset packs (`Mod98.Packs`)

`Mod98.Packs` is an optional plugin for data-only packs (sprite/sound overrides, zone music, and custom cursors via `pack.json`). Put packs in `BepInEx/plugins/Mod98Packs/<pack>/`. See [src/Mod98.Packs/README.md](src/Mod98.Packs/README.md).

## Building from source

```bash
dotnet build src/Mod98/Mod98.csproj -c Release
dotnet build src/Mod98.Packs/Mod98.Packs.csproj -c Release
python pack/build.py        # dist/Mod98-0.10.0.zip
python pack/build-packs.py  # dist/Mod98.Packs-0.1.0.zip
```

Run `pack/build.py` before `pack/build-packs.py` because `build.py` wipes `dist/`.

`GameDir` defaults to `C:\Program Files (x86)\Steam\steamapps\common\Desktop Survivors 98`. Override it with `-p:GameDir=...` or `DS98_GAME_DIR`. `pack/build.py` does not bundle any game files and pulls the patched hook from `../bepinex-ds98` if built (or `MOD98_HOOK` / `MOD98_HOOK_URL`).

## Troubleshooting

- Mods stopped loading after a Steam update: Steam overwrote `Desktop Survivors 98.runtimeconfig.json`. Run `install.bat` (or `./install.sh`) again.
- Save fails to load after removing a mod: Mod98 strips missing mod item IDs from `save.dat` on load and saves a backup to `save.dat.modcleanup.bak`.
- Mod does not appear in `BepInEx/LogOutput.log`: make sure the DLL is in `BepInEx/plugins/`, has `[BepInDependency("mod98")]`, and does not ship its own copy of `Mod98.dll`.
