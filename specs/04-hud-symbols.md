# HUD: short texts

**Status:** Draft 2, 2026-12-31
**Read first:** [Core](core.md#4-hud) and [Bombs](bombs.md#4-hud) for the HUD of today. After an agreement, we move these rules into those specs.

## 1. Purpose

The bomb sight has too much text: long lines, two lines, and numbers that a symbol already shows. The missiles do not have this problem.
This is not the full HUD module. It changes only the parts that our modules added.

## 2. What stays

- The launch text, such as `LOCK`, `NO LOS` and `NO LASER`
- The missile status: weapon, target, guidance and time
- The large cross
- The names on the range scale
- All symbols, also the broken symbol for an old position

## 3. Rules

- **HUD-1:** The HUD shows one launch text at a time. It has three words or less, and one line.
- **HUD-2:** The launch text has no number if a symbol shows the same value. The escape from a nuclear bomb is the only text with a time.
- **HUD-3:** The large cross means that a press of the trigger does not launch the selected weapon at the selected target. This rule is the same for all weapons with a target. Until now, bombs did not have the cross.
- **HUD-4:** If the selected target is outside of the HUD, a line from the nose points to it, with the angle. With a bomb on the wrong course, the arrows replace this line.
- **HUD-5:** A selected friend has a small cross on its symbol.

## 4. Bombs

![Bombs](images/hud-1-bombs.png)

| Case | Text today | New text | What shows the other information |
|---|---|---|---|
| Wrong course | `STEER 14° RIGHT` | None | The arrows and the dashed line. New: the cross. |
| Too far, also for a loft | `6.3km TOO FAR` | `OUT OF RANGE` | The range scale. New: the cross. |
| Too far, but a press starts a loft | `2.1km TOO FAR`, `OR LOFT` | `LOFT` | The range scale |
| Loft, you hold the trigger | `LOFT 5s` | `LOFT` | The gate appears when you press |
| Loft, 2 seconds before the pull-up | `LOFT 2`, large | `LOFT` | The ring closes, with the tones |
| Loft, pull up | `PULL UP`, large, and `HOLD 3s` | `LOFT` | The arrows, the gate and the thick line |
| Level drop | `HOLD 8s` | `HOLD` | The thick line |
| Glide bomb in range | `IN RANGE 2` | `IN RANGE` | The circles around the targets |
| Nuclear bomb, escape | `2.1km`, `TOO CLOSE 12s` | `TOO CLOSE 12s` | The thick line |

`TOO LOW` does not change, and it has no cross, because the drop is still possible.
`NO LASER` replaces `HOLD` if no laser can be on the target. Before, it was a second line. It has no cross, because the drop is still possible.

## 5. Missiles and rockets

![Missiles and rockets](images/hud-2-missiles.png)

Only two symbols are new: the line to the target (HUD-4) and the cross on a friend (HUD-5).

## 6. Decisions

| Decision | Reason |
|---|---|
| We rejected a HUD with symbols only | The short texts are simple and informative, and real HUDs have them |
| We rejected small darts for the missile status | The text lines are realistic, as on the HUD of the F-16 and the F/A-18 |
| We rejected a cross that appears only after a press | The pilot must know before the press that a launch is not possible |