# Mod98.Packs

Lets you swap sprites, sounds, zone music, or add custom cursors without writing C#. Just drop a folder with a `pack.json` into `BepInEx/plugins/Mod98Packs/<your-pack>/`.

Example `pack.json`:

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

Sprites are PNGs (by `SpriteID`), sounds are WAVs (by `SoundID`), music is OGG (by `ZoneIDs`, `combat` is optional), and cursor icons are 32x32 PNGs.

To build:

```bash
dotnet build src/Mod98.Packs/Mod98.Packs.csproj -c Release
```

Then copy `Mod98.Packs.dll` into `BepInEx/plugins/`.
