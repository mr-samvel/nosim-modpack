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
| Lens | In some clips, the top left corner shows the symbol of the selected target larger. In the view itself, it is too small to read. |
| Lower view | A camera at the targets. A red mark is a target that is alive. A green circle is a weapon in flight. |
| Bottom line | At the left: what the base game does. At the right: what the feature adds or changes. |

- Length: 15 to 35 seconds. No sound.
- Format: animated WebP, 1286 x 668, 15 pictures for each second. A GIF is four times larger and has fewer colors.

## 3. Wording

The clips inform. They do not advertise.

- State only facts that the viewer can see in the clip or read in a spec.
- Do not judge the base game or the mod. Do not use words such as "better", "correct" or "realistic".
- Do not give instructions to the viewer.
- If the result of the attack is the same in the two games, do not hide it.

## 4. Flight

The clips must look like real attack runs, as a player flies them.

- The aircraft uses the flight model of the game. The autopilot of the game moves the stick, so the turns, the g and the loss of speed are real.
- The pilot rolls in, dives, pulls out and turns away. With two targets, the pilot attacks one after the other.
- While a laser must stay on a target, the pilot flies around it.
- The pilot looks at the target when it is in view, and looks forward again and again. If the target is important for the feature, the pilot turns away only so far that it stays in view.
- The screens in the cockpit operate, with the target camera.
- The pilot does the same attack in the two games, unless a feature needs different work. Example: without a laser, the pilot can leave immediately.

## 5. Clips

| Clip | Base game | NOSim |
|---|---|---|
| `core-symbols` | One symbol shape for all enemy ground units. | The shape shows the type and the sensor. A number shows a group. Far units are small. |
| `core-structures` | Structures have the same symbol as other units. | Structures have wide symbols. A thick roof shows a hard structure. |
| `core-keys` | The pilot selects a target with the designator at the center of the view. | Four keys also select the next target: up, down, left or right. |
| `agm-68` | No lock is necessary. The datalink guides the missile to the target. | The seeker must lock the target before the launch. The datalink does not guide the missile. |
| `agm-48` | No lock is necessary. The datalink guides the missile to the target. | The laser of the aircraft guides the missile until HANDOFF. Then its seeker finds the target. |
| `agm-hidden` | A launch at a hidden target is possible. The datalink position is sufficient. | A launch at a hidden target is not possible. The seeker must see the target. |
| `agm-48-switch` | The missile keeps the target that was selected at the launch. | Before HANDOFF, the missile follows the laser to a new target. |
| `rockets-agr18` | The rockets fly straight. The HUD does not show the impact point. | The rockets fall with a spread. The HUD shows the impact point and the spread. |
| `rockets-agr24` | Without a target: the rockets fly straight. The HUD does not show the impact point. | Without a target: the rockets fall freely. The HUD shows the impact point. |
| `rockets-agr24` | With a target: one rocket launches each 0.1 seconds. | With a target: one rocket launches each 0.7 seconds. |
| `rockets-agr24` | New target: the rockets in flight lose the laser and drift from the first target. | New target: the rockets in flight follow the laser to it. |
| `bombs-dive` | The bomb steers to the impact point of the sight during the full fall. | The bomb falls without guidance. In the last 3 seconds, a seeker corrects 40 m or less. |
| `bombs-level` | One release time for all selected targets. The bombs steer to the targets. | One release time for each selected target. One bomb drops for each target. |
| `bombs-loft` | The HUD shows the time to the release. | The HUD shows the pull-up time and the climb angle for a loft. The release is automatic. |
| `bombs-glide` | The datalink gives the target position to the bomb during the flight. | The HUD shows how many targets are in reach. Each bomb gets one position at the drop. |
| `bombs-laser` | The GPO-500 steers to the selected target without a laser. | The GPO-500 falls without guidance. It follows a laser in the last 10 seconds. |
| `bombs-steer` | The HUD shows a line to the target and the time to the release. | If the course is wrong, the HUD shows the angle and the side of the turn. |
| `bombs-moving` | The bomb follows a target that moves. | The bomb glides to the position that the target had at the drop. |
| `bombs-submunitions` | The GBM-500LR opens 2.5 km from the target. | The GBM-500LR opens 1 km from the target. The circle shows the search area. |
| `bombs-nuclear` | The GPO-N steers to the target. | The GPO-N falls without guidance. The HUD shows if the aircraft is far enough away. |
| `bombs-teammate` | The GPO-500 steers to the selected target without a laser. | The GPO-500 can follow the laser of a teammate. A blue mark shows this target. |

A clip with more than one line has one part for each line.

These features have no clip: the sounds (a clip has no sound), the weaker CRAM and the AI pilots (one clip cannot show an average), the GPO-2P and the helicopter weapons.

## 6. Comparison of the pace

The goal of the mod is a slower and more realistic battle with fewer missiles in the air. The clips above show single features. These clips show the full work for the same task in the two games.
The top line also shows the time, the launches and the destroyed targets.

| Clip | Task | State |
|---|---|---|
| `pace-agm-48` | Destroy four vehicles with the AGM-48 | Recorded as the example |
| `pace-agm-68` | Destroy four tanks, two of them behind a hill | Plan |
| `pace-rockets` | Destroy a truck group and two tanks with rockets | Plan |
| `pace-bombs` | Destroy a hard shelter and a row of trucks with bombs | Plan |
| `pace-defense` | Attack a group with air defenses | Plan |
| `pace-battle` | AI pilots of the two sides fight for three minutes, from outside. The count is the missiles in the air. | Plan |

## 7. How to record

`record.ps1 -Clip bombs-level` starts the two hidden games and puts the pictures together. It needs Python with the package Pillow.
Do not fly at the same time. A new clip is one entry in `tools\Clips\Clip.cs`.
