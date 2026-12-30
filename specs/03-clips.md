# Clips

**Status:** Draft, 2026-12-30
**Read first:** [Vision](00-vision.md) for the rule: we record a module only when it is finished.

## 1. Purpose

A clip shows one feature of the mod in some seconds. The original game is at the left and the mod is at the right.
The battle, the aircraft and the start are the same. The pilot follows the sight of each game.

## 2. Picture

| Part | Content |
|---|---|
| Top line | The name of the game, and a lamp that is on while the pilot holds the trigger |
| Upper view | The view of the pilot with the HUD |
| Lower view | A camera at the targets. A red mark is a target that is alive. A green circle is a weapon in flight. |
| Bottom line | One sentence that tells what to look at |

- Length: 10 to 25 seconds. No sound.
- Format: animated WebP, 1286 x 668, 15 pictures for each second. A GIF is four times larger and has fewer colors.

## 3. Clips

| Module | Clip | It shows |
|---|---|---|
| Core | `core-symbols` | The symbols of the HUD in a battle with many units |
| AGM | `agm-68` | Launch range, `LOCK`, one missile for each press, then the pilot leaves |
| AGM | `agm-48` | The laser until `HANDOFF`, then the missile finds the target |
| Rockets | `rockets-agr18` | The impact sight and the area effect against a truck group |
| Rockets | `rockets-agr24` | Precise rockets that follow the laser |
| Bombs | `bombs-dive` | The sight in a dive |
| Bombs | `bombs-level` | One bomb for each selected target. **Recorded as the example.** |
| Bombs | `bombs-loft` | A target that is too far, and the loft cues |
| Bombs | `bombs-glide` | The reach of the glide bombs, and one bomb for each target |
| Bombs | `bombs-laser` | A laser-guided bomb and a hard shelter |

## 4. How to record

`record.ps1 -Clip bombs-level` starts the two hidden games and puts the pictures together. It needs Python with the package Pillow.
Do not fly at the same time. A new clip is one entry in `tools\Clips\Clip.cs`.
