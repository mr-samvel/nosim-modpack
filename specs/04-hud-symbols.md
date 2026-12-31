# HUD: short texts

**Status:** Draft 3, 2026-12-31. Only the question in section 7 is open.
**Read first:** [Core](core.md#4-hud) and [Bombs](bombs.md#4-hud) for the HUD of today. After an agreement, we move these rules into those specs.

## 1. Purpose

The bomb sight has too much text: long lines, two lines, and numbers that a symbol already shows. The texts also appear at five places, and some of them move and cover symbols.
This is not the full HUD module. It changes only the parts that our modules added.

## 2. What stays

- The launch text, such as `LOCK`, `NO LOS` and `NO LASER`
- The missile status: weapon, target, guidance and time
- The large cross
- The names on the range scale
- All symbols, also the broken symbol for an old position

## 3. Rules

- **HUD-1:** The HUD shows one launch text at a time. It has three words or less, and one line.
- **HUD-2:** If symbols show the full information, there is no text. Only two texts have a countdown: the level drop, and the escape from a nuclear bomb.
- **HUD-3:** The large cross means that a press of the trigger does not launch the selected weapon at the selected target. This rule is the same for all weapons with a target. Until now, bombs did not have the cross.
- **HUD-4:** If the selected target is outside of the HUD, a line from the nose points to it, with the angle. With a bomb on the wrong course, the arrows replace this line.
- **HUD-5:** A selected friend has a small cross on its symbol.
- **HUD-6:** The launch text of all weapons has one fixed place: at the top, where the missiles have it today. No text moves with the sight. The distance to the impact point is not a launch text and stays at the sight.
- **HUD-7:** The loft gate stays below the launch text.

## 4. Bombs

![Bombs](images/hud-1-bombs.png)

| Case | Text today | New text | What shows the other information |
|---|---|---|---|
| Wrong course | `STEER 14° RIGHT` | None | The arrows and the dashed line. New: the cross. |
| Too far, also for a loft | `6.3km TOO FAR` | None | The range scale. New: the cross. |
| Too far, but a press starts a loft | `2.1km TOO FAR`, `OR LOFT` | None | On the range scale, the target is between `LOFT` and `DROP` |
| Loft, you hold the trigger | `LOFT 5s` | `LOFT` | The gate appears when you press |
| Loft, 2 seconds before the pull-up | `LOFT 2`, large | `LOFT` | The ring closes fully onto the flight path marker, with the tones. Then you pull. |
| Loft, pull up | `PULL UP`, large, and `HOLD 3s` | `LOFT` | The arrows, the gate and the thick line |
| Level drop, 10 seconds or less | `HOLD 8s` | `HOLD 8s` | It appears also before you press, because a press now gives a level drop |
| Glide bomb in range | `IN RANGE 2` | `IN RANGE` | The circles around the targets |
| Nuclear bomb, escape | `2.1km`, `TOO CLOSE 12s` | `TOO CLOSE 12s` | The thick line |

`TOO LOW` does not change, and it has no cross, because the drop is still possible.
If no laser can be on the target, `NO LASER 8s` replaces `HOLD 8s`. Before, it was a second line. It has no cross, because the drop is still possible.

## 5. Missiles and rockets

![Missiles and rockets](images/hud-2-missiles.png)

Only two symbols are new: the line to the target (HUD-4) and the cross on a friend (HUD-5).

## 6. Decisions

| Decision | Reason |
|---|---|
| We rejected a HUD with symbols only | The short texts are simple and informative, and real HUDs have them |
| We rejected small darts for the missile status | The text lines are realistic, as on the HUD of the F-16 and the F/A-18 |
| We rejected a cross that appears only after a press | The pilot must know before the press that a launch is not possible |
| Bombs do not show `OUT OF RANGE` for a selected target | The range scale and the cross already show it |

## 7. Question

Where does the countdown of the level drop appear?

![Places of the texts](images/hud-3-places.png)

- **A (proposal):** beside the word, at the top. The pilot reads one place only.
- **B:** a separate number on the right, below the range scale, as on the F-16.

The [HUD description of an F-16 simulator model](https://github.com/NikolaiVChr/f16/wiki/HUD) gives this layout. It is not an official manual:

| Place | Contents |
|---|---|
| Left | `ARM`, the selected weapon, Mach number and G |
| Right | Height, distance to the target, and one time: to the release, and after that to the impact |
| Center | Only warnings, such as `WARN` and `FUEL` |
| Sight | Only symbols, no text |
