# QuickStart

A mod for *Hardspace: Shipbreaker* (needs BepInEx 5) that skips the startup logos, warning screens, employment application, onboarding cutscenes, and tutorials so you can jump straight into the Hab on a new save.

## What it does

- Skips the startup splash logos, epilepsy warning, and data collection screens straight to the Profile Selection screen.
- Replaces the multi-page employment application and onboarding sequence with a single Quick Start screen when clicking an empty save slot, letting you pick only the important options: **Save Name**, **Camera Orientation (Y-Axis)**, **Cutter Voice** (with live preview), and **Oxygen Drain** (for Open Shift).
- Remembers your last-used save name, orientation, and voice and pre-fills them next time so you can immediately launch straight into the Hab.
- Automatically skips the tutorials (starting at Rank 3 with the Job Board and starter tools unlocked) and loads directly into the Hab.

## Configuration

Your last-used choices are automatically saved to `BepInEx/config/dcragusa.quickstart.cfg` when starting a new save, or you can edit them manually:

- `DefaultSaveName` (default: `""`) — Pre-filled save/cutter name in the Quick Start screen.
- `InvertYAxis` (default: `false`) — Pre-selected Y-axis orientation (`false` = Standard, `true` = Inverted).
- `VoiceIndex` (default: `0`) — Pre-selected 0-based cutter voice index.

## Installation

- Install BepInEx for Hardspace: Shipbreaker if you haven't already.
- Get QuickStart from [Nexus Mods](https://www.nexusmods.com/hardspaceshipbreaker/mods/50) or the [Releases](https://github.com/dcragusa/QuickStart/releases) page.
- Drop `QuickStart.dll` into `BepInEx/plugins/` in your game directory.
- Launch the game.
