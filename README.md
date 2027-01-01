<div align="center">

<img src="res/logo.png" alt="Rera Visual Logo" width="140" />

# Rera Visual

**Client-side visual mod for Terraria 1.4.6.2 — attach cleanly to the running game, customize your sky, winter effects, character, and visuals in a Liquid Glass menu, and detach without touching game files.**

[![English](https://img.shields.io/badge/lang-English-FF387C?style=flat-square)](README.md)
[![Українська](https://img.shields.io/badge/lang-%D0%A3%D0%BA%D1%80%D0%B0%D1%97%D0%BD%D1%81%D1%8C%D0%BA%D0%B0-1E1F26?style=flat-square)](README.uk.md)
[![Русский](https://img.shields.io/badge/lang-%D0%A0%D1%83%D1%81%D1%81%D0%BA%D0%B8%D0%B9-1E1F26?style=flat-square)](README.ru.md)

<p>
  <a href="https://github.com/MultiVisual/ReraVisual/releases/latest"><img src="https://img.shields.io/github/v/release/MultiVisual/ReraVisual?style=for-the-badge&color=FF387C&label=RELEASE" alt="Latest Release" /></a>
  <a href="https://github.com/MultiVisual/ReraVisual/releases"><img src="https://img.shields.io/github/downloads/MultiVisual/ReraVisual/total?style=for-the-badge&color=FFB03A&label=DOWNLOADS" alt="Downloads" /></a>
  <img src="https://img.shields.io/badge/License-All_Rights_Reserved-1E1F26?style=for-the-badge" alt="License" />
  <img src="https://img.shields.io/badge/Platform-Windows_10%2F11_(x86)-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
  <img src="https://img.shields.io/badge/Stack-C%23_%7C_.NET_4.8_%7C_D3D9-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="Tech Stack" />
  <a href="https://discord.gg/PhByFpv6pc"><img src="https://img.shields.io/badge/Discord-Join_Community-5865F2?style=for-the-badge&logo=discord&logoColor=white" alt="Discord" /></a>
</p>

**[Download](#download)** • **[Showcase](#showcase)** • **[Features](#features)** • **[Quick Start](#quick-start)** • **[Build](#build)** • **[Architecture](#architecture)** • **[Community](#community)**

</div>

---

<a id="download"></a>
## ⬇️ Download

<div align="center">

<a href="https://github.com/MultiVisual/ReraVisual/releases/latest">
  <img src="https://img.shields.io/badge/Download_Latest_Release-ReraVisual_v1.1.zip_(v1.1.0)-FF387C?style=for-the-badge&logo=github&logoColor=white" alt="Download Latest Release" />
</a>

</div>

<br />

| Artifact | Platform | Size | Requirements |
| :--- | :--- | :--- | :--- |
| **`ReraVisual_v1.1.zip`** | Windows 10 / 11 (x86 game process) | ~0.60 MB | Terraria 1.4.6.2 • .NET Framework 4.8 (pre-installed on Windows 10/11) |

> [!WARNING]
> **Fair-play notice:** Ore, treasure, box, and tracer highlights provide a gameplay advantage. Keep those features to **single-player** or private servers where everyone agrees to use them.

> [!IMPORTANT]
> `ReraVisual.exe` is not code-signed and attaches into the running `Terraria.exe` process, so SmartScreen or antivirus tools may warn. You can inspect the source and build it yourself with the .NET SDK.

---

<a id="showcase"></a>
## 🖼️ Showcase

<div align="center">
  <img src="docs/menu.png" alt="Rera Visual in-game menu" width="820" />
  <p><em>In-game Liquid Glass menu rendered with a custom Direct3D 9 backend</em></p>
</div>

| Launcher Window | Config Manager |
| :---: | :---: |
| <img src="docs/window.png" width="320" alt="Launcher window" /> | <img src="docs/configs.png" width="460" alt="Config manager" /> |

---

<a id="features"></a>
## ✨ Key Features

- **⚡ Clean Attach & Detach** — Loads into the running game with a single button click and cleanly unsubscribes all hooks when toggled off or closed. Zero game files modified.
- **💡 Visual Comfort** — Full brightness, custom zoom, background toggle, smooth cursor, and customizable crosshair.
- **🎯 Entity & Ore Tracking** — Boxes, names, health bars, and tracers for NPCs, players, items, and projectiles, plus ore & treasure highlighting with a **"nearby"** HUD panel.
- **🌌 Custom Sky Engine** — Replace the sky with custom sun, moon, stars, northern aurora, and clouds.
- **❄️ Winter Mode** — Falling snow, Santa hats, decorative garland, and snow caps on menu panels.
- **👤 Live Character Editor** — Tweak hair, clothes, and colors of an existing character directly in-game.
- **🎨 15 Liquid Glass Themes & Shareable Configs** — Save, load, rename, and share named config files across friends.

> [!TIP]
> The in-game UI and launcher are in **Russian**.

---

<a id="quick-start"></a>
## 🚀 Quick Start & Usage

1. Download **`ReraVisual_v1.1.zip`** from [Releases](https://github.com/MultiVisual/ReraVisual/releases/latest) and extract it anywhere.
2. Launch **Terraria 1.4.6.2** and wait on the main menu.
3. Run **`ReraVisual.exe`** and press the attach button.
4. Press **`Insert`** in-game to open or close the menu (rebindable inside the menu).

The window also has **Discord** and **GitHub** buttons. The first time the visuals are loaded on a PC, our Discord invite and GitHub profile open once in your browser; after that nothing opens by itself.

| Control | Action |
| :--- | :--- |
| **`Insert`** (rebindable) | Toggle the in-game Liquid Glass menu |
| **Launcher Button / Close** | Attach or cleanly detach visuals (restores cursor, lighting, sky, and zoom) |

<details>
<summary><b>📁 Configs & Log Locations</b></summary>

| Path | Contents |
| :--- | :--- |
| `%AppData%\MultiVisuals\ReraVisual` | Current settings |
| `%AppData%\MultiVisuals\ReraVisual\configs\` | Named config files you can share with friends |
| `<Terraria Folder>\FoxVisuals.log` | Runtime log file |

</details>

---

<a id="build"></a>
## 🛠️ Build from Source

Requires the **.NET SDK**, the **XNA 4.0 redistributable** (installed with Terraria), and your own copy of **`Terraria.exe`**.

```powershell
# Extract ReLogic.dll from your own Terraria.exe into refs\
.\tools\get-relogic.ps1 -GameDir "D:\Games\Terraria"

# Build ReraVisual.exe -> bin\ReraVisual.exe
dotnet build -p:GameDir="D:\Games\Terraria"
```

> [!TIP]
> If Terraria is installed in the default Steam directory (`C:\Program Files (x86)\Steam\steamapps\common\Terraria`), you can omit `-GameDir`.

---

<a id="architecture"></a>
## 🧠 Architecture

The WinForms launcher (`src/StartWindow.cs`) copies the executable to a temp folder and spawns a thread in `Terraria.exe` that loads it into the running CLR (`src/Injector.cs`). `src/Payload.cs` subscribes to the game's public draw and update events, and removes those subscriptions plus restores lighting, sky, cursor, and zoom on detach. The loaded assembly remains in memory until the game exits because .NET Framework cannot unload a loaded assembly from the default AppDomain.

The menu and overlays are powered by a lightweight custom **Direct3D 9** renderer inside `src/Rera/` (`Draw.cs`, `Glass.cs`, `Kit.cs`).

<details>
<summary><b>📂 Source Layout (<code>src/</code>)</b></summary>

| Files | Responsibility |
| :--- | :--- |
| `StartWindow.cs`, `Injector.cs` | Liquid Glass launcher window & CLR attach logic |
| `Payload.cs`, `Overlay.cs`, `Hud.cs` | Game event hooks, overlay drawing, HUD panels |
| `Menu.cs`, `Ui.cs`, `Rera/Draw.cs`, `Rera/Glass.cs`, `Rera/Kit.cs` | Custom D3D9 Liquid Glass UI renderer & widgets |
| `Config.cs`, `Configs.cs`, `Profiles.cs` | Settings persistence & named config manager |
| `Esp.cs`, `Character.cs`, `Sky.cs`, `Winter.cs`, `Fx.cs`, `Gfx.cs`, `Gen.cs` | Tracking, character editor, sky, winter effects, graphics |

</details>

---

<a id="community"></a>
## 🌐 Links & Community

<div align="center">

[![Discord](https://img.shields.io/badge/Discord-Multi_Visual-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/PhByFpv6pc)
[![MultiVisual Profile](https://img.shields.io/badge/MultiVisual-GitHub_Profile-181717?style=for-the-badge&logo=github)](https://github.com/MultiVisual)
[![Report Bug](https://img.shields.io/badge/Issues-Report_Bug-E60039?style=for-the-badge&logo=github)](https://github.com/MultiVisual/ReraVisual/issues/new)
[![Font Awesome](https://img.shields.io/badge/Icons-Font_Awesome_5_Free-528DD7?style=for-the-badge&logo=fontawesome&logoColor=white)](https://fontawesome.com)

</div>

---

<div align="center">
  <sub>Unofficial fan project — not affiliated with or endorsed by Re-Logic. Ships none of Terraria's code. Icons: Font Awesome 5 Free Solid (SIL OFL 1.1), Simple Icons (CC0).</sub>
</div>
