# BepInExPack for Desktop Survivors 98

BepInEx 6 CoreCLR pack for Desktop Survivors 98, built from [bepinex-ds98](https://github.com/ostia27/bepinex-ds98).

Ships with a `d3d11.dll` proxy shim so BepInEx attaches to .NET 6 without touching `Desktop Survivors 98.runtimeconfig.json`.

If you're using r2modman or Thunderstore Mod Manager, just install this and hit Start modded. For manual install, copy the contents of `BepInExPack/` right next to `DS98.exe`.

Note for Linux Console Mode (`DS98_OpenGL.exe`): OpenGL doesn't load `d3d11.dll`, so set Steam Launch Options instead:

```text
DOTNET_STARTUP_HOOKS="Z:\path\to\Desktop Survivors 98\BepInEx\core\BepInEx.NET.CoreCLR.dll" %command%
```
