# HUD: symbols, not text

**Status:** Draft, 2026-12-31
**Read first:** [Core](core.md#4-hud), [Bombs](bombs.md#4-hud), [Rockets](rockets.md#4-hud) and [AGM](agm.md#4-hud) for the HUD of today. After an agreement, we move these rules into those specs.

## 1. Purpose

Our modules add too much text. A pilot in an attack has no time to read. Real HUDs give the same information with lines, marks and motion.
This is not the full HUD module. It changes only the parts that our modules added.

## 2. Rules

- **HUD-1:** A symbol gives the state. Only numbers, unit types and weapon names are text.
- **HUD-2:** One item of information appears in one place only.
- **HUD-3:** The state of a target is on its symbol, because the pilot looks there.
- **HUD-4:** A symbol appears only while the pilot can use it.
- **HUD-5:** If the pilot presses the trigger and a launch is not possible, the cause flashes. Thus the HUD still shows the reason.

## 3. Bombs

![Bombs](images/hud-1-bombs.png)

| Text today | Replacement |
|---|---|
| `STEER`, angle, side, three arrows | The dashed line at the side. If it is outside of the HUD, one arrow at the edge. |
| `TOO FAR`, `OR LOFT` | The arrow on the range scale. A thin open gate above means that a press now starts a loft. |
| `HOLD` and the time | The thick line, which becomes shorter. At the drop, the flight path marker flashes. |
| `LOFT`, `PULL UP`, `30°` | The gate becomes solid, the ring closes, then the arrows |
| `TOO LOW` | A crossed circle in the warning color |
| `IN RANGE`, `OUT OF RANGE` | The circles around the targets, and the range scale |
| `DROP`, `LOFT`, `MAX`, `MIN`, `TGT` on the scale | A straight mark for a level drop and an angled mark for a loft |
| `SAFE`, `TOO CLOSE` | A cross while you are too near. The number is the time to the explosion. |

## 4. Missiles and rockets

![Missiles and rockets](images/hud-2-missiles.png)

| Text today | Replacement |
|---|---|
| `LOCKING`, `LOCK`, `SHOOT` | The circle in the square turns, then it is complete |
| `NO LOS`, `DATALINK ONLY` | The symbol of the target is a circle, not a square |
| `OLD POSITION` | The symbol of the target is broken |
| `OUT OF RANGE`, `TOO CLOSE` | The arrow is outside of the range scale |
| `OUT OF ARC` | A line from the nose to the target, with the angle |
| `NO LASER` | The mark of the laser is empty and broken |
| `TOO FAST`, `FRIENDLY` | A cross on the symbol of the target |
| `NO TARGET` | Nothing |
| The large permanent cross | It appears only for a moment, when a launch is refused |
| Missile status: weapon, target, word, time | A small dart and the seconds. Open: it needs your laser. Filled: it flies alone. Broken: no guidance. |

## 5. Questions

1. Is a dart with seconds sufficient for a missile in flight, or do you also want the type of its target?
2. The words teach a new player what a symbol means. Do we add a setting that shows them, off by default?