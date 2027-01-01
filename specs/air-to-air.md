# Air-to-air

**Status:** Draft 3, 2027-01-01. There are open questions in [section 9](#9-decisions-and-questions).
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

- the engine and the warhead of the missiles, with one exception: the engine of the AAM-36 ([section 6](#range-and-speed))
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

### More than one target

- **AIR-10:** The radar of the aircraft sets the quantity of targets that you can select and support at the same time ([section 6](#radars)).
- **AIR-11:** You must support each missile. Thus all supported targets must stay in the view of the radar.
- **AIR-12:** A radar that can support only one target does not search for other targets during the support.
- **AIR-13:** Your selection has no effect on missiles in flight.
- **AIR-26:** One of the selected targets is the *next target*. One press launches one missile at it. It is the first one that you selected and that has no missile of yours. If all have one, it is the first one that you selected.
- **AIR-27:** If the radar already supports its maximum, you can select a new target, but the launch must wait for the next handoff.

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
- **AIR-22:** Without a selected target, the seeker looks forward, in a circle on the HUD. If an enemy aircraft with sufficient heat comes into the circle, the seeker locks it, and you can launch. Without a lock, the missile does not launch.
- **AIR-28:** If you selected a target, the seeker prefers it, also outside the circle. While the seeker cannot see it, the seeker looks forward as in AIR-22 (question 3). It never takes a friend.

### Flares

- **AIR-23:** A flare pulls the seeker away only for a moment. Then the seeker looks again and takes the hottest source in its view.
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
| A mark for the course of the target, as seen from above | All four | Yes, the arrow of the Su-27 |
| The no-escape range is a thick part of the range scale | F-16 | Yes |
| A diamond shows where the infrared seeker looks | F-16 | Yes |
| The time until the seeker of the missile starts | F-15, F-16, F/A-18 | Yes, we already have it in the missile status |
| A line to a target that is not in view | F-16, F/A-18 | Yes, we already have it |
| The optimum climb angle for a launch at long range | F-16 | No. Our missiles climb automatically. |
| The type of the radar pulses, and the speed to the target | F-16, Su-27 and others | No. It gives no decision to the pilot in this game. |

### Our HUD

![Our HUD](images/air-2-hud.png)

- **Attack circle:** it is around the nose. A dot shows where the target is, compared with the nose. Before the launch, the edge of the circle is the launch angle. During the support, it is the limit of the radar.
- **Broken or full:** a broken circle means that the next target can escape. A full circle means that it cannot.
- **Flash:** a dot flashes when its target is 10° or less from the limit.
- **Course:** an arrow below the range scale, as seen from above. Down means that the target flies to you. It shows the hot side and the correct moment to launch.
- **Radar mark:** two small arcs at a supported target. They are green for your radar and blue for the radar of a friend.

With more than one target:

- **Next target:** the label with the type and the distance, the lock symbol, the range scale, the course, the launch text and the form of the circle always belong to the next target. Thus the HUD shows one answer: what does the next press do?
- **Dots:** each selected or supported target has one. An open dot is a target that waits.
- **Radar squares:** below the circle, one small square for each target that your radar can support. A full square is a target that it supports now.

### Lock symbol

The symbol in the square touches its sides. It tells who guides the missile (question 1):

| Symbol | Meaning | For the pilot |
|---|---|---|
| Circle | The sensor of an aircraft guides the missile: radar or laser | Stay until the handoff |
| Diamond | The missile sees the target itself: infrared, optical, or a radar missile at short range | Launch and leave |

- For the air-to-air missiles, this is the same as "circle for radar, diamond for infrared".
- The AGM-48 changes from the circle to the diamond when its own seeker sees the target. The pilot then knows that the laser is not necessary.
- In a round datalink symbol, the lock circle is smaller, because it cannot touch the sides.

| Text | Cause |
|---|---|
| `NO RADAR` | No radar that the missile can use sees the target, and the target is too far for the missile seeker |
| `IN RANGE` | You have a lock and can launch, but the target can escape if it turns away |
| `SHOOT` | You have a lock, and the target is inside the no-escape range (`NEZ` on the range scale) |
| `RADAR FULL` | Your radar already supports its maximum of targets |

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
- **AIR-36: Quantity.** The radar also limits the targets of an AI pilot. A second missile at the same target follows only if the first one probably misses.

Tactics for a pair of aircraft are not in this module. They come with the wingman tactics.

## 6. Numbers

### Range and speed

- **AIR-40:** The energy of the missile gives its range. Altitude, speed and the course of the target are thus important, and there is no fixed maximum.
- **AIR-41:** At 5 km altitude, the range stays near the value of the original game, because the maps are small. A launch from a high altitude reaches farther, and a launch from a low altitude reaches less far. This is the reward for a pilot who flies high, where the enemy radars see the aircraft.

The engines of the original game are realistic, and without the fixed limit most missiles fly approximately two times as far as the game permits, at 5 km altitude. Thus we increase the drag. The AAM-36 also gets a shorter engine time, 40 seconds in place of 60.

Range in km for a target that flies to you, with the two aircraft at 900 km/h. The second number is the no-escape range:

| Missile | Original game, fixed | 1 km altitude | 5 km | 10 km | Real weapon, maximum |
|---|---|---|---|---|---|
| AAM-36 | 100 | 55 / 21 | 68 / 28 | 91 / 42 | 120 to 200 |
| AAM-29 | 35 | 26 / 9 | 35 / 13 | 55 / 20 | 105, newest version 160 |
| MMR-S3 | 15 | 11 / 3 | 15 / 5 | 25 / 8 | 60 to 80 |
| IRM-S2 | 10 | 7 / 2 | 10 / 3 | 17 / 5 | 35 |
| IRM-S1 | 5 | 5 / 1 | 7 / 2 | 12 / 3 | 5 to 8 |

| Missile | Drag | Top speed, 1 km to 10 km altitude | Top speed, real |
|---|---|---|---|
| AAM-36 | x 1.5 | Mach 2.6 to 4.6 | Mach 4 |
| AAM-29 | x 2.8 | Mach 3.1 to 4.2 | Mach 4 |
| MMR-S3 | x 2.4 | Mach 3.0 to 4.1 | Mach 4 |
| IRM-S2 | x 2.0 | Mach 2.7 to 3.3 | Mach 2.5 |
| IRM-S1 | x 1.8 | Mach 2.4 to 3.0 | Mach 2 to 2.7 |

- We calculated these values for a straight flight. We did not fly them. The final drag comes from tests in the game.
- From behind, a missile reaches less than half of these distances.
- The lock is a second limit. Against a fighter that is difficult to see, it is usually the shorter one.
- The real values are from open sources, which do not agree with each other. The official values are secret.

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

Targets at the same time (question 2):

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
| AAM-29 at an FS-12, 30 km | 16 s | 31 s |
| AAM-36 at an FS-12, 50 km | 37 s | 47 s |
| AAM-36 at an A-19, 65 km | 49 s | 64 s |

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

- From behind, the energy of the missile is usually the limit, because the target flies away.
- The circle for the search without a selection is 5° from the nose to each side.

### Launch

| Value | AAM-29 | AAM-36 | MMR-S3 | IRM-S2 | IRM-S1 |
|---|---|---|---|---|---|
| Minimum range | 2 km | 5 km | 1 km | 0.5 km | 0.2 km |
| Launch angle | 30° | 30° | 45° | 60° | 30° |
| Lock time, random | 0.5 to 1.5 s | 0.5 to 1.5 s | 0.4 to 1 s | 0.4 to 1 s | 0.4 to 1 s |
| Hold time | 0.3 s | 0.3 s | 0.3 s | 0.3 s | 0.3 s |

- The minimum ranges are from the game. The launch angle of the game is 30° for all, but it is advice only. The AIM-9X can attack targets far from the nose, so the IRM-S2 gets the largest angle. We measure this first.

### Goals for the strength (question 4)

One missile, launched inside the no-escape range at an AI pilot who defends. How frequently the target is destroyed:

| Missile | Original game | Goal |
|---|---|---|
| IRM-S1 | 0 to 17% | 20 to 30% |
| IRM-S2 | 0 to 17% | 40 to 50% |
| MMR-S3 | 0% | 40 to 50% |
| AAM-29 | 42 to 100% | 60 to 70% |
| AAM-36, own radar | 8% | 50 to 60% |
| AAM-36, radar of a friend | 8% | 30 to 40% |

The original values come from launches at 50% of the range. Before we change a value, we measure the original missiles again inside the no-escape range. Near the maximum range, a pilot who defends must usually escape.

## 7. Technical approach

Parts of [Core](architecture.md#3-structure) that we use again: launch conditions, trigger, guidance and its phases, range scale, missile status, sounds, person of an AI pilot.

New parts:

- **Radar support**, for each aircraft: which targets the radar follows, for whom, and with which signal. It is similar to the laser.
- **Guidance phases:** radar support, then the seeker of the game.
- **Heat of a target:** one function for the lock and for the flares.
- **Next target:** for weapons with more than one target and one launch for each press. It goes into Core.
- **Attack circle:** a sight for the missiles, with the parts of the other sights.
- **Lock symbols:** the circle and the diamond are for all weapons, so this changes Core and the symbols of the AGMs and the AGR-24. We change those specs after your agreement.
- **Air combat of an AI pilot:** one object for each aircraft, similar to the rocket runs.

| Risk | Action |
|---|---|
| The faction forgets the position after 4 seconds without detection, and the missile then loses its target | During the support, your radar keeps the position current, as the laser does |
| The game does not count a missile that has no target. AI pilots then launch again. | The missile keeps its target in the game data during the support |
| AI pilots fly to a target but do not get a lock | We examine this in the flight checks, as with the AGMs |
| Fighters that are difficult to see find each other late, so the battles become close fights | This is the purpose. We look at the pace in flight. |
| A C-75 with a radar makes the AAM-36 too strong | We measure battles with and without it. Then we decrease the quantity of targets first. |
| The larger drag also changes missiles from ground units | We change it only for missiles that an aircraft launches |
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
| Select targets with a VT-7, an FS-12 and a KR-67. Launch at each one. The label always shows the next target. | 10 to 13, 26 |
| With an FS-12, launch at two targets and select a third one. `RADAR FULL` goes away at the handoff. | 27 |
| Launch an AAM-36 with the radar of a friendly C-75. Destroy the C-75 during the flight. | 4, 14 to 17 |
| Look for an infrared lock from the front, from the side and from behind, with low and full power of the target | 18, 19 |
| Fly behind an enemy without a selection. The diamond goes to the enemy, and the launch is possible. Without an enemy in the circle, it is not. | 22 |
| Do the same with a friend in the circle, and with a selected target that is at the side or too far | 28 |
| Defend against an infrared missile with flares only, and then with flares, low power and a turn | 23, 24 |
| Launch at high and at low altitude, and compare the distance that the missile flies with the range scale | 40, 41 |
| Measure all missiles again with the cases of the weapon tests | 23, goals |
| Watch AI pilots: two against two, four against four, and with different persons | 30 to 36 |

## 9. Decisions and questions

### Questions

| | Question | Proposal |
|---|---|---|
| 1 | What does the lock symbol tell? A: who guides the missile. B: which sensor, with four symbols. | A. The pilot already knows the sensor, because it depends on the weapon. "Must I stay or can I leave?" is the more important information, and two symbols are easier to see than four. |
| 2 | Do you agree with the quantity of targets for each radar? | 1, 2, 4, 6, and 8 for the C-75 |
| 3 | You selected a target, but the seeker of an infrared missile cannot see it. Can the seeker then take a different enemy in front of you? | Yes. The diamond and the label show clearly which one it is. |
| 4 | Do you agree with the goals for the strength, and with flares that work only together with low power and a turn? | Yes. The pilot who defends must work, but can escape. |

### Decisions

| Decision | Reason |
|---|---|
| The MMR-S3 is a MICA IR, not an R-27T | In the game it is 3.0 m long, has a mass of 100 kg, and steers with its engine. The MICA has 3.1 m and 112 kg. The R-27T is two times as heavy. |
| The MMR-S3 launches only with a lock, as the R-27T does. The real MICA can also launch without one. | Without a lock, it would be a radar missile without a warning, and the target could not react |
| The AAM-36 can use the radar of a friend, also of a C-75 | It is the design of the real missile. AIR-14 to AIR-17 limit it: somebody must always support the missile, and the enemy can attack the friend. |
| The range comes from the energy of the missile, but stays shorter than the real one | Altitude and speed become important. The maps of the game are too small for the real ranges. |
| Infrared missiles can launch without a selected target, but not without a lock | It is quick in a turning fight, and the F-15, the F-16 and the F/A-18 can do it |
| We use the radar signal of the original game | It already makes a stealth aircraft difficult to see, and a target that flies across the path of the missile with a jammer |
| The view of the radar for a supported target is larger than for the search | With 30°, a turn away from the enemy is almost not possible |
| `SHOOT` means that the target cannot escape | The pilot sees the difference between a possible launch and a good launch |
| One circle shows the launch angle and the limit of the radar | The pilot learns one rule: keep the dot in the circle. A separate scale is not necessary. |
| The course is an arrow below the range scale, as on the Su-27 | We rejected a short line, a triangle on the symbol, a triangle on the circle and a letter. With more than one target, the arrow belongs to the next target, as the scale does. |
| The range scale shows only the next target | One press launches one missile. Bombs keep the longer arrow for all targets, because they drop on all of them. |

### Sources

| Fact | Source |
|---|---|
| HUD of the F-15C | [DCS F-15C manual](https://www.digitalcombatsimulator.com/upload/iblock/1ad/F-15C%20DCS%20Flaming%20Cliffs%20Flight%20Manual%20EN.pdf), pages 53 to 62 |
| HUD of the F-16C, and the quantity of targets | [Falcon BMS weapon manual](https://cdn.falcon-bms.com/docs/4.37/TO%201F-16CMAM-34-1-1%20BMS.pdf), pages 607 to 640 |
| HUD of the F/A-18C | [DCS F/A-18C manual](https://www.digitalcombatsimulator.com/upload/iblock/ea9/lxf69u2uk1fhqq7ndb55z9egzabe8hdg/DCS%20FA-18C%20Early%20Access%20Guide%20EN.pdf), pages 271 to 293 |
| HUD of the Su-27. The R-27T needs a lock before the launch and has no datalink. | [DCS Su-27 manual](https://www.digitalcombatsimulator.com/upload/iblock/ed7/Su-27%20DCS%20Flaming%20Cliffs%20Flight%20Manual%20EN.pdf), pages 51 to 58 and 124 |
| Crank, and the decision to leave or to continue after a launch | [Article on long-range air combat](https://migflug.com/afterburner/bvr-air-combat-explained-beyond-visual-range-f-pole-no-escape-zone/) |
| Meteor: engine power until the impact, and target data from others | [MBDA data sheet](https://mbdainc.com/wp-content/uploads/2025/03/2023-METEOR-datasheet.pdf), [Saab](https://saab.com/products/meteor) |
| Ranges, speeds and masses | Wikipedia: [Meteor](https://en.wikipedia.org/wiki/Meteor_(missile)), [AMRAAM](https://en.wikipedia.org/wiki/AIM-120_AMRAAM), [MICA](https://en.wikipedia.org/wiki/MICA_(missile)), [R-27](https://en.wikipedia.org/wiki/R-27_(air-to-air_missile)), [Stinger](https://en.wikipedia.org/wiki/FIM-92_Stinger). Also [Deagel](https://deagel.com/Weapons/Mica/a001128) and [The Defense Watch](https://thedefensewatch.com/comparison/aim-120-amraam-vs-aim-9x-sidewinder/). |

The manuals are for simulators. For the missile data, we read only the summaries of a search. The official US manuals for air combat did not load. We look for a primary source again before we write the code for the AI pilots.
