# Mod98

Modding API + BepInEx 6 pack for Desktop Survivors 98 (`mod98`).

Docs are at https://ostia27.github.io/mod98-docs/.

Other repos:
- [bepinex-ds98](https://github.com/ostia27/bepinex-ds98)
- [mod98-devtools](https://github.com/ostia27/mod98-devtools)
- [mod98-testmod](https://github.com/ostia27/mod98-testmod)
- [mod98-docs](https://github.com/ostia27/mod98-docs)

## Installing

Grab the latest `Mod98-*.zip` from Releases, unzip it into your game folder right next to `DS98.exe`, and launch the game via Steam.

If you're on Linux/Steam Deck and running Console Mode (`DS98_OpenGL.exe`), it uses OpenGL so `d3d11.dll` won't get picked up. Run `./install.sh` or add this to Steam Launch Options:

```text
DOTNET_STARTUP_HOOKS="Z:\path\to\Desktop Survivors 98\BepInEx\core\BepInEx.NET.CoreCLR.dll" %command%
```

Put mods in `BepInEx/plugins/`. If something isn't loading, check `BepInEx/LogOutput.log`.

To remove it, just delete `d3d11.dll` and `BepInEx/` (if you used the old `install.bat`/`install.sh` script before, run the uninstaller first so it restores `runtimeconfig.json`).

## Writing a mod

Make a `net6.0` class library and reference `Mod98.dll`, `DesktopSurvivors98.Shared.dll`, `MonoGame.Framework.dll`, `BepInEx.Core.dll`, `BepInEx.NET.Common.dll`, and `0Harmony.dll` (`Private=false`).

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

Everything else (weapons, passives, enemies, vanilla IDs, `Mod98.Packs`) is covered in the [docs](https://ostia27.github.io/mod98-docs/).

## Building

```bash
dotnet build src/Mod98/Mod98.csproj -c Release
dotnet build src/Mod98.Packs/Mod98.Packs.csproj -c Release
python pack/build.py
python pack/build-packs.py
python pack/build-bepinexpack.py
```

If Steam isn't in the default `C:\Program Files (x86)\...` path, pass `-p:GameDir="..."` or set `DS98_GAME_DIR`.
