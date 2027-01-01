# Air-to-air

**Status:** Agreed, 2027-01-01
**Read first:** [Core](core.md) for the lock, the trigger and the HUD. [Game notes](01-game-notes.md#4-guidance) for the original guidance. [Weapon tests](02-weapon-tests.md#air-to-air-missiles-2026-12-29) for the results of the original missiles.

## 1. Purpose

This module gives work and decisions to the pilot in an air battle: find the target, get a lock, support the missile, defend, and attack again.

The problems of the original game:

- A radar missile needs no radar. The datalink gives the target and guides the missile.
- An infrared missile gets no lock if the target is hidden or unknown, and the HUD does not tell the pilot.
- Flares stop infrared missiles almost always. The target does not have to turn or to decrease its engine power.
- AI pilots launch at up to 16 targets at the same time. After the launch, they continue to fly to the enemy.

| Missile | Real weapon | Job |
|---|---|---|
| AAM-36 | Meteor | Long range. It has engine power almost until the impact, and a friend can support it. |
| AAM-29 | AIM-120 AMRAAM | Medium range. The best missile against a pilot who defends. |
| MMR-S3 | MICA IR | Medium range without a radar warning for the target |
| IRM-S2 | AIM-9X | Short range, in a turning fight |
| IRM-S1 | Light infrared missile, such as the Stinger | Defense for helicopters |

We do not change:

- the engine and the warhead of the missiles. We change the drag of one missile, the AAM-29 ([section 6](#range-and-speed)).
- the quantity of missiles that an aircraft can carry
- the flight models, and the strength of the radars and jammers
- missiles that ground units and ships launch

## 2. In the cockpit

### Radar missile

1. The datalink shows an FS-20 at 24 km. It is difficult to see for a radar, so you have no lock. The HUD shows `NO RADAR`.
2. At 18 km your radar sees it. The HUD shows `IN RANGE`. You can launch, but the target can still escape.
3. You decide to wait. At 11 km the HUD shows `SHOOT`, and you launch.
4. You turn to the side and go down, but you keep the target in the view of your radar. The status shows `RADAR 4s`.
5. You hear the handoff. The radar of the missile sees the target. You turn away from the enemy.

### Infrared missile

1. An FS-12 flies to you with low engine power. Your IRM-S2 sees it only at 4 km.
2. You turn behind it and look at it. The circle of the seeker follows your eyes. The engine is hot, and you hear the growl of the lock immediately.
3. You launch and leave. The target uses flares, but it does not turn. The seeker finds it again.

## 3. Rules

These rules apply to missiles that an aircraft launches.

### Radar lock

This lock is for the AAM-29 and the AAM-36. "Seeker" is here the small radar in the nose of the missile.

- **AIR-1:** The missile needs a lock from the radar of your aircraft. The datalink cannot give it.
- **AIR-2:** The radar gives a lock when it sees the target: the radar is on, the target is in its view, there is line of sight, and the signal is strong enough. We use the signal of the original game. Thus the lock distance depends on the target, its height above the ground, and its jammer.
- **AIR-3:** If the target is so near that the radar of the missile itself can see it, the missile does not need the radar of the aircraft. Thus the T/A-30, which has no radar, can use the AAM-29 at short range.
- **AIR-4:** The AAM-36 can also use the radar of a friendly aircraft, for the lock and for the support. It cannot use ground and ship radars.

### Support

- **AIR-5:** After the launch, the radar supports the missile. The missile flies to the position that the radar gives.
- **AIR-6:** The radar follows a supported target up to 60° from the nose. Thus you can turn away from the enemy during the support. Pilots call this *crank*.
- **AIR-7:** If the support stops, the missile flies to the expected position of the target. If the support comes back, the missile uses it again.
- **AIR-8:** The handoff occurs when the target is in the range of the missile seeker. This range is shorter for a target that is difficult to see for a radar. After the handoff, the missile does not need you.
- **AIR-9:** If the missile has no support at the handoff, it looks for its target near the expected position. If it does not find it, it takes the nearest enemy aircraft in its view. It never takes a friend.

### Radar seeker of the missile

- **AIR-44:** If the seeker loses the signal after the handoff, the missile flies to the expected position: the last course and speed of the target. The error of this position increases with time, up to a maximum. The seeker looks again and again, until the missile passes this position.
- **AIR-45:** A target that flies across the path of the missile has almost no speed to the missile. Its signal is then the same as the signal of the ground, and the seeker loses it. This is the *notch*. Without a jammer, the seeker still sees the target in a part of its looks. The jammer hides it fully, and makes the notch wider.
- Thus a short notch does not save the target. A correct notch with a change of course can.

### More than one target

- **AIR-10:** The radar of the aircraft sets the quantity of targets that it can follow at the same time ([section 6](#radars)). It follows the targets that you selected, and the targets of your missiles that need support.
- **AIR-11:** All supported targets must stay in the view of the radar.
- **AIR-12:** A radar that can follow only one target does not search for other targets during the support.
- **AIR-13:** If the radar is at its maximum, a new selection replaces the oldest one. If a missile still needs support for that target, the support stops (AIR-7).
- **AIR-26:** One press of the trigger launches one missile at each selected target that has a lock, one after the other with an interval of 0.5 seconds. If you hold the trigger, nothing more launches.
- **AIR-27:** The next press launches only at targets without a missile of yours. If all targets have one, it launches again at all of them.
- **AIR-29:** If you change the weapon, the support continues.

### Support by a friend

These rules are for the AAM-36.

- **AIR-14:** The friend does nothing special. The support continues while the radar of the friend sees the target. It stops if the friend turns away, turns the radar off, or is shot down.
- **AIR-15:** The friend supports the same quantity of targets as for its own missiles.
- **AIR-16:** The position from a friend is new only after each search of its radar, each 4 seconds. Thus the missile is less accurate than with your own radar, and a target that turns can escape more easily.
- **AIR-17:** If your own radar sees the target, the missile uses your radar.

### Infrared lock

This lock is for the IRM-S1, the IRM-S2 and the MMR-S3.

- **AIR-18:** The seeker must see the heat of the target before the launch. The datalink cannot give the lock.
- **AIR-19:** The seeker range depends on the engine power of the target and on the side that you see. It is longest from behind and with full power.
- **AIR-20:** An infrared missile needs no radar. After the launch, it needs no help.
- **AIR-21:** These missiles accept one target, and one press launches one missile.
- **AIR-22:** The seeker looks at a small area, which the HUD shows as a circle. If an enemy aircraft with sufficient heat comes into the circle, the seeker locks it, and you can launch. A selection is not necessary. Without a lock, the missile does not launch.
- **AIR-28:** If you selected a target that the seeker can see, the seeker goes to it by itself and prefers it. If the seeker cannot see it, the seeker looks at the circle as in AIR-22. It never takes a friend.
- **AIR-37:** The seeker of the IRM-S2 and of the MMR-S3 looks where the pilot looks, up to an angle from the nose ([section 6](#launch)). With an external camera, it looks forward.
- **AIR-38:** The seeker of the IRM-S1 always looks forward. The pilot must point the aircraft at the target.
- **AIR-39:** After the lock, the seeker follows the target up to the same angle, also if the pilot looks at a different place. A target that leaves this angle breaks the lock. The IRM-S1 keeps its lock only in the circle.

### Flares

- **AIR-23:** The seeker tests each flare one time, when the target ejects it. The flare can pull the seeker away. The chance is larger if the target has less heat on the side that the seeker sees.
- **AIR-42:** A flare pulls the seeker only for a moment. Then the seeker looks again around the flare. If the target is still in its view, the missile follows the target again. If not, the missile lost it. Thus a flare from far away is usually not sufficient, and the last flares before the impact are the important ones.
- **AIR-43:** The engine cools slowly for the seeker. A pilot who decreases the power late gets little help from it.
- **AIR-24:** Thus three things together save the target: flares, low engine power, and a turn out of the view of the seeker. Each one alone helps less.
- **AIR-25:** An infrared missile that lost its target does not select a different aircraft.

### Warnings

We do not change the warnings of the game. They already agree with the real behavior:

- There is no warning at the launch of a radar missile. The warning comes when the radar of the missile starts.
- There is no radar warning for an infrared missile. The aircraft sees it at 5 km or less.

## 4. HUD

### Real aircraft

![What the real fighters show](images/air-1-real.png)

| Idea | From | We use it |
|---|---|---|
| A circle around the nose, and a dot for the target. The pilot keeps the dot in the circle. | F-15, F-16, F/A-18. The Su-27 has the dot without a circle. | Yes |
| The form of the circle shows the no-escape range. On the F-16, it flashes. | F-16 | Yes, but broken or full in place of a flash |
| The dot flashes near the limit of the radar | F/A-18 | Yes |
| A mark for the course of the target, as seen from above | All four | Yes: the arrow of the Su-27 for one target, a triangle as on the F-16 for more than one |
| The no-escape range is a thick part of the range scale | F-16 | Yes |
| A diamond shows where the infrared seeker looks. With the helmet, the seeker follows the eyes of the pilot. | F-16 | Yes |
| The time until the seeker of the missile starts | F-15, F-16, F/A-18 | Yes, we already have it in the missile status |
| After the launch, a text with the time. The HUD has no mark at the target. The radar screen has one. | All four, the radar screen of the F-16 | The text, and a small dot, because we have no radar screen |
| A line to a target that is not in view | F-16, F/A-18 | Yes, we already have it |
| The optimum climb angle for a launch at long range | F-16 | No. Our missiles climb automatically. |
| The type of the radar pulses, and the speed to the target | F-16, Su-27 and others | No. It gives no decision to the pilot in this game. |

### Our HUD

![Our HUD](images/air-2-hud.png)

Radar missiles:

- **Attack circle:** it is around the nose. Each selected or supported target has a dot, which shows where it is compared with the nose. Before the launch, the edge of the circle is the launch angle. During the support, it is the limit of the radar.
- **Open and full dots:** an open dot is a target without a missile. The next press launches at the open dots that have a lock.
- **Flash:** a dot flashes when its target is 10° or less from the limit.
- **Radar squares:** below the circle, one small square for each target that your radar can follow. A full square is a target that it supports now.
- **Support:** a supported target has the [dot](core.md#lock-symbol) in its lock circle.

Infrared missiles:

- **Seeker circle:** it is the real view of the seeker, at its real place and size. It has no other scale. Put the target into it.
- **Limit:** if you look too far to the side, the circle stops at the limit of the seeker, with a cross in it.

All missiles of this module:

- **Broken or full:** a broken circle means that the target can escape. A full circle means that it cannot. With more than one target, the circle is full only if this applies to all targets of the next press. The launch text has the same rule.
- **Course:** as seen from above. Down means that the target flies to you. It shows the hot side and the correct moment to launch. With one target, it is an arrow below the range scale. With more than one, it is a triangle at each target, with three directions only: down is hot, to the side is beam, up is cold. Beam is from 70° to 110°, as on the F-16.
- **Range scale:** with more than one target, it shows the nearest and the farthest one, as for the other weapons.

### Lock symbol

The [lock symbol of Core](core.md#lock-symbol) applies: a circle for radar missiles and a diamond for infrared missiles. A radar missile also has the diamond when its own radar already sees the target (AIR-3).

| Text | Cause |
|---|---|
| `NO RADAR` | No radar that the missile can use sees the target, and the target is too far for the missile seeker |
| `IN RANGE` | You have a lock and can launch, but the target can escape if it turns away |
| `SHOOT` | You have a lock, and the target is inside the no-escape range (`NEZ` on the range scale) |

The game already calculates the no-escape range. `NO RANGE`, `OUT OF ARC`, `NO LOS` and `LOCKING` have the same meaning as for other missiles.

| Word in the missile status | Meaning | Work for the pilot |
|---|---|---|
| `RADAR` | The missile uses your radar. The time is the time to the handoff. | Keep the dot in the circle |
| `DATALINK` | The AAM-36 uses the radar of a friend. The time is the time to the handoff. | None, but the friend can stop the support |
| `NO RADAR` | The support stopped. Warning color. | Turn back, or accept a less accurate missile |
| `HANDOFF`, `SEEKER`, `SEARCH` | The same as for the [AGMs](agm.md#4-hud) | None |

## 5. AI

AI pilots obey the same rules. The situation and the [person](core.md#person-of-an-ai-pilot) decide.

- **AIR-30: Launch distance.** A careful pilot launches near the maximum range and makes the enemy defend. A brave pilot waits until the target cannot escape.
- **AIR-31: After the launch.** The pilot cranks and goes lower until the handoff. A pilot with less skill turns too far sometimes, and the support stops.
- **AIR-32: After the handoff.** The pilot decides to leave or to continue the attack. This depends on the bravery, the quantity of enemies, the missiles that are left, and a missile that flies to the pilot.
- **AIR-33: Under attack.** If the missile is far away, the pilot turns away and flies with full power. If it is near, the pilot flies across its path and uses the jammer, as in the original game. A brave pilot first completes the support if only some seconds are left.
- **AIR-34: Infrared fight.** The pilot tries to get behind the target. Against an infrared missile, the pilot uses flares, decreases the power and turns.
- **AIR-35: Again.** After the defense, the pilot looks at the situation and attacks again, selects a different target, or goes home.
- **AIR-36: Quantity.** The radar also limits the targets of an AI pilot. A careful pilot launches at one target, and a brave one at more. A second missile at the same target follows only if the first one probably misses.

Tactics for a pair of aircraft are not in this module. They come with the wingman tactics.

## 6. Numbers

### Range and speed

- **AIR-40:** The energy of the missile gives its range. Altitude, speed and the course of the target are thus important. This is the reward for a pilot who flies high, where the enemy radars see the aircraft.
- **AIR-41:** The lock is the second limit, and it keeps the distances short, because the maps are small. The reference ranges of the infrared seekers are the ranges of the original game. The AAM-36 keeps its maximum of 100 km.

**Is the flight of the missiles realistic?** We compared the drag in the game with the size of the real weapons. A flow simulation of the real AIM-120 gives a drag coefficient of 0.35 to 0.55 at supersonic speed. We found no such data for the other missiles, but their values are near it.

| Missile | Drag coefficient in the game | Change |
|---|---|---|
| AAM-36 | 0.45 | None |
| MMR-S3 | 0.45 | None |
| IRM-S2 | 0.59 | None |
| IRM-S1 | 0.52 | None |
| AAM-29 | 0.20 | x 2 |

Only the AAM-29 is wrong: it almost does not become slower after its engine stops. The simulation gives approximately two times its drag. We do not change an engine.

The larger drag does not weaken the AAM-29 where it must be good. At 5 km altitude, against a target that flies to you:

| Launch distance | Flight time, before and after | Speed at the target | Possible turn |
|---|---|---|---|
| 13 km | 11.0 s, 11.4 s | Mach 3.8, 3.3 | 30 g, 30 g |
| 20 km | 16.1 s, 17.4 s | Mach 3.3, 2.6 | 30 g, 30 g |
| 35 km | 29.0 s, 34.2 s | Mach 2.5, 1.6 | 30 g, 30 g |

Range of the energy in km, for a target that flies to you, with the two aircraft at 900 km/h. The second number is the no-escape range:

| Missile | Original game, fixed | 1 km altitude | 5 km | 10 km | Lock on a fighter |
|---|---|---|---|---|---|
| AAM-36 | 100 | 93 / 42 | 100 / 56 | 100 / 76 | 18 to 59, more with a friend |
| AAM-29 | 35 | 33 / 12 | 45 / 17 | 69 / 26 | 18 to 59 |
| MMR-S3 | 15 | 22 / 8 | 32 / 11 | 51 / 18 | 5 to 15 |
| IRM-S2 | 10 | 13 / 4 | 19 / 5 | 31 / 9 | 3 to 10 |
| IRM-S1 | 5 | 8 / 2 | 12 / 3 | 19 / 5 | 2 to 5 |

- We calculated all values for a straight flight. We did not fly them. We measure them in the game.
- From behind, a missile reaches less than half of these distances.
- The top speeds are Mach 2.5 to 5, near the real values.

### Radars

We calculated the lock distances from the game data, for a target high above the ground.

| Target | FS-20, KR-67, EW-25, SFB-81, AB-4 | FS-12 | VT-7 | C-75 with the AESA radar | Handoff |
|---|---|---|---|---|---|
| FS-20 | 18 km | 14 km | 9 km | 53 km | 5 km |
| KR-67 | 20 km | 16 km | 10 km | 59 km | 6 km |
| AB-4 | 22 km | 18 km | 11 km | 67 km | 7 km |
| EW-25 | 28 km | 22 km | 14 km | 83 km | 8 km |
| SFB-81 | 32 km | 25 km | 16 km | 95 km | 9 km |
| SAH-46 | 38 km | 30 km | 19 km | 113 km | 11 km |
| UH-90 | 42 km | 33 km | 21 km | 125 km | 12 km |
| FS-12 | 53 km | 43 km | 27 km | 160 km | 12 km |
| T/A-30, VT-7 | 59 km | 47 km | 29 km | 177 km | 12 km |
| CI-22, A-19, VL-49, C-75 | More than 80 km | More than 65 km | More than 40 km | More than 250 km | 12 km |

Targets at the same time:

| Radar | View to each side | Targets | Reason |
|---|---|---|---|
| VT-7 | 30° | 1, without search | A simple radar in a trainer |
| FS-12 | 30° | 2 | The game calls it a fighter of lower cost than the new ones |
| FS-20 | 30° | 4 | An advanced fighter |
| AB-4, EW-25 | 60° | 4 | A wide view and good electronics. The EW-25 carries no radar missiles, but it can support the AAM-36 of a friend. |
| SFB-81 | 60° | 2 | A bomber without radar missiles. It can only support a friend. |
| KR-67 | 30° | 6 | The game says that it has powerful sensors |
| C-75 with the AESA radar | All around | 8 | A radar aircraft. It can only support a friend. |

- For comparison: simulator manuals give up to 6 targets for the AIM-120 on the F-16, and open sources say that the radar of the Su-35 attacks 8 targets.
- The CI-22, the A-19, the T/A-30 and the helicopters have no radar.

Time of the support, calculated for a target that flies to you, at 5 km altitude:

| Launch | Support | Flight |
|---|---|---|
| AAM-29 at an FS-20, 16 km | 10 s | 14 s |
| AAM-29 at an FS-12, 30 km | 16 s | 28 s |
| AAM-36 at an FS-12, 50 km | 35 s | 44 s |
| AAM-36 at an A-19, 80 km | 56 s | 64 s |

### Infrared seeker

The seeker range is a reference range × the square root of the visible heat. The reference is an FS-12 with full power, from behind: 15 km for the MMR-S3, 10 km for the IRM-S2 and 5 km for the IRM-S1. These are the ranges of the original game. The heat values are also from the game. From low to full power:

| Missile and target | From the front | From the side | From behind |
|---|---|---|---|
| IRM-S2, FS-12 | 4 to 7 km | 3 to 6 km | 6 to 10 km |
| IRM-S2, FS-20 | 3 to 6 km | 3 to 5 km | 5 to 8 km |
| IRM-S2, A-19 | 4 km | 3 to 4 km | 6 km |
| MMR-S3, FS-12 | 6 to 11 km | 5 to 9 km | 8 to 15 km |
| MMR-S3, FS-20 | 5 to 8 km | 4 to 7 km | 7 to 12 km |
| IRM-S1, FS-12 | 2 to 4 km | 2 to 3 km | 3 to 5 km |

From behind, the energy of the missile is usually the limit, because the target flies away.

### Launch

| Value | AAM-29 | AAM-36 | MMR-S3 | IRM-S2 | IRM-S1 |
|---|---|---|---|---|---|
| Minimum range | 2 km | 5 km | 1 km | 0.5 km | 0.2 km |
| Angle from the nose | 30° | 30° | 40° | 80° | In the circle |
| Radius of the seeker circle | - | - | 4° | 5° | 5° |
| Lock time, random | 0.5 to 1.5 s | 0.5 to 1.5 s | 0.4 to 1 s | 0.4 to 1 s | 0.4 to 1 s |
| Hold time | 0.3 s | 0.3 s | 0.3 s | 0.3 s | 0.3 s |

- The minimum ranges are from the game.
- The AIM-9X is said to attack targets up to 90° from the nose. We measure which angle the IRM-S2 can really fly, and use the largest one that operates.

### Flares and notch

| Value | Default | Comment |
|---|---|---|
| Chance of a flare that is as hot as the target | 2% | For each flare. A target ejects approximately 10 flares each second. |
| Heat of a flare | 6 | An FS-12 from behind has 6 with low power and almost 20 with full power. From the front, it has 3 to 10. |
| Chance for a different heat | × (heat of the flare / heat of the target) ^ 1.5 | Two times the heat gives approximately one third of the chance |
| Time at a flare | IRM-S1 and MMR-S3: 1 s. IRM-S2: 1.5 s | Then the seeker looks again |
| View of the seeker when it looks again | 5° | If the target is not in this view, the missile lost it |
| Cooling time of an engine | 2.5 s | From full to low power. In the game, it is approximately 1 s. |
| Effect of flares | IRM-S1: 1. IRM-S2: 1.5. MMR-S3: 1.1 | The chance × this value. The IRM-S1 is already weak against a turn. |
| Notch without a jammer | Speed of the target to the missile below 15 m/s | With a jammer, the original signal of the game decides |
| Looks without a signal, in the notch without a jammer | 85% | The seeker looks each 0.5 s |
| Error of the expected position | 10 m more in each second, up to 35 m | Each missile has its own setting |

We set these values with the test `air-matrix`. The [results](02-weapon-tests.md#each-defense-alone-and-together-2027-01-01) show the difference to the goals.
### Goals for the strength

How frequently one missile destroys an FS-12, launched at 70% of the no-escape range. The test is `air-matrix` of the [weapon tests](02-weapon-tests.md#air-to-air-missiles-each-defense-alone-and-together). The three numbers are for a target that flies to you (hot), across (beam) and away (cold) at the launch.

| Infrared missiles | IRM-S1 | IRM-S2 | MMR-S3 |
|---|---|---|---|
| No defense, or low power only | 85 / 80 / 90% | 100 / 100 / 100% | 100 / 100 / 100% |
| Turn | 50 / 0 / 0% | 90 / 85 / 95% | 85 / 80 / 90% |
| Flares | 55 / 50 / 75% | 80 / 75 / 95% | 80 / 75 / 95% |
| Flares and low power | 40 / 35 / 55% | 60 / 55 / 75% | 60 / 55 / 75% |
| Flares and turn | 35 / 0 / 0% | 55 / 45 / 65% | 50 / 40 / 60% |
| Flares, turn and low power | 15 / 0 / 0% | 35 / 30 / 45% | 30 / 25 / 40% |

| Radar missiles | AAM-29 | AAM-36, own radar | AAM-36, radar of a friend |
|---|---|---|---|
| No defense | 100 / 100 / 100% | 100 / 100 / 100% | 95 / 95 / 95% |
| Jammer | 90 / 80 / 90% | 95 / 85 / 95% | 85 / 70 / 85% |
| Notch | 75 / 70 / 75% | 80 / 75 / 80% | 60 / 55 / 60% |
| Notch and jammer | 50 / 45 / 50% | 55 / 50 / 55% | 35 / 30 / 35% |

The rules behind the numbers:

- Without a defense, a launch inside the no-escape range destroys the target. The IRM-S1 has a small warhead: almost all of its missiles arrive, but some targets survive the hit.
- The IRM-S1 cannot follow a hard turn from the side or from behind. It is a small missile with a short engine time, and we keep its flight.
- With this exception, no defense is a sure escape, and no defense is useless. Each more part of the defense decreases the rate.
- An infrared missile is best from behind, because it sees the hot engine. The beam is the worst side.
- For a radar missile, the beam is the worst side, because the speed of the target to the missile is small there.
- An AI pilot does not fly a perfect defense. Thus its results are better for the attacker than the last line of each table.

Comparison with real launches: in the Falklands war, 27 AIM-9L gave approximately 19 kills (70%). The AIM-120 has approximately 60% in combat, with a small number of launches. In Vietnam, 612 AIM-7 gave 56 kills (9%). These numbers mix good and bad launches. We found no public numbers for each type of defense, so the lines between "no defense" and "full defense" are our estimate.
## 7. Technical approach

Parts of [Core](architecture.md#3-structure) that we use again: launch conditions, trigger, guidance and its phases, range scale, missile status, sounds, person of an AI pilot.

New parts:

- **Radar support**, for each aircraft: which targets the radar follows, for whom, and with which signal. It is similar to the laser.
- **Guidance phases:** radar support, then the seeker of the game.
- **Heat of a target:** one function for the lock and for the flares.
- **Launch at each target with one press:** similar to the bombs. The common part goes into Core.
- **Attack circle and seeker circle:** two sights for the missiles, with the parts of the other sights. The game already has the direction in which the pilot looks.
- **Lock symbols:** the circle and the diamond are for all weapons, so this changes Core, and the symbols of the AGMs, the AGR-24 and the laser-guided bombs.
- **Air combat of an AI pilot:** one object for each aircraft, similar to the rocket runs.

| Risk | Action |
|---|---|
| The faction forgets the position after 4 seconds without detection, and the missile then loses its target | During the support, your radar keeps the position current, as the laser does |
| The game does not count a missile that has no target. AI pilots then launch again. | The missile keeps its target in the game data during the support |
| AI pilots fly to a target but do not get a lock | We examine this in the flight checks, as with the AGMs |
| Fighters that are difficult to see find each other late, so the battles become close fights | This is the purpose. We look at the pace in flight. |
| A C-75 with a radar makes the AAM-36 too strong | We measure battles with and without it. Then we decrease the quantity of targets first. |
| The range scale of the game uses the original drag | We calculate it with the new drag for the AAM-29 |
| The range changes how AI pilots select their weapons | The AI gets the range at its altitude. We examine which weapons they use. |
| The signal test costs time in each frame | Some tests each second for the selected and supported targets only. We measure it. |

## 8. Flight checks

| Check | Rules |
|---|---|
| Select a datalink target behind a hill, and a target that is too far for the radar. There is no lock. | 1, 2 |
| Compare the lock distance of an FS-12 and of an FS-20 | 2 |
| Launch an AAM-29 from a T/A-30 at 10 km and at 4 km | 3 |
| Launch, turn 50° away, and go back after the handoff. The support continues. | 5, 6, 8 |
| Launch and turn away immediately. The missile flies to the expected position. | 7, 9 |
| Select three targets with a KR-67, one of them too far. One press launches two missiles. Hold the trigger: nothing more launches. | 10, 11, 26 |
| Press again when the third target is in range. Only this target gets a missile. Press again: all three get one. | 27 |
| With an FS-12, launch at two targets and select a third one. The oldest selection goes away, and its missile shows `NO RADAR`. | 13 |
| Change to an infrared missile during the support. The support continues. | 29 |
| Launch an AAM-36 with the radar of a friendly C-75. Destroy the C-75 during the flight. | 4, 14 to 17 |
| Look for an infrared lock from the front, from the side and from behind, with low and full power of the target | 18, 19 |
| Fly behind an enemy without a selection. The diamond goes to the enemy, and the launch is possible. Without an enemy in the circle, it is not. | 22 |
| Do the same with a friend in the circle, and with a selected target that is at the side or too far | 28 |
| Look to the side with each infrared missile, and launch an IRM-S2 far from the nose | 37 to 39 |
| Defend against an infrared missile with flares only, and then with flares, low power and a turn | 23, 24 |
| Launch at high and at low altitude, and compare the distance that the missile flies with the range scale | 40, 41 |
| Measure all missiles again with the cases of the weapon tests | 23, goals |
| Watch AI pilots: two against two, four against four, and with different persons | 30 to 36 |

## 9. Decisions and questions

### Decisions

| Decision | Reason |
|---|---|
| We do not change the flight of the IRM-S1, although a turn from the side or from behind always saves the target | It is the design of this missile. The pilot must select a good moment for the launch. |
| The strength has goals for each defense and each course of the target | One average for each missile hides too much |
| The seeker tests each flare, and not each second with flares | It is more realistic |
| The engine cools in approximately 2.5 seconds for the seeker. We rejected 5 seconds. | 5 seconds is too long |
| A radar missile that lost the signal flies to the expected position and looks again | If not, a notch with a jammer is a sure escape |
| A selected target without a lock has no dot (option B in the picture) | If not, a dot has two meanings. This changes all weapons. |
| The MMR-S3 is a MICA IR, not an R-27T | In the game it is 3.0 m long, has a mass of 100 kg, and steers with its engine. The MICA has 3.1 m and 112 kg. The R-27T is two times as heavy. |
| The MMR-S3 launches only with a lock, as the R-27T does. The real MICA can also launch without one. | Without a lock, it would be a radar missile without a warning, and the target could not react |
| The AAM-36 can use the radar of a friend, also of a C-75 | It is the design of the real missile. AIR-14 to AIR-17 limit it: somebody must always support the missile, and the enemy can attack the friend. |
| The range comes from the energy of the missile, and the lock keeps the distances short | Altitude and speed become important. The maps of the game are too small for the real ranges. |
| We rejected more drag for all missiles and a shorter engine time for the AAM-36 | It only made the missiles slower and weaker. Only the AAM-29 has an unrealistic drag. |
| The lock symbol shows who guides the missile | The pilot sees if support is necessary. The sensor depends on the weapon, and the pilot already knows it. We rejected one symbol for each sensor. |
| Infrared missiles have a circle with the real view of the seeker | The targets are usually in visual range. The pilot puts the target into the circle. |
| Infrared missiles can launch without a selected target, but not without a lock | It is quick in a turning fight, and the F-15, the F-16 and the F/A-18 can do it |
| We use the radar signal of the original game | It already makes a stealth aircraft difficult to see, and a target that flies across the path of the missile with a jammer |
| The view of the radar for a supported target is larger than for the search | With 30°, a turn away from the enemy is almost not possible |
| `SHOOT` means that the target cannot escape | The pilot sees the difference between a possible launch and a good launch |
| The radar sets the quantity of targets: 1, 2, 4, 6, and 8 for the C-75 | A better radar is a real advantage of a better aircraft |
| Flares operate well only together with low power and a turn | The pilot who defends must work, but can escape |
| A dot in the lock circle shows the support | It needs no space outside the square. We rejected two arcs (too many symbols), a symbol that flashes (many flashes with several targets), and no mark (the pilot does not know which target needs the radar). |
| The triangle for the course has only three directions | The pilot needs only hot, beam or cold, and sees it quickly |
| One circle shows the launch angle and the limit of the radar | The pilot learns one rule: keep the dot in the circle. A separate scale is not necessary. |
| The course is an arrow below the range scale for one target, and a triangle at each target for more than one | One press launches at all targets, so one arrow is not sufficient |

![Does the dot confuse?](images/air-4-dot.png)

### Sources

| Fact | Source |
|---|---|
| HUD of the F-15C | [DCS F-15C manual](https://www.digitalcombatsimulator.com/upload/iblock/1ad/F-15C%20DCS%20Flaming%20Cliffs%20Flight%20Manual%20EN.pdf), pages 53 to 62 |
| HUD of the F-16C, and the quantity of targets | [Falcon BMS weapon manual](https://cdn.falcon-bms.com/docs/4.37/TO%201F-16CMAM-34-1-1%20BMS.pdf), pages 194, 223 and 607 to 640 |
| HUD of the F/A-18C | [DCS F/A-18C manual](https://www.digitalcombatsimulator.com/upload/iblock/ea9/lxf69u2uk1fhqq7ndb55z9egzabe8hdg/DCS%20FA-18C%20Early%20Access%20Guide%20EN.pdf), pages 271 to 293 |
| HUD of the Su-27. The R-27T needs a lock before the launch and has no datalink. | [DCS Su-27 manual](https://www.digitalcombatsimulator.com/upload/iblock/ed7/Su-27%20DCS%20Flaming%20Cliffs%20Flight%20Manual%20EN.pdf), pages 51 to 58 and 124 |
| Drag of the real AIM-120: a flow simulation by a private group, with an error of 10%. We compared the area and the values of its page 40 with the game. | [AIM-120C-5 performance assessment](https://www.generalstaff.org/BBOW/Progs/FlySIM/AIM120C5-Performance-Assessment-rev2.pdf), pages 9 to 15 and 40 |
| Crank, and the decision to leave or to continue after a launch | [Article on long-range air combat](https://migflug.com/afterburner/bvr-air-combat-explained-beyond-visual-range-f-pole-no-escape-zone/) |
| Real launches: AIM-9L in the Falklands war | [The War Zone](https://www.twz.com/36949/her-majestys-death-ray-how-the-aim-9l-sidewinder-vanquished-argentine-air-force), [MiGFlug](https://migflug.com/afterburner/falklands-sea-harrier-20-kills-zero-losses-1982/). Other pages give up to 24 hits. |
| Real launches: AIM-7 in Vietnam | [Article on long-range air combat](https://migflug.com/afterburner/bvr-air-combat-explained-beyond-visual-range-f-pole-no-escape-zone/), from a paper of the Air War College |
| Real launches: AIM-120 | [19FortyFive](https://www.19fortyfive.com/2023/05/fox-3-behold-the-slammer-the-aim-120-amraam-missile/). A secondary source. |
| Meteor: engine power until the impact, and target data from others | [MBDA data sheet](https://mbdainc.com/wp-content/uploads/2025/03/2023-METEOR-datasheet.pdf), [Saab](https://saab.com/products/meteor) |
| Ranges, speeds and masses | Wikipedia: [Meteor](https://en.wikipedia.org/wiki/Meteor_(missile)), [AMRAAM](https://en.wikipedia.org/wiki/AIM-120_AMRAAM), [MICA](https://en.wikipedia.org/wiki/MICA_(missile)), [R-27](https://en.wikipedia.org/wiki/R-27_(air-to-air_missile)), [Stinger](https://en.wikipedia.org/wiki/FIM-92_Stinger). Also [Deagel](https://deagel.com/Weapons/Mica/a001128) and [The Defense Watch](https://thedefensewatch.com/comparison/aim-120-amraam-vs-aim-9x-sidewinder/). |

The manuals are for simulators. For the missile data, we read only the summaries of a search. The official US manuals for air combat did not load. We look for a primary source again before we write the code for the AI pilots.
