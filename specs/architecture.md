# Architecture

**Status:** Agreed, 2026-12-30

## 1. Purpose

All modules use the same structure for the same behavior. Core has the common part. A module contains only the things that are special for its weapons.

Thus a correction in Core repairs all modules, a new module needs less code, and all weapons behave in the same way for the pilot.

This spec does not change the behavior of the weapons.

## 2. The problem now

AGM, Rockets and Bombs each have their own copy of these parts:

| Part | Copies |
|---|---|
| Connection of our guidance to a launched weapon | 3 |
| Search for the laser, and the reaction when it goes away | 3 |
| Steps of the guidance, such as fall, laser and seeker | 2, and each has many tests for "which step is this?" |
| Fall without steering | 2 |
| Line of the missile status: name, target, seconds | 3 |
| Selection of enemies near a point | 2 |
| Range, view and angle conditions before a launch | 2 |
| Kill distances and their settings | 2 |
| Sight on the HUD: is it visible, which area does it cover | 2 |
| Start of a module: settings, weapons, changes of the game | 4 |

## 3. Structure

```mermaid
flowchart LR
  Module[Module] -->|registers| Rules[Weapon rules]
  Rules -->|has| Conditions[Launch conditions]
  Rules -->|has| Trigger[Trigger]
  Rules -->|has| Kill[Kill distances]
  Rules -->|makes| Guidance[Guidance]
  Rules -->|makes| Sight[Sight]
  Guidance -->|has one active| Phase[Phase]
  Guidance -->|uses| Laser[Laser receiver]
  Guidance -->|uses| Search[Target search]
```

| Part | Pattern | Core contains | A module adds |
|---|---|---|---|
| Module | Template method | The sequence of the start | Its settings and its weapons |
| Weapon rules | Strategy, in a registry | The registry, and defaults for all values | One set of rules for each weapon type |
| Lock | One object for each target | The lock time, the interruption, the sound | The conditions, and which sensor guides the weapon |
| Launch conditions | Chain of conditions | Known position, view, range, angle, laser, speed | The list for its weapon. The first condition that fails gives the launch text. |
| Trigger | Strategy | Launch with a lock, ripple, launch at each locked target | A special trigger, such as the drop computer of the bombs |
| Guidance | Factory method and template method | The connection to the weapon, the status line, the laser, the fall | The first phase |
| Phase | State | Fall, and the change from one phase to the next | Its own phases, such as the glide |
| Kill distances | Component | The settings, and the change of the explosion | The values |
| Target search | Shared service | Enemies near a point, selected targets | Its own priority, such as "one bomb for each target" |
| Sight | Factory method and template method | When the sight is visible, the area that it covers, the drawing of lines | The drawing of its symbols |
| Part of an aircraft | Factory method | One object for each aircraft, made at its first use | The computer of the bombs, the rocket attack of an AI pilot |

Each phase gives its own word, its own time and the next phase. Thus it is not necessary to ask "which step is this?" in many places.

## 4. Rules

- **ARC-1:** If two modules need the same behavior, it goes into Core.
- **ARC-2:** A module does not use another module. It uses Core only.
- **ARC-3:** Core does not know the modules. It does not contain a weapon name or a weapon type.
- **ARC-4:** Before a new module, we compare it with section 3. Its spec tells which parts it uses, and which part is new.
- **ARC-5:** We prefer small parts that a weapon has to a deep family of classes. There are two levels at most: the common class of Core and the class of the module.
- **ARC-6:** We make an abstraction for a behavior that two weapons have now, or that an agreed spec needs. We do not make one for an idea.
- **ARC-7:** A common part must not make the game slower. We measure it.

## 5. Later modules

| Module | Parts that it can use again | New part |
|---|---|---|
| Air-to-air | Lock, launch conditions, trigger, guidance | A phase with support from the radar of an aircraft, the heat of a target, and two sights |
| Anti-radiation | Launch conditions, guidance, target search | A phase that follows a radar |
| Standoff | Stored position from the bombs, seeker phase | A phase for the route |

## 6. Sequence of the work

1. Guidance and phases, with target search
2. Launch conditions, trigger and kill distances
3. Sights, parts of an aircraft and the start of a module

After each step, the same tests as before must give the same results: hits, kill distances, landing points of the rockets, and time for each frame.

## 7. Decisions

| Question | Decision |
|---|---|
| Do we change all three modules now, or only the new ones? | All three now. If not, we keep two structures. |
| Do we wait for your test flight of the bombs? | No. The behavior does not change, and your changes are then easier to make. |
