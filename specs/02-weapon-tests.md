# Weapon tests

**Status:** Draft, 2026-12-29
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
| Kill rate | How many targets are destroyed, for each quantity of weapons? |
| Weapons for each kill | What does one kill cost in weapons? |
| Hit rate through a defense | Which weapons can go through a defense, and in which quantity? |
| Flight time | How long does the target have to react? |
| Damage around the target | Is the weapon good against a group? |
| Work time of the pilot | How long must the pilot support the weapon? |

## 3. Standard test

- One aircraft launches 1, 2 or 4 weapons at one target. It flies straight, at 2 km altitude and 700 km/h. Helicopters fly at 0.3 km and 180 km/h.
- The launch distance is 80% of the maximum launch range of the munition, but not more than 12 km. Free-fall bombs launch at the distance that their fall needs.
- Each case has 10 trials or more, at different airbases. The same cases run with and without the defense, at the same airbases.
- A weapon arrives if it comes to less than 60 m from the target.
- The test runs in a hidden game. No person flies, and the AI pilots cannot launch.

| Part | Munitions | Targets | Defenses |
|---|---|---|---|
| 1 | Rockets, AGMs, ATP-1, AT-145, glide bombs, guided bombs | Tank, armored vehicle, truck, group of vehicles | None, CRAM |
| 2 | The same, and ARAD-116 | CRAM, infrared SAM, radar SAM with its radar | The target defends itself |
| 3 | Cruise missiles, anti-ship missiles, Tusko-B | Ship, large building | The ship defends itself |
| 4 | Air-to-air missiles | Aircraft that flies straight, that turns, and that uses flares | None |

Nuclear weapons are not in the tests.

## 4. Results

### AGMs, with the mod, 2026-12-29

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

## 5. Questions

1. Do we measure with the mod only, or also in the original game? *Proposal: with the mod. We measure the original game only for munitions that have a module, to see the effect of the module.*
2. Is a hit rate through one CRAM sufficient, or do we also want two or more defenses together? *Proposal: one defense first. A second one only for the munitions that go through easily.*
3. Do we keep the test tool in the project? *Proposal: yes, in `tools`. Now it is in a temporary folder that the computer can delete.*
