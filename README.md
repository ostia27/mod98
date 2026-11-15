# Mod98

Modding API for *Desktop Survivors 98*. It is a BepInEx 6 plugin with GUID `mod98` and exposes `Mod98.Api`
to mods.

Repositories: mod98 (this one), [`bepinex-ds98`](../bepinex-ds98) (pinned BepInEx fork),
[`mod98-devtools`](../mod98-devtools) (debug hotkeys), [`mod98-testmod`](../mod98-testmod) (example mod),
[`mod98-docs`](../mod98-docs) (documentation site).

## Install

### Windows

Close the game, extract the pack into the game folder next to `DS98.exe`, and run `install.bat`. The installer
backs up `Desktop Survivors 98.runtimeconfig.json` and adds `STARTUP_HOOKS` pointing at
`BepInEx\core\BepInEx.NET.CoreCLR.dll`; `Desktop Survivors 98.deps.json` is left untouched. Start the game from
Steam.

### Linux / Steam Deck (Proton)

*Desktop Survivors 98* is a Windows build running under Proton:

1. Extract the pack into the game folder next to `DS98.exe` and run `./install.sh` (requires `python3`). It
   patches `Desktop Survivors 98.runtimeconfig.json` with the Proton `Z:\...` path and prints the exact Steam
   Launch Options line.
2. If you launch in **Console Mode** (`DS98_OpenGL.exe`, single-file bundle), .NET ignores the external
   `runtimeconfig.json`. Set the game's Steam Launch Options to the line printed by `install.sh`:
   ```
   DOTNET_STARTUP_HOOKS="Z:\path\to\Desktop Survivors 98\BepInEx\core\BepInEx.NET.CoreCLR.dll" %command%
   ```

`BepInEx/LogOutput.log` must contain `BepInEx 6.0.0-be.697` and `Loading [Mod98 0.10.0]`.

Mods go to `BepInEx/plugins/`: a `.dll`, optionally with a folder of assets next to it.

## Build

```bash
dotnet build src/Mod98/Mod98.csproj -c Release
dotnet build src/Mod98.Packs/Mod98.Packs.csproj -c Release
python pack/build.py                       # dist/Mod98-0.10.0.zip
python pack/build-packs.py                 # dist/Mod98.Packs-0.1.0.zip
```

`pack/build.py` deletes and recreates `dist/`, so run `pack/build-packs.py` after it. The second script only
adds the Packs archive and leaves the main zip alone; it needs `src/Mod98.Packs/bin/Release/net6.0/Mod98.Packs.dll`,
which is why the Packs project is built first.

`GameDir` defaults to `C:\Program Files (x86)\Steam\steamapps\common\Desktop Survivors 98`; override it with
`-p:GameDir=...` or `DS98_GAME_DIR`. `pack/build.py` bundles no game files and does not need the game folder.

Set `MOD98_HOOK` to use a specific hook build. Without it the script takes `../bepinex-ds98` when that build
exists, otherwise downloads `MOD98_HOOK_URL`. The BepInEx release is downloaded into `third_party/` when it is
missing, and the main zip lands in `dist/` named after `Api.Version`. `pack/build-packs.py` names its archive
after the `<Version>` in `src/Mod98.Packs/Mod98.Packs.csproj`.

## Build a mod

Target `net6.0` and reference the game and Mod98 assemblies with `Private=false`. The `mod98-testmod` repository
is a working example; drop the built DLL into `BepInEx/plugins/`.

| Reference | Where from |
| --- | --- |
| `Mod98.dll` | `BepInEx/plugins/` |
| `DesktopSurvivors98.Shared.dll` | game folder |
| `MonoGame.Framework.dll` | game folder |
| `BepInEx.Core.dll`, `BepInEx.NET.Common.dll`, `0Harmony.dll` | `BepInEx/core/` |

## Quickstart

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
        Api.RegisterWeapon<MyWeapon>();    // false if already registered
        Api.Events.EnemyKilled += () => Log.LogInfo("kill");
    }
}
```

The game creates content types with `Activator.CreateInstance`, so each one needs a public parameterless
constructor. `Api` is the only entry point. `Mod98.xml`, shipped next to `Mod98.dll`, carries the reference the
IDE shows on hover.

## When to call

Registration runs in `Load()`; a few calls have tighter rules:

- Icons and enemy sprites are copied into the atlas when the game first loads it. Once it is built,
  `RegisterWeaponIcon` and `RegisterPassiveIcon` return `-1`, and `RegisterEnemy` rejects an enemy that has
  `Pixels`.
- `RegisterRoom` and `RegisterWave` resolve `ZoneId` when they run, so the zone has to be registered first. An
  enemy id listed in `ZoneDefinition.EnemyTypes` has to be registered before the zone, otherwise the id is
  dropped.
- `RegisterSprite` and `RegisterSound` check the name against `SpriteID` / `SoundID`, return `false` on a typo
  or a null asset, and apply to assets loaded after the call.

`RegisterWeaponIcon` and `RegisterPassiveIcon` return a cell index. Return it from `SpriteIndex`:

```csharp
public override int SpriteIndex => MyPlugin.WeaponIconSlot;
```

`RegisterWeaponIcon` and `RegisterPassiveIcon` accept `pixels` alone for a 36x36 or 32x32 icon, or
`pixels, width, height`; any size other than the cell is rejected with `-1`.

A registered zone can use its own music. `Api.RegisterZoneMusic(zone, "assets/explore.ogg", "assets/combat.ogg")`
takes OGG files next to the mod DLL; the combat file is optional. The game's fades, pause and volume still
apply.

`Api.RegisterCursor(new CursorDefinition { ... })` adds a cursor to the run setup menu. The icon is 32x32,
`Stats` is required (a null `Stats` is rejected), and `StartingWeapon` accepts a vanilla `ItemIDs` value or a
registered custom weapon; it defaults to `CDLauncher`. At most three mod cursors can be registered. See the docs
for the full list.

`LoadTexture` needs the game's `GraphicsDevice`, which does not exist during `Load()`, so call it through
`Api.WhenGameReady(callback)` or from a `GameReady` handler. `WhenGameReady` runs the callback immediately when
the event has already fired and otherwise subscribes once; it logs an exception instead of throwing. `LoadSound`
needs no device: it reads a RIFF/WAVE file, so `Load()` works; OGG is not supported there. `GameReady` fires
once, in the first updated frame; a handler subscribed later can check `Api.Events.IsGameReady` instead.

Game state reads (`Player`, `Health`, `Currency`, `DataDirectory`) work at any time, though `Player` is null
during `Load()`. `Heal` and `Damage` call the game methods once the player exists; `AddCurrency` has no such
check but needs the HUD, so call it from a run event, not from `Load()`. Everything runs on the game thread,
so do not block in a handler.

## Packs

`Mod98.Packs` is a separate plugin that loads data-only asset packs from `BepInEx/plugins/Mod98Packs/<pack>/`.
A `pack.json` can replace sprites and sounds, set zone music, and add cursors. It does not add weapons,
passives or enemy behaviour; those still need C#. See `src/Mod98.Packs/README.md`.

## Documentation

The `mod98-docs` repository holds the guide and the API reference (`npm run dev` serves it locally).

## Uninstall

Run `uninstall.bat` (Windows) or `./install.sh --uninstall` (Linux/Steam Deck) to restore
`Desktop Survivors 98.runtimeconfig.json` from its backup, then delete `BepInEx/`, `install.bat`,
`uninstall.bat`, `install.ps1`, `install.sh`, and `README.md` from the game folder (and clear any Steam Launch
Options if you set `DOTNET_STARTUP_HOOKS`).

## Troubleshooting

### Mods stopped working after a game update

Steam restored `Desktop Survivors 98.runtimeconfig.json`, so the hook no longer runs. Run `install.bat` again.

### The game does not start after a mod is removed

`save.dat` still holds that mod's item ids. Mod98 drops them while loading and keeps a copy in
`save.dat.modcleanup.bak`.

### A mod is missing from the log

Check `[BepInDependency("mod98")]`, check that the DLL is in `BepInEx/plugins/`, and do not bundle `Mod98.dll`
with the mod.
