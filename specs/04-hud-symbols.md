# HUD: short texts

**Status:** Agreed, 2026-12-31, except the two questions in section 8.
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
- **HUD-2:** If symbols show the full information, there is no text. The launch text has no numbers.
- **HUD-3:** The large cross means that a press of the trigger does not launch the selected weapon at the selected target. This rule is the same for all weapons with a target. Until now, bombs did not have the cross.
- **HUD-4:** If the selected target is outside of the HUD, a line from the nose points to it, with the angle. With a bomb on the wrong course, the arrows replace this line.
- **HUD-5:** A selected friend has a small cross on its symbol.
- **HUD-6:** The launch text of all weapons has one fixed place: at the top, where the missiles have it today. No text moves with the sight. The distance to the impact point is not a launch text and stays at the sight.
- **HUD-7:** The loft gate stays below the launch text.
- **HUD-8:** A countdown is a separate number at the right, below the range scale, as on the F-16. It shows the time to a level drop. After the drop of a nuclear bomb, it shows the time to the explosion.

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
| Level drop, 10 seconds or less | `HOLD 8s` | `HOLD` | The countdown and the thick line. `HOLD` appears also before you press, because a press now gives a level drop. |
| Glide bomb in range | `IN RANGE 2` | `IN RANGE` | The circles around the targets |
| Nuclear bomb, escape | `2.1km`, `TOO CLOSE 12s` | `TOO CLOSE` or `SAFE` | The thick line and the countdown |

`TOO LOW` does not change, and it has no cross, because the drop is still possible.
If no laser can be on the target, `NO LASER` replaces `HOLD`, and the countdown stays. Before, it was a second line. It has no cross, because the drop is still possible.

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
| The countdown is at the right, not beside the word | It has the same place on the F-16. On the A-10, the time of a Maverick is also below the range scale. |

![Places of the texts](images/hud-3-places.png)

The [HUD description of an F-16 simulator model](https://github.com/NikolaiVChr/f16/wiki/HUD) gives this layout. It is not an official manual:

| Place | Contents |
|---|---|
| Left | `ARM`, the selected weapon, Mach number and G |
| Right | Height, distance to the target, and one time: to the release, and after that to the impact |
| Center | Only warnings, such as `WARN` and `FUEL` |
| Sight | Only symbols, no text |

## 7. Ideas from the A-10

The source is the [manual of the DCS A-10C II simulator](https://www.digitalcombatsimulator.com/upload/iblock/715/t05fb1h8itdhcvcf6fyi3h5944fvv4fx/DCS_A-10C_II_Flight_Manual_EN.pdf), pages 441 to 462.

![Ideas from the A-10](images/hud-4-a10.png)

We use these:

- **HUD-9: Staple for the minimum height.** In a dive, a staple comes down the fall line. It appears 5 seconds before the bomb becomes too low, and it is at the circle when the bomb is too low. Then the circle gets an X, and `TOO LOW` appears. The drop is still possible, but the bomb does not explode.
- **HUD-10: Distance on the range scale.** The number beside the arrow is the distance to the nearest target, in place of `TGT`. This applies to all weapons with the scale.
- **HUD-11: Flash at the impact.** At zero, the line of the munition flashes for 2 seconds. If a defense destroys the munition, the line goes away without a flash. Thus the pilot knows the difference.

We do not use these:

| A-10 | Reason |
|---|---|
| A bar in the reticle shows the range | The sight of the rockets has it. For bombs, the range scale and the circle show enough. |
| Lines are dashed if the impact point is outside of the HUD | We already have it |
| Without a selected target, the pilot can mark a point on the ground, pull up, and the computer drops on that point | This is a new way to drop, not only a symbol. It is an idea for the Bombs module. |

## 8. Questions

### More than one target on the range scale

Today, a bar shows the distance from the nearest to the farthest target. The pilot does not see where each target is. Proposal:

![Range scale with more than one target](images/hud-6-targets.png)

- **HUD-12:** The range scale has one mark for each selected target, in place of the bar. A filled mark is in reach, and an empty mark is not. If a target is in range but the bomb cannot turn to it, the mark is empty.
- **HUD-13:** Marks that would overlap become one, with the number of targets. A filled and an empty mark do not merge.
- **HUD-14:** Only the nearest target has its distance (HUD-10). After its bomb, a target goes off the scale.

This applies to all weapons of our modules that accept more than one target. With one target, there is one mark.

### Place of the countdown

On the A-10, the time to the release is beside the solution cue, and it moves down with it. Do we want this in place of HUD-8? The [animation](images/hud-5-countdown.webp) shows the two.

![Fixed and moving countdown](images/hud-5-countdown.png)

- **Fixed:** the number never covers a symbol. The pilot must look to the side.
- **Moving:** the pilot sees the number while they look at the line. It can cover the symbols of other targets near the line.

## 9. Flight checks

| Check | Rules |
|---|---|
| Fly beside a target with a bomb. The arrows and the cross show, without a text. On the correct course, they go away. | 2, 3 |
| Fly to a far target. There is no text until `HOLD`. Press the trigger early: `LOFT` and the gate appear, and the ring closes onto the marker. | 1, 2, 7 |
| Look at the text with a missile, a rocket and a bomb. It is always at the same place. | 6 |
| Select a target behind you. A line points to it with the angle. Turn to it, and the line goes away. | 4 |
| Select a friend. Its symbol has a cross. | 5 |
| Dive until the staple is at the circle. The circle gets an X, and `TOO LOW` appears. | 9 |
| Select a target with a missile and with a bomb. The scale shows the distance beside the arrow. | 10 |
| Let a missile hit, and let a defense shoot one down. Only the first line flashes. | 11 |
