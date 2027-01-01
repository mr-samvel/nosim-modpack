# AGM

**Status:** Agreed, 2026-12-28
**Read first:** [Core](core.md) for the lock, the trigger, the laser and the HUD. [Game notes](01-game-notes.md#4-guidance) for the original guidance.

## 1. Purpose

This module gives a different job to each air-to-ground missile. The [vision](00-vision.md#5-weapon-roles) gives the roles.

In the original game, these missiles need no lock, and the datalink guides them to the target. This module removes these two functions.

We do not change:

- the maximum launch range
- the warhead, the motor and the flight path of the missiles
- the quantity of missiles that an aircraft can carry
- the AT-145 when a ground unit launches it
- the Eyeball Mk.II, which is an AGM-48 with a camera

## 2. In the cockpit

### AGM-68: launch and leave

1. You select a tank 18 km away. The HUD shows `NO RANGE`.
2. At 15 km the seeker sees the tank. The HUD shows `LOCKING`, then `SHOOT`.
3. You hold the trigger for a moment. The missile launches, and the status shows `SEEKER`.
4. You turn away, or you select the next target.

### AGM-48: lase, then leave

1. You select an armored vehicle. At 15 km your laser starts to lase it.
2. At 10 km the HUD shows `SHOOT`. You launch, and the status shows `LASER 7s`.
3. For 7 seconds, you keep line of sight to the target.
4. You hear a tone, and the status shows `HANDOFF`. The missile does not need you.
5. You select the next target. The laser moves to it, and the first missile continues alone.

## 3. Rules

### Seeker lock

This lock is for the AGM-68, the ATP-1 and the AT-145. The AGM-48 can also use it at short range.

- **AGM-1:** The seeker gets a lock when all these conditions are satisfied:
  - The seeker has line of sight to the target.
  - The target is in the seeker range.
  - The target is in the lock angle.
  - The target is slower than the maximum target speed.
- **AGM-2:** The seeker range is smaller for small targets. It is the visibility of the target × 3, between the minimum and the maximum in section 6.
- **AGM-3:** The datalink cannot give a lock. The seeker must see the target. Then the target has the state *own sensor*.

### Laser lock

This lock is for the AGM-48 only.

- **AGM-4:** The AGM-48 gets a lock when a laser is on the target. The target must also be in the launch range and in the lock angle.
- **AGM-5:** The laser of your aircraft or of a teammate can give this lock.
- **AGM-6:** If a seeker lock is possible, the AGM-48 does not need a laser. A change between the two locks does not start the lock time again.

### After the launch

- **AGM-7:** The datalink does not guide these missiles.
- **AGM-8:** The lock stays after a launch. Thus you can launch more missiles at the same target immediately, with one press for each missile.
- **AGM-9:** In the seeker phase, the missile follows only its own target. Your laser and your selection have no effect. All missiles that you launch with a seeker lock start in this phase.
- **AGM-10:** If the seeker cannot see its target, the missile flies to the expected position. If the seeker sees the target again near that position, the missile follows it again.

### Laser phase of the AGM-48

- **AGM-11:** The missile follows the laser, as in [CORE-12 to CORE-14](core.md#laser). If the lased target is not in the laser view angle of the missile, the missile has no laser guidance.
- **AGM-12:** The handoff starts the seeker phase. It occurs when the lased target, or the last lased point, is in the seeker range. It does not need a laser.
- **AGM-13:** At the handoff, the seeker selects the first of these targets that it sees:
  1. The target that the laser is on.
  2. The previous lased target, if it is still near the last lased point.
  3. The enemy ground unit or ship that is nearest to the last lased point, in the search distance.
- **AGM-14:** If the seeker sees no target, the missile flies to the last lased point. It continues to look for a target.

## 4. HUD

This module adds these launch texts:

| Text | Cause |
|---|---|
| `NO LASER` | AGM-48: no laser is on the target, and the target is too far for a seeker lock. Normal color. |
| `TOO FAST` | The target is faster than the maximum target speed |

The [lock symbol](core.md#lock-symbol) is a diamond for a seeker lock and a circle for a laser lock. The circle of the AGM-48 becomes a diamond when its own seeker can see the target. The pilot then knows that the laser is not necessary. In the laser phase, the target has the dot.

These are the guidance words in the missile status:

| Word | Meaning | Work for the pilot |
|---|---|---|
| `LASER` | The missile follows the laser. The time is the time to the handoff. | Keep line of sight to the target |
| `NO LASER` | The missile flies to the last lased point. Warning color. | Lase the target again, or accept that the missile can select a different target |
| `HANDOFF` | The seeker phase started. This is information only. It shows for 2 seconds, with a tone. | None |
| `SEEKER` | The seeker sees its target | None |
| `SEARCH` | The seeker does not see a target. Warning color. | None |

## 5. AI

- **AGM-15:** An AI pilot without a laser launches the AGM-48 with a seeker lock, or with the laser of a teammate.
- **AGM-16:** An AI pilot goes to the next target only when all its AGM-48 missiles completed the handoff.

## 6. Numbers

| Value | AGM-68 | AGM-48, laser | AGM-48, seeker | ATP-1 | AT-145 |
|---|---|---|---|---|---|
| Maximum launch range | 15 km | 10 km | 6.7 km | 8 km | 4 km |
| Minimum launch range | 0.5 km | 0.5 km | 0.5 km | 0.5 km | 0.5 km |
| Lock time, random | 0.4 to 1 s | 0 s | 0.4 to 1 s | 0.4 to 1 s | 0.4 to 1 s |
| Hold time | 0.3 s | 0.3 s | 0.3 s | 0.3 s | 0.3 s |

- All these missiles need a lock, accept one target and use the *single* trigger mode.
- The maximum launch ranges are the values that the original game shows in its menus.
- The seeker range of the AGM-48 is 2/3 of its maximum launch range.
- For a seeker lock, the maximum launch range is also the maximum seeker range.
- The hold time only gives a better feel to the launch. It is not a delay for balance.

| Common value | Default | Reason |
|---|---|---|
| Minimum seeker range | 3 km | Emplacements and infantry bunkers have a very small visibility |
| Lock angle | 30° from the nose | The launch angle of AI pilots in the original game |
| Maximum target speed | 180 km/h | The limit of AI pilots in the original game. It permits attacks on slow helicopters. |
| Laser view angle | 45° from the nose of the missile | The missile can follow a target change, but it cannot turn back |
| Previous target distance | 100 m from the last lased point | A target that moved farther is not where the missile looks |
| Search distance | 500 m from the last lased point | The missile must not attack a different group of units |

We calculated these flight times for an AGM-48 launched at 10 km. We did not do tests in flight.

| Launch | Handoff | Impact |
|---|---|---|
| Aircraft, 720 km/h at 2 km altitude | 7 s | 23 s |
| Helicopter, 180 km/h at 100 m altitude | 10 s | 32 s |

## 7. Technical approach

- **Datalink:** we set the `useDatalink` switch to off for these missiles, only when an aircraft launches them.
- **Laser phase:** while the AGM-48 follows a laser, we replace the target check of its seeker. The flight path code does not change.
- **Minimum range:** we change the range data of the weapon.

| Risk | Action |
|---|---|
| The game ignores a missile that has no target: the AI launches again, and the air defenses do not attack it | In the laser phase, the missile keeps its target in the game data, also without a laser |
| AI pilots fly to the target but do not get a lock | We examine this in the flight checks. If necessary, we adjust the AI. |
| The air defenses stop too many missiles, because there are fewer missiles in flight | The [weapon tests](02-weapon-tests.md) show that one CRAM stops most of them. We do not change this before all munitions have results. Then we prefer to decrease the fire of the defenses, not to make the missiles stronger. |

## 8. Flight checks

| Check | Rules |
|---|---|
| Launch an AGM-68 at a tank from 15 km, then fly behind a hill. The missile hits the tank. | 1, 7, 9 |
| Select a datalink target behind a hill. There is no lock. | 3 |
| Compare the lock distance for a tank and for an emplacement. The emplacement needs a shorter distance. | 2 |
| Launch three AGM-68 missiles at one target. A new lock is not necessary. | 8 |
| Launch an AGM-48 at 10 km and lase until the handoff. Then turn away. The missile hits the target. | 4, 12, 13 |
| Launch an AGM-48 at 10 km at one vehicle in a group, then hide immediately. The missile attacks this vehicle or the nearest one. | 12, 13 |
| Do the same with one vehicle that is alone and moves fast. | 13, 14 |
| Launch two AGM-48 missiles, then select a different target before the handoff. The two missiles go to it. | 11 |
| Select a different target after the handoff. The missile stays on its target. | 9 |
| Launch an AGM-48 without a laser at 6 km, and with the laser of a teammate at 10 km. | 5, 6 |
| Let terrain hide the target after an AGM-68 launch. The status shows `SEARCH`. | 10 |
| Watch AI aircraft attack with each missile. | 15, 16 |
| Launch one, two and four missiles at a target that a CRAM protects. Record how many hit. | 8 |

## 9. Decisions and questions

| Decision | Reason |
|---|---|
| The AGM-48 uses a laser first, then its own seeker | It is between the AGM-68 and the guided rocket. The JAGM and the Brimstone operate in a similar way. |
| The AGM-48 goes to the seeker phase also without a laser | The penalty for a lost laser is the risk of a different target, not a lost missile |
| The AT-145 has the same rules as the ATP-1 | It is a first solution. We can change it after the flight checks. |
| We rejected seeker locks through the datalink | These missiles have no satellite navigation. They have only the seeker. |
| The seeker lock time is random | With a fixed time, the pilot can press the trigger without a look at the HUD |
| We rejected long lock times and hold times | They make the launch slow, but they give no work to the pilot |
| These missiles do not become more difficult to intercept | AGM-8 keeps a salvo at one target possible. The [vision](00-vision.md#weapons-against-air-defenses) gives each weapon type its own job against air defenses. |
| Small targets have a shorter seeker range (AGM-2) | The seeker must see the target. Armored vehicles, trucks and tanks use the full range. |

There are no open questions.