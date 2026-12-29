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

### Conditions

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

### Subsequent parts

| Munitions | Targets |
|---|---|
| Cruise missiles, anti-ship missiles, Tusko-B, Piledriver | Ship, large building. Alone and with the defenses. |
| Air-to-air missiles | Aircraft that flies straight, that turns, and that uses flares |
| Guns | The targets of the effect cases |

Nuclear weapons are not in the tests. The CBO-400 and the ARAD-45 are also not in the tests, because the developers disabled them.

### Tool

`measure.ps1` runs the tests in a hidden game without sound. Its code is in `tools\FiringRange`. It writes one line for each trial, so we can calculate all values again. `summary.ps1` in the same folder makes the tables.

## 4. Results

### Ground attack, 2026-12-29

The results come from 7392 trials. All data is in `tools\FiringRange\results`.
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

### AI pilots, 2026-12-29

One run for each line. Six aircraft attack 28 vehicles without a defense for 165 seconds.

| Game | Launches | Most launches in 10 s | Vehicles destroyed |
|---|---|---|---|
| Original | 40 (24 AGM-68, 16 AGM-48) | 23 | 26 |
| With the mod | 19 (4 AGM-68, 15 AGM-48) | 8 | 14 |

- The helicopters with the ATP-1 did not launch in the two runs.
- With the mod, two of the six aircraft were lost. We do not know the cause.
