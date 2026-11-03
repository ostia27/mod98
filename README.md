# Mod98

Modding API for *Desktop Survivors 98*: a BepInEx 6 plugin that serves `Mod98.Api`.

Three repositories: **mod98** (this one), `bepinex-ds98` (pinned BepInEx fork), `mod98-testmod` (example mod).

## Install

Close the game, extract the pack into the game folder (next to `DS98.exe`), start the game.
`BepInEx/LogOutput.log` must contain `Loading [Mod98 0.3.0]`.

## Build

```bash
dotnet build src/Mod98 -c Release
python pack/build.py                       # release zip in dist/
```

`pack/build.py` needs the game installed: it copies the game's `deps.json` and `runtimeconfig.json` and adds
the hook entry. The BepInEx hook comes from the `bepinex-ds98` release; set `MOD98_HOOK_URL` to its asset, or
`MOD98_HOOK` to a local build.

`GameDir` defaults to the Steam path; override with `-p:GameDir=...` or `DS98_GAME_DIR`.

## Build a mod

`net6.0`, references with `Private=false`:

| Reference | Where from |
| --- | --- |
| `Mod98.dll` | `BepInEx/plugins/` |
| `DesktopSurvivors98.Shared.dll` | game folder |
| `MonoGame.Framework.dll` | game folder |
| `BepInEx.Core.dll`, `BepInEx.NET.Common.dll`, `0Harmony.dll` | `BepInEx/core/` |

Working example: the `mod98-testmod` repository. Drop the built DLL into `BepInEx/plugins/`.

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
        Api.RegisterWeapon(typeof(MyWeapon));    // false if not a Weapon or already registered
        Api.Events.EnemyKilled += () => Log.LogInfo("kill");
    }
}
```

Content types need a public parameterless constructor: the game creates them with
`Activator.CreateInstance`.

API reference lives in `Mod98.xml`, shipped next to `Mod98.dll`: the IDE shows signatures and descriptions
on hover. Start from `Api` — it is the only entry point.

## When to call

Everything is legal in `Load()`, with two exceptions:

- `LoadTexture` / `LoadSound` need a `GraphicsDevice`, so call them from the `GameReady` event.
- `RegisterWeaponIcon` / `RegisterPassiveIcon` must run before the first icon load, i.e. in `Load()`.

Icons return a cell index; return it from `SpriteIndex`:

```csharp
public override int SpriteIndex => MyPlugin.WeaponIconSlot;
```

## Uninstall

Delete `BepInEx/` and `BepInEx.NET.CoreCLR.dll`, then Steam → *Properties → Installed files → Verify integrity*.

## Troubleshooting

- **Mods stopped working after a game update.** Steam restored `deps.json` and `runtimeconfig.json`.
  Extract the pack again.
- **Game does not start after removing a mod.** `save.dat` still holds that mod's item ids. Mod98 drops
  them on load and keeps a copy in `save.dat.modcleanup.bak`.
- **Mod is not loaded.** Its log line is missing: check `[BepInDependency("mod98")]` and that the DLL is in
  `BepInEx/plugins/`. Do not bundle `Mod98.dll` with your mod.
