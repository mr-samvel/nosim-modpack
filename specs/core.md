# Core

**Status:** Agreed, 2026-12-28
**Read first:** [Vision](00-vision.md) for the principles and the glossary. [Game notes](01-game-notes.md) for the original behavior.

## 1. Purpose

Core contains the parts that all weapon modules use:

- the sensor state of each target
- the permission to launch, the trigger and the selection of targets
- the laser
- the target symbols, the launch text and the missile status on the HUD

Core does not contain rules for one specified weapon. The weapon modules contain those rules.
Core does not change how sensors detect targets. It only shows the source and the age of the data.

## 2. In the cockpit

1. You see many small markers on the HUD. They show where the enemy and friendly areas are. One marker has the radar mark.
2. You fly nearer. Some markers become circles, because your weapon can almost reach these targets.
3. You select one circle. The camera turns to it, but a hill is in the way. The HUD shows `NO LOS`.
4. You fly around the hill. The circle becomes a square, because your sensors now see the target.
5. The weapon gets a lock. A circle or a diamond comes into the square, and the HUD shows `SHOOT`.
6. You hold the trigger, and the missile launches. The missile status shows what guides it.
7. A dot in the circle shows that the missile needs you. At the handoff, the dot goes away, and you select the next target.

## 3. Rules

"Module weapon" is a weapon that has a module.

### Sensor states

- **CORE-1:** The state shows the source and the age of the target data:

| State | Condition |
|---|---|
| Own sensor | Your aircraft detected the target in the last 6 seconds, with its radar, its optical sensor, its laser or the seeker of the selected weapon. Or your aircraft has a *clear view* of the target. |
| Datalink | Only other units of your faction detect the target now, and your aircraft has no clear view of it |
| Own sensor, old position | No unit detects the target now. Your aircraft was the last one that detected it. |
| Datalink, old position | No unit detects the target now. A different unit was the last one that detected it. |

- **CORE-2:** The symbol of an old position stays at the last known position.
- **CORE-20:** Your aircraft has a clear view of a target when these two conditions are satisfied. The direction is not important.
  - There is line of sight to the target.
  - The target is in the *view distance* of section 6. This distance is the same for all units.
- **CORE-21:** A clear view changes only the symbol. It does not detect the target for your faction, and it does not keep an old position current.

### Permission to launch

- **CORE-3:** The module sets these values for each weapon:

| Value | Meaning |
|---|---|
| Lock | Yes: the weapon launches only with a lock. No: the weapon has no lock. It always launches, unless its module gives a different rule for a selected target. |
| Lock conditions | The conditions for a lock, such as line of sight or a laser on the target |
| Lock time, shortest and longest | The time that the conditions must stay satisfied before the lock. Each time that a lock starts, the time is a random value between these two. |
| Hold time | The time that you must hold the trigger before the launch |
| Trigger mode | *Single* or *ripple* |
| Quantity for each launch | One weapon, or more at the same time |
| Maximum number of targets | One selected target, or more |

The trigger values can be different with and without a selected target.

- **CORE-4:** If you change the target or the weapon, the lock starts again. An interruption of less than 0.4 seconds does not break the lock.
- **CORE-53:** A module weapon can have a separate lock on each selected target. Then one press launches one weapon at each target with a lock. If not, the lock is on the newest target.
- **CORE-5:** If you release the trigger, the hold time starts again. The loss of the lock has the same effect.
- **CORE-6:** In *single* mode, one press of the trigger launches one weapon. Release the trigger before the next launch.
- **CORE-7:** In *ripple* mode, the aircraft launches again and again at a set interval while you hold the trigger. Rockets are an example.

### Selection

- **CORE-8:** The *target limit* of a module weapon is the maximum of CORE-3, but not more than the quantity of this weapon that you have left. A new target goes into the list. If the list is at the limit, the new target replaces the oldest one. With a limit of one, each selection thus replaces the previous one.
- **CORE-9:** When you change to a module weapon, the game keeps only the last selected targets, up to the limit. A launch does not remove targets from the list.
- **CORE-10:** From the HUD, you can select only units with a full symbol. You can select all known units from the map.

- **CORE-41:** The newest target has a label with its type and its distance, as in the original game. The label goes away while it covers the sight of the weapon.

### Selection with keys

- **CORE-32:** Four keys select a target: up, down, left and right. The new target is the nearest full symbol in that direction on the screen. If there is none less than 45° from that direction, it is the nearest one on that side.
- **CORE-33:** The search starts at the last selected target. If this target is not in view, it starts at the center of the screen.
- **CORE-34:** The keys ignore friendly and neutral units, small markers, targets that you already selected, and symbols that are not on the screen.
- **CORE-35:** A group is one symbol. The key selects one unit of the group, as in CORE-26. A press of Select then takes the next unit.
- **CORE-36:** The new target goes into the list as in CORE-8. For a weapon without a module, the keys use the quantity that you have left as the limit. For a gun, the limit is one.
- **CORE-37:** If there is no symbol on that side, nothing changes.
- **CORE-38:** Each key can be a key of the keyboard, or a button or a hat switch of a joystick. You set it in the settings window. At first, no key is set.

### Laser

- **CORE-11:** Each aircraft has one laser. It lases the selected target automatically, if the target is an enemy or a neutral unit, with the [limits of the original game](01-game-notes.md#5-lasers).
- **CORE-12:** All module weapons that your laser guides follow it. If you select a different target, all of them go to that target.
- **CORE-13:** If your aircraft does not lase a target, the weapon follows the laser of a teammate on its initial target.
- **CORE-14:** If the laser stops after the launch, the weapon flies to the last lased point. If the laser comes back, the weapon follows it again.
- **CORE-15:** A module can give different rules for a weapon that launches without a laser, or that does not use the laser of a teammate.

### Balance

Core changes the strength of defenses, because all weapon modules need the same defenses. The modules change only their own weapons.

- **CORE-42:** The shells of the CRAM explode only when they hit. In the original game, each shell explodes at the nearest point to the weapon.
- **CORE-43:** The range of the CRAM is shorter, as for the real one.
- **CORE-44:** A bomb has a steel case and withstands some hits of small shells. Missiles do not change.
- **CORE-45:** The goal is that one CRAM stops 60 to 70% of the weapons that come alone, as the real one does.

### Aim of AI pilots

- **CORE-46:** AI pilots make errors when they aim unguided weapons, as a person does. Each attack gets a random error. A pilot with less skill gets a larger one.

### Person of an AI pilot

The original game gives almost all AI pilots the same skill (1.0) and bravery (0.5). Thus they would all act in the same way.

- **CORE-50:** Each AI pilot is a different person. The pilot gets a small change of skill and bravery, and habits, for the full flight. Each decision also varies a little.
- **CORE-51:** An AI pilot judges the danger of a place from the known air defenses near it. A brave pilot accepts more danger.
- **CORE-52:** An AI pilot can decide to leave a place. For four minutes, the pilot does not select targets there. Without other targets, the pilot flies home.

All modules can use these rules.

## 4. HUD

### Symbols

![Target symbols](images/core-symbols.svg)

- A unit has a **full symbol** or a **small marker**. The full symbol shows the state. The small marker does not.
- The type marks are the same on the two, and for enemy, friendly and neutral units:

| Mark | Type | Units |
|---|---|---|
| Line on top | Aircraft | All aircraft, except friendly aircraft at 30 km or less |
| Hat on top | Air defense | Vehicles and emplacements made to attack aircraft, with or without a radar |
| Bowl on top | Radar | Radar vehicles and radar buildings, which have no weapons |
| Line below | Ship | All ships |
| No mark | Other | All other units |

- The color shows if the unit is a friend or an enemy, as in the original game. Selected targets have the selection color. The colors in the picture are examples.
- The shape of a small marker also shows the side: a block is an enemy or a neutral unit, and a dome is a friend.
- A missile in flight is a small dot, for the two sides. It has no type mark. An incoming missile keeps the original warning icon.

### Lock symbol

- **CORE-54:** The lock symbol is in the symbol of the target and touches its sides. It tells who guides the weapon:

| Symbol | Meaning | For the pilot |
|---|---|---|
| Circle | The sensor of an aircraft guides the weapon: radar or laser | Stay until the handoff or the impact |
| Diamond | The weapon sees the target itself | Launch and leave |

- **CORE-55:** A dot in the lock circle means that a weapon in flight needs the sensor of an aircraft on this target. It is green for your own sensor, and blue for the sensor of a friend. It goes away at the handoff or at the impact. It stays if you remove the selection or change the weapon.
- **CORE-56:** A selected target without a lock has no mark in its symbol. The size and the color show the selection. Thus each step adds one thing: square, lock symbol, dot.
- In a round datalink symbol, the lock circle is smaller, because it cannot touch the sides.

### Structures

- **CORE-47:** While the selected weapon can attack structures, enemy structures in the attack distance have a full symbol, and you can select them from the HUD. A structure is a wide box. A hard structure also has a thick roof. With datalink only, the box is round at its ends.
- **CORE-48:** An enemy structure that you cannot select with the current weapon has a small marker. This includes a structure that is too far away, or too hard for the weapon.
- Hard structures are aircraft shelters, munitions bunkers, underground hangars and dams.
- Pillboxes, infantry bunkers, emplacements and radars keep the symbols of units.

![Structures: option A](images/bombs-3-structures.png)

### Laser mark

- **CORE-49:** A lased unit has a mark: a short beam that ends in a diamond on its corner. It is blue for the laser of a teammate and green for your own laser. The mark of a teammate shows only if the selected weapon can use this laser.

![Laser mark: option E](images/bombs-4-laser-mark.png)

### Small marker or full symbol

The HUD shows all known units at all distances. Thus you can always see the threats, and the enemy and friendly areas.

An enemy unit has a full symbol when one or more of these conditions apply:

- You selected it.
- Your weapon can almost reach it: the selected weapon can attack this unit, and the unit is in the *attack distance*.
- It can almost reach you: you are in the *threat distance* of its anti-aircraft weapons.
- It is an aircraft, and your sensors see it.

| Unit | Symbol |
|---|---|
| Enemy structures | Full symbol if you selected it, or as in CORE-47. If not, a small marker. |
| Neutral structures, and buildings that are only scenery | No symbol. If you selected it, a full symbol. |
| Friendly aircraft, up to 30 km | Full symbol |
| All other friendly units | Small marker |
| Neutral units | Small marker. If you selected it, a full symbol with the state, as for an enemy unit. |

- The small marker of an old position is dim.
- If you set a unit type to off in the game menu "HUD options", its units get small markers. This has no effect on selected targets and on units that can almost reach you.

### Groups

Symbols that are the same become one symbol when they are on top of each other on the screen.

- **CORE-22:** Symbols are the same when they have the same side, state, type mark and size. Different symbols do not merge. Thus the number tells you what you see: a square with `5` and a circle with `3` are five targets in view and three targets that you cannot see.
- **CORE-23:** A full symbol shows the quantity of units with a number at its right side: `2` to `9`, then `9+`. A small marker has no number.
- **CORE-24:** The place of a group is the place of one of its units. When you fly nearer or zoom in, the group divides.
- **CORE-25:** A selected target, a lased unit and an incoming missile are never in a group.
- **CORE-26:** Each short press of Select on a group selects one of its units. First it takes the units that you did not select before. A long press selects all units of the group, if the weapon accepts more than one target.
- **CORE-27:** Different full symbols do not overlap. If they are at the same place, one of them moves to the nearest free place at a side, above or below. It does not move farther than the maximum in section 6.
- **CORE-28:** Selected targets do not move. Then squares get their place first, and circles after them. A circle shows a target that you cannot see, so its accurate place is less important.

### Units near the sight

Some weapons have a sight that shows an impact area. Near this sight, the pilot must see each unit.

- **CORE-39:** Enemy and neutral units near the sight are not in groups. Their full symbols are smaller, and they stay at their accurate places. When the sight moves away, the groups come back. The module gives the size of this area.
- **CORE-40:** A symbol near the sight is filled while the unit is in the impact area, if the weapon can damage the unit.

### Common base

All weapons use the same symbols for the same situation. Each weapon can add its own symbols. [HUD texts](04-hud-symbols.md) gives the reasons.

![One base for all weapons](images/hud-7-base.png)

| Part | Rule |
|---|---|
| Launch text | One short text at the top, always at the same place |
| Large cross | A target is selected, but the weapon cannot attack it now. A press of the trigger does not launch. |
| Range scale | The limits of the weapon, and an arrow with the distance to the target. With more than one target, the arrow becomes longer, and there are two distances. |
| Target line | With `OUT OF ARC`, a line from the nose points to the target |
| Countdown | At the right, below the range scale |
| Selected friend | A cross on its symbol |

### Launch text

The HUD shows the first line that applies.

| Text | Cause |
|---|---|
| `NO TARGET` | You did not select a target |
| `FRIENDLY` | The target is on your side. A lock on it is not possible. |
| `NO LOS` | There is no line of sight to the target |
| `OLD POSITION` | No unit detects the target now |
| `DATALINK ONLY` | Your sensors do not see the target |
| `NO RANGE` | The target is too far for a lock or for the weapon, or nearer than the minimum range. The arrow of the range scale shows which one. |
| `OUT OF ARC` | The target is too far from the nose of the aircraft |
| Text from the module | A condition of the weapon, such as `NO LASER` |
| `LOCKING` | The lock time is not complete |
| `SHOOT` | You can launch |

- The HUD shows only causes that are lock conditions of the selected weapon.
- The module gives the texts that replace `NO TARGET` and `SHOOT`.
- If you press the trigger and the launch is not permitted, the text changes to the warning color for a short time.
- The range scale shows the shorter of two distances: the range of the missile and the range of the lock.

### Missile status

The HUD shows one line for each of your missiles in flight, to a maximum of five.
Each line gives the weapon, the target, the guidance and a time.
While you must support the missile, it is the time to the handoff. After that, it is the time to impact:

```
AGM-48 MBT  LASER   7s
AGM-48 AFV  SEEKER  12s
```

The modules give the guidance words. You hear a tone at each handoff. A lost missile has the warning color.
At the impact, the line flashes for 2 seconds. If a defense destroys the weapon, its line goes away without a flash.

### Sounds

- **CORE-29:** You hear a sound at each of these events:

| Event | Sound |
|---|---|
| You select a target | The click of the original game |
| Lock | [Growl](sounds/lock.wav): a short rough buzz, as from an infrared seeker |
| The lock breaks, but you did not change the target or the weapon, and the target is not destroyed | A [lower growl](sounds/lock-lost.wav) that falls |
| You press the trigger and the launch is not permitted | [Two short low tones](sounds/launch-refused.wav) |
| Handoff | [Two tones that rise](sounds/handoff.wav) |
| Loft: two seconds before the pull-up, and at the pull-up | Two fast tones that rise |

- **CORE-30:** Each lock gives its own sound, without a minimum time between them. With more than one target, the pilot thus hears how many locks there are, and how quickly they come.
- **CORE-31:** Only your own aircraft makes these sounds. Each sound has a setting for its volume, and zero sets it to off.

## 5. AI

- **CORE-16:** AI pilots need the same lock as the player. For a weapon without a lock, they need the conditions for guidance. They have no hold time.
- **CORE-17:** With a module weapon, an AI pilot makes one launch or one ripple at one target. Then it examines the target again.
- **CORE-18:** An AI pilot does not launch at a target that already has sufficient missiles in flight.
- **CORE-19:** The laser of an AI pilot stays on the target until the handoff or the impact.

## 6. Numbers

You can change these values in the game with ConfigurationManager. If a new version has a new default, it applies only to the values that you did not change. The module specs give the values for each weapon.

| Value | Default | Reason |
|---|---|---|
| Own sensor time | 6 s | A radar scans again after 4 to 5 seconds. A shorter time makes the symbol change between scans. |
| View distance | 15 km | The range of the laser. Thus the symbol does not change when you select the target and your laser starts. |
| Attack distance | Range of the selected weapon × 1.5 | It gives time to plan the attack |
| Attack distance, limits | 10 km to 60 km | Guns have a very short range. Cruise missiles have a very long one. |
| Threat distance | Range of the anti-aircraft weapon × 1.5 | You see the threat before it can attack |
| Weapons that attack structures | 200 kg of explosive or more | Smaller weapons cannot destroy most structures |
| Friendly aircraft, full symbol | 30 km | It helps to prevent a collision or an attack on a friend |
| Width: small marker | 6 pixels, friends 8 pixels | Near the size in the original game. The dome must be larger, or its type mark is not clear. Sizes are for a 1080p screen. |
| Width: missile | 4 pixels | It must not look like a unit on the ground |
| Width: datalink | 11 pixels | The original icons are 30 pixels wide |
| Width: own sensor | 15 pixels | A target that you can attack is easier to see |
| Width: selected | 23 pixels | The most important symbol is the largest |
| Width: near the sight | 11 pixels | Trucks that are 35 m apart are 17 pixels apart at 2.4 km. Larger symbols cover each other. |
| Group distance | 1.7 × the symbol width to the side, 1.3 × up and down | The number needs space at the side |
| Maximum move of a symbol | 45 pixels | A symbol must stay near its target. If there is no free place, it overlaps. |
| Group distance, to stay in a group | 25% more | It prevents a symbol that changes again and again at the limit |

The weapon ranges are the "AI range" values in the [game notes](01-game-notes.md#6-weapon-data), unless a module gives a different range.

### CRAM

The CRAM stops all weapons that come alone, and most salvos. The real Centurion C-RAM has the same gun, but it reaches 2 km and stops 60 to 70%. We tested one weapon and four weapons, with the GBM-500LR at 1 km:

| CRAM | One weapon shot down | Four weapons shot down | Tank destroyed by four GBM-500LR |
|---|---|---|---|
| Original | 100% | 86% | 8% |
| Shorter range (2.5 km) | 100% | 82% | 8% |
| Shells explode only on a hit | 90% | 71% | 0% |
| The same, with 5 times the spread and 2 km | 93% | 54% | 42% |

The causes: each shell explodes at the nearest point to the weapon, one hit destroys each bomb, and glide bombs fly slowly and straight. Radar SAMs and lasers also stop most GBM-500LR that open late. Thus we change the CRAM and the bombs together.

Final values: the shells explode only on a hit, the spread is 16 (original 3), the range is 2 km (original 3 km), and a bomb withstands approximately 5 shells.
With these values, one CRAM stops this part of single weapons, 12 trials for each:

| PAB-125 | GBM-500LR | PAB-250 | AGM-48 | GPO-2P | GPO-500 | AGR-24 | ATP-1 | PAB-80LR | AGM-68 | PAB-250LR |
|---|---|---|---|---|---|---|---|---|---|---|
| 8% | 25% | 33% | 50% | 50% | 58% | 58% | 75% | 92% | 92% | 100% |

The average is 58%, a little below the goal. Slow glide bombs and the AGM-68 are easy targets. Fast free-fall bombs are difficult ones.

## 7. Technical approach

[Game notes, section 10](01-game-notes.md#10-where-to-make-changes) gives the parts of the game that Core changes.

- **Modules:** each module gives Core the values of CORE-3 and its guidance words. Core does not need the modules to operate.
- **Sensor states:** Core reads the detections of the game and the time of each one. It does not add or remove detections. Core tests the line of sight for a clear view itself, two times per second for each target, with a maximum of four tests in each frame.
- **Laser:** Core gives each laser its own list of one target. The game then lases that target.
- **Symbols:** Core draws the images when the game starts, and adds them to the images of the HUD.
- **Groups:** Core compares the positions on the screen 5 times per second. It hides the markers of the other units in the group, and uses one of them to show the number.

| Risk | Action |
|---|---|
| A game update changes a function that we use | Each change loads separately. The log gives the name of a change that does not load. |
| The game compiles each function at its first use, which can cause a stutter in flight | Core does this for all modules while the game starts, after all plugins are loaded |
| The HUD examines hundreds of units in each frame | Core decides each symbol 5 times per second, and immediately after a change of selection, lock or weapon. We measure the cost with the mod on and off. |
| Small type marks are difficult to see | We examine them in flight. If necessary, we make the small markers of threats larger. |
| The flat HUD does not show our texts | The launch rules stay active. If a launch is refused, the game message area gives the reason. |

## 8. Flight checks

| Check | Rules |
|---|---|
| Select a target behind a hill, then get line of sight. The circle becomes a square, then the lock symbol comes into it. | 1, 3, 54 |
| Select a target without a lock. There is no dot in its symbol. Launch a laser-guided weapon: the dot appears, and goes away at the handoff. | 55, 56 |
| Fly to a target in the open. The circle becomes a square at 15 km, without a selection. An emplacement does the same. | 1, 20 |
| Fly behind a hill. The square becomes a circle after approximately one second. Your optical sensor can delay this by 6 seconds at short range. | 1, 20 |
| Let your sensors lose a target that no teammate sees. The square becomes an old position and does not move. | 1, 2 |
| Press the trigger without a necessary lock. Nothing launches, and the HUD gives the reason. | 3 to 5 |
| Hold the trigger after a launch in *single* mode. A second weapon does not launch. | 6 |
| Hold the trigger in *ripple* mode. The launches continue until you release it. | 7 |
| Select a second target. The first selection goes away. | 8, 9 |
| Fly to a group of vehicles. The small markers become circles, and then you can select them. | 10, section 4 |
| Look at a group of vehicles from far away, then fly nearer. One symbol with a number becomes more symbols. | 22 to 24 |
| Look at a group that a hill hides partly. The square and the circle are side by side, each with its number. Select the group: the symbol goes to the accurate place. | 27, 28 |
| Press Select again and again on a group. Each press selects a different unit. | 25, 26 |
| Set the four keys, also on a joystick. Go from target to target with them, in each direction. | 32 to 38 |
| Get a lock, lose it behind a hill, and press the trigger too early. Each event has a different sound. | 29 to 31 |
| Look at your base from far away. Domes, type marks and missile dots are clear. | Section 4 |
| Fly to an air defense with an air-to-air weapon selected. Its symbol becomes full before it can attack. | Section 4 |
| Launch two laser-guided weapons, then select a different target. The two weapons go to it. | 11, 12 |
| Let a teammate lase, and stop the laser before the impact. | 13, 14 |
| Watch an AI aircraft attack a group of vehicles. It makes one launch at a time. | 16 to 19 |
| Look at an enemy factory with a missile for vehicles selected. It has a small marker. Select a large bomb and fly nearer: the marker becomes a wide box. | 47, 48 |
| Use a weapon that has no module. It operates as in the original game. | Vision, principle 7 |

The laser and AI checks need the AGM module. The ripple check needs the Rockets module.

## 9. Decisions and questions

| Decision | Reason |
|---|---|
| Core contains the balance of the defenses | The rules of the weapon modules only operate well with it, so it cannot be optional. |
| The limit of one laser also applies to guided rockets before the Rockets module is ready | An aircraft has the same laser for all weapons. This is an exception to principle 7 of the vision. |
| Core does not change the gauges, such as speed and fuel. A separate HUD module will do this. | The gauges are not related to weapons |
| Friends and enemies have different colors | This is the IFF of the game |
| A clear view gives the state *own sensor* (CORE-20) | The optical sensor of the T/A-30 sees a tank only at 6 km or less. The pilot saw the target, but the symbol stayed a circle until the laser was on it. |
| We rejected a shorter view distance for small units | An emplacement stayed a circle until 3 km, but it became a square when the pilot selected it. The launch text shows if the seeker is too far for a lock. |
| A clear view does not detect targets for the faction (CORE-21) | Detection must stay as in the original game |
| We rejected fixed distances for each unit type | The distance must agree with the weapons of the pilot and of the enemy |
| Different symbols move to the side of each other (CORE-27) | In flight, squares and circles in the same area were not clear |
| We rejected one column with a symbol for each unit | The column is long, and most symbols are far from their targets |
| The lock sound is a growl | It is different from the tones of the game. Clean tones sounded like a telephone. |
| We rejected a continuous tone during the lock | It hides the other warnings |
| The pilot cannot select a small marker from the HUD | The HUD has many of them, and the pilot can select a far target on the map |
| Enemy structures always have a small marker. Before, they had no symbol. | In flight, the structures disappeared when the pilot changed the weapon |

There are no open questions.
