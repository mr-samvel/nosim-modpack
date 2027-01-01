# Bombs

**Status:** Agreed, 2026-12-30
**Read first:** [Core](core.md) for the trigger, the laser and the HUD. [Rockets](rockets.md#impact-sight) for the impact sight. [Game notes](01-game-notes.md#4-guidance) for the original behavior.

## 1. Purpose

In the original game, all bombs do the same job. The pilot selects targets and drops, and each bomb steers to its target. The aim has almost no effect: in our tests, bombs that fell 3.5 km too early still hit the target.

This module gives a different job to each bomb:

| Bomb | Job | Real weapon |
|---|---|---|
| PAB-125, PAB-250 | Dumb bomb with a small correction at the end | Mk 81 and Mk 82, with a seeker that does not exist |
| PAB-80LR, PAB-250LR | The same, with wings | StormBreaker, JDAM-ER |
| GPO-500 | Laser-guided bomb for one target | GBU-16 |
| GPO-2P | Bunker buster | GBU-50 |
| GBM-500LR | Glide bomb against a group of vehicles | JSOW with submunitions |
| Demolition Bomb | Very large explosion in the air | GBU-43 MOAB |
| GPO-N | Unguided nuclear bomb | B61, older versions |

We do not change:

- the quantity of bombs that an aircraft can carry
- the yield of the nuclear bombs and of the Demolition Bomb
- the defenses

## 2. In the cockpit

### PAB: dive at a group

1. You select the PAB-250 and dive. The HUD shows a fall line with a circle at its end.
2. You put the circle on a truck. Its symbol becomes filled.
3. You press the trigger. One bomb falls. Three seconds before the impact, its seeker finds the truck and corrects the last meters.

### PAB: carpet

1. You select a row of vehicles and fly level to them. The HUD shows a line to the first one, and the time to the drop.
2. You hold the trigger. The computer drops one bomb for each vehicle, at the correct moment.
3. A vehicle to the side of your path gets no bomb.

### GPO-500: drop, turn, lase

1. You select one building. You follow the line and hold the trigger. The bomb falls.
2. You turn away. The status shows `LASER IN 9s`.
3. The status changes to `LASER 10s`. Your laser is on. You keep line of sight until the impact.

## 3. Rules

### Two ways to drop

- **BMB-1:** Without a selected target, or in a dive, the HUD shows where the bomb lands (CCIP). The bomb drops when you press the trigger.
- **BMB-2:** With a selected target, and level or in a climb, the HUD shows a line to the target (CCRP). You hold the trigger, and the computer drops the bomb at the correct moment. If you release the trigger, nothing drops.
- **BMB-39:** While you hold the trigger, the way to drop does not change. If the nose goes down during CCRP, the computer still waits for the correct moment.
- **BMB-3:** The computer calculates the drop from the current speed and climb. Thus a drop in a climb (loft) goes farther.
- **BMB-40:** If the bomb cannot reach the target from the current course, the HUD shows `STEER`, three arrows and the cross. There is no `HOLD` and no time. Far from the target, 5° of error are permitted. Near the drop, the course must be accurate.
- **BMB-41:** A range scale shows the targets and the limits of the bomb early: `DROP` for a level drop, `MAX` for a glide bomb, and `LOFT`. It is the same scale as for missiles, at the same place.
- **BMB-34:** `HOLD` and the thick line appear 10 seconds before the drop. Until then, the range scale shows the distance. If a loft is also not possible in the next 10 seconds, the HUD shows `NO RANGE` and the cross.
- **BMB-42:** The moment when you press the trigger selects the way to drop. If you press it before `HOLD`, you get a loft: the HUD tells you when to pull up, and to which angle, and the bomb drops in the climb. If you press it at `HOLD` or later, you get a level drop. If you release the trigger, the loft stops.
- **BMB-44:** If you asked for a loft but stay level, the computer drops the bomb as in a level drop.
- **BMB-4:** For the drop, the datalink is sufficient. Line of sight and own sensors are not necessary.
- **BMB-5:** The calculation includes terrain, wind and the drag of the bomb. It also includes how the speed and the climb of the aircraft change until the bomb leaves its rack.
- **BMB-6:** A bomb does not explode if it falls for less than its arming time. The HUD shows `TOO LOW` before the drop. The drop is still possible.

### PAB

- **BMB-7:** The bomb falls without guidance. Its fins turn the nose into the direction of flight.
- **BMB-8:** A short time before the impact, the seeker starts. It looks for enemy ground units and ships in the *correction area* around the impact point.
- **BMB-9:** The correction area is the area that the bomb can really reach with its fins in that time. It is small, and never larger than the limit in section 6. A faster fall gives a larger area.
- **BMB-10:** The seeker first looks for the units that were selected **at the moment of the drop**. If none of them is in the area, it takes the unit that is nearest to the impact point. A later change of the selection has no effect.
- **BMB-11:** Each of your bombs takes a different unit. If there are more bombs than units, the bombs share them.
- **BMB-12:** If the area is empty, the bomb continues to fall to the impact point.
- **BMB-13:** While you hold the trigger, the computer drops one bomb for each selected target along your path. After the last one, no more bombs fall. For a carpet of bombs, do not select targets: then a held trigger drops bombs at the ripple interval.

### PAB with wings

- **BMB-14:** At the drop, the bomb gets a stored position: the selected target, or the point at the center of the sight. It glides there. Then BMB-8 to BMB-12 apply.
- **BMB-15:** The bomb does not get a new position in flight. A target that drives away escapes.
- **BMB-16:** While you hold the trigger, one bomb goes to each selected target that the bombs can reach, in all directions. For a second bomb on the same target, press the trigger again.
- **BMB-17:** The range depends on height and speed, as for the real bomb.
- **BMB-43:** If you press the trigger while the target is out of range, you also get a loft. The bomb leaves as soon as it can reach the target. The scale shows `LOFT` only if a loft gives 15% more range or more, thus at low height and high speed.

### GPO-500

- **BMB-18:** The bomb accepts one target and drops one bomb for each press.
- **BMB-19:** The bomb falls without guidance until the *laser time* before the impact. Then it follows the laser, as in CORE-12 to CORE-14.
- **BMB-20:** Your laser starts at that moment automatically. The laser of a teammate can replace it. Thus the bombers, which have no laser, can also use this bomb.
- **BMB-21:** The fins move fully or not at all. Thus the bomb moves from side to side while it follows the laser.
- **BMB-22:** Without a laser, it is an unguided bomb. It has no seeker for BMB-8.

### GPO-2P

- **BMB-35:** The GPO-2P does the same job as the GPO-500, with a head that goes through concrete. As in the real bomb, the thick steel leaves space for only 20% more explosive. The price is its mass, its cost and the small quantity that an aircraft can carry.
- **BMB-23:** The bomb gets a stored position as in BMB-14, and guides itself there. It has no wings, so you must drop near the correct moment. It dives steeply at the end.
- **BMB-24:** If a laser is on its target in the last seconds, it follows the laser. Without a laser, it continues to the stored position.
- **BMB-25:** In a structure, it goes in and explodes after a delay. On all other targets and on the ground, it explodes at the impact. Thus it is a little better than the GPO-500 against soft targets, and much better against hard structures.

### Other bombs

- **BMB-26:** The GBM-500LR glides to one stored position. It opens at 1 km. Each submunition looks for its own vehicle in the *search area*, and each takes a different one.
- **BMB-27:** The Demolition Bomb guides itself to one stored position. It has no seeker. It explodes above the ground.
- **BMB-28:** The GPO-N has no guidance. It uses BMB-1 to BMB-6, one bomb for each drop, and the hold time of section 6.
- **BMB-29:** After the drop of a GPO-N, the HUD shows the time to the explosion and if you are far enough away.

### Damage

- **BMB-30:** Each bomb has a preferred target. The table in section 6 gives the result that we want.

### Interception

- **BMB-37:** A bomb that a defense destroys explodes. The explosion pushes the bombs near it with a realistic strength.
- **BMB-38:** This explosion never sets off other bombs from the same aircraft. Thus there is no chain reaction in a row.

## 4. HUD

The bomb sight is not the rocket sight. The F-16 and VTOL VR give ideas, but the parts agree with our other symbols: thin green lines, filled units, and a thick part that shows what is left.

We selected option B: the thick part of the line becomes shorter.

![Bomb sight, two options](images/bombs-1-sights.png)

![Loft](images/bombs-5-loft.png)

![The other cases](images/bombs-2-other.png)

![Steering, range scale and loft](images/bombs-6-steering.png)

These pictures are from before the [HUD texts](04-hud-symbols.md) became shorter. The table and that spec are correct.

| Case | Symbols |
|---|---|
| Dive (CCIP) | A fall line from the flight path marker to the impact point, with a circle at its end. The circle is also visible on the instrument panel, because the impact point is frequently 13 to 15 degrees below the path. Farther down, the line is dashed and has no circle. |
| Level (CCRP) | The same circle around the target, and the fall line above it. The thick part of the line shows the time to the drop. It appears at 10 seconds. |
| Wrong course | The line is dashed and shows where to fly. Three arrows show the side. |
| Range scale | The scale of the game for missiles. Its upper end is the farthest limit: `LOFT`, or `DROP` or `MAX` if a loft does not help. If there is a loft, the nearer limit is a mark on the scale. `TGT` shows the nearest and the farthest selected target. A target above the upper end is out of range. |
| Target out of view, also in a loft | The line hangs below the flight path marker and shows the time in the same way |
| Loft, you hold the trigger | A gate at the climb angle |
| Loft, 2 seconds before the pull-up | A thick ring flashes around the flight path marker and closes fully onto it, with a tone |
| Loft, pull up | Three wide arrows that move to the gate |
| Dive, near the lowest height | A staple comes down the fall line. At the circle, the bomb is too low, and the circle gets an X. |
| Row of targets | The circle goes from target to target. A target that is too far to the side is dim. |
| Glide bomb | A circle around each target that the bomb can reach, and the maximum range now |
| GPO-N after the drop | The thick part is the distance that you still need |

The circle always has the real size of the area on the ground. It changes with height, speed and distance:

| Bomb | Circle |
|---|---|
| PAB | Correction area (BMB-9) |
| GBM-500LR | Search area |
| Demolition Bomb, GPO-N | Area in which the explosion destroys trucks |
| GPO-500, GPO-2P | No circle |

For the PAB, only the unit that the next bomb will take has a filled symbol. Thus you see the result before the drop. The groups near the circle divide, as in [CORE-39](core.md#units-near-the-sight).
| Text | Cause |
|---|---|
| `NO RANGE` | The target is too far, also for a loft. A glide bomb: also too near. |
| `STEER` | The course does not go to the target |
| `HOLD` | CCRP: the computer drops the bomb if you hold the trigger. With the countdown at the right. |
| `LOFT` | You hold the trigger for a loft |
| `NO LASER` | GPO-500: no laser can be on the target at the impact. It falls without guidance. It replaces `HOLD`. |
| `TOO LOW` | The bomb would not explode (BMB-6). No cross, because the drop is possible. |
| `IN RANGE` | Glide bomb: a press drops the bombs |
| `TOO CLOSE`, `SAFE` | GPO-N after the drop: your distance from the explosion. With the time to it at the right. |

| Status word | Meaning |
|---|---|
| `FALL` | The bomb falls without guidance |
| `GLIDE` | The bomb flies to its stored position |
| `SEEKER` | The seeker has a target |
| `LASER IN` | GPO-500: the time until it needs the laser |
| `LASER`, `NO LASER` | As in [AGM](agm.md#4-hud) |

The target of a GPO-500 has the [dot](core.md#lock-symbol) only in the laser time, when the bomb needs the laser. The GPO-2P can also follow a laser, but does not need it. Thus it never has the dot.

## 5. AI

- **BMB-31:** An AI pilot uses the same rules, and it makes errors as a person does. Each attack gets a random error in the aim, and a pilot with less skill gets a larger one. Thus some bombs miss.
- **BMB-36:** The original AI drops up to 2 seconds too early or too late, which is 400 m, because the bomb corrects it. The new error must be much smaller, but not zero.
- **BMB-32:** An AI pilot drops the GPO-500 only if a laser can be on the target at the impact.
- **BMB-33:** AI bombers drop a row of PABs on a group.

## 6. Numbers

| Value | PAB-125 | PAB-250 | PAB-80LR | PAB-250LR | Reason |
|---|---|---|---|---|---|
| Seeker time | 3 s | 3 s | 3 s | 3 s | Calculated: the fins can correct 50 to 60 m from 500 to 2000 m of height |
| Limit of the correction area | 40 m | 40 m | 40 m | 40 m | It must feel like a dumb bomb. The larger explosion helps with small errors. |
| Ripple interval | 0.15 s | 0.15 s | 0.25 s | 0.3 s | Original values |
| Longest range from 12 km of height | - | - | 110 km | 80 km | Published ranges of the real bombs |
| Range from 2 km of height | - | - | 23 km | 16 km | Result of the line above |

| Other values | Default | Reason |
|---|---|---|
| Laser time, GPO-500 | 10 s | Real bombs of this type fall short if the laser is on too early |
| GBM-500LR: distance at which it opens | 1 km | The original value is 2.5 km. A later opening gives the defenses more time. See the test below. |
| GBM-500LR: search area | 300 m | It was 400 m |
| Hold time, GPO-N | 1 s | The drop is a deliberate action |
| Aim error of an AI pilot with full skill | 25 m on average | Estimate. We compare it with the drops of the player. |
| Row of an AI pilot | 3 PABs for each target, or 6 with a load of 24 or more | A row compensates for the aim error |
| Arming time | 3 to 4 s, GPO-N 8 or 16 s | Original values |
| Push of an explosion on a falling bomb | 0.7 m/s for a PAB-250 at 27 m from another one | Estimate, not from published data. The original value is 12.6 m/s, which moves the bomb more than 100 m. It increases with the explosive^(2/3) and the side area of the bomb, and decreases with the distance and the mass. |

### Loft of a glide bomb

How much farther a glide bomb goes with a loft of 30°. The smaller number is for the PAB-80LR:

| Height | 200 m/s | 270 m/s |
|---|---|---|
| 300 m | 8 to 16% | 27 to 35% |
| 1000 m | 3 to 13% | 19 to 26% |
| 2000 m | 1 to 6% | 14 to 20% |
| 4000 m | -4 to 5% | 6 to 12% |

A loft has a price: the bomb arrives slowly, at 60 to 140 m/s, and flies for approximately 2 minutes. Thus it is an easy target for the defenses.

### GBM-500LR: opening distance

Four bombs attack a defended tank in the original game. How frequently the tank is destroyed, 6 trials each:

| Opens at | No defense | CRAM | gun | infrared SAM | radar SAM | long-range SAM | CRAM + radar SAM |
|---|---|---|---|---|---|---|---|
| 2.5 km | 100% | 100% | 100% | 100% | 83% | 83% | 67% |
| 1.2 km | 83% | 17% | 83% | 100% | 17% | 0% | 0% |
| 0.6 km | 100% | 0% | 100% | 100% | 0% | 0% | 0% |

Thus the original bomb must open early. With the [balance of Core](core.md#balance), it opens at 1 km: a CRAM then stops 25% of single bombs, and four bombs always destroyed the tank.

### Explosion

The *kill distance* is the distance at which the explosion alone destroys the unit. In the Rockets module we made it larger, but the bombs still have the original values. Thus the PAB-125 with 100 kg of yield is not better than the AGR-24 with 10 kg:

| Kill distance | AGR-18 | AGR-24 | PAB-80LR | PAB-125 | PAB-250 | GPO-500 | GPO-2P |
|---|---|---|---|---|---|---|---|
| Trucks, original | 15 m | 21 m | 20 m | 22 m | 27 m | 34 m | 43 m |
| Trucks, goal | - | - | 28 m | 33 m | 42 m | 55 m | 58 m |
| Trucks, measured | - | - | 28 m | 32 m | 40 m | 50 m | 55 m |
| Armored vehicles, now | 8 m | 12 m | 17 m | 18 m | 23 m | 29 m | 36 m |
| Tanks, original | 0 m | 0 m | 10 m | 11 m | 13 m | 17 m | 22 m |
| Tanks, goal | - | - | 3 m | 3 m | 6 m | 12 m | 15 m |
| Tanks, measured | - | - | 6 m | 6 m | 6 m | 12 m | 14 m |

The relation between the bombs is real: the distance increases with the cube root of the explosive. The real bombs have 44 kg (Mk 81), 87 kg (Mk 82), 202 kg (GBU-16) and 240 kg (BLU-109, the penetrator of the GBU-50). The game gives the GPO-2P two times the explosive of the GPO-500. We decrease it to the real relation.
The start value of 42 m for the PAB-250 is our estimate. Armored vehicles keep their values.

### Damage

These are 6 trials for each number in the original game, with one bomb and a direct hit. All bombs destroy vehicles.

| Destroyed | Pillbox | Infantry bunker | Large factory | Aircraft shelter | Munitions bunker |
|---|---|---|---|---|---|
| PAB-80LR | 67% | 100% | 0% | 0% | 0% |
| PAB-125 | 100% | 33% | 0% | 0% | 0% |
| PAB-250 | 100% | 33% | 0% | 0% | 0% |
| GPO-500 | 100% | 100% | 100% | 33% | 100% |
| GPO-2P | 100% | 67% | 100% | 100% | 100% |

Thus the game already protects the hardest structures from small bombs. But the GPO-500 destroys almost everything, so the GPO-2P has no job. We want this result:

| Target | PAB-80LR, PAB-125 | PAB-250, PAB-250LR | GPO-500 | GPO-2P |
|---|---|---|---|---|
| Trucks, radars, light vehicles | Good, also near the target | Good, also near the target | Good, large area | Good, but expensive |
| Armored vehicles | Good | Good | Good | Good, but expensive |
| Tanks | Direct hit only | Direct hit, or very near | Good | Good, but expensive |
| Pillboxes, infantry bunkers | Weak: 3 to 4 bombs | Direct hit: 1 to 2 bombs | Good | Good |
| Hangars | Good: 1 bomb | Good: 1 bomb | Good | Good |
| Factories | Weak | 3 to 4 bombs | Good: 1 to 2 bombs | Good |
| Aircraft shelters, munitions bunkers, underground hangars | No effect | No effect | Almost no effect | Good: 1 bomb |

With the mod, 12 trials for each number. How frequently one bomb / four bombs destroy the target. The GPOs and the Demolition Bomb always drop one bomb.

| Bomb | Vehicles | Pillbox | Infantry bunker | Hangar | Large factory | Shelter, munitions bunker |
|---|---|---|---|---|---|---|
| PAB-80LR | 100% / 100% | 0% / 67% | 0% / 58% | 100% / 100% | 0% / 42% | 0% / 0% |
| PAB-125 | 95% / 97% | 0% / 67% | 0% / 50% | 100% / 100% | 0% / 42% | 0% / 0% |
| PAB-250 | 100% / 92% | 42% / 100% | 50% / 58% | 100% / 100% | 0% / 100% | 0% / 0% |
| PAB-250LR | 97% / 97% | 42% / 100% | 58% / 58% | 100% / 100% | 0% / 100% | 0% / 0% |
| GBM-500LR | 100% / 100% | 100% / 100% | 67% / 58% | 100% / 100% | 42% / 100% | 0% / 0% |
| GPO-500 | 100% | 100% | 100% | 100% | 100% | 0% |
| GPO-2P, Demolition Bomb | 100% | 100% | 100% | 100% | 100% | 100% |

### Performance

At 120 FPS, a frame has 8.3 ms. The bomb sight costs 0.02 ms for each frame, and 36 falling bombs together cost 0.04 ms.

## 7. Technical approach

- **Flight:** we calculate the fall as in the Rockets module, with the data of each bomb. The game steers a bomb only by its nose, which corrects too little in the last seconds. We use our own correction, with the lift and the drag of the game.
- **Glide:** we increase the drag of the wings until the range agrees with section 6.
- **Sight:** we use the parts of the impact sight and the groups near the sight.
- **Damage:** we change the values of the bombs, not of the targets. If this is not possible without an effect on other targets, we change this section first.

| Risk | Action |
|---|---|
| The correction area on the HUD is not the real one | We compare it with real drops at different heights, speeds and dive angles |
| The impact point is below the HUD in level flight | CCRP shows the target. CCIP is for dives. |
| 68 bombs in one pass cost frames | We measure the frame time of a full row, compared with the original game |
| The AI does not hit without guidance | We measure AI attacks before and after |
| The numbers of the seeker and of the glide are only calculated | We measure them in flight before we agree on the final values |

## 8. Flight checks

| Check | Rules |
|---|---|
| Dive at one truck and drop. Then drop so that the truck is just outside the circle. The bomb misses. | 1, 7 to 9, 12 |
| Put two trucks in the circle and drop two bombs. Each bomb takes a different truck. | 11 |
| Select the farther truck and drop one bomb. It takes the selected truck. | 10 |
| Select five vehicles along your path and continue to hold the trigger. Five bombs fall, and no more. | 2, 13 |
| Drop in level flight, then in a climb of 30°. The second bomb lands farther away. | 3 |
| Fly beside a target. The HUD shows `STEER` and the cross until the course is correct. | 40 |
| Press the trigger far from the target and follow the loft cues. Then do it again, but wait for `HOLD` and stay level. | 34, 42 |
| Hold the trigger at `HOLD` and push the nose down. The bomb does not leave early. | 39 |
| Fly low and fast at a target that a PAB-250LR cannot reach. Hold the trigger and pull up. | 43 |
| Fly very low. The HUD shows `TOO LOW`, and the bomb does not explode. | 6 |
| Drop two glide bombs at two targets in different directions. | 14, 16 |
| Drop a glide bomb at a truck that drives. The truck escapes. | 15 |
| Drop a GPO-500, turn away, and come back into line of sight for the last 10 seconds. | 18 to 21 |
| Do the same, but stay behind a hill. The bomb falls without guidance. | 22 |
| Drop a GPO-500 from a bomber at a target that a teammate lases. | 20 |
| Drop a GPO-2P on an aircraft shelter, without a laser. | 23 to 25 |
| Drop a GBM-500LR at a group of vehicles. | 26 |
| Drop each bomb on each target type of section 6. | 30 |
| Watch AI bombers and AI fighters. | 31 to 33 |

## 9. Changes in other specs

- **Core, laser mark:** a lased unit gets a mark. It is blue for the laser of a teammate and green for your own laser. The mark of a teammate shows only if the selected weapon can use this laser. A lased unit is never in a group (CORE-25). This also helps the AGM-48. We selected option E.

![Laser marks](images/bombs-4-laser-mark.png)
- **Core, structures:** while the selected weapon can attack structures, enemy structures have symbols, and you can select them from the HUD. Hard structures have a different symbol. A structure that the weapon cannot destroy has a small marker. We selected option A.

![Symbols for structures](images/bombs-3-structures.png)

- **Core, balance:** weaker CRAMs, and bombs that withstand more hits. See [Core](core.md#balance).
- **Core, AI:** the aim error of BMB-31 applies to all unguided weapons, thus also to the rockets.
- **Vision:** bombs with a stored position can use the datalink. The price is that the position does not change after the drop.
- **Vision:** glide bombs do not keep their original range.

## 10. Decisions and questions

| Decision | Reason |
|---|---|
| The PABs have no laser guidance | All PABs have the same optical seeker |
| The PABs prefer selected targets | In a carpet, all bombs could go to the same unit |
| The correction is small, and the HUD shows it | The PABs must feel like dumb bombs |
| The GPO-N has no guidance | The older B61 bombs also have none, and an error of 100 m is not important for this yield |
| The bomb sight has a line that becomes shorter | It gives our HUD its own identity |
| The pilot selects the loft with the moment of the press | Before, the computer started the loft cues, and the pilot confused them with a level drop |
| A held trigger never drops more bombs than selected targets | Before, more bombs fell after the last target, and the pilot wasted them |
| The datalink is sufficient for the drop | The computer and the stored position need only a position |

There are no open questions.
