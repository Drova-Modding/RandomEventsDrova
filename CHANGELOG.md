# Changelog

## 1.5.0 - Stronger Enemies
- An event ends as soon as all its enemies are dead, instead of when its time runs out. The next global event no longer has to wait for it, and a beaten regional ambush only follows the regional cooldown of the mod options, not the extra ten minutes. The bodies stay for four minutes, so there is time to loot.
- New `boost` block for creatures and bandits in the encounter files: `health`, `damage`, `armour`, `magicResistance`, `experience`, `moveSpeed` and `attackSpeed`, as points (`20`), as a percentage (`"50%"`) or as a random value between two limits (`["10%", "40%"]`).
- Easier enemies stay a threat: stronger versions of Boars, Rippers, Snappers, Frogs, Bloodquitos, Water Rats, bandits and more now appear at higher levels. They also give more experience. Schlund no longer runs out of enemies at levels 11 to 19.
- Ambushes in the Mine at levels 5 to 11 and in the Ruins from level 20 work. Only bandits are listed there, and a region without a matching creature never spawned anything. The same goes for your own files.
- Events also work above level 40.
- Killed bandits no longer come back to life when you walk away from their bodies and return.
- Bandits still alive when an event runs out of time disappear like the creatures do. They used to drop dead.
- Coming back to a region right after leaving it no longer leaves the creatures of its ambush there for good.
- Bandits have 1.5 times their health in the Insane modes. Until now they were as weak as in Classic.
- New guide `STATS.md` with the default values of every creature and bandit, in the normal and the Insane modes, and how the game calculates damage.

## 1.4.3 - Unbeatable Creatures Fix
- Heath (Heide) events no longer spawn the Great Tusk. Outside its quest this boss is invisible and can never die.
- Deathmoor events no longer spawn the Banshee and the Menshee, which are invincible. Foglets fill the gap: they now appear up to level 35, the weak ones up to level 19.
- Encounter files can no longer spawn creatures that can't be beaten outside their quest or are no longer in the game. The mod skips such an entry and names it in the log, so your own files are safe too. `SPAWNABLES.md` lists them.

## 1.4.2 - Loading Fix
- Regional events load their creatures one at a time without blocking the game. A spawn during a load could freeze it.

## 1.4.1 - Spider Fix
- Glowing forest (Leuchtwald) events no longer spawn the `BigSpider_Leuchtwald_Spot_01` spider. That prefab can never die: it heals whenever its health reaches 0, so it always survived with one heart. The other Leuchtwald spider takes its spawn weight.

## 1.4.0 - Bandit Variety
- New bandit types for encounter files: `SwordBow`, `SpearBow`, `SwordNet`, `AxeNet`, `SpearNet`, `SwordKnives` and `SpearKnives` (net is the Fangnetz). `Random` picks them too. The Bandit Raid, Mine and Ruins events now spawn them from mid levels on.
- `Dagger` bandits fight with a sword: NPCs with a dagger could circle the player without ever striking.
- Requires Drova Modding API 0.9.0 or newer.

## 1.3.0 - Bandit Groups
- Bandits of one event fight as a group: once one of them fights, the others join in.
- Bandits notice the player from where they spawn and chase further, instead of walking to where the player stood when the event started.
- Requires Drova Modding API 0.8.0 or newer.

## 1.2.0 - Coop Update
- Added support for coop

## 1.1.4 – Regional spawn fixes

- Fixed the regional re-entry cooldown being pushed out by every blocked attempt, which could keep a region from ever firing while the player crossed its border repeatedly.
- Encounter definitions are re-read on every gameplay load, so edited JSON files no longer need a full game restart.

## 1.1.3 – Cave & boss area toggles

- Events no longer fire in caves and dungeons, or in the regions that stage a boss fight.
- Two switches in the options menu (Modding tab) turn each block off again. Both defaults are true.

## 1.1.2 – Bugfix release
- Fixed Intro Region could spawn events.

## 1.1.1 – Modding API Compatibility

- Updated to be compatible with the latest Drova Modding API (v0.5.0).

## 1.1.0 – Bandit Routines Update

- Bandits now have by default a routine to rotate between spawn point and current player position
- Switched `BanditEntry` to spawn `LazyActor` bandits directly (no `GameObject` return).
- Added `SpawnTracker` utility to manage mixed spawned entities (`GameObject` + `LazyActor`) in one place.

