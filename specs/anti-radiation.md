# Anti-radiation

**Status:** Ideas, 2026-12-31. We write the rules when we start this module.
**Read first:** [Game notes](01-game-notes.md#selection-of-targets-and-weapons) for the original behavior of the AI.

## 1. Contents

- The ARAD-116: launch, guidance and HUD.
- How AI aircraft suppress air defenses. We agreed on 2026-12-31 that this is part of this module, because it needs the ARAD-116.

## 2. Problem

In the original game, AI pilots prefer air defenses, but they have no plan:

- A pilot attacks a radar SAM with rockets, although the SAM shoots much farther.
- No pilot destroys the defenses first so that the others can attack.
- The weapons of a new AI aircraft are random. Possibly no aircraft has an anti-radiation missile when the enemy has radars.

## 3. Ideas

- **Danger and range:** a pilot does not attack a defense with a weapon that has a much shorter range, if a different pilot or weapon can do it.
- **Order:** aircraft with anti-radiation missiles attack the radars first. The others wait outside the range, or select targets that are not defended.
- **Weapons:** when the enemy has known radars, more new AI aircraft get anti-radiation missiles.
- **Persons:** the decisions use the danger and the person of the pilot ([CORE-50 to CORE-52](core.md#person-of-an-ai-pilot)).

## 4. Questions

- What are the real procedures? We look for primary sources first, as for the rocket runs.
- Does the 100 times larger value of long-range weapons change here, or in the Standoff module?
