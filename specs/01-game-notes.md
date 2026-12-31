# Game notes

**Status:** Agreed, 2026-12-28
**Game version:** 0.35.4 (Steam build 27635720)

This document tells how the original game operates. It contains facts, not plans.

We read these facts in the game code and in the game data. We did not do tests in flight.
After each game update, examine them again.
Names in `this style` are names in the game code.

## 1. Datalink and detection

- Each unit has a visibility value. An optical sensor sees a unit when the distance is less than visibility × sensor magnification, and there is line of sight.
- Radars detect only aircraft and missiles. They do not detect vehicles, ships or buildings.
- When one unit detects a target, the full faction immediately gets the track. The track has no error and no delay.
- For 4 seconds after each detection, the track gives the true position of the target. After that, it gives the last known position.
- The game also keeps a list of the targets that each sensor detects. Thus we can separate "my sensor" from "datalink". (`TargetDetector.detectedTargets`)
- A radar scans again after 4 to 5 seconds. The optical sensor of an aircraft scans again after 2 seconds.
- The optical sensor of an aircraft has a magnification of 0.7 to 2, and a limit of 10 to 12 km. Thus it sees a tank at 4 to 12 km.
- The game has the type `RDR` for radar vehicles and radar buildings. Air defense vehicles have the types `AAA`, `IR_SAM` and `R_SAM`.

| Unit | Visibility |
|---|---|
| Emplacements and infantry bunkers | 0.5 km |
| Small ground robots | 1.2 km |
| Most aircraft | 2 to 5 km |
| Light and armored vehicles | 4 to 5.5 km |
| Trucks and tanks | 6 to 6.5 km |
| Most large buildings | 10 km |
| Ships | 5 to 50 km |

## 2. Target selection

- A short press of Select adds the best target near the HUD designator. "Near" is 100 pixels.
- A long press adds all enemy targets in that area that the weapon can damage. This function ignores the distance.
- The pilot can select each target that the datalink shows. Line of sight and own sensors are not necessary.
- The target list holds a maximum of 128 targets.
- The targeting camera turns to the selected targets automatically. It is only a display. It has no effect on the weapons.

## 3. Launch

- The game makes sure only that the weapon is loaded and that the safety is off.
- "OUT OF RANGE", "OUT OF ARC" and "TOO CLOSE" on the HUD are advice only. The pilot can launch at all times.
- With more than one target, one press launches one missile at each target.
- If the pilot holds the trigger, the aircraft launches again and again.

## 4. Guidance

| Seeker | Weapons | Before launch | After launch |
|---|---|---|---|
| `OpticalSeeker` | AGM-48, AGM-68, ATP-1, AT-145, glide bombs, Tusko-B | No lock necessary | Datalink gives the true position until the seeker sees the target. The seeker has no range limit. |
| `OpticalSeekerBomb` | PAB, GPO and CBO free-fall bombs | No lock necessary | The bomb guides itself to the selected target. With no target, it goes to the calculated impact point. |
| `LaserSeeker` | AGR-18, AGR-24 | No lock necessary | The rocket needs a laser on the target. Its field of view is 10° to each side. |
| `OpticalSeekerCruiseMissile` | AGM-99, ALM-C450, ALND-4, AShM-300 | No lock necessary | Datalink gives the track during the full flight. The final attack starts at 2 to 8 km. |
| `ARHSeeker` | AAM-29, AAM-36, NL-98 | No radar lock necessary | Datalink guides the missile with an error of up to 200 m. The missile radar starts at 12 km. |
| `IRSeeker` | IRM-S1, IRM-S2, MMR-S3 | The heat source must be in line of sight, or the missile gets no lock. The HUD does not show this. | The missile follows the heat source. Flares can break the lock. |
| `ARMSeeker` | ARAD-116, ARAD-45 | No detected emission necessary | The missile follows the selected radar. If the radar stops, the missile drifts. It then looks for a different radar. |
| `SARHSeeker` | RAM-45, R9 | Ground and ship weapons only | The launcher radar must see the target until impact. |

More facts:

- `OpticalSeeker` has a `useDatalink` switch. If it is off, the missile uses only the launch position and its own seeker.
- The seeker finds the target if the target is near the known position. "Near" is 50 m for the AGM-48 and 100 m for the AGM-68.
- When a missile loses its target, the AI no longer counts it. The AI can then launch again at the same target.
- Each flare increases a counter in an infrared missile. If the counter becomes too high, the missile follows the flare. The missile accepts more flares after 5 seconds of flight.
- An aircraft that flies directly to the missile or away from it gives the strongest radar signal. The jammer decreases the signal by a constant value. Thus it operates only if the aircraft flies across the path of the missile. (`RadarParams.GetSignalStrength`)
- The AAM-36 follows the source of a jamming signal. This applies to the jamming pod, not to the jammer that protects the aircraft.
- When the AAM radar gets a lock, the missile state changes to `activeLock`. The HUD can show this as "pitbull".

### Rockets

- A rocket without a laser at the launch follows a different lased target, if there is one in its field of view.
- If there is none, the rocket steers to a fixed point 10 km in front of the aircraft. Thus it does not fall as an unguided rocket does.
- We calculated where it lands: 0.1° to 0.6° below the nose. The random error is 0.1° or less, which is 4 m at 3 km.
- A held trigger launches a rocket each 0.1 seconds.
- The *kill distance* is the distance at which the explosion alone destroys the unit. We calculated it from the armor data:

| Unit | AGR-18 | AGR-24 |
|---|---|---|
| Trucks | 6 m | 10 m |
| Armored vehicles | 5 m | 8 m |
| Emplacements | 5 m | 8 m |

- An explosion pushes the missiles and rockets that fly near it. The push changes their speed by up to 30 m/s. In a ripple, a few rockets thus land far from the others.
- AI helicopters launch rockets with their missile attack. In a test of two minutes, two SAH-46 launched 47 AGR-24, and two others launched 85 AGR-18. An earlier version of this page said that they never launch rockets. That was an error: in our test, the landing gear was down, and the weapons were thus safe.

## 5. Lasers

- An aircraft lases its first selected targets automatically, in all directions. The limits are 15 km and line of sight.
- The track of the target must be correct to 100 m or less. While the laser is on the target, it keeps the track current.
- Weapons can use the laser of a teammate.
- If no laser is on a target at the launch, a guided rocket gets no guidance for the full flight.

| Targets at the same time | Aircraft |
|---|---|
| 4 | SAH-46 Chicane |
| 3 | A-19 Brawler |
| 2 | CI-22 Cricket, UH-90 Ibis |
| 1 | T/A-30 Compass, VT-7 Vagrant, FS-12 Revoker, FS-20 Vortex, KR-67 Ifrit |
| No laser | VL-49 Tarantula, EW-25 Medusa, SFB-81 Darkreach, Alkyon AB-4 |

## 6. Weapon data

"AI range" is the maximum launch range for AI pilots. It does not limit the player.
"Real weapon" is our opinion. We compared size, seeker and role.

| Weapon | AI range | Blast yield | Real weapon |
|---|---|---|---|
| AGR-18 | 6 km | 2.5 | APKWS |
| AGR-24 | 8 km | 10 | Laser-guided Zuni |
| AT-145 | 4 km | 8 | Light anti-tank missile |
| ATP-1 | 8 km | 8 | Spike or Javelin |
| AGM-48 | 10 km | 9 | JAGM or Brimstone |
| AGM-68 | 15 km | 130 | AGM-65 Maverick |
| PAB-80LR | 10 km | 80 | StormBreaker |
| PAB-250LR | 10 km | 200 | JDAM-ER or SPICE |
| GBM-500LR | 10 km | 12 submunitions of 15 | JSOW with sensor-fuzed submunitions |
| PAB-125, PAB-250, GPO-500 | 4 to 5 km | 100 to 400 | JDAM or KAB-500Kr |
| ARAD-116 | 60 km | 70 | AGM-88 HARM |
| AGM-99 | 100 km | 250 | JSM |
| AShM-300 | 250 km | 300 | Supersonic anti-ship missile |
| ALM-C450 | 1000 km | 450 | JASSM |
| Tusko-B | 60 km | 300 | Short-range air-launched ballistic missile |
| Piledriver | 250 km | 1000 | Air-launched ballistic missile |
| IRM-S2 | 10 km | 6.5 | AIM-9X |
| MMR-S3 | 15 km | 11 | MICA IR |
| AAM-29 | 35 km | 19 | AIM-120 AMRAAM |
| AAM-36 | 100 km | 25 | Meteor |

- The developers disabled the CBO-400 cluster bomb and the ARAD-45. No aircraft can carry them.
- The AT-145 is a small anti-tank missile. The only aircraft that can carry it is the UH-90 Ibis, with four on each side pylon. Ground emplacements also launch it.

Comparison of the light weapons:

| Weapon | Mass | Penetration |
|---|---|---|
| AGR-18 | 11 kg | 800 |
| ATP-1 | 45 kg | 2500 |
| AGM-48 | 50 kg | 1550 |
| AGR-24 | 58 kg | 1700 |
| AGM-68 | 250 kg | 2500 |

- The HUD calculates the maximum range from the missile energy. At 900 km/h and 3 km altitude, our copy of that calculation gives 36 to 40 km for the AGM-48 and the AGM-68.
- The blast radius increases with the cube root of the yield. Thus eight times the yield gives two times the radius.

## 7. HUD

The game has two HUDs: a 3D HUD (default) and an older flat HUD. The F8 key is the default key to change between them.

Causes of the clutter on the 3D HUD:

- The HUD draws a marker for each known unit in view, of the two factions. There is no distance limit.
- A full marker is 30 pixels wide on a 1080p screen. A small marker is 6 pixels for enemies and 3 pixels for friends.
- Each new contact gets a full marker for 4 seconds.
- Aircraft always have full markers. Other enemy units can have full markers at 15 km or more. Units that are a threat to your aircraft have them at longer ranges.
- The marker shows the type and the side of the unit. It does not show the source of the data.
- The pilot can select each marker, and also units that have no marker.
- Gauges and texts fill the area around the center: speed, altitude, climb, angle of attack, G, fuel, throttle, gear, weapon, countermeasures and time.

The menu "HUD options" sets the unit types that get full markers. Each HUD mode (NAV, GUN, A2A, A2G, EW, LOG) has its own settings.

The game includes these armed units in "buildings", with the type `DEF`: anti-aircraft guns, machine guns, IRM-S1 and AT-145 emplacements, bunkers and guard towers.

## 8. AI pilots

- The AI obeys the AI range and the launch angle. The angle is 30° for most weapons and 8° for guided rockets.
- For one attack, the AI takes up to 16 targets that are less than 1 km from the primary target.
- If one missile is not sufficient for a target, the AI launches more missiles at it.
- The AI can launch again after 2.5 seconds.

### Selection of targets and weapons

- The AI gives points to each known enemy with each weapon on board, and selects the best pair: weapon value for the target type x (1 + threat to aircraft) / distance.
- At the same distance, a radar SAM or a radar gets 2.0 times the points of a truck, an infrared SAM or an anti-aircraft gun 1.7, and a tank 1.2.
- If a different aircraft already attacks the target, the part for the threat becomes smaller.
- A weapon that needs no view and flies more than 10 km gets 100 times the points. Thus the AI uses it first, also on targets of little value.
- The AI does not compare the range of its weapon with the range of the defense. In two tests, an FS-20 attacked a radar with AGR-24 rockets and was shot down.
- The game selects the type of a new AI aircraft and its standard set of weapons at random. The enemy units have no effect on this.

### Defense against missiles

- Each turret or launcher attacks one target at a time. A RAM-45 or R9 launcher waits 4 seconds between launches.
- A defense launches one interceptor at each missile, then waits for the result.
- A defense ignores a missile that has no target, unless its blast yield is 400 or more.
- A defense also ignores a missile if the interceptor costs more than the unit that is in danger.
- RAM-45 and R9 launchers have no sensor. They need a radar at 300 m or less, or a fire control truck at 300 m or less that has a radar. The T9K41 Boltstrike has its own radar.
- CRAM guns, lasers and infrared SAMs use an optical sensor. The loss of a radar has no effect on them.

| Defense weapon | Range |
|---|---|
| 20 mm and 30 mm defense guns, such as the CRAM | 3 to 4 km |
| IRM-S1 | 5 km |
| Laser | 4 to 8 km |
| 40 mm and 57 mm guns | 5.5 to 9 km |
| RAM-45 | 15 km |
| R9 | 50 km |

## 9. Quantity of units

- Each faction can have 6 AI aircraft by default. It gets one more for each enemy player. Most missions change these values.
- A faction tries to send units each 5 seconds. A factory makes a unit each 15 minutes by default.

| Mission | Vehicles | Ships | Buildings | Aircraft |
|---|---|---|---|---|
| Escalation | 628 | 47 | 274 | 29 |
| Cold Front | 600 | 17 | 540 | 0 |
| Terminal Control | 287 | 52 | 201 | 4 |
| Permafrost | 215 | 0 | 251 | 7 |
| Confrontation | 143 | 10 | 44 | 8 |
| Altercation | 64 | 0 | 66 | 6 |
| Domination | 57 | 0 | 21 | 8 |

These are the units at the start of the mission.

## 10. Where to make changes

The game uses BepInEx 5 and Harmony for mods.

| To change | Use |
|---|---|
| Permission to launch | `WeaponManager.Fire` |
| Target selection from the HUD | `CombatHUD.TargetSelect` |
| Units that the HUD cannot select | `TargetListSelector.CheckExclusions`. The map also uses this function. |
| Marker symbol, size and color | `PhysicalHUDMarkerManager.SetupMarkerForUnit` |
| Symbol images | `PhysicalHUDMarkerAtlas.GetAllSprites` |
| Anti-aircraft range of a unit | `Unit.GetMaxRangeAntiAir` |
| Launch text and range scale | `PhysicalHUDMissileState` |
| Optical guidance | `OpticalSeeker.OpticalCheck` |
| Targets of the laser | The fields `targetList` and `maxTargets` of `LaserDesignator` |
| Targets of the AI | `CombatAI.LookForMissileTargets` |

Other mods on the test computer:

- **UIPlus** reads the texts of `PhysicalHUDMissileState`.
- **MouseAim** moves the HUD designator after `PhysicalHUDRoot.LateUpdate`.

## 11. How we got the facts

- **Code:** ILSpy (`ilspycmd`) decompiles `NuclearOption_Data\Managed\Assembly-CSharp.dll`.
- **Data:** UnityPy with TypeTreeGeneratorAPI reads the `.assets` files in `NuclearOption_Data`.
- **Wiki:** [How detection works](https://nuclearoption.wiki.gg/wiki/How_detection_works) and [Game Mechanics](https://nuclearoption.wiki.gg/wiki/Game_Mechanics). The wiki agrees with the code on datalink and on lasers. For the AAM radar it gives approximately 10 km, but the data gives 12 km.
- We found no document from the developer that gives the reasons for this design.
