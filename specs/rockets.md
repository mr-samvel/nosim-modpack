# Rockets

**Status:** Agreed, 2026-12-29
**Read first:** [Core](core.md) for the trigger, the laser and the HUD. [Game notes](01-game-notes.md#rockets) for the original behavior.

## 1. Purpose

In the original game, the two rockets do the same job: guided shots. Rockets without a laser fly almost straight and all hit the same point, and the HUD does not show that point.

This module gives a different job to each rocket:

| Rocket | Job | Real weapon |
|---|---|---|
| AGR-18 | Unguided salvo at an area with emplacements, trucks and light armored vehicles | S-8, Hydra 70: many small rockets |
| AGR-24 | Precise shots at armored targets, with the laser or with the impact sight | S-13, Zuni: few large rockets |

We do not change:

- the maximum launch range
- the damage and the penetration
- the motor of the AGR-24
- the quantity of rockets that an aircraft can carry
- the defenses, which do not shoot at a rocket without a target

## 2. In the cockpit

### Unguided: attack an area

1. You select the AGR-18. The HUD shows the impact sight.
2. You dive at a group of trucks. At first, it is one symbol with a number.
3. You move the sight to the group. The group divides, and each truck has its own symbol. The symbols in the circle become filled. The arc of the sight becomes shorter.
4. The end of the arc goes past the first line, so the trucks are near enough. You hold the trigger. The rockets launch in pairs, fall as real rockets, and land in the circle.
5. You pull the nose along the group, then you release the trigger and turn away.

### Guided: attack one target

1. You select the AGR-24 and an armored vehicle. Your laser starts to lase it, and the impact sight goes away.
2. You point the nose at it. The HUD shows `SHOOT`.
3. You press the trigger. One rocket launches, and the status shows `LASER 8s`. If you hold the trigger, one more rocket launches each 0.7 seconds.
4. You keep line of sight to the target until the impact. Then you select the next target.

## 3. Rules

### Guided or unguided

- **RKT-1:** The AGR-18 has no guidance. For the AGR-24, the launch is guided with a selected target, and unguided without one.
- **RKT-2:** The trigger operates in *ripple* mode. The first rockets launch immediately, without a hold time:

| Launch | AGR-18 | AGR-24 |
|---|---|---|
| Unguided, one short press | 2 rockets, one from each side | 1 rocket |
| Unguided, held trigger | 2 more rockets at each short interval | 1 more rocket at each short interval |
| Guided, one short press | - | 1 rocket |
| Guided, held trigger | - | 1 more rocket at each long interval |

- **RKT-3:** There is no lock. Without a selected target, the rocket always launches. The AGR-18 also launches with one.
- **RKT-24:** With a selected target, the AGR-24 launches only when the HUD shows `SHOOT`. With the large cross, a press does not launch. To launch without guidance, remove the target.
- **RKT-25:** If the target of the AGR-24 is destroyed or removed while you hold the trigger, the launches stop. They continue if you select a new target. For an unguided launch, press the trigger again.

### Laser guidance

These rules are for the AGR-24 only.

- **RKT-4:** A rocket follows only the laser of your aircraft. It does not use the laser of a teammate. Thus CORE-13 does not apply.
- **RKT-5:** Each rocket in flight looks for your laser. When it sees the laser, it follows it. It is not important if the laser was on at the launch.
- **RKT-6:** The rocket follows the laser until the impact, as in [CORE-12 and CORE-14](core.md#laser). It has no seeker phase.
- **RKT-7:** If the lased target is not in the laser view angle of the rocket, the rocket has no laser guidance.

### Flight

- **RKT-8:** Before a rocket sees a laser, it does not steer. It falls as a real rocket, and its fins turn the nose into the direction of flight.
- **RKT-9:** Each rocket gets a random error in its direction, the *spread*. The AGR-18 has a much larger spread than the AGR-24.
- **RKT-20:** The motor of the AGR-18 gives one short and strong push. After that, the rocket becomes slower quickly, because it is light. Thus it falls more than the AGR-24.
- **RKT-10:** If an obstacle is in the way, the rocket hits it.

### Impact sight

- **RKT-11:** The impact sight shows where a rocket lands if you launch it now. It includes terrain, buildings and the wind.
- **RKT-12:** The inner circle of the sight has the size of the spread. Almost all rockets of a salvo land in it. The circle of the AGR-24 is much smaller.
- **RKT-22:** The arc around the sight shows the distance to the impact point. It becomes shorter when you fly nearer. Each quarter is 1 km. Two lines outside the arc show the start and the end of a good attack.
- **RKT-13:** The HUD shows the sight only when the next launch is unguided and the landing gear is up. For the AGR-18, a selected target does not change the sight.
- **RKT-14:** If the impact point is farther than the maximum launch range, there is no sight, and the HUD shows `NO RANGE`. If the impact point is more than 20° from the nose, it is not on the HUD, and the text is `OUT OF ARC`. The launch is still possible.

### Units near the sight

- **RKT-23:** The units near the impact sight have separate symbols, and they are filled while they are in the inner circle, as in [CORE-39 and CORE-40](core.md#units-near-the-sight). This occurs only while the arc is not full. Farther away, the symbols cover each other.

### Explosion

- **RKT-15:** The explosion has a larger area of effect. The *kill distance* of section 6 replaces the original one for units with little armor. The maximum damage and the penetration do not change, so tanks, ships and bunkers are not easier to destroy.

## 4. HUD

![Rocket HUD](images/rockets-hud.svg)

The number below the sight is also the distance to the impact point.

For an unguided launch, the sight replaces the launch text. Only these texts can appear: the two texts of RKT-14, and `FRIENDLY` if you selected a friend with the AGR-18.
For the AGR-24 with a selected target, the text is the first cause of the [Core list](core.md#launch-text) that applies. The range scale and the large cross are the same as for missiles. With the cross, a press does not launch (RKT-24).
This module adds two texts:

| Text | Cause |
|---|---|
| `NO LASER` | Your laser is not on the target. It comes after `OLD POSITION` in the list. |
| `SHOOT` | Your laser is on the target, and the rocket can follow it |

There is no lock sound. While the text is `SHOOT`, the target has the circle of the [lock symbol](core.md#lock-symbol), because the laser guides the rocket. It has the dot while a guided rocket is in flight.

The missile status shows only guided launches. The time is always the time to impact.

| Word | Meaning | Work for the pilot |
|---|---|---|
| `LASER` | The rocket follows the laser | Keep line of sight to the target |
| `NO LASER` | The rocket falls, or it flies to the last lased point. Warning color. | Lase the target again |

## 5. AI

- **RKT-16:** An AI pilot does the same attacks as a player. It launches guided rockets only when the HUD of a player would show `SHOOT`.
- **RKT-17:** In a guided attack, it launches the quantity that the original game calculates for the target. It goes to the next target after the last impact.
- **RKT-18:** It attacks a group of weak targets with unguided rockets, in [rocket runs](#rocket-runs). The AGR-18 is always used in this way, also for one target.
- **RKT-21:** It does not attack a target that has too much armor for the AGR-18.
- **RKT-19:** If the target is too near for an attack, the pilot flies away first. It does not circle above the target.

RKT-17 is only for airplanes. For a guided attack, an AI helicopter uses the missile attack of the original game. It launches one AGR-24 at a time.

### Rocket runs

**Status:** Agreed, 2026-12-31. These rules make the unguided attacks of AI pilots similar to the real procedures.

**All aircraft**

- **RKT-26:** An attack is a run: approach, short dive, launch, break. The pilot breaks before the target and does not fly over it.
- **RKT-27:** The next run comes from a different direction, at least 45° from the last one.
- **RKT-28:** After the pilot sees the impacts, the aim error of the next ripple is smaller.

**Helicopters**

- **RKT-29:** The helicopter approaches low. It climbs only when it must see the target, then it starts a shallow dive.
- **RKT-30:** In one run it launches two times. First it launches two pairs to see where they land. Then it corrects the aim and launches the ripple.
- **RKT-39:** Near air defenses, a helicopter makes a bump attack. It stays low until just before the launch point, climbs only until it sees the target, and aims for some seconds only. It launches one ripple, also with a larger aim error, and then goes down immediately. If it gets no aim in this time, it breaks without a launch.
- **RKT-40:** If the rockets reach farther than the air defenses, the pilot launches from outside their range with a raised nose. A very brave pilot does not do this and flies nearer.
- **RKT-31:** It breaks to one side and flies low until it is away. Then it starts the next run.

**Airplanes**

- **RKT-32:** An airplane launches one ripple in each run, because it is too fast to see the impacts and correct in the same run. It corrects in the next run.
- **RKT-33:** Near enemy air defenses, the airplane approaches low, climbs near the target and dives (a pop-up attack). Without them, it dives from a larger height and at a steeper angle.

**Decisions of the pilot**

The situation and the person ([CORE-50 to CORE-52](core.md#person-of-an-ai-pilot)) decide the values of each run. Thus two pilots do not make the same attack.

- **RKT-34:** Near defenses, the pilot launches from farther away and breaks earlier. Without defenses, the pilot flies nearer. A brave pilot flies nearer in the two cases.
- **RKT-35:** The size of the ripple depends on the size of the group, on the habit of the pilot, and on the rockets that are left. A helicopter pilot does not launch the first pairs if the last run was accurate, and in a bump attack.
- **RKT-36:** The pilot selects the direction of the next run: few defenses, and hills that hide the approach. The group must be visible from the launch distance.
- **RKT-37:** Near strong defenses, a pilot often makes only one run and then leaves.
- **RKT-38:** No pilot holds the nose completely still. A pilot with less skill aims less steadily and needs more time to correct.

**Bump attack, usual values**

| Value | Into the range of the defenses | From outside their range (RKT-40) |
|---|---|---|
| Launch distance | 2 to 3 km | 100 to 250 m outside, 4.7 km at most |
| Start of the climb | 300 m before the launch point | 900 m before the launch point |
| Time to aim | 2 to 3 s, then also with a larger error | 5 to 9 s, with a small error |
| Break without a launch | After 2.5 times this time, or 9 s without a view | The same, or when the helicopter enters the range |

In low flight, the pilot flies over hills and bridges, and around towers and steep hills.

**Usual values without defenses.** The table shows them before the decisions of the pilot. In the test battles, helicopters launched from 1.5 to 2.9 km, airplanes from 1.8 to 3.7 km, and a ripple of AGR-18 had 6 to 24 rockets.

| Value | Helicopter | Airplane | Real procedure |
|---|---|---|---|
| Start of the climb | 4 km | Pop-up: as late as possible, near 6 km | Helicopter: 6 km |
| Dive angle | 6° | 13° pop-up, 23° from height | Helicopter: 3 to 5°. Airplane: 5 to 45° at low altitude, 20 to 60° above it |
| First launch | 2 km | 2.5 km | Helicopter: 5 km. Accuracy decreases beyond 1.0 to 1.2 km |
| Break | After the ripple, or at 1 km | After the ripple, at 0.8 km, or at 1.2 km without a launch | Helicopter: 3 km |
| AGR-18 in one run | 4, then 14 | 14 | Helicopter: at least two pairs, then at least five pairs |
| AGR-24 in one run | 1, then 4 | 4 | - |
| Next run | 50 to 130° from the last one | The same | A different direction each time |
| Aim error after the impacts | 40% of the last one | The same | - |

Our distances are shorter than the real ones, because the AGR-18 has a large spread. First we used 2.5 km and 4° for helicopters. The rockets arrived at a flat angle and landed up to 200 m from each other along the path.

**Results of the test battles** (six trucks in an area of 80 x 40 m):

| Value | Helicopter | Airplane |
|---|---|---|
| Center of a ripple from the center of the group | Usually less than 60 m, along the path | Less than 30 m |
| Deviation of the rockets, along the path | 50 to 80 m | 15 to 35 m |
| Time between two runs | 80 to 110 s | 45 to 60 s |

**Results near air defenses** (the same battles before and after RKT-39 and RKT-40: four SAH-46 with AGR-18, six trucks and one defense vehicle, 200 s, 16 helicopters for each number):

| Defense | | Helicopters lost | Trucks destroyed |
|---|---|---|---|
| Gun vehicle, range 4 km | Before | 15 | 5 of 24 |
| | After | 1 | 5 of 24 |
| Infrared missiles, range 10 km | Before | 7 | 9 of 24 |
| | After | 5 | 5 of 24 |

- Against the gun, most of the improvement comes from RKT-40. The bump attack alone did not help: all helicopters on flat ground were lost.
- Against the missiles, the difference is too small to be sure. The rockets cannot reach farther than these missiles.
- Near the gun, the pilots attack less frequently. In 200 s, 7 of 16 pilots launched.
- A helicopter that evades a missile stops its run. It starts again after that.
- The cost is 0.03 ms for each picture with four helicopters.
- The pilots who leave a place fly home and land, also with rockets left.

Sources: [FM 1-140, Helicopter Gunnery, 1996](https://www.bits.de/NRANEU/others/amd-us-archive/FM1-140(96).pdf), sections 7-3 and 7-8. [FM 3-04.126, Attack Reconnaissance Helicopter Operations, 2007](https://aviation-assets.info/wp-content/uploads/fm-3-04-126-attack-reconnaissance-helicopter-operations.pdf), sections 3-288 to 3-305 and table E-4. [JP 3-09.3, Close Air Support](https://www.bits.de/NRANEU/others/jp-doctrine/jp3_09_3ch1.pdf), chapter V.

## 6. Numbers

| Value | AGR-18 | AGR-24 | Reason |
|---|---|---|---|
| Maximum launch range | 6 km | 8 km | Original value |
| Minimum launch range, guided | - | 0.5 km | Original value, for the launch text |
| Unguided interval | 0.2 s for each pair | 0.3 s | AGR-18: the same quantity in each second as in the original game |
| Guided interval | - | 0.7 s | One second was too slow in the flight checks. The pilot can still see the result and stop. |
| Launch angle for `SHOOT` | - | 8°, at short range 2° for each km | Original value |
| Laser view angle | - | 10° | Original value |
| Burn time of the motor | 0.15 s | 1.5 s, original | An almost immediate push |
| Total push of the motor | 55% of the original | Original | The original AGR-18 is much faster than a real rocket |
| Air drag | 2 times the original | Original | A light rocket becomes slower quickly |
| Speed at which the rocket destroys itself | 100 m/s | 200 m/s, original | With 200 m/s, the AGR-18 does not reach its maximum range |
| Spread: half of the rockets land in | 5 m for each km | 1.5 m for each km | See below |
| Circle of the sight | 10 m for each km | 3 m for each km | Two times the spread. 94% of the rockets land in it. |
| Groups divide when a unit is in | 2.5 times the outer circle | the same | The group divides before the inner circle is on it |
| Area with separate symbols after that | 4 times the outer circle | the same | All units of the group divide at the same time |
| Arc of the sight: full circle | 4 km | 4 km | Near the 12,000 ft of the A-10 |
| Arc of the sight: the two lines | 2.5 and 0.8 km | 2.5 and 0.8 km | The distances of the AI ripple |
| AI: smallest group for an unguided ripple | 1 | 3 | One guided rocket is better for one vehicle |
| AI: quantity in an unguided ripple | 14 | 4 | One attack must not use all rockets |
| AI: maximum armor tier in the game data | 3 | 7, original | Tier 3 includes light APCs and IFVs. Tier 4 and more are heavy IFVs, anti-aircraft gun vehicles and tanks. |
| AI airplanes: distance of an unguided ripple | 2.5 to 0.8 km | 2.5 to 0.8 km | Near enough for a small circle, and sufficient height to climb away |

### Kill distance

This is the distance at which the explosion destroys the unit. The first number is the original game, the second one is this module.

| Unit | AGR-18 | AGR-24 |
|---|---|---|
| Trucks and trailers | 6 → 15 m | 10 → 21 m |
| Emplacements | 5 → 12 m | 8 → 18 m |
| Light armored vehicles | 5 → 8 m | 8 → 12 m |
| Heavy IFVs, anti-aircraft gun vehicles | No change | 7 → 11 m |
| Tanks, ships, bunkers | No change | No change |

The game has no infantry units on the ground. Emplacements and small robots are the nearest ones.

### Fall

We calculated the point where a rocket lands, for a launch at 720 km/h in a dive of 15°. The nose points at the ground at 2.5 km, and the rocket lands before that point:

| Rocket | Below the nose | Flight time | Maximum speed |
|---|---|---|---|
| AGR-18, before this change | 1.5° | 3.3 s | 906 m/s |
| AGR-18 | 2.7° | 5.2 s | 605 m/s |
| AGR-24 | 1.6° | 3.4 s | 872 m/s |

### Real weapons

| Data | Source and use |
|---|---|
| S-8: spread of 3 m for each km | Articles, not an official document. The AGR-18 has 5 m, because an aircraft carries fewer of them than S-8 rockets. |
| S-13 and Zuni: spread | We found no number. Half of the S-8 is our assumption. |
| Hydra 70, M151 warhead: blast radius 10 m, fragments up to 50 m | [Hydra 70](https://en.wikipedia.org/wiki/Hydra_70). 50 m is for persons. The AGR-18 has 15 m for trucks, a value between the two, because an aircraft carries few of them. |
| S-13OF: maximum speed of 530 m/s | [S-13](https://en.wikipedia.org/wiki/S-13_rocket). It shows that the original rockets are fast. |
| Zuni, Mk 32 warhead: fragments damage light vehicles up to 21 m | [Zuni](https://en.wikipedia.org/wiki/Zuni_(rocket)). We use it for trucks. |
| S-13OF: 450 fragments of 23 to 35 g | [S-13](https://en.wikipedia.org/wiki/S-13_rocket). They go through light armor. The 12 m for armored vehicles is our assumption. |
| S-24: warhead of 123 kg, fragments up to 300 to 400 m | [S-24](https://en.wikipedia.org/wiki/S-24_rocket). The full AGR-24 has a mass of only 58 kg, so we do not use the S-24. |

### Expected result

We calculated how many of five trucks a salvo destroys at 2 km, in a dive of 10°. The trucks are 30 m apart, and the pilot does not move the sight.

| Salvo | With the original kill distance | This module |
|---|---|---|
| 2 AGR-18 | 0.5 | 1.1 |
| 14 AGR-18 | 2.0 | 3.0 |
| 28 AGR-18 | 2.6 | 3.3 |
| 1 AGR-24 | 0.7 | 1.3 |
| 4 AGR-24 | 1.3 | 2.2 |
| 8 AGR-24 | 1.5 | 2.7 |

## 7. Technical approach

- **Core:** the trigger values of [CORE-3](core.md#permission-to-launch) can be different with and without a selected target.
- **Laser guidance:** the AGM-48 already follows the laser with the same rules. We move this part from the AGM module to Core, and the two modules use it.
- **Fall:** the original rocket always steers. Without a laser, we turn the nose of the rocket ourselves. The steering of the game reacts too much to the changes of speed during the motor burn, so the impact point was not predictable.
- **Impact sight:** the bomb sight of the original game gives the method: it calculates the flight 10 times per second, finds the terrain, and moves the sight smoothly between the results. A bomb has no motor, so we calculate the flight of the rocket ourselves. For the AGR-24, the impact point is 2° to 3.5° below the nose. The pods of some aircraft do not point in the same direction, so the sight always shows the next rocket.
- **Explosion:** the damage of the original game decreases with the distance. We make this decrease slower for the explosions of the two rockets only, with a factor for each armor class.
- **Motor:** we change the data of the AGR-18 when the game uses it for the first time.
- **HUD:** the game has its own HUD part for laser-guided weapons. We put the texts of Core on it. For the AGR-24, we keep its circle and its range scale.
- **AI:** the game data gives the maximum armor that a weapon can attack. We decrease this value for the AGR-18. We also replace the attack mode of the game for laser-guided weapons, only for rockets. The AI pilot uses the same impact point as the sight.

| Risk | Action |
|---|---|
| The calculated flight is not the same as the real flight | We launch rockets without spread and compare the impact with the sight |
| The sight is some tenths of a second late. The rockets then land beyond it, most of all in a shallow dive. | The sight continues its last movement. We compare it with the real impacts in dives of 4, 8 and 15 degrees, also while the nose moves. |
| The game moves its origin each kilometer. The first search for an obstacle after that needs 0.2 ms. | We do nothing. It is the same in the original game, and the sight only pays it first. |
| The sight costs frames or causes a stutter | The calculation occurs only when the sight shows. We spread its steps over many frames, and we measure the average cost and the largest one. |
| A ripple with larger explosions costs frames | We compared 28 AGR-18 with the original game. The slowest frames are the same. Each explosion costs 0.04 ms more. |
| The game ignores a missile that has no target | A rocket that followed a laser keeps its target in the game data. Thus the defenses continue to shoot at it. |
| Unguided salvos are too strong, because the defenses ignore them | We [measured](02-weapon-tests.md#ripples-of-rockets-2026-12-29) this: the defenses stop 1% or less. We do not change it before the balance work. |

## 8. Flight checks

| Check | Rules |
|---|---|
| Press the trigger for a moment without a target. Two AGR-18 launch, or one AGR-24. | 1, 2 |
| Hold the trigger without a target. The rockets launch until you release it, and they land in the circle. The circle of the AGR-24 is smaller. | 2, 8, 9, 12 |
| Do the same in a turn, in wind, at a hill and at a building. The sight stays correct. | 11 |
| Do the same in a shallow dive. The rockets land before and behind the target in equal quantities. | 11, 12 |
| Lift the nose until the impact point is too far. The sight goes away, and the HUD shows `NO RANGE`. | 14 |
| Select a target with the AGR-18. The sight stays, and the rockets do not follow the laser. | 1, 13 |
| Move the sight to a group with a number. The group divides. Move the sight away, and the group comes back. | 23 |
| Move the sight across the units. A symbol is filled only while it is in the inner circle. | 23 |
| Put the sight of the AGR-18 on a tank. Its symbol is not filled. With the AGR-24, it is filled. | 23 |
| Dive at a group. The arc becomes shorter and goes past the two lines. | 22 |
| Compare the flight of the two rockets. The AGR-18 falls more. | 20 |
| With the AGR-24, select a target far to the side and press the trigger. Nothing launches. Remove the target and press again: one rocket launches. | 24 |
| With the AGR-24, hold the trigger until the target is destroyed. The launches stop. Press again: they continue without guidance. | 25 |
| With the AGR-24, select a target at 5 km and hold the trigger. The sight goes away, and one rocket launches each 0.7 seconds. | 1, 2, 13 |
| Launch at a selected target behind a hill. The rocket launches and hits the hill. | 3, 10 |
| Launch before the laser is on the target. The rocket falls, then it follows the laser. | 5, 8 |
| Launch a guided rocket, then hide behind a hill. The status shows `NO LASER`. | 6 |
| Launch three guided rockets, then select a different target near the first one. The rockets go to it. | 6 |
| Do the same with a target far to the side. The rockets do not go to it. | 7 |
| Launch at a target that only a teammate lases. The rocket falls. | 4 |
| Launch at trucks, armored vehicles and tanks. Compare the kill distances. | 15 |
| Watch AI aircraft attack one tank and a group of trucks. | 16 to 21 |
| Playground battle 16: watch the runs of AI helicopters and AI airplanes. | 26 to 40 |

The pilot did these checks on 2026-12-29. After that, we measured the rockets again: see the [weapon tests](02-weapon-tests.md#ripples-of-rockets-2026-12-29).

## 9. Decisions and questions

| Decision | Reason |
|---|---|
| The AGR-18 has no guidance | With guidance, the two rockets did the same job, and the AGR-18 was boring to use |
| The AGR-24 does not change | In the flight checks, it already felt like a heavy and precise rocket |
| Groups divide near the sight | The pilot sees each unit without more work |
| We rejected many selected targets for the AGR-18 | The pilot had to select them before each attack, and their color was the same as the sight |
| The sight has a range arc, as in the A-10 | The pilot sees the distance without reading a number |
| The two circles and the cross are as in the ASP-17V sight of the Mi-24 | It is a known sight for rockets. Our outer circle is nearer: 1.8 times the inner one, and not 2.65 times. Thus the pilot sees all parts at the same time. The lines are only between the two circles, and there is no dot, because the center was cluttered. The AGR-24 had a dot, but a small circle has the same meaning for the two rockets. |
| There is no special symbol for a friend near the sight | The color is sufficient |
| We rejected brackets without an arc, and a fall line as for bombs | The brackets do not show the distance. We keep the fall line for the Bombs module. |
| Units in the circle are filled | The pilot sees how many targets the salvo can hit. Real sights do not have this. |
| We rejected a constant motor for the guided AGR-24 | See the line above |
| A held trigger does not change from guided to unguided launches | Before, 8 more rockets left in 2.5 seconds after the target was destroyed. BMB-13 has the same rule for bombs. |
| The cross blocks the AGR-24 | The cross must mean the same for all weapons. Before, the rocket always launched, and the text was only advice. |
| The selected target sets guided or unguided for the AGR-24 | A key for the mode is one more control, and the pilot can forget its position |
| The rockets have no lock | They only follow the laser |
| The rockets do not use the laser of a teammate | The pilot must support the attack. The AGM-48 can still use it. |
| Unguided rockets fall as real ones | It gives work to the pilot, and the impact sight helps |
| A held trigger launches more AGR-24 rockets, also without a target | A short press always launches one only |
| A rocket that you launched without a target also follows the laser, if it sees it (RKT-5) | All rockets thus have the same rule |
| AI helicopters launch from outside the range of a gun vehicle, from a height of approximately 350 m (RKT-40) | In its range, almost all were lost. A lower launch is possible, but hills then hide the target more frequently. |
| The kill distance of the AGR-24 against armored vehicles is 12 m | It is an estimate. The flight checks and the measurements can change it. |

There are no open questions.
