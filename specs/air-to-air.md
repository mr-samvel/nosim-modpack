# Air-to-air

**Status:** Draft, 2027-01-01. There are open questions in [section 9](#9-decisions-and-questions).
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
| AAM-36 | Meteor | Long range. It has engine power almost until the impact. |
| AAM-29 | AIM-120 AMRAAM | Medium range. The best missile against a pilot who defends. |
| MMR-S3 | MICA IR | Medium range without a radar warning for the target |
| IRM-S2 | AIM-9X | Short range, in a turning fight |
| IRM-S1 | Light infrared missile, such as the Stinger | Defense for helicopters |

We do not change:

- the motor, the warhead and the maximum range of the missiles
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
2. You turn behind it. Its engine is hot, and you hear the growl of the lock immediately.
3. You launch and leave. The target uses flares, but it does not turn. The seeker finds it again.

## 3. Rules

These rules apply to missiles that an aircraft launches.

### Radar lock

This lock is for the AAM-29 and the AAM-36.

- **AIR-1:** The missile needs a lock from the radar of your aircraft. The datalink cannot give it.
- **AIR-2:** The radar gives a lock when it sees the target: the radar is on, the target is in its view, there is line of sight, and the signal is strong enough. We use the signal of the original game. Thus the lock distance depends on the target, its height above the ground, and its jammer.
- **AIR-3:** If the target is in the range of the missile seeker, the missile does not need the radar of the aircraft. Thus the T/A-30, which has no radar, can use the AAM-29 at short range.
- **AIR-4 (question 1):** The AAM-36 can also use the radar of a friendly aircraft, for the lock and for the support. It cannot use ground and ship radars.

### Support

- **AIR-5:** After the launch, the radar supports the missile. The missile flies to the position that the radar gives.
- **AIR-6:** The radar follows a supported target up to 60° from the nose. Thus you can turn away from the enemy during the support. Pilots call this *crank*.
- **AIR-7:** If the support stops, the missile flies to the expected position of the target. If the support comes back, the missile uses it again.
- **AIR-8:** The handoff occurs when the target is in the range of the missile seeker. This range is shorter for a target that is difficult to see for a radar. After the handoff, the missile does not need you.
- **AIR-9:** If the missile has no support at the handoff, it looks for its target near the expected position. If it does not find it, it takes the nearest enemy aircraft in its view. It never takes a friend.
- **AIR-10 (question 2):** You can select two targets. One press launches one missile, at the target that has fewer of your missiles.
- **AIR-11:** Your selection has no effect on missiles in flight.

### Infrared lock

This lock is for the IRM-S1, the IRM-S2 and the MMR-S3.

- **AIR-12:** The seeker must see the heat of the target before the launch. The datalink cannot give the lock.
- **AIR-13:** The seeker range depends on the engine power of the target and on the side that you see. It is longest from behind and with full power.
- **AIR-14:** An infrared missile needs no radar. After the launch, it needs no help.
- **AIR-15:** These missiles accept one target, and one press launches one missile.

### Flares

- **AIR-16:** A flare pulls the seeker away only for a moment. Then the seeker looks again and takes the hottest source in its view.
- **AIR-17:** Thus three things together save the target: flares, low engine power, and a turn out of the view of the seeker. Each one alone helps less.
- **AIR-18:** An infrared missile that lost its target does not select a different aircraft.

### Warnings

We do not change the warnings of the game. They already agree with the real behavior:

- There is no warning at the launch of a radar missile. The warning comes when the radar of the missile starts.
- There is no radar warning for an infrared missile. The aircraft sees it at 5 km or less.

## 4. HUD

![HUD examples](images/air-1-hud.png)

| Text | Cause |
|---|---|
| `NO RADAR` | Your radar does not see the target, and the target is too far for the missile seeker |
| `IN RANGE` | You have a lock and can launch, but the target can escape if it turns away |
| `SHOOT` | You have a lock, and the target is inside the no-escape range (`NEZ` on the range scale) |

The range scale of the game already calculates the no-escape range. `NO RANGE`, `OUT OF ARC`, `NO LOS` and `LOCKING` have the same meaning as for other missiles.

| Word in the missile status | Meaning | Work for the pilot |
|---|---|---|
| `RADAR` | The missile uses the radar. The time is the time to the handoff. | Keep the target in the view of the radar |
| `NO RADAR` | The support stopped. Warning color. | Turn back, or accept a less accurate missile |
| `HANDOFF`, `SEEKER`, `SEARCH` | The same as for the [AGMs](agm.md#4-hud) | None |

New symbols (question 4):

- **Course of the selected aircraft:** a short line on its symbol, as seen from above. Down means that it flies to you. It shows the hot side and the correct moment to launch.
- **Radar mark:** two small arcs at a target that your radar supports.
- **Radar limit:** a scale that appears only during the support. The arrow shows where the target is in the view of the radar.

## 5. AI

AI pilots obey the same rules. The situation and the [person](core.md#person-of-an-ai-pilot) decide.

- **AIR-20: Launch distance.** A careful pilot launches near the maximum range and makes the enemy defend. A brave pilot waits until the target cannot escape.
- **AIR-21: After the launch.** The pilot cranks and goes lower until the handoff. A pilot with less skill turns too far sometimes, and the support stops.
- **AIR-22: After the handoff.** The pilot decides to leave or to continue the attack. This depends on the bravery, the quantity of enemies, the missiles that are left, and a missile that flies to the pilot.
- **AIR-23: Under attack.** If the missile is far away, the pilot turns away and flies with full power. If it is near, the pilot flies across its path and uses the jammer, as in the original game. A brave pilot first completes the support if only some seconds are left.
- **AIR-24: Infrared fight.** The pilot tries to get behind the target. Against an infrared missile, the pilot uses flares, decreases the power and turns.
- **AIR-25: Again.** After the defense, the pilot looks at the situation and attacks again, selects a different target, or goes home.
- **AIR-26: Quantity.** The pilot launches at two targets at most. A second missile at the same target follows only if the first one probably misses.

Tactics for a pair of aircraft are not in this module. They come with the wingman tactics.

## 6. Numbers

### Radar

We calculated these distances from the game data, for a target high above the ground. The [weapon rules](#radar-lock) also limit the launch to the range of the missile.

| Target | Lock: FS-20, KR-67, EW-25, SFB-81, AB-4 | Lock: FS-12 | Lock: VT-7 | Handoff |
|---|---|---|---|---|
| FS-20 | 18 km | 14 km | 9 km | 5 km |
| KR-67 | 20 km | 16 km | 10 km | 6 km |
| AB-4 | 22 km | 18 km | 11 km | 7 km |
| EW-25 | 28 km | 22 km | 14 km | 8 km |
| SFB-81 | 32 km | 25 km | 16 km | 9 km |
| SAH-46 | 38 km | 30 km | 19 km | 11 km |
| UH-90 | 42 km | 33 km | 21 km | 12 km |
| FS-12 | 53 km | 43 km | 27 km | 12 km |
| T/A-30, VT-7 | 59 km | 47 km | 29 km | 12 km |
| CI-22, A-19, VL-49, C-75 | More than 80 km | More than 65 km | More than 40 km | 12 km |

- The view of the radar is 30° to each side for fighters, and 60° for the EW-25, the SFB-81 and the AB-4.
- The CI-22, the A-19, the T/A-30 and the helicopters have no radar.

Time of the support, estimated from the flight times of the weapon tests, head-on:

| Launch | Support | Flight |
|---|---|---|
| AAM-29 at an FS-20, 16 km | 9 s | 14 s |
| AAM-29 at an FS-12, 30 km | 15 s | 25 s |
| AAM-36 at an FS-12, 50 km | 35 s | 44 s |
| AAM-36 at an A-19, 80 km | 54 s | 63 s |

### Infrared seeker

The seeker range is the maximum range × the square root of the visible heat. The reference is an FS-12 with full power, from behind. The heat values are from the game. From low to full power:

| Missile and target | From the front | From the side | From behind |
|---|---|---|---|
| IRM-S2, FS-12 | 4 to 7 km | 3 to 6 km | 6 to 10 km |
| IRM-S2, FS-20 | 3 to 6 km | 3 to 5 km | 5 to 8 km |
| IRM-S2, A-19 | 4 km | 3 to 4 km | 6 km |
| MMR-S3, FS-12 | 6 to 11 km | 5 to 9 km | 8 to 15 km |
| MMR-S3, FS-20 | 5 to 8 km | 4 to 7 km | 7 to 12 km |
| IRM-S1, FS-12 | 2 to 4 km | 2 to 3 km | 3 to 5 km |

From behind, the range of the missile itself is shorter than these distances, because the target flies away.

### Launch

| Value | AAM-29 | AAM-36 | MMR-S3 | IRM-S2 | IRM-S1 |
|---|---|---|---|---|---|
| Maximum range | 35 km | 100 km | 15 km | 10 km | 5 km |
| Minimum range | 2 km | 5 km | 1 km | 0.5 km | 0.2 km |
| Launch angle | 30° | 30° | 45° | 60° | 30° |
| Lock time, random | 0.5 to 1.5 s | 0.5 to 1.5 s | 0.4 to 1 s | 0.4 to 1 s | 0.4 to 1 s |
| Hold time | 0.3 s | 0.3 s | 0.3 s | 0.3 s | 0.3 s |

- The ranges are from the game. The launch angle of the game is 30° for all, but it is advice only. The AIM-9X can attack targets far from the nose, so the IRM-S2 gets the largest angle. We measure this first.

### Goals for the strength (question 3)

One missile, launched inside the no-escape range at an AI pilot who defends. How frequently the target is destroyed:

| Missile | Original game | Goal |
|---|---|---|
| IRM-S1 | 0 to 17% | 20 to 30% |
| IRM-S2 | 0 to 17% | 40 to 50% |
| MMR-S3 | 0% | 40 to 50% |
| AAM-29 | 42 to 100% | 60 to 70% |
| AAM-36 | 8% | 40 to 60% |

The original values come from launches at 50% of the range. Before we change a value, we measure the original missiles again inside the no-escape range. Near the maximum range, a pilot who defends must usually escape.

## 7. Technical approach

Parts of [Core](architecture.md#3-structure) that we use again: launch conditions, trigger, guidance and its phases, range scale, missile status, sounds, person of an AI pilot.

New parts:

- **Radar support**, for each aircraft: which targets the radar follows, and with which signal. It is similar to the laser.
- **Guidance phases:** radar support, then the seeker of the game.
- **Heat of a target:** one function for the lock and for the flares.
- **Air combat of an AI pilot:** one object for each aircraft, similar to the rocket runs.

| Risk | Action |
|---|---|
| The faction forgets the position after 4 seconds without detection, and the missile then loses its target | During the support, your radar keeps the position current, as the laser does |
| The game does not count a missile that has no target. AI pilots then launch again. | The missile keeps its target in the game data during the support |
| AI pilots fly to a target but do not get a lock | We examine this in the flight checks, as with the AGMs |
| Fighters that are difficult to see find each other late, so the battles become close fights | This is the purpose. We look at the pace in flight. |
| The signal test costs time in each frame | Some tests each second for the selected and supported targets only. We measure it. |

## 8. Flight checks

| Check | Rules |
|---|---|
| Select a datalink target behind a hill, and a target that is too far for the radar. There is no lock. | 1, 2 |
| Compare the lock distance of an FS-12 and of an FS-20 | 2 |
| Launch an AAM-29 from a T/A-30 at 10 km and at 4 km | 3 |
| Lock a target with the radar of a friendly EW-25, with the two radar missiles | 4 |
| Launch, turn 50° away, and go back after the handoff. The support continues. | 5, 6, 8 |
| Launch and turn away immediately. The missile flies to the expected position. | 7, 9 |
| Select two targets and press two times | 10, 11 |
| Look for an infrared lock from the front, from the side and from behind, with low and full power of the target | 12, 13 |
| Defend against an infrared missile with flares only, and then with flares, low power and a turn | 16, 17 |
| Measure all missiles again with the cases of the weapon tests | 16, goals |
| Watch AI pilots: two against two, four against four, and with different persons | 20 to 26 |

## 9. Decisions and questions

### Questions

| | Question | Proposal |
|---|---|---|
| 1 | Can the AAM-36 use the radar of a friendly aircraft? | Yes. Against fighters, your own radar sees only 18 to 59 km, so the long range of the missile has little use without help. The real Meteor can get data from others. It is similar to the laser of a teammate for the AGM-48. It also gives a job to the EW-25. |
| 2 | How many targets can you attack at the same time with radar missiles? | Two. The AIM-120 can attack more than one target, but more than two brings back the missile spam. |
| 3 | Do you agree with the goals for the strength, and with flares that work only together with low power and a turn? | Yes. The pilot who defends must work, but can escape. |
| 4 | Which symbols do you select in the picture for the course and for the radar limit? | A and A |
| 5 | Can the MMR-S3 launch without a lock, as the real MICA can? | No. It would be a radar missile without a warning, and the target could not react. |

### Decisions

| Decision | Reason |
|---|---|
| We use the radar signal of the original game | It already makes a stealth aircraft difficult to see, and a target that flies across the path of the missile with a jammer |
| The view of the radar for a supported target is larger than for the search | With 30°, a turn away from the enemy is almost not possible |
| `SHOOT` means that the target cannot escape | The pilot sees the difference between a possible launch and a good launch |

### Sources

| Fact | Source |
|---|---|
| The launch aircraft supports the AIM-120 until its seeker starts. The HUD shows the no-escape range, the time to this moment and the course of the target. `SHOOT` has a special form inside the no-escape range. | [Manual of the DCS F/A-18C simulator](https://www.digitalcombatsimulator.com/upload/iblock/ea9/lxf69u2uk1fhqq7ndb55z9egzabe8hdg/DCS%20FA-18C%20Early%20Access%20Guide%20EN.pdf), pages 275 to 293 |
| Crank: the pilot turns but keeps the target at the limit of the radar. After a launch, the pilot leaves or continues the attack. A flight across the path hides an aircraft from some radars. | [Article on long-range air combat](https://migflug.com/afterburner/bvr-air-combat-explained-beyond-visual-range-f-pole-no-escape-zone/) |
| The Meteor has engine power until the impact, and gets target data in flight, also from others | [MBDA data sheet](https://mbdainc.com/wp-content/uploads/2025/03/2023-METEOR-datasheet.pdf), [Saab](https://saab.com/products/meteor) |
| The MICA can launch with or without a lock | [Airforce Technology](https://www.airforce-technology.com/projects/mica-air-to-air-missile-system/) |
| The AIM-9X attacks targets far from the nose and resists flares better than older versions | [DOT&E report, 2015](https://www.dote.osd.mil/Portals/97/pub/reports/FY2015/navy/2015aim9x.pdf) |

The manual is for a simulator. We read the Meteor, MICA and AIM-9X facts only in the summaries of a search. The official US manuals for air combat did not load. We look for a primary source again before we write the code for the AI pilots.
