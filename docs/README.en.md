<div align="center">

# HonorConfirm

**A Red Dead Redemption 2 mod that asks before your honor changes.**

Good honor counts 2×, bad honor only 0.5×, and you can accept or reject every change.

[Download](https://github.com/NixxyHorwitz/HonorConfirm/releases) · [Install](#install) · [Controls](#controls) · [Settings](#settings) · [Troubleshooting](#troubleshooting) · [Bahasa Indonesia](../README.md)

<img src="ask-good.png" width="640" alt="The question card: accept +10 honor?">

<sub>Simulated from the mod's own card code, not a game screenshot. The fonts are look-alikes.</sub>

</div>

## Features

- **Honor multipliers:** 2× good and 0.5× bad, both adjustable.
- **A question for every change.** Honor is only written once you accept or time runs out.
- **RDR2 look.** The card, honor meter, button prompts, fonts and sounds all use assets already in the game.
- **Preview on the meter** of where your honor would end up.
- **A queue** for events in quick succession, each with its full time.
- **Save-safe.** Honor from a freshly loaded save is never multiplied, and the game's own limits still apply.
- **Keyboard and controller.**

The on-screen text is currently **Indonesian only**: *Terima* means accept and *Tolak* means reject.

## Versions

| Version | Status |
|---|---|
| [v2.0.0-beta.1](https://github.com/NixxyHorwitz/HonorConfirm/releases/tag/v2.0.0-beta.1) | Beta. Passes its logic tests but **hasn't been tried in the game yet** |
| [v1.0.0](https://github.com/NixxyHorwitz/HonorConfirm/releases/tag/v1.0.0) | Stable, played on 1.0.1491.50. Plain box UI, `F5`/`F6`, 3 seconds. `F6` clashes with Photo Mode, so change `RejectKey` |

This page describes v2.

## Requirements

- Red Dead Redemption 2 for PC, build **1.0.1491.50**, **Story Mode**. Don't enter Red Dead Online with the mod installed.
- [ScriptHookRDR2](http://www.dev-c.com/rdr2/scripthookrdr2/) by Alexander Blade.
- [ScriptHookRDR2DotNet-V2](https://github.com/Halen84/ScriptHookRDR2DotNet-V2/releases) **2.2.0**.
- [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) or later.

## Install

1. Install both script hooks into the folder that contains `RDR2.exe`.
2. Download the `.zip` from the [releases page](https://github.com/NixxyHorwitz/HonorConfirm/releases).
3. Extract it into the same folder, so `HonorConfirm.dll` and `HonorConfirm.ini` end up in `scripts\`.
4. Start the game and load a Story Mode save.

To uninstall, delete the `HonorConfirm.*` files from `scripts`.

## Controls

| Action | Keyboard | Controller |
|---|---|---|
| Accept | Tap <kbd>V</kbd> | Tap View (Back) |
| Reject | Hold <kbd>V</kbd> | Hold View (Back) |
| Do nothing | Accepted after 5 seconds | Same |

The countdown pauses while a button is held. This is the camera button; it doesn't change the view while a question is up.

v2.0.0-beta.1 still uses the right arrow or D-pad right to accept and left to reject, both held.

## Settings

Edit `scripts\HonorConfirm.ini`, then restart the game or press <kbd>Insert</kbd> in game.

| Name | Default | Meaning |
|---|---|---|
| `GoodMultiplier` | `2.0` | Good honor multiplier, 0–100 |
| `BadMultiplier` | `0.5` | Bad honor multiplier, 0–100 |
| `ConfirmSeconds` | `5` | Time to answer in seconds, 0.5–60 |
| `OnTimeout` | `Accept` | When time runs out: `Accept` or `Reject` |
| `AcceptKey` / `RejectKey` | `V` / `V` | Keyboard only: `V`, `Right`, `Left`, `Up`, `Down`, `PageUp`, `PageDown`, `Enter` or `Delete`. The same key for both means tap to accept, hold to reject; with two keys, both are held |
| `HoldSeconds` | `0.4` | How long to hold, 0.3–3 seconds |
| `Controller` | `1` | `0` turns controller answers off |
| `Sounds` | `1` | Sound effects |
| `GameFonts` | `1` | RDR2's own fonts |
| `HandleOtherMods` | `1` | Also hold honor written by other mods |
| `AllowOtherGameVersion` | `0` | Run on other game builds. Risky: honor may be stored elsewhere, and writing there can damage a save |

## Troubleshooting

- **The card never appears.** Check `scripts\HonorConfirm.log`. No file means the mod wasn't loaded, so check both script hooks. "Mod dimatikan" means your game build isn't supported.
- **`<FONT ...>` shows on screen.** Set `GameFonts=0`.
- **The game's own "+" or "−" appears before you answer.** That is RDR2's built-in notification. Your honor is still held.
- **You quit or load while a question is up.** The unanswered change is dropped.

Otherwise, [open an issue](https://github.com/NixxyHorwitz/HonorConfirm/issues/new/choose) and include `HonorConfirm.log`.

## Build

No Visual Studio needed, only the C# compiler that ships with Windows.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -GameDir "D:\Games\Red Dead Redemption 2"
```

Use `-TestsOnly` to run the logic tests without the game.

## License

The code is [MIT](../LICENSE). This is a fan-made mod, not affiliated with Rockstar Games or Take-Two Interactive. The mod package contains no game files. The sample images in this folder show game textures and are not covered by the MIT license.
