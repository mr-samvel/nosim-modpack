# Weapon tests

**Status:** Agreed, 2026-12-29
**Read first:** [Vision](00-vision.md#5-weapon-roles) for the weapon roles. [Game notes](01-game-notes.md#6-weapon-data) for the data and the real weapon of each munition.

## 1. Purpose

We measure each munition before we balance it. The results show its strengths and weaknesses.
With them, we give each munition a specialty that agrees with its use in the real world.

**We do not change the strength of a weapon or of a defense before we have the results.**

1. Measure all munitions in the same conditions.
2. Compare the results with the use of the real weapon.
3. Set the specialty of each munition in the vision.
4. Change the values in the spec of its module, and measure again.

## 2. What we measure

| Value | It answers |
|---|---|
| Hit rate | How many weapons arrive at the target? |
| Cause of each loss | Was the weapon shot down, and by which defense? Or did it miss? |
| Kill rate | How frequently is the target destroyed? |
| Units destroyed in a group | Is the weapon good against an area? |
| Flight time | How long does the target have to react? |
| Aircraft lost | Can the pilot use the weapon and stay alive? |
| Weapons, mass and cost for each kill | What does one kill cost? How many kills can one aircraft carry? |
| Work time of the pilot | How long must the pilot support the weapon? We take this from the rules of the weapon and the flight time. |

## 3. Standard test

### Conditions for ground targets

- The aircraft flies straight at the target, at 2 km altitude and 700 km/h. Helicopters fly at 0.3 km and 180 km/h.
- For guided rockets, the aircraft dives at the target.
- The pilot presses the trigger again 0.5 seconds after each launch.
- After the last launch, an aircraft turns 90° away and a helicopter stops. They keep line of sight to the target.
- The launch distance is 80% of the maximum launch range, but not more than 12 km. Free-fall bombs launch at the distance that their fall needs.
- A weapon arrives if it comes to less than 60 m from the target.
- Each case has 12 trials, at 12 different places. All cases use the same places.
- The crews of the defenses have the maximum skill. They can shoot only at units of their own trial.
- No person flies. The AI pilots do not fly the test aircraft and do not launch.

### Original game and mod

- We measure all munitions in the original game. This is the baseline.
- With the mod, we measure the munitions that have a module. The mod does not change the other munitions. We make sure of this with some of them.
- When a module changes a munition, we measure that munition again with the same cases.

### Cases against ground targets

| Case | Weapons in one attack | Target | Defenses |
|---|---|---|---|
| Effect | 1 | Tank, armored vehicle, truck, group of five trucks, infrared SAM, large building | None. The targets cannot shoot. |
| Penetration | 1 and 4 | Tank | Each defense in the table below |
| SEAD and DEAD | 4 | The first unit of each defense | The defense protects itself |
| Ripple at an area | AGR-18: 14 and 28. AGR-24: 4 and 8. | Nine parked trucks and nine parked armored vehicles, in three rows, 30 m apart | None |
| Ripple near a defense | AGR-18: 14. AGR-24: 4. | The nine trucks, and the defense itself | CRAM, laser, gun, infrared SAM, radar SAM |

For a ripple, the aircraft dives at 15° and holds the trigger from a distance of 2.5 km. With the mod, the launch is unguided, with the impact sight on the middle of the group. In the original game, the pilot selects the full group, and the rockets follow the laser.
With the mod, the AGR-18 has no guidance. Thus we measure it only in the ripple cases.

The munitions are the guided rockets, the AGMs, the ATP-1, the AT-145, the glide bombs and the free-fall bombs. The ARAD-116 is only in the SEAD and DEAD cases with a radar.

### Defenses

Defenses can complement each other, so we measure them alone and together. They are 300 m in front of the target.

| Defense | Units |
|---|---|
| CRAM | HLT-CRAM |
| Laser | HLT-HEL |
| Anti-aircraft gun | AeroSentry SPAAG |
| Infrared SAM | AFV8 Mobile Air Defense |
| Radar SAM | T9K41 Boltstrike |
| Long-range radar SAM | StratoLance R9 Launcher, HLT Radar Truck, HLT Fire Control |
| CRAM and infrared SAM | One of each |
| CRAM and laser | One of each |
| CRAM and radar SAM | One of each |
| Full site | Radar SAM, infrared SAM and CRAM |

### Air-to-air missiles

The missiles are the IRM-S1, IRM-S2, MMR-S3, AAM-29 and AAM-36.

- The launch aircraft and the target fly at 4 km altitude and 900 km/h. The IRM-S1 is a helicopter weapon: its launch aircraft flies at 180 km/h, and the two aircraft are at 1 km altitude.
- "Range" is the maximum range that the AI uses for the missile.
- The target has no weapons. The pilot of the launch aircraft always knows its position.
- A missile arrives if it comes to less than 20 m from the target.
- The target is destroyed if it is disabled or if it loses a part of its structure.

| Case | Missiles in one attack | Target | Launch |
|---|---|---|---|
| Reach | 1 | FS-12 that flies straight and does not defend itself | Head-on and from behind, at 30%, 60% and 90% of the range |
| Defense | 1 and 2 | FS-12 with one of the defenses in the table below | Head-on and from behind, at 50% of the range |
| Target type | 1 | T/A-30, A-19, SFB-81, EW-25, SAH-46, each with an AI pilot | Head-on, at 50% of the range |

| Defense of the target | Behavior |
|---|---|
| Countermeasures | It flies straight. It uses flares against infrared missiles from the launch, and the jammer against radar missiles in the last 8 seconds. AI pilots do the same. |
| Turn | It turns across the path of the missile with 7 g in the last 10 seconds |
| AI pilot | The AI pilot of the game uses all its methods |

### Air-to-air missiles: each defense alone and together

Part `air-matrix`. One missile at an FS-12, launched at 70% of the no-escape range. The target does exactly what the case says, without an AI pilot.

- **Course at the launch:** hot (it flies to you), beam (it flies across) and cold (it flies away).
- **Infrared missiles:** no defense, low power, flares, turn, flares and low power, flares and turn, flares and turn and low power.
- **Radar missiles:** no defense, jammer, notch, notch and jammer.
- **Flares** come in the last 5 seconds, when the pilot can see the missile. If they start at the launch, the aircraft has no flares left at the end of a long flight. **The jammer** operates in the last 8 seconds.
- **Turn and notch** are the same movement: in the last 10 seconds, the target turns with 7 g until it flies across the path of the missile, and stays on that course.
- **Low power** is idle power in the last 5 seconds.

### Cruise, anti-ship and ballistic missiles

The missiles are the AGM-99, AShM-300, ALM-C450, Tusko-B and Piledriver.

- An SFB-81 launches them at 30 km from the target, at 4 km altitude and 900 km/h. All these missiles can reach a target at that distance.
- An attack has 16 missiles only if the aircraft can carry them.
- The ships do not move. They defend themselves with all their weapons.
- We also measure the damage: the part of the structure that the target loses.
- The other conditions are the same as for ground targets.

| Case | Missiles in one attack | Target | Defenses |
|---|---|---|---|
| Ships | 1, 4, 8 and 16 | Shard Class Corvette, Argus Class Frigate, Dynamo Class Destroyer, Annex Class Carrier | The ship defends itself |
| Ship group | 1, 4, 8 and 16 | Destroyer with a frigate at 400 m | The two ships |
| Structures | 1 and 4 | Large factory, munitions bunker | None |
| Defended structure | 1 and 4 | Large factory | CRAM, laser, radar SAM, long-range radar SAM, full site |

### Subsequent parts

| Munitions | Targets |
|---|---|
| Guns | The targets of the effect cases |

Nuclear weapons are not in the tests. The CBO-400 and the ARAD-45 are also not in the tests, because the developers disabled them.

### Tool

`measure.ps1` runs the tests in a hidden game without sound. Its code is in `tools\FiringRange`. It writes one line for each trial, so we can calculate all values again. `summary.ps1` in the same folder makes the tables.

## 4. Results

### Ground attack, 2026-12-29

The results come from 7824 trials. All data is in `tools\FiringRange\results`.
Each percentage comes from 12 trials, so a difference of less than 30 points can be chance.

**Tank with a defense, attack with four weapons, original game.** How frequently the tank is destroyed:

| Munition | CRAM | laser | gun | infrared SAM | radar SAM | long-range SAM | CRAM + infrared SAM | CRAM + laser | CRAM + radar SAM | full site |
|---|---|---|---|---|---|---|---|---|---|---|
| AGR-18 | 0% | 0% | 0% | 0% | 0% | 0% | 0% | 0% | 0% | 0% |
| AGR-24 | 8% | 0% | 75% | 50% | 83% | 75% | 67% | 0% | 17% | 42% |
| AT-145 | 0% | 0% | 0% | 92% | 92% | 75% | 0% | 0% | 0% | 0% |
| ATP-1 | 0% | 100% | 0% | 75% | 33% | 100% | 0% | 0% | 0% | 0% |
| AGM-48 | 92% | 0% | 92% | 67% | 75% | 92% | 67% | 0% | 75% | 17% |
| AGM-68 | 50% | 17% | 92% | 100% | 0% | 100% | 33% | 0% | 0% | 0% |
| PAB-80LR | 0% | 0% | 0% | 100% | 0% | 17% | 0% | 0% | 0% | 0% |
| PAB-250LR | 8% | 100% | 17% | 100% | 0% | 100% | 0% | 0% | 0% | 0% |
| GBM-500LR | 100% | 25% | 92% | 100% | 83% | 67% | 100% | 0% | 42% | 25% |
| PAB-125 | 75% | 0% | 50% | 100% | 100% | 75% | 67% | 0% | 50% | 50% |
| PAB-250 | 25% | 100% | 100% | 100% | 92% | 100% | 17% | 17% | 25% | 17% |
| GPO-500 | 33% | 100% | 100% | 100% | 75% | 100% | 50% | 83% | 0% | 0% |
| GPO-2P | 17% | 100% | 83% | 100% | 100% | 75% | 33% | 83% | 8% | 0% |

**Attack on the defense, four weapons, original game.** How frequently the first unit of the defense is destroyed:

| Munition | CRAM | laser | gun | infrared SAM | radar SAM | long-range SAM | CRAM + infrared SAM | CRAM + laser | CRAM + radar SAM | full site |
|---|---|---|---|---|---|---|---|---|---|---|
| AGR-18 | 0% | 0% | 17% | 100% | 100% | 100% | 0% | 0% | 0% | 25% |
| AGR-24 | 0% | 0% | 0% | 100% | 100% | 100% | 0% | 0% | 0% | 0% |
| AT-145 | 0% | 8% | 0% | 83% | 92% | 100% | 0% | 0% | 0% | 0% |
| ATP-1 | 8% | 100% | 0% | 25% | 8% | 100% | 0% | 0% | 0% | 0% |
| AGM-48 | 8% | 8% | 42% | 92% | 92% | 100% | 8% | 0% | 0% | 8% |
| AGM-68 | 8% | 17% | 17% | 83% | 8% | 100% | 0% | 0% | 0% | 0% |
| PAB-80LR | 0% | 8% | 0% | 100% | 33% | 58% | 0% | 0% | 0% | 0% |
| PAB-250LR | 0% | 100% | 25% | 100% | 8% | 100% | 0% | 0% | 0% | 0% |
| GBM-500LR | 100% | 25% | 100% | 100% | 42% | 83% | 92% | 8% | 8% | 17% |
| PAB-125 | 75% | 0% | 0% | 100% | 100% | 58% | 92% | 0% | 25% | 33% |
| PAB-250 | 17% | 100% | 50% | 100% | 100% | 100% | 8% | 0% | 0% | 17% |
| GPO-500 | 0% | 100% | 92% | 100% | 75% | 83% | 0% | 17% | 8% | 8% |
| GPO-2P | 0% | 100% | 100% | 100% | 100% | 67% | 25% | 25% | 0% | 0% |
| ARAD-116 | - | - | - | - | 92% | 100% | - | - | 92% | 100% |

**Effect of the mod.** Average of all defenses, original game / mod:

| Munition | Tank, one weapon | Tank, four weapons | SEAD and DEAD |
|---|---|---|---|
| AT-145 | 8% / 8% | 26% / 22% | 28% / 29% |
| ATP-1 | 3% / 3% | 31% / 33% | 24% / 23% |
| AGR-24, guided | 13% / 14% | 42% / 33% | 30% / 30% |
| AGM-48 | 6% / 1% | 58% / 56% | 36% / 34% |
| AGM-68 | 2% / 3% | 39% / 35% | 23% / 22% |

What the results show:

- **Without a defense, all weapons arrive.** One weapon is usually sufficient for each vehicle. The AGR-18 cannot destroy a tank.
- **One weapon alone is usually lost.** The infrared SAM is the primary exception, because it does not stop bombs and rockets. The laser does not stop a bomb of 500 kg or more.
- **The infrared SAM did not stop one bomb.** It is good against the ATP-1 and the AGM-68, and less good against the AGM-48.
- **The CRAM shoots at everything.** It stopped all weapons that came alone, but not all GBM-500LR. In a salvo, the GBM-500LR, the AGM-48 and the PAB-125 go through it best.
- **The laser stops almost all light weapons.** It is too slow for four bombs of 250 kg, and for four ATP-1.
- **The radar SAM stops single missiles and bombs.** It does not shoot at the AGR-18. The probable cause is the cost of its interceptor.
- **Mixed defenses are much stronger.** In the full site, the radar SAM and the CRAM do almost all the work.
- **For most missiles, it is easier to destroy the target near a CRAM than the CRAM.**
- **The ARAD-116 destroys radars in all sites**, also with a CRAM.
- **Light anti-tank warheads need a direct hit.** At 5 m from a tank they do nothing.
- **Salvos can stop themselves.** A weapon that exploded stays in the air for 2 seconds. The subsequent weapon can hit its wreck.
- **A higher cost or mass does not always give a better weapon.** The PAB-125 is the least expensive weapon and one of the best.

Limits of this test: the launch distance is not the same for all munitions. The pilot always knows the position of the target. The targets do not move.

### Bombs with the mod, 2026-12-30

The AI pilots of this test aim without an error, because the test measures the weapons. Each number comes from 12 trials.
[Bombs, section 6](bombs.md#6-numbers) gives the effect on each target type. How frequently a tank with a defense is destroyed:

| Munition | CRAM | laser | gun | infrared SAM | radar SAM | long-range SAM |
|---|---|---|---|---|---|---|
| PAB-80LR, four | 100% | 0% | 100% | 100% | 0% | 0% |
| PAB-250LR, four | 100% | 0% | 83% | 100% | 0% | 0% |
| GBM-500LR, four | 100% | 0% | 100% | 100% | 17% | 0% |
| PAB-125, four | 100% | 0% | 0% | 100% | 50% | 100% |
| PAB-250, four | 92% | 17% | 42% | 100% | 42% | 100% |
| GPO-500, one | 42% | 100% | 100% | 100% | 0% | 0% |
| GPO-2P, one | 50% | 100% | 100% | 100% | 0% | 0% |

- **Each defense has its own weakness.** Rows of PABs go through a CRAM. A heavy bomb goes through a laser and a gun.
- **Radar SAMs stop glide bombs and single heavy bombs.** The ARAD-116 must come first.
- **A destroyed bomb pushed the other bombs of its row more than 100 m away.** This is now much weaker (BMB-37).
- **Ruins of a destroyed building protect the subsequent target.** The tool now removes them. For buildings, use one game for each target type.
- The results of the AGMs, the ATP-1 and the AGR-24 near a CRAM are new, because the CRAM is weaker. The results of the AT-145 and all SEAD results are from before this change.

### Ripples of rockets, 2026-12-29

These are 672 trials. The first number is the original game, the second one is the mod. We measured the AGR-18 with the mod again on 2026-12-31. The differences from the first test are small and can be chance.

**Vehicles destroyed**, of nine, without a defense:

| Attack | Trucks | Armored vehicles |
|---|---|---|
| 14 AGR-18 | 1.1 → 4.3 | 1.1 → 2.9 |
| 28 AGR-18 | 1.0 → 5.3 | 1.1 → 3.7 |
| 4 AGR-24 | 3.3 → 3.5 | 3.6 → 1.7 |
| 8 AGR-24 | 4.3 → 5.0 | 4.3 → 1.3 |

**Near a defense**, attack with 14 AGR-18 or 4 AGR-24:

| Value | Munition | CRAM | laser | gun | infrared SAM | radar SAM |
|---|---|---|---|---|---|---|
| Trucks destroyed, of nine | AGR-18 | 2.6 → 4.1 | 1.2 → 4.6 | 1.8 → 4.3 | 1.3 → 3.9 | 1.0 → 4.5 |
| Trucks destroyed, of nine | AGR-24 | 3.8 → 3.6 | 3.4 → 3.5 | 3.3 → 3.3 | 3.6 → 3.3 | 3.3 → 3.5 |
| Defense destroyed | AGR-18 | 83% → 92% | 100% → 92% | 83% → 25% | 100% → 75% | 100% → 17% |
| Defense destroyed | AGR-24 | 67% → 92% | 100% → 92% | 100% → 83% | 100% → 100% | 100% → 100% |
| Aircraft lost | AGR-18 | 50% → 33% | 0% → 0% | 33% → 0% | 8% → 0% | 4% → 13% |
| Aircraft lost | AGR-24 | 50% → 29% | 0% → 0% | 46% → 17% | 4% → 0% | 0% → 0% |

What the results show:

- **The AGR-18 is now an area weapon.** A ripple destroys four times as many trucks as before. In the original game, all rockets follow one laser and hit one vehicle.
- **The AGR-18 is weak against armor**, as we planned. The gun and the radar SAM usually stay alive.
- **The AGR-24 is a weapon for single targets.** An unguided ripple at one point destroys fewer armored vehicles than guided rockets do.
- **The defenses do not stop unguided rockets.** With the mod, they shot down 1% or less. The CRAM is still dangerous for the aircraft: it destroys up to half of them at this distance.
- **The interval of the guided AGR-24 has almost no effect on the defenses.** With 240 trials for each value, four rockets destroy the tank in 38% of the attacks in the original game. With the mod it is 34% with an interval of 0.7 seconds, and 33% with 0.5 seconds. The difference can be chance.

Limits of this test: the pilot keeps the sight on one point and does not move it along the group. The vehicles do not move.

### Air-to-air missiles, 2026-12-29

These are 1380 trials in the original game. The mod does not change these missiles. We made sure of this in a part of the cases.
Each percentage comes from 12 trials and tells how frequently the target is destroyed.

**Reach.** The target flies straight and does not defend itself:

| Munition | head-on 30% | head-on 60% | head-on 90% | from behind 30% | from behind 60% | from behind 90% |
|---|---|---|---|---|---|---|
| IRM-S1 | 100% | 100% | 100% | 100% | 0% | 0% |
| IRM-S2 | 92% | 92% | 100% | 100% | 100% | 0% |
| MMR-S3 | 100% | 92% | 92% | 100% | 100% | 33% |
| AAM-29 | 100% | 100% | 100% | 100% | 100% | 100% |
| AAM-36 | 100% | 100% | 100% | 100% | 100% | 0% |

**Defense, one missile:**

| Munition | head-on, countermeasures | head-on, turn | head-on, AI pilot | from behind, countermeasures | from behind, turn | from behind, AI pilot |
|---|---|---|---|---|---|---|
| IRM-S1 | 0% | 0% | 17% | 0% | 0% | 0% |
| IRM-S2 | 0% | 100% | 17% | 0% | 100% | 0% |
| MMR-S3 | 0% | 100% | 0% | 0% | 100% | 0% |
| AAM-29 | 100% | 100% | 100% | 100% | 100% | 42% |
| AAM-36 | 100% | 100% | 8% | 100% | 100% | 8% |

**Defense, two missiles:**

| Munition | head-on, countermeasures | head-on, turn | head-on, AI pilot | from behind, countermeasures | from behind, turn | from behind, AI pilot |
|---|---|---|---|---|---|---|
| IRM-S1 | 33% | 100% | 25% | 0% | 0% | 0% |
| IRM-S2 | 0% | 100% | 42% | 0% | 100% | 0% |
| MMR-S3 | 0% | 100% | 0% | 0% | 100% | 0% |
| AAM-29 | 100% | 100% | 100% | 100% | 100% | 33% |
| AAM-36 | 100% | 100% | 58% | 100% | 100% | 33% |

**Target type.** One missile, head-on, with an AI pilot in the target:

| Munition | T/A-30 | A-19 | SFB-81 | EW-25 | SAH-46 |
|---|---|---|---|---|---|
| IRM-S1 | 0% | 0% | 17% | 25% | 0% |
| IRM-S2 | 0% | 8% | 33% | 0% | 0% |
| MMR-S3 | 0% | 0% | 8% | 0% | 17% |
| AAM-29 | 75% | 42% | 100% | 92% | 100% |
| AAM-36 | 25% | 17% | 25% | 17% | 8% |

What the results show:

- **Without a defense, almost all missiles hit**, at all ranges, if the target comes to the launch aircraft.
- **Behind a target, the reach is much shorter.** The IRM-S1 fails at 60% of its range. At 90%, only the AAM-29 always hits.
- **Flares stop infrared missiles almost always.** The target does not have to turn. A second missile does not help much.
- **A turn alone stops no missile**, with one exception: the IRM-S1.
- **The jammer alone also stops no missile.** It operates only if the target flies across the path of the missile. Then the radar of the missile gets a weak signal. AI pilots do the two at the same time.
- **The AAM-29 is the best missile against a pilot who defends.** It destroys 82% of the aircraft in the target type cases. The jammer has less effect on it than on the AAM-36.
- **The AAM-36 has the longest reach, but pilots who defend usually escape.** It destroys 18% of the aircraft in the target type cases.
- **Two missiles help the AAM-36 head-on** (8% to 58%). For the other missiles, the difference is too small for this test.
- **Infrared missiles are weak in all cases with an AI pilot.** Large aircraft are hit more frequently, but usually not destroyed.

Limits of this test: the pilot always knows the position of the target. All launches are at the same altitude and speed. The target has no weapons.

### Air-to-air missiles near the no-escape range, 2027-01-01

The baseline for the goals of the [air-to-air module](air-to-air.md#goals-for-the-strength), in the original game. One missile at an FS-12 with an AI pilot, launched at 70% of the no-escape range. Each percentage comes from 24 trials.

| Munition | Distance | head-on | from behind |
|---|---|---|---|
| IRM-S1 | 1.5 km | 38% | 0% |
| IRM-S2 | 3.5 km | 8% | 0% |
| MMR-S3 | 7 km | 4% | 0% |
| AAM-29 | 11.5 km | 100% | 92% |
| AAM-36 | 38 km | 21% | 25% |

The infrared missiles with the mod, in the same conditions. The AI pilots do not have their new defense yet, so we measure again after that:

| Munition | head-on | from behind | Average | Goal |
|---|---|---|---|---|
| IRM-S1 | 50% | 4% | 27% | 20 to 30% |
| IRM-S2 | 83% | 25% | 54% | 40 to 50% |
| MMR-S3 | 63% | 33% | 48% | 40 to 50% |

In an earlier run with the same values, the IRM-S2 had 42%. With this quantity of trials, such a difference is normal.

### Each defense alone and together, 2027-01-01

The missiles with the mod, before we changed them for the goals. Target hot / beam / cold. Each percentage comes from 12 trials:

| Defense | IRM-S1 | IRM-S2 | MMR-S3 | AAM-29 | AAM-36 |
|---|---|---|---|---|---|
| No defense | 92 / 67 / 100% | 100 / 100 / 100% | 100 / 100 / 100% | 100 / 100 / 100% | 100 / 100 / 100% |
| Low power | 100 / 67 / 100% | 100 / 100 / 100% | 92 / 100 / 100% | - | - |
| Turn or notch | 83 / 0 / 0% | 100 / 100 / 100% | 100 / 100 / 100% | 100 / 100 / 100% | 100 / 100 / 100% |
| Flares or jammer | 67 / 83 / 100% | 100 / 17 / 100% | 100 / 100 / 100% | 100 / 75 / 100% | 100 / 0 / 100% |
| Flares and low power | 75 / 0 / 17% | 100 / 0 / 67% | 67 / 50 / 100% | - | - |
| Flares and turn, or notch and jammer | 0 / 0 / 0% | 42 / 0 / 50% | 100 / 100 / 100% | 0 / 0 / 8% | 0 / 0 / 8% |
| Flares, turn and low power | 0 / 0 / 0% | 0 / 0 / 0% | 0 / 0 / 100% | - | - |

- **Without a defense, all missiles destroy the target**, with one exception: the IRM-S1. It arrives, but its small warhead does not always destroy the aircraft. In 72 more trials, it had 88 / 79 / 92%.
- In this first version, the flares and the low power started at the launch.
- **The defenses are almost a switch:** most results are near 0% or 100%.
- **The result with an AI pilot was worse from behind** because the flight takes two times as long, so the target uses two times as many flares. Each flare was a new chance. The engine also cools in one second to the heat of one flare.
- **Notch and jammer together** almost always stop a radar missile. AI pilots defend in this way, but not perfectly.

**With the new rules** for flares, heat and notch (AIR-23, AIR-42 to AIR-45). At least 16 trials for each percentage. The IRM-S2 with flares has 72, and the AAM-36 with a notch has 80 to 152:

| Defense | IRM-S1 | IRM-S2 | MMR-S3 | AAM-29 | AAM-36 |
|---|---|---|---|---|---|
| No defense | 94 / 81 / 100% | 100 / 100 / 100% | 100 / 100 / 100% | 100 / 100 / 100% | 100 / 100 / 100% |
| Low power | 88 / 81 / 94% | 100 / 100 / 100% | 100 / 100 / 100% | - | - |
| Turn or notch | 44 / 0 / 0% | 94 / 100 / 100% | 100 / 100 / 100% | 75 / 75 / 75% | 82 / 81 / 85% |
| Flares or jammer | 94 / 62 / 94% | 100 / 56 / 89% | 100 / 50 / 100% | 100 / 100 / 100% | 100 / 100 / 100% |
| Flares and low power | 94 / 50 / 94% | 99 / 33 / 83% | 88 / 50 / 88% | - | - |
| Flares and turn, or notch and jammer | 62 / 0 / 0% | 57 / 47 / 61% | 38 / 62 / 75% | 48 / 42 / 38% | 31 / 50 / 49% |
| Flares, turn and low power | 50 / 0 / 0% | 51 / 14 / 49% | 38 / 38 / 12% | - | - |

- Each more part of the defense now helps, and almost no defense is a sure escape.
- **The IRM-S1 cannot follow a hard turn** from the side or from behind. It becomes slow after the end of its engine and passes approximately 78 m from the target. This is its flight, and not its seeker.
- **A turn alone does not help** against the IRM-S2 and the MMR-S3, and the jammer alone does not help against radar missiles.
- The beam is the weak side of the infrared missiles, as we want. From the front, flares help less than the goal.
- **Notch and jammer need many trials.** The missiles pass the target at 5 to 35 m, and a hit needs approximately 20 m. Thus one game with 16 trials gave 73% for the AAM-36, and all games together give 43%. Use four games with the same values.
- We did not measure the AAM-36 with the radar of a friend yet.

### Cruise, anti-ship and ballistic missiles, 2026-12-29

These are 1980 trials in the original game. The mod does not change these missiles.
Each percentage comes from 12 trials.

**Ships.** How frequently the ship is destroyed by 1, 4, 8 and 16 missiles. For the group, the ship is the destroyer. The aircraft carries only 8 Piledrivers.

| Munition | corvette | frigate | destroyer | carrier | destroyer and frigate |
|---|---|---|---|---|---|
| AGM-99 | 0 / 42 / 100 / 100% | 0 / 0 / 0 / 0% | 0 / 0 / 0 / 8% | 0 / 0 / 0 / 0% | 0 / 0 / 0 / 0% |
| AShM-300 | 0 / 0 / 75 / 100% | 0 / 0 / 0 / 0% | 0 / 0 / 0 / 0% | 0 / 0 / 0 / 0% | 0 / 0 / 0 / 0% |
| ALM-C450 | 0 / 0 / 0 / 100% | 0 / 0 / 0 / 0% | 0 / 0 / 0 / 0% | 0 / 0 / 0 / 0% | 0 / 0 / 0 / 0% |
| Tusko-B | 0 / 0 / 67 / 100% | 0 / 0 / 0 / 25% | 0 / 0 / 0 / 0% | 0 / 0 / 0 / 67% | 0 / 0 / 0 / 0% |
| Piledriver | 0 / 100 / 100% | 67 / 92 / 92% | 75 / 83 / 75% | 0 / 0 / 67% | 83 / 100 / 100% |

**Structures, one missile.** How frequently the target is destroyed. A defense always protects the large building:

| Munition | large building, no defense | munitions bunker, no defense | CRAM | laser | radar SAM | long-range SAM | full site |
|---|---|---|---|---|---|---|---|
| AGM-99 | 100% | 0% | 8% | 8% | 8% | 17% | 0% |
| AShM-300 | 100% | 42% | 0% | 8% | 17% | 33% | 0% |
| ALM-C450 | 100% | 100% | 0% | 100% | 17% | 17% | 8% |
| Tusko-B | 100% | 42% | 0% | 8% | 0% | 0% | 0% |
| Piledriver | 100% | 100% | 100% | 100% | 25% | 83% | 50% |

**Structures, four missiles:**

| Munition | large building, no defense | munitions bunker, no defense | CRAM | laser | radar SAM | long-range SAM | full site |
|---|---|---|---|---|---|---|---|
| AGM-99 | 100% | 100% | 42% | 25% | 50% | 92% | 25% |
| AShM-300 | 100% | 100% | 67% | 50% | 92% | 100% | 25% |
| ALM-C450 | 100% | 100% | 33% | 100% | 75% | 100% | 17% |
| Tusko-B | 100% | 100% | 100% | 100% | 0% | 0% | 0% |
| Piledriver | 100% | 100% | 100% | 100% | 100% | 92% | 100% |

What the results show:

- **Without a defense, one missile destroys the large building.** For the munitions bunker, only the ALM-C450 and the Piledriver are sufficient alone.
- **A frigate or a destroyer stops almost all cruise and anti-ship missiles**, also 16 at the same time. The frigate destroys most of them when the two ships are together.
- **The corvette is the only ship that these missiles destroy regularly.** This takes 8 AGM-99, or 8 to 16 of the other types.
- **The Piledriver is the exception.** One is frequently sufficient for a frigate or a destroyer, and the full site does not stop four of them. It is the most expensive missile. Its flight takes more than 4 minutes, and the defenses destroyed the launch aircraft in 107 of 180 attacks on ships.
- **The Tusko-B goes through guns and lasers in a salvo**, but no Tusko-B went through a radar SAM. It is the fastest: 45 seconds for 30 km.
- **The laser does not stop the ALM-C450.**
- **Speed does not help the AShM-300 against ships.** It is faster than the AGM-99, but it is not better against them.
- **The carrier has a weaker defense than its escorts**, but it needs many hits. 16 Tusko-B or 8 Piledrivers destroy it in two of three attacks.

Limits of this test: all missiles come from one direction, and at the same time. The ships do not move. The launch distance is only 30 km, so the long range of these missiles has no effect.

### AI pilots, 2026-12-29

One run for each line. Six aircraft attack 28 vehicles without a defense for 165 seconds.

| Game | Launches | Most launches in 10 s | Vehicles destroyed |
|---|---|---|---|
| Original | 40 (24 AGM-68, 16 AGM-48) | 23 | 26 |
| With the mod | 19 (4 AGM-68, 15 AGM-48) | 8 | 14 |

- The helicopters with the ATP-1 did not launch in the two runs.
- With the mod, two of the six aircraft were lost. We do not know the cause.
