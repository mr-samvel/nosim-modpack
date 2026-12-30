# Bombs

**Status:** Draft, 2026-12-30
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
- **BMB-3:** The computer calculates the drop from the current speed and climb. Thus a drop in a climb (loft) goes farther.
- **BMB-4:** For the drop, the datalink is sufficient. Line of sight and own sensors are not necessary.
- **BMB-5:** The calculation includes terrain, wind and the drag of the bomb.
- **BMB-6:** A bomb does not explode if it falls for less than its arming time. The HUD shows `TOO LOW` before the drop. The drop is still possible.

### PAB

- **BMB-7:** The bomb falls without guidance. Its fins turn the nose into the direction of flight.
- **BMB-8:** A short time before the impact, the seeker starts. It looks for enemy ground units and ships in the *correction area* around the impact point.
- **BMB-9:** The correction area is the area that the bomb can really reach with its fins in that time. It is small, and never larger than the limit in section 6. A faster fall gives a larger area.
- **BMB-10:** The seeker takes a selected target in the area. If there is none, it takes the unit that is nearest to the impact point.
- **BMB-11:** Each of your bombs takes a different unit. If there are more bombs than units, the bombs share them.
- **BMB-12:** If the area is empty, the bomb continues to fall to the impact point.
- **BMB-13:** With more than one selected target, the computer drops one bomb for each target along your path. If you hold the trigger after the last one, more bombs fall at the ripple interval.

### PAB with wings

- **BMB-14:** At the drop, the bomb gets a stored position: the selected target, or the point at the center of the sight. It glides there. Then BMB-8 to BMB-12 apply.
- **BMB-15:** The bomb does not get a new position in flight. A target that drives away escapes.
- **BMB-16:** While you hold the trigger, one bomb goes to each selected target that the bombs can reach, in all directions.
- **BMB-17:** The range depends on height and speed, as for the real bomb.

### GPO-500

- **BMB-18:** The bomb accepts one target and drops one bomb for each press.
- **BMB-19:** The bomb falls without guidance until the *laser time* before the impact. Then it follows the laser, as in CORE-12 to CORE-14.
- **BMB-20:** Your laser starts at that moment automatically. The laser of a teammate can replace it. Thus the bombers, which have no laser, can also use this bomb.
- **BMB-21:** The fins move fully or not at all. Thus the bomb moves from side to side while it follows the laser.
- **BMB-22:** Without a laser, it is an unguided bomb. It has no seeker for BMB-8.

### GPO-2P

- **BMB-23:** The bomb gets a stored position as in BMB-14, and guides itself there. It has no wings, so you must drop near the correct moment. It dives steeply at the end.
- **BMB-24:** If a laser is on its target in the last seconds, it follows the laser. Without a laser, it continues to the stored position.
- **BMB-25:** It goes into the target and explodes after a delay.

### Other bombs

- **BMB-26:** The GBM-500LR glides to one stored position. It opens near this position. Each submunition looks for its own vehicle in the *search area*, and each takes a different one.
- **BMB-27:** The Demolition Bomb guides itself to one stored position. It has no seeker. It explodes above the ground.
- **BMB-28:** The GPO-N has no guidance. It uses BMB-1 to BMB-6, one bomb for each drop, and a long hold time.
- **BMB-29:** After the drop of a GPO-N, the HUD shows the time to the explosion and if you are far enough away.

### Damage

- **BMB-30:** Each bomb has a preferred target. The table in section 6 gives the result that we want.

## 4. HUD

| Mode | Symbols |
|---|---|
| CCIP | A fall line from the flight path marker to the impact point, with the circle of the bomb at its end |
| CCRP | A vertical line through the target, a mark that moves down to the drop, and the same circle around the target |
| Glide bomb | A scale with the shortest and the longest distance that the bomb can reach now |

The circle always has the real size of the area on the ground. It changes with height, speed and distance:

| Bomb | Circle |
|---|---|
| PAB | Correction area (BMB-9) |
| GBM-500LR | Search area |
| Demolition Bomb, GPO-N | Area in which the explosion destroys trucks |
| GPO-500, GPO-2P | No circle, only a small cross |

Units in the circle have filled symbols, as in [CORE-39 and CORE-40](core.md#units-near-the-sight). For the PAB, only the unit that the next bomb will take has a filled symbol. Thus you see the result before the drop.

| Text | Cause |
|---|---|
| `TOO LOW` | The bomb would not explode (BMB-6) |
| `OUT OF RANGE` | A glide bomb cannot reach the position |
| `NO LASER` | GPO-500: no laser can be on the target at the impact. It falls without guidance. |
| `HOLD` | CCRP: the computer drops the bomb if you hold the trigger |

| Status word | Meaning |
|---|---|
| `FALL` | The bomb falls without guidance |
| `GLIDE` | The bomb flies to its stored position |
| `SEEKER` | The seeker has a target |
| `LASER IN` | GPO-500: the time until it needs the laser |
| `LASER`, `NO LASER` | As in [AGM](agm.md#4-hud) |

## 5. AI

- **BMB-31:** An AI pilot uses the same rules. The original AI drops up to 2 seconds too early or too late, which is 400 m. It must thus drop at the correct moment.
- **BMB-32:** An AI pilot drops the GPO-500 only if a laser can be on the target at the impact.
- **BMB-33:** AI bombers drop a row of PABs on a group.

## 6. Numbers

| Value | PAB-125 | PAB-250 | PAB-80LR | PAB-250LR | Reason |
|---|---|---|---|---|---|
| Seeker time | 3 s | 3 s | 3 s | 3 s | Calculated: the fins can correct 50 to 60 m from 500 to 2000 m of height |
| Limit of the correction area | 60 m | 60 m | 60 m | 60 m | It must feel like a dumb bomb |
| Ripple interval | 0.15 s | 0.15 s | 0.25 s | 0.3 s | Original values |
| Longest range from 12 km of height | - | - | 110 km | 80 km | Published ranges of the real bombs |
| Range from 2 km of height | - | - | 23 km | 16 km | Result of the line above |

| Other values | Default | Reason |
|---|---|---|
| Laser time, GPO-500 | 10 s | Real bombs of this type fall short if the laser is on too early |
| GBM-500LR: distance at which it opens | 0.6 km | It was 2.5 km. The bomb must come near the defenses. |
| GBM-500LR: search area | 300 m | It was 400 m |
| Hold time, GPO-N | 2 s | The drop is a deliberate action |
| Arming time | 3 to 4 s, GPO-N 8 or 16 s | Original values |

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
| Trucks, radars, light vehicles | Good, also near the target | Good, also near the target | Good, large area | Direct hit only |
| Armored vehicles | Direct hit, or very near | Good | Good | Direct hit only |
| Tanks | Direct hit only | Direct hit, or very near | Good | Direct hit only |
| Pillboxes, infantry bunkers | Weak: 3 to 4 bombs | Direct hit: 1 to 2 bombs | Good | Good |
| Hangars, factories | Weak | 3 to 4 bombs | Good: 1 to 2 bombs | Good |
| Aircraft shelters, munitions bunkers, underground hangars | No effect | No effect | Almost no effect | Good: 1 bomb |

The kill distance of the PAB-125 against a tank is now 11 m. For "direct hit", it must be 3 m or less.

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
| Select five vehicles along your path and hold the trigger. One bomb falls for each. | 2, 13 |
| Drop in level flight, then in a climb of 30°. The second bomb lands farther away. | 3 |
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

- **Core:** a symbol gets a small `L` at its left side while a teammate lases the unit, if the selected weapon can use this laser. Today the HUD does not show it. This also helps the AGM-48.
- **Vision:** bombs with a stored position can use the datalink. The price is that the position does not change after the drop.
- **Vision:** glide bombs do not keep their original range.

## 10. Decisions and questions

| Decision | Reason |
|---|---|
| The PABs have no laser guidance | All PABs have the same optical seeker |
| The PABs prefer selected targets | In a carpet, all bombs could go to the same unit |
| The correction is small, and the HUD shows it | The PABs must feel like dumb bombs |
| The datalink is sufficient for the drop | The computer and the stored position need only a position |

Open questions:

1. Is the GPO-N unguided? Proposal: yes. The older B61 bombs fall without guidance and miss by 110 to 170 m, which is not important for this yield. The bomb of the game also has a parachute, as the older versions have.
2. Is a correction of 60 m at most, in 3 seconds, small enough?
3. Is the damage table correct?
4. Is the `L` the correct mark for the laser of a teammate?
