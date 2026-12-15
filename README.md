<p align="center">
  <img src="docs/assets/img/studio-logo.png" alt="Pixel Forge Studio" width="220">
</p>

<h1 align="center">Circuit Escape</h1>

<p align="center">
  <b>A 2D top-down electrical puzzle game made with Unity.</b><br>
  Guide maintenance robot C-07 through a dead substation, repair real circuits and reach the airlock before the battery runs out.
</p>

<p align="center">
  <a href="https://github.com/erkanrzgc/circuit-escape/releases/latest/download/CircuitEscape-Setup.exe"><b>Download for Windows</b></a> ·
  <a href="https://erkanrzgc.github.io/circuit-escape/"><b>Website</b></a> ·
  <a href="https://erkanrzgc.github.io/circuit-escape/#trailer"><b>Trailer</b></a> ·
  <a href="#getting-started">Getting started</a> ·
  <a href="#project-structure">Project structure</a> ·
  <a href="#team">Team</a>
</p>

<p align="center">
  <img alt="Unity 6000.0.84f1" src="https://img.shields.io/badge/Unity-6000.0.84f1-111d28?logo=unity">
  <img alt="Platform Windows x64" src="https://img.shields.io/badge/platform-Windows%20x64-31a694">
  <img alt="Language C#" src="https://img.shields.io/badge/language-C%23-ffb75d">
  <img alt="Course YAM415" src="https://img.shields.io/badge/course-YAM415%20Game%20Programming-6ff6dc">
</p>

## Trailer

<p align="center">
  <a href="https://erkanrzgc.github.io/circuit-escape/#trailer">
    <img src="docs/assets/img/story-trailer-preview.gif" alt="Circuit Escape story trailer preview. Click to watch the full trailer with sound." width="80%">
  </a><br>
  <sub>▶ <a href="https://erkanrzgc.github.io/circuit-escape/#trailer">Watch the story trailer with sound</a> · <a href="docs/assets/video/circuit-escape-story-trailer.mp4">download MP4</a></sub>
</p>

<p align="center">
  <a href="https://erkanrzgc.github.io/circuit-escape/#trailer">
    <img src="docs/assets/img/trailer-preview.gif" alt="Circuit Escape gameplay trailer preview." width="60%">
  </a><br>
  <sub>Gameplay trailer · <a href="docs/assets/video/circuit-escape-trailer.mp4">download MP4</a></sub>
</p>

<p align="center">
  <img src="docs/assets/img/wiring.jpg" alt="Charger wiring panel" width="49%">
  <img src="docs/assets/img/schematic.jpg" alt="Live circuit map" width="49%">
</p>

## About

At 02:17 the grid fails and every exit of the plant seals. The only unit still running is maintenance robot **C-07**. Each room is a small, solvable electrical fault: dock the power cart, isolate the supply, measure the return, swap a fuse, energise a relay, cut a damaged feeder. Every door and charger follows the circuit model, so the player wins by reading the wiring, not by guessing.

## Features

- **Training Facility.** An untimed 12-step tutorial that teaches every mechanic. C-07 can't fail here. A new profile starts here; press `Esc` and choose **Skip training** to jump straight to the shop and Chapter 01.
- **Eight chapters.** Each one has its own fault, layout and time limit, from an untimed intake room to a 35-second evacuation in the Main Airlock.
- **Real circuit logic.** Feed and return paths, isolators, fuses, relays, transfer feeders and live test floors are solved by a small network solver (`CircuitNetwork`).
- **Diagnostics.** The Tab schematic shows live, open and return conductors. Service panels give voltage and continuity readings.
- **Charger patch panel.** Four leads (A–D) with sockets that shuffle on every attempt. Wire them by mouse drag or by keyboard.
- **Battery and clock.** About 180 s of charge. Sprinting and pushing drain extra power. Lightning pads recharge C-07 and save a checkpoint.
- **Hazards.** Timed pulse grids from Chapter 04, and live floors that must be isolated without killing power to the exit.
- **Progression.** Three stars per chapter (clear, no hints, no failures), energy credits, hidden tokens and a seven-item upgrade station.
- **Original presentation.** All in-game sprites are drawn procedurally in code (`FacilityArt`). Three ambience themes, an 11-second intro cinematic and a walkable hub between chapters.

## Chapters

| No. | Chapter | Fault to clear | Parts | Time |
|---|---|---|---|---|
| 01 | Intake and Diagnostics | Dock the cart, isolate the supply, repair the open return | None | Untimed |
| 02 | Return Gallery | Trace the return conductor through junction J2 | Cable | 6:00 |
| 03 | Protection Bay | Cut the feed before reseating fuse F1 | Fuse | 5:00 |
| 04 | Interlock Lab | Energise the relay coil from its own control switch | Board | 5:00 |
| 05 | Twin Feed Hall | Two carts, two independent branches | Cable, fuse | 4:00 |
| 06 | Isolation Floor | Isolate the live floor and keep the exit powered | Cable, board | 4:00 |
| 07 | Transfer Station | Open the damaged feeder, close the alternate route | Fuse, board | 3:30 |
| 08 | Main Airlock | Restore both plants, then beat the evacuation alarm | All three | 3:00 |

## Controls

| Key | Action |
|---|---|
| `W` `A` `S` `D` / arrows | Move |
| `Shift` | Sprint |
| `E` | Interact, inspect a panel |
| `Tab` | Circuit map and parts |
| `H` | Hint (3 per chapter, 4 with the module) |
| `R` | Restart or recover from a checkpoint |
| `F` | Work light (upgrade) |
| `Esc` | Pause, leave a panel |
| Mouse | Menus and the charger patch panel |

## Getting started

**Play.** Download the latest Windows x64 release:

- [**CircuitEscape-Setup.exe**](https://github.com/erkanrzgc/circuit-escape/releases/latest/download/CircuitEscape-Setup.exe): installs for the current user (no admin rights), adds a Start menu entry and an optional desktop shortcut. Uninstall from Windows Settings.
- [**CircuitEscape-Windows-x64.zip**](https://github.com/erkanrzgc/circuit-escape/releases/latest/download/CircuitEscape-Windows-x64.zip): portable build. Unzip and run `Circuit Escape.exe`.

The files are not code-signed, so Windows SmartScreen may show "Windows protected your PC". Choose **More info**, then **Run anyway**. SHA-256 checksums are listed on the [releases page](https://github.com/erkanrzgc/circuit-escape/releases). On the project disc the same build is in `GameBuild/`. No internet connection is needed to play.

**Open the project.**

1. Install **Unity 6000.0.84f1** through Unity Hub.
2. Clone the repository and add the folder in Unity Hub.
3. Open `Assets/Scenes/CircuitEscape.unity` and press Play. The game builds its scene at runtime from `FacilityGame.StartGame`.

**Build from the command line** (Windows, PowerShell):

```powershell
$env:CIRCUIT_OUTPUT = 'Build/Presentation'
& 'C:\Program Files\Unity\Hub\Editor\6000.0.84f1\Editor\Unity.exe' -batchmode -nographics -quit `
  -projectPath "$PWD" -executeMethod CircuitEscapeBuild.BuildWindows -logFile build.log
```

**Package the installer** with [Inno Setup 6](https://jrsoftware.org/isinfo.php) after building to `Build/Presentation`. The script writes `CircuitEscape-Setup.exe` to `../tmp/release/`:

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" /DAppVersion=1.0.0 Installer\CircuitEscape.iss
```

**Run the automated verification** against the built player:

```powershell
& '.\Build\Presentation\Circuit Escape.exe' -screen-fullscreen 0 -screen-width 1280 -screen-height 720 `
  -facility-verify verify-1280 -logFile verify-1280.log
```

The run plays the training, solves all eight chapters through the real input and solver paths, checks saving, checkpoints, the wiring panel and the star ledger, and writes screenshots to `verify-1280/`. A passing log contains `FACILITY VERIFIED 1280x720` and `FACILITY RECOVERY VERIFIED`. The verification uses its own in-memory profile and never touches the player's save.

**Run the autoplay demo** used for the gameplay video:

```powershell
& '.\Build\Presentation\Circuit Escape.exe' -popupwindow -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 `
  -facility-demo demo-audio.wav -logFile demo.log
```

The demo plays the menu, the training, the shop, the intro and all eight chapters at a human pace, dragging each cable on the wiring panel. A corner label marks the footage as an autoplay run. It opens on an eight-second black frame, then writes the game's own audio from that moment to `demo-audio.wav`, so a screen recording can be lined up with the sound. Like the verification, it uses an in-memory profile and never writes the player's save.

## Project structure

```text
CircuitEscape/
├── Assets/
│   ├── Scenes/            CircuitEscape.unity (entry scene)
│   ├── Scripts/
│   │   ├── Core/          FacilityGame state machine, hub, intro story, training
│   │   ├── Circuit/       CircuitNetwork solver, FacilityPower wiring, sector layouts, charger station
│   │   ├── Gameplay/      battery and checkpoints, repair panel, patch lead mesh
│   │   ├── Economy/       EnergyWallet save file, rewards, upgrade shop
│   │   ├── Presentation/  view, HUD and menus, procedural art, robot, lighting
│   │   ├── Demo/          autoplay demo and in-game audio recorder for the gameplay video
│   │   └── Verification/  automated player verification and logic checks
│   ├── Editor/            CircuitEscapeBuild (Windows x64 build), audio generation script
│   └── Resources/         audio, Chakra Petch fonts (OFL), menu key art
├── Documentation/         report draft and figures
├── docs/                  promotional website (GitHub Pages)
├── Installer/             Inno Setup script for the Windows installer
├── Packages/
└── ProjectSettings/
```

`FacilityGame` is a `partial` class split by responsibility across `Core`, `Gameplay`, `Economy` and `Presentation`. The circuit model in `Circuit/` is plain C# with no scene dependencies, so it is checked by `CircuitNetworkChecks` and `FacilitySectorChecks`.

**Save data.** Progress is stored in a single JSON file at `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Circuit Escape\Progress.json`. Deleting it resets the campaign to the Training Facility. Audio levels are kept in PlayerPrefs.

## Credits

- **Fonts:** Chakra Petch, SIL Open Font License (`Assets/Resources/OFL.txt`).
- **Trailers:** the gameplay trailer is cut from footage of the Windows build. The story trailer uses illustrations and voice-over made with Higgsfield, an original synthesised score and gameplay shots from the build.
- **In-game sprites:** drawn procedurally by `FacilityArt.cs`.

## Team

**Pixel Forge Studio** · Group GX · YAM415 Game Programming · Istanbul Sabahattin Zaim University · Fall 2026

- Erkan RISNGITS
- Adrian CUERVO GARCIA
- Muhammet Arif ERGİN
