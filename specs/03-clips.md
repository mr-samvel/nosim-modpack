# Clips

**Status:** Draft, 2026-12-30
**Read first:** [Vision](00-vision.md) for the rule: we record a module only when it is finished.

## 1. Purpose

A clip shows one feature of the mod in some seconds. The base game is at the left and the mod is at the right.
The battle, the aircraft and the start are the same. The pilot follows the sight of each game.

## 2. Picture

| Part | Content |
|---|---|
| Top line | `Base game` or `NOSim`, and a lamp that is on while the pilot holds the trigger. `speed x4` shows a part that plays faster. |
| Upper view | The view of the pilot with the HUD |
| Lower view | A camera at the targets. A red mark is a target that is alive. A green circle is a weapon in flight. |
| Bottom line | At the left: what the base game does. At the right: what the feature adds or changes. |

- Length: 15 to 30 seconds. No sound.
- Format: animated WebP, 1286 x 668, 15 pictures for each second. A GIF is four times larger and has fewer colors.

## 3. Wording

The clips inform. They do not advertise.

- State only facts that the viewer can see in the clip or read in a spec.
- Do not judge the base game or the mod. Do not use words such as "better", "correct" or "realistic".
- Do not give instructions to the viewer.
- If the result of the attack is the same in the two games, do not hide it.

## 4. Clips

| Clip | Base game | NOSim |
|---|---|---|
| `core-symbols` | One symbol shape for all enemy ground units. | The shape shows the type and the sensor. A number shows a group. Far units are small. |
| `agm-68` | No lock. A held trigger launches more missiles. The datalink guides them to the target. | The seeker must lock the target first. One press launches one missile. No datalink guidance. |
| `agm-48` | No lock. A held trigger launches more missiles. The datalink guides them to the target. | The laser of the aircraft guides the missile until HANDOFF. Then its seeker finds the target. |
| `rockets-agr18` | The rockets fly straight. The HUD does not show the impact point. | The rockets fall with a spread. The HUD shows the impact point and the spread. |
| `rockets-agr24` | While the trigger is held, one rocket launches each 0.1 seconds. | While the trigger is held, one rocket launches each 0.7 seconds. |
| `bombs-dive` | The bomb steers to the impact point of the sight during the full fall. | The bomb falls without guidance. In the last 3 seconds, a seeker corrects 40 m or less. |
| `bombs-level` | One release time for all selected targets. The bombs steer to the targets. | One release time for each selected target. One bomb drops for each target. |
| `bombs-loft` | The HUD shows the time to the release. | The HUD shows the pull-up time and the climb angle for a loft. The release is automatic. |
| `bombs-glide` | The datalink gives the target position to the bomb during the flight. | The HUD shows how many targets are in reach. Each bomb gets one position at the drop. |
| `bombs-laser` | The GPO-500 steers to the selected target without a laser. | The GPO-500 falls without guidance. It follows a laser in the last 10 seconds. |

## 5. How to record

`record.ps1 -Clip bombs-level` starts the two hidden games and puts the pictures together. It needs Python with the package Pillow.
Do not fly at the same time. A new clip is one entry in `tools\Clips\Clip.cs`.
