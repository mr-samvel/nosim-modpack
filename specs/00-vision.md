# Vision

**Status:** Agreed, 2026-12-28

## 1. Goal

This modpack makes combat in Nuclear Option slower and more tactical. The model is a simulator such as DCS.
The game must not become harder for its own sake.

The pilot must do real work before and after each launch. That work sets the pace of the battle.

We do not change the aircraft or the flight models.

## 2. The problem

In the game, one click finds a target, identifies it, and gives permission to launch.
The faction datalink then guides most weapons to the target.
Thus a pilot can attack many targets at long range, one immediately after the other.
[Game notes](01-game-notes.md) gives the details.

## 3. Principles

1. **Datalink gives information only.** It shows the pilot where to look. It does not give permission to launch.
2. **Each aircraft supports its own attack.** A lock comes from the sensors of the aircraft or of the weapon. A teammate can help only with a specified action, such as laser designation.
3. **Each weapon has one clear role.** If two weapons do the same job in the same way, we change one of them.
4. **The HUD shows the reason.** If the pilot cannot launch, the HUD tells the pilot why.
5. **The HUD shows less.** It shows only the data that the pilot needs for the current task. The information is in the symbols, not in text.
6. **AI pilots obey the same rules.**
7. **Unchanged means unchanged.** If we have no module for a weapon, it operates as in the original game. Only the defenses of Core are different.

## 4. Modules

Each module is a separate mod. It contains the behavior and the HUD elements for its weapons.
All modules need Core.

| Order | Module | Contents |
|---|---|---|
| 1 | Core | Sensor states, permission to launch, HUD symbols, status of missiles in flight, balance of the defenses |
| 1 | AGM | AGM-68, AGM-48, ATP-1, AT-145 |
| 2 | Rockets | AGR-18 (unguided) and AGR-24 (guided and unguided) |
| Later | HUD | Gauges, such as speed, altitude, fuel and throttle |
| 3 | Bombs | Unguided, glide, laser-guided and nuclear bombs |
| 4 | [Air-to-air](air-to-air.md) | Radar and infrared missiles, and how AI pilots fight with them |
| Later | [Anti-radiation](anti-radiation.md) | ARAD-116, and how AI aircraft suppress air defenses |
| Later | Standoff | Cruise, anti-ship and ballistic missiles |
| Later | Tempo | Quantity of units, reinforcements, limits for AI aircraft |

We did not set the order of the "Later" modules.

## 5. Weapon roles

| Weapon | Role | Work for the pilot |
|---|---|---|
| Unguided rocket | Area attack at short range | Aim with an impact point |
| Guided rocket | Precision attack at short range | Lase one target until impact |
| AGM-48 | Attack on light vehicles, one after the other | Lase until the missile seeker takes control |
| ATP-1, AT-145 | Attack on tanks at short range | Get a seeker lock, launch, leave |
| AGM-68 | Attack on tanks and structures at longer range | Get a seeker lock, launch, leave |

The module specs give the rules and the numbers. The later modules will add their weapons to this table.

### Weapons against air defenses

Each weapon type has its own job. No weapon type is the best in all situations.

| Weapon | Job |
|---|---|
| Anti-radiation missile | Destroy the radar from far away. The launchers that need this radar then have no targets. |
| AGM-68, AGM-48 | Destroy short-range defenses, or launchers without a radar |
| Rocket, unguided bomb | Destroy the remaining units at short range |
| Glide bomb, cruise missile | Attack from long range with many weapons at the same time |

## 6. HUD symbols

The symbols use the style of the F-16 and the F/A-18.

| Symbol | Meaning |
|---|---|
| Circle | Only the datalink shows this target |
| Square | The sensors of your aircraft see this target |
| Circle or diamond in the symbol | Your weapon has a [lock](core.md#lock-symbol) on this target. Circle: it needs you. Diamond: it does not. |
| Dot in the circle | A weapon in flight needs your sensor, or the sensor of a friend, on this target |

The pilot cannot select all objects from the HUD. For example, most buildings are not available there.
Gun and missile emplacements stay on the HUD, although the game includes them in "buildings".

## 7. Decisions

| Decision | Reason |
|---|---|
| Some weapons launch only after the pilot holds the trigger for a set time. The AGMs are the first ones. | The launch becomes a deliberate action |
| Weapons keep the maximum launch range of the original game. Glide bombs and air-to-air missiles are exceptions. | The work of the pilot sets the pace, not a shorter range. Glide bombs flew two times as far as real ones. The range of air-to-air missiles was much shorter than their engines permit. |
| Bombs with a stored position can use the datalink | The position does not change after the drop, so a target that moves can escape |
| Some weapons accept only one selected target. The module specs tell which ones. | The pilot supports one attack at a time |
| A laser-guided weapon follows the laser, and the laser follows the selected target. If the pilot selects a different target, the weapon goes to that target. | The weapon can hit a target that moves, and the pilot can change the target in flight |
| We measure all munitions before we balance them. The [weapon tests](02-weapon-tests.md) give the method and the results. | The specialty of each munition must agree with the real weapon and with its real strength in the game |
| The targeting camera stays automatic | The pilot must not move the camera by hand |
| Single-player first | We will change the mods for multiplayer only if other players want it |
| 3D HUD first | It is the default HUD. The older flat HUD can come later. |
| We ignore all other mods during development, unless one of our mods needs them. At this time, none does. | Compatibility patches can come later, if they are necessary |

## 8. How we work

1. We write the spec for a module. The spec lists the open questions.
2. We answer the questions together. Then the status of the spec changes to **Agreed**.
3. We write the code from the agreed spec.
4. We do the flight checks in the game.
5. If a rule must change, we change the spec first. Then we change the code.
6. When the full modpack is complete, we record a short clip for each feature. Each one shows the original game and the mod in the same situation. Until then, we only collect the ideas in [Clips](03-clips.md), because we continue to change what the clips show.

### Contents of a module spec

| Section | Contents |
|---|---|
| Purpose | The problem, and the items that we do not change |
| In the cockpit | One attack, as the pilot sees it |
| Rules | Behavior that we can test. Each rule has a number, such as AGM-4. |
| HUD | Each state, its symbol, its text and its cause |
| AI | How AI pilots obey the rules, and the exceptions |
| Numbers | Each value that we can adjust, its default and its reason |
| Technical approach | The parts of the game that we change, and the risks |
| Flight checks | How to make sure that each rule operates correctly |
| Decisions and questions | Our decisions, the ideas that we rejected, and the open questions |

### Writing rules

- Use ASD-STE100 Simplified Technical English.
- Be brief. Write each fact in one place only, and link to it from other places.
- Do not put code in a spec.

### Code rules

- Before we write new code, we look for a method or an abstraction of the game that does the job. We use it if possible. Thus the mod changes less of the game, and costs less performance.
- Before we write a behavior, we think about its structure: which design pattern fits, and which part is common. Common parts go into Core. [Architecture](architecture.md) gives the structure.
- Do not use magic strings. A magic string often shows that an abstraction is missing. If an abstraction is not necessary, declare a constant.

## 9. Glossary

| Term | Meaning |
|---|---|
| Datalink | The target data that all units of a faction share |
| Track | The stored position of one target |
| Seeker | The part of a weapon that finds and follows the target |
| Lock | The seeker or the sensor follows the target, and you can launch |
| Lase | To point the laser at a target |
| Laser designator | The part of an aircraft that lases targets |
| Handoff | The moment when the missile seeker takes control and the launch aircraft becomes free |
| Pitbull | The handoff of a radar missile |
| Line of sight | No terrain or building is between two points |
