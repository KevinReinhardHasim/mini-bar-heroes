# Mini Bar Heroes

An idle auto-battler that lives **on top of your Windows desktop**: a borderless, always-on-top, per-pixel transparent strip sitting right above the taskbar, where a party of pixel heroes fights waves of enemies and bosses while you keep working.

Built in **Unity 6 (6000.3.20f1)** with C# as my undergraduate thesis project (Skripsi).

![Arena strip](docs/arena.png)

*The arena strip. In the Windows build the sky is transparent, so the desktop shows through behind the heroes.*

## Highlights

- **Desktop overlay window.** Per-pixel transparency through DWM composition, click-through decided per pixel under the cursor (`WS_EX_TRANSPARENT`), draggable strip with a persisted position. See `Assets/Scripts/MiniBarHeroes/Platform/TaskbarOverlay.cs`.
- **Game systems.** Three hero classes, Portal stages at three difficulties, seal stones, 7-slot equipment, 6-gem decoration, Cube crafting, pets, loot tables, and a save system.
- **Data-driven balance.** Every balance constant in code cites the thesis table it comes from (`Core/GameConfig.cs`, `Core/GameDatabase.cs`, `Battle/DamageMath.cs`).
- **Editor tooling.** A scene builder writes the whole object tree into the scene, and a batchmode validator checks it headlessly (`Assets/Editor/`).
- **Code size.** About 13.5k lines of C# across Core, Battle, Presentation, Platform, and UI layers.

| Hero and Status | Hero and Portal |
|---|---|
| ![Hero and Status windows](docs/menu-status.png) | ![Hero and Portal windows](docs/menu-portal.png) |

## Project layout

```
Assets/Scripts/MiniBarHeroes/
  Core/          game state, config, database, loot, save, localization
  Battle/        units, damage math, projectiles, battle manager
  Presentation/  arena view, audio, procedural sprites
  Platform/      Windows overlay window, startup registry, input
  UI/            screens (Hero, Status, Portal, Cube, Settings) and UI kit
Assets/Editor/   scene builder and validator
```

## Running

1. Open the project in Unity 6000.3.20f1.
2. Open `Assets/Scenes/MiniBarHeroes.unity`.
3. Set the Game view to 1220 x 780 and press Play.

A Windows build runs as the transparent overlay. The full implementation guide (in Indonesian) is in [PANDUAN_MINI_BAR_HEROES.md](PANDUAN_MINI_BAR_HEROES.md).

## Author

Kevin Reinhard Hasim · [GitHub](https://github.com/KevinReinhardHasim) · [LinkedIn](https://www.linkedin.com/in/kevinreinhardmhasim/) · [itch.io](https://kevinreinhardhasim.itch.io)
