# Mod98.Packs

Data-only asset pack loader for Mod98. Put a folder with a `pack.json` and your assets under `BepInEx/plugins/Mod98Packs/<pack>/`.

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

## Notes

- Sprites map a `SpriteID` name to a PNG file and replace the vanilla texture on `GameReady`.
- Sounds map a `SoundID` name to a RIFF/WAVE `.wav` file (OGG is not supported for sound effects).
- Music entries take a zone ID or vanilla `ZoneIDs` name and `.ogg` paths (`combat` is optional).
- Cursors take a 32x32 PNG icon, stats, and a vanilla `ItemIDs` starting weapon. Mod98 allows up to three custom cursors total across all loaded mods and packs.
- Asset paths must stay inside the pack folder.
- Packs only cover sprites, sounds, music, and cursors; custom weapons, passives, and enemy behavior need a C# plugin.

## Build

```bash
dotnet build src/Mod98.Packs/Mod98.Packs.csproj -c Release
```

Copy `src/Mod98.Packs/bin/Release/net6.0/Mod98.Packs.dll` into `<game>/BepInEx/plugins/`.
