# Mod98.Packs

Data-only asset packs for Mod98. Drop a folder into `BepInEx/plugins/Mod98Packs/<pack>/` with a
`pack.json` and the asset files; no C# required.

```json
{
  "id": "example.pixelpack",
  "name": "Pixel Pack",
  "version": "1.0.0",
  "sprites": { "Spr_UI_Checkbox": "sprites/checkbox.png" },
  "sounds": { "Acquire": "sounds/acquire.wav" },
  "music": [
    { "zone": "Grove", "explore": "music/calm.ogg", "combat": "music/fight.ogg" }
  ],
  "cursors": [
    {
      "title": "Pixel",
      "description": "Starts with a CD launcher.",
      "icon": "cursors/pixel.png",
      "maxHealth": 120,
      "reach": 30,
      "armor": 0.1,
      "startingWeapon": "CDLauncher"
    }
  ]
}
```

Rules:

- `sprites`: `SpriteID` name to PNG. The texture is created on `GameReady` and replaces the vanilla asset.
- `sounds`: `SoundID` name to RIFF/WAVE. OGG is not supported here.
- `music`: zone id or vanilla `ZoneIDs` name to OGG files; the combat file is optional.
- `cursors`: 32x32 PNG, required stats, vanilla `ItemIDs` starting weapon. Mod98 accepts at most three mod
  cursors across all packs.
- Paths cannot leave the pack folder, extensions are checked, and each pack reports one summary line.
- New weapons, passives and enemy behaviours still need C#; packs can only feed their art.

Build: `dotnet build src/Mod98.Packs/Mod98.Packs.csproj -c Release`, then copy `Mod98.Packs.dll` into
`BepInEx/plugins/`.
