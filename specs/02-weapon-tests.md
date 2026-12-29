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
- After the last launch, the aircraft turns 90° away. It keeps line of sight to the target.
- The launch distance is 80% of the maximum launch range, but not more than 12 km. Free-fall bombs launch at the distance that their fall needs.
- A weapon arrives if it comes to less than 60 m from the target.
- Each case has 10 trials or more, at different places. All cases use the same places.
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

Nuclear weapons are not in the tests.

### Tool

`measure.ps1` runs the tests in a hidden game without sound. Its code is in `tools\FiringRange`. It writes one line for each trial, so we can calculate all values again.
## 4. Results

### AGMs, with the mod, first test, 2026-12-29

Target: one tank. Launch distance: 12 km for the AGM-68, 9.5 km for the AGM-48. The CRAM is at 300 m from the tank.

| Munition | Weapons | Arrive, no defense | Arrive, one CRAM | Tank destroyed, one CRAM |
|---|---|---|---|---|
| AGM-48 | 1 | 4 of 5 | 2 of 9 | 3 of 9 |
| AGM-48 | 2 | 8 of 10 | 6 of 18 | 4 of 9 |
| AGM-48 | 4 | 16 of 20 | 16 of 40 | 7 of 10 |
| AGM-68 | 1 | 4 of 5 | 1 of 10 | 1 of 10 |
| AGM-68 | 2 | 4 of 8 | 2 of 18 | 1 of 9 |
| AGM-68 | 4 | 12 of 16 | 7 of 36 | 3 of 9 |

- The AGM-48 goes through a CRAM two times more frequently than the AGM-68. We do not know the cause yet. Size, speed and flight path are possible causes.
- In these trials, a weapon that does not arrive did not always meet a defense. Without a defense, one of four weapons did not arrive. We must find the cause before part 1, because it can come from one airbase.

### AI pilots, 2026-12-29

One run for each line. Six aircraft attack 28 vehicles without a defense for 165 seconds.

| Game | Launches | Most launches in 10 s | Vehicles destroyed |
|---|---|---|---|
| Original | 40 (24 AGM-68, 16 AGM-48) | 23 | 26 |
| With the mod | 19 (4 AGM-68, 15 AGM-48) | 8 | 14 |

- The helicopters with the ATP-1 did not launch in the two runs.
- With the mod, two of the six aircraft were lost. We do not know the cause.
