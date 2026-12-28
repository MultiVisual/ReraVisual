# Rera Visual
![Logo](res/rera.ico)

A visual mod for Terraria 1.4.6.2. You start the game as usual, then press one button in `ReraVisual.exe` to load
the visuals into it. Press it again, or close the window, and they are gone. No game files are changed.

![The in-game menu](docs/menu.png)

## What is in it

- Full brightness, custom zoom, background off, smooth cursor, crosshair
- Boxes, names, health and tracers for NPCs, players, items and projectiles
- Ore and treasure highlighting with a "nearby" panel
- A custom sky with its own sun, moon, stars, aurora and clouds
- Winter mode: snowfall, Santa hats, a garland and snow on the panels
- Character editor: hair, clothes and colours of an existing character
- Named configs you can save, rename and share
- 15 colour themes

The interface is in Russian.

## Using it

1. Download `ReraVisual_v1.zip` from [Releases](../../releases) and unpack it anywhere.
2. Start Terraria and wait for the main menu.
3. Run `ReraVisual.exe` and press the button.
4. Open the menu in game with `Insert` (you can bind another key).

You need your own copy of Terraria 1.4.6.2 and .NET Framework 4.8, which Windows 10 and 11 already have.

<img src="docs/window.png" alt="The program window" width="360">

The program is not code signed and it injects itself into the running game, so SmartScreen or an antivirus may warn
about it. The box and ore highlighting give a real advantage: keep them to single player, or to servers where
everyone is fine with it.

## Configs

Current settings and saved configs live in `%AppData%\MultiVisuals\ReraVisual`. A file from the `configs` folder can
be handed to a friend. The log, `FoxVisuals.log`, is written to the game folder.

![Config manager](docs/configs.png)

## Building

Needs the .NET SDK, the XNA 4.0 redistributable (Terraria installs it) and your own `Terraria.exe`.

```powershell
.\tools\get-relogic.ps1 -GameDir "D:\Games\Terraria"
dotnet build -p:GameDir="D:\Games\Terraria"
```

Leave out the folder if the game is in the default Steam location. The result is `bin\ReraVisual.exe`.

## How it works

The window copies its own exe to a temporary folder and starts a thread in the game that asks the already running
.NET runtime to load it (`src/Injector.cs`). Inside, `src/Payload.cs` subscribes to the game's public draw and update
events. Removing the visuals unsubscribes them and puts back the cursor, lighting, sky and zoom. The loaded code
itself stays in memory until the game is closed, because .NET cannot unload it.

The menu is drawn with a small Direct3D 9 renderer of its own (`src/Rera`).

## Credits

- Icons: [Font Awesome 5 Free](https://fontawesome.com) Solid, SIL OFL 1.1.
- Terraria is a game by Re-Logic. This project is not affiliated with or endorsed by them, and ships none of the
  game's code. Screenshots show the game with the mod on.
