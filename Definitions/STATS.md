# Default values and damage

What every creature and bandit brings along without a `boost`, and how the game turns that into damage. Use it to
pick sensible numbers for the `boost` block, see [README.md](./README.md).

The values were read from the running game after its update of 2026-12-18.

## How to read the tables

- **`850 / 1200`** means 850 in the normal modes (Classic, Immersive, Hardcore, Story) and 1200 in the Insane modes. A
  single number counts for all of them.
- **Damage per hit** is what a hit does before armour, strength included. A range covers all attacks of the enemy, from the weakest to
  the strongest. *Not known* means the enemy fights with spells or abilities whose damage could not be read.
- **Speed** is the speed in a fight. The player runs at 113, and at 90 in a fight.
- **Experience** is what the kill pays. It is the same in all modes.
- The attack speed of every enemy is 100%.

A percentage boost starts from the value of the current mode: `"health": "50%"` turns a `Snapper` into 1275 health in
Classic and 1800 in Insane.

## How damage works

### 1. The hit

```text
hit = (attack damage × (100% + strength bonus) + flat boost) × (100% + percentage boost)
```

A `Boar` with an attack of 20 hits for 25 with `"damage": 5`, and for 30 with `"damage": "50%"`. A flat boost counts for every
single hit, so it helps weak and fast enemies most.

**Strength** raises weapon attacks. Up to 5 it does nothing, after that:

```text
strength bonus = (5.5 × √(strength − 5) + (strength − 5) ÷ 1.2) %
```

| Strength | 5  | 10  | 20  | 40  | 60   | 80   | 100  |
|----------|----|-----|-----|-----|------|------|------|
| Bonus    | 0% | 16% | 34% | 62% | 87%  | 110% | 133% |

Mind does the same for spells, with `(7 × √(mind − 5) + (mind − 5) ÷ 2) %`. Only the Draugr with a spear or a sword have
more than 5 strength, and no enemy has more than 5 mind. The tables below already include it.

**Critical hits** multiply physical damage, but only the player lands them. Dexterity raises the chance.

### 2. The armour

There are three types of damage. Armour protects from physical damage, magic resistance from magical damage, and nothing
protects from pure damage.

**An enemy is hit,** or **the player is hit by magic:**

```text
blocked = (7 × √armour + armour ÷ 7) %
damage  = hit × (100% − blocked)
```

For magical damage, use the magic resistance instead of the armour.

| Armour or magic resistance | 5   | 10  | 20  | 30  | 40  | 50  | 60  | 80  | 100 | 120 | 134 and more |
|----------------------------|-----|-----|-----|-----|-----|-----|-----|-----|-----|-----|--------------|
| Damage blocked             | 16% | 24% | 34% | 43% | 50% | 57% | 63% | 74% | 84% | 94% | all but 1    |

This is what is left of a hit on an enemy. The strongest one of a player, the charged last blow of a Berserk Axe combo with 100
strength, is about 1300. Critical hits come on top.

| Hit \ enemy armour | 0   | 20  | 50  | 80  | 100 | 120 | 131 | 134 |
|--------------------|-----|-----|-----|-----|-----|-----|-----|-----|
| 50                 | 50  | 32  | 21  | 12  | 7   | 3   | 1   | 1   |
| 100                | 100 | 65  | 43  | 25  | 15  | 6   | 1   | 1   |
| 200                | 200 | 131 | 86  | 51  | 31  | 12  | 2   | 1   |
| 400                | 400 | 263 | 173 | 103 | 62  | 24  | 4   | 1   |
| 800                | 800 | 526 | 346 | 207 | 125 | 49  | 9   | 1   |
| 1300               | 1300 | 855 | 563 | 337 | 204 | 80  | 15  | 1   |

> **Careful:** the last few points matter most. At 131 armour a strong character still gets through, from 134 on every hit
> costs the enemy only 1 health. Add the boost to the default value before you write it down: a `Golem` already has 80
> armour, so `"armour": 60` makes it practically unbeatable with normal weapons.

A negative value works the other way round, the enemy takes more damage.

**The player is hit by a physical attack:**

```text
damage = hit × hit ÷ (hit + 2 × armour)
```

Strong hits go through armour much better than weak ones. This is what the player loses:

| Hit \ player armour | 0   | 40  | 80 | 120 | 180 |
|---------------------|-----|-----|----|-----|-----|
| 10                  | 10  | 1   | 0  | 0   | 0   |
| 20                  | 20  | 4   | 2  | 1   | 1   |
| 30                  | 30  | 8   | 4  | 3   | 2   |
| 45                  | 45  | 16  | 9  | 7   | 5   |
| 60                  | 60  | 25  | 16 | 12  | 8   |
| 90                  | 90  | 47  | 32 | 24  | 18  |
| 120                 | 120 | 72  | 51 | 40  | 30  |
| 180                 | 180 | 124 | 95 | 77  | 60  |

This matters for high levels. Players without other mods reach about level 30 and can wear 120 to 180 armour long before
that, with about 150 health. A hit of 20 then costs 1 health, no matter how many enemies you add. To keep weak enemies
dangerous, raise their damage and not only their health. A flat boost works best for attacks below 30.

The game rounds the result down. An enemy always loses at least 1 health, the player can lose 0. Blocking and talents come
on top. In Story mode the player deals 20% more and takes 40% less damage, unless the sliders in the game options say
otherwise.

## Bandits from `banditType`

They are rolled anew for every bandit. In the Insane modes only the health is different: it is 1.5 times as high.

| `banditDifficulty` | Health                | Armour | Magic resistance | Experience |
|--------------------|-----------------------|--------|------------------|------------|
| `Easy`             | 200–400 / 300–600     | 0–10   | 0                | 60         |
| `Normal`           | 700–900 / 1050–1350   | 8–80   | 0–25             | 120        |
| `Hard`             | 1700–2500 / 2550–3750 | 92–120 | 64–74            | 180        |

Their damage depends on the weapon. The first number is a normal attack, the second one a fully charged attack:

| Weapon    | `Easy`  | `Normal` | `Hard`    |
|-----------|---------|----------|-----------|
| Sword     | 48 / 86 | 38 / 68  | 44 / 79   |
| Axe       | 25 / 50 | 45 / 90  | 90 / 180  |
| Spear     | 8 / 14  | 39 / 70  | 36 / 65   |
| Bow       | 26 / 39 | 58 / 87  | 136 / 174 |
| Slingshot | 8       | 12       | 92        |

Talents and combos can raise these numbers a little.

> **Careful:** `Hard` bandits already have up to 120 armour. 14 more points make them practically unbeatable with normal
> weapons.

## Creatures

| Name                                                 | Health      | Armour  | Magic resistance | Damage per hit                                                             | Speed | Experience |
|------------------------------------------------------|-------------|---------|------------------|----------------------------------------------------------------------------|-------|------------|
| `BabyRedFox`                                         | 90          | 0       | 0                | 20 physical                                                                | 113   | 40         |
| `BabyRedFox_Outside`                                 | 90          | 0       | 0                | 20 physical                                                                | 113   | 40         |
| `BabySnapper`                                        | 30          | 0       | 0                | 15 physical                                                                | 113   | 5          |
| `Bear`                                               | 2500        | 50      | 0                | 20–70 physical<br>Insane: 20–80 physical                                   | 56    | 300        |
| `BigSpider`                                          | 3000        | 50      | 0                | 30–55 physical                                                             | 113   | 500        |
| `BigSpider_AuwaldDungeon`                            | 5000 / 6000 | 70      | 0                | 80–100 physical, 50 magical                                                | 113   | 500        |
| `BigSpider_Leuchtwald_Spot_02`                       | 3000        | 50      | 0                | 30–55 physical                                                             | 113   | 500        |
| `Bloodquito_Auwald`                                  | 22 / 40     | 0       | 0                | 9–21 physical                                                              | 90    | 10         |
| `Bloodquito_Kamikaze`                                | 60          | 5       | 0                | 25 pure                                                                    | 113   | 0          |
| `Bloodquito_Rotmoor`                                 | 150         | 5       | 0                | 21–24 physical                                                             | 75    | 40         |
| `Bloodquito_RotmoorEnemiesWithFrogs`                 | 150         | 5       | 0                | 21–24 physical                                                             | 75    | 40         |
| `Boar`                                               | 600         | 8       | 0                | 20–35 physical                                                             | 113   | 80         |
| `Boar_Intro`                                         | 1           | 0       | 0                | 20–35 physical                                                             | 113   | 0          |
| `Boar_Luminous`                                      | 1200        | 30      | 0                | 35–50 physical, 15 magical<br>Insane: 35–50 physical, 9 magical            | 113   | 140        |
| `Boar_Luminous_ExpeditionML`                         | 800         | 45 / 30 | 0                | 35–50 physical, 15 magical<br>Insane: 35–50 physical, 9 magical            | 113   | 140        |
| `Boar_Luminous_ExpeditionRL`                         | 800         | 45 / 30 | 0                | 35–50 physical, 15 magical<br>Insane: 35–50 physical, 9 magical            | 113   | 140        |
| `Boar_Luminous_GreatTuskMinion`                      | 550         | 30      | 0                | 22–32 physical, 12 magical<br>Insane: 35–50 physical, 9 magical            | 113   | 0          |
| `Boar_Luminous_GreatTuskMinion_EndPhase`             | 800         | 30      | 0                | 28–40 physical, 12 magical<br>Insane: 35–50 physical, 9 magical            | 113   | 140        |
| `Boar_Luminous_GreatTuskMinion_Intimidate`           | 450         | 30      | 0                | 22–32 physical, 12 magical<br>Insane: 35–50 physical, 9 magical            | 113   | 0          |
| `Brutus`                                             | 12000       | 90      | 30               | not known                                                                  | 113   | 2500       |
| `BrutusEnd_BigSpider`                                | 3000        | 50      | 0                | not known                                                                  | 113   | 500        |
| `ChaosSpirit`                                        | 3000        | 95      | 40               | 10–25 pure                                                                 | 105   | 2000       |
| `DiggerPig`                                          | 150         | 5       | 0                | 12–23 physical                                                             | 56    | 30         |
| `Draugr_Axe`                                         | 5000 / 3500 | 80      | 5 / 15           | 24–123 physical                                                            | 113   | 300        |
| `Draugr_Mage`                                        | 1500 / 2400 | 60 / 70 | 25               | not known                                                                  | 113   | 180        |
| `Draugr_Spear`                                       | 1900 / 2600 | 80      | 5 / 15           | 38–69 physical                                                             | 113   | 180        |
| `Draugr_Spear_RedTower_Letter`                       | 1900 / 2600 | 80      | 5 / 15           | 38–69 physical                                                             | 113   | 180        |
| `Draugr_Sword_Library_Letter`                        | 1900 / 2400 | 80 / 70 | 5 / 25           | 48–86 physical<br>Insane: 36–65 physical                                   | 113   | 100        |
| `Draugr_Sword_Shield`                                | 1900 / 2800 | 80      | 5 / 15           | 48–86 physical<br>Insane: 43–78 physical                                   | 113   | 180        |
| `Draugr_Sword_Shield_DraugrDungeonIntro`             | 1900 / 2800 | 80      | 5 / 15           | 48–86 physical<br>Insane: 43–78 physical                                   | 113   | 180        |
| `EliteRipper`                                        | 1200        | 30      | 10               | 35–45 physical                                                             | 113   | 150        |
| `EliteRipper_HuntTheRipper`                          | 1200        | 25      | 10               | 35–45 physical                                                             | 113   | 150        |
| `EnemyFlesh_Baneling`                                | 500         | 35      | -10              | 165 magical                                                                | 113   | 0          |
| `EnemyFlesh_Melee`                                   | 200         | 50      | -10              | 37 physical                                                                | 113   | 0          |
| `EnemyFlesh_Plant`                                   | 500         | 35      | -10              | 10 pure                                                                    | 0     | 0          |
| `EnemyFlesh_Ranged`                                  | 450         | 50      | -10              | 30 magical                                                                 | 113   | 0          |
| `EnemyFlesh_Tank`                                    | 1250        | 50      | -10              | 65–80 physical                                                             | 75    | 0          |
| `Foglet`                                             | 1000        | 50      | 0                | 40–60 physical                                                             | 113   | 120        |
| `Foglet_Weak`                                        | 650         | 50      | 0                | 28–42 physical                                                             | 113   | 120        |
| `Foglet_WithoutFog`                                  | 1000        | 50      | 0                | 40–60 physical                                                             | 113   | 120        |
| `Frog_Friendly_Hansi`                                | 500         | 5       | 0                | 20–22 physical, 50 magical                                                 | 55    | 50         |
| `Frog_Friendly_Player`                               | 500         | 5       | 0                | 20–22 physical, 50 magical                                                 | 55    | 50         |
| `Frog_Melee`                                         | 400         | 5       | 0                | 20–22 physical, 50 magical                                                 | 55    | 50         |
| `Frog_Ranged`                                        | 320         | 5       | 0                | 7 magical<br>Insane: 5 magical                                             | 55    | 50         |
| `Golem`                                              | 6000 / 7600 | 80      | 0                | 60–120 physical, 20–180 magical<br>Insane: 60–120 physical, 28–252 magical | 113   | 600        |
| `Harpy`                                              | 1600 / 2200 | 50      | 0                | 70–80 physical, 40 magical, 15 pure                                        | 158   | 150        |
| `HungryRipper`                                       | 120         | 5       | 0                | 12–22 physical                                                             | 113   | 40         |
| `HungryRipper_InstantAggro`                          | 120         | 5       | 0                | 12–22 physical                                                             | 113   | 40         |
| `Leshen`                                             | 7500        | 60      | 30               | 20–60 magical, 10 pure                                                     | 48    | 1500       |
| `LightBear`                                          | 3250        | 55      | 0                | 20–70 physical<br>Insane: 24–84 physical                                   | 56    | 300        |
| `LightBear_ExpeditionML`                             | 5500        | 20 / 55 | 0                | 20–70 physical<br>Insane: 24–84 physical                                   | 56    | 300        |
| `LightBear_GreatTuskMinion`                          | 1200        | 30 / 55 | 0                | 12–42 physical<br>Insane: 24–84 physical                                   | 56    | 0          |
| `MortarShroom`                                       | 1300        | 40      | 0                | not known                                                                  | 113   | 110        |
| `RedFox`                                             | 500         | 10      | 0                | 20 physical                                                                | 113   | 150        |
| `Ripper`                                             | 420         | 15      | 0                | 20–27 physical                                                             | 113   | 60         |
| `Ripper_InstantAggro`                                | 420         | 15      | 0                | 20–27 physical                                                             | 113   | 60         |
| `ShadowRipper`                                       | 1000        | 25      | 0                | 40–45 physical                                                             | 113   | 120        |
| `ShadowRipper_Ambush`                                | 1250        | 25      | 0                | 40–45 physical                                                             | 113   | 120        |
| `ShadowRipper_Ambush_LittleAggroRange`               | 1250        | 25      | 0                | 40–45 physical                                                             | 113   | 120        |
| `ShadowRipper_Ambush_LittleAggroRange_NoReactionGrp` | 1250        | 25      | 0                | 40–45 physical                                                             | 113   | 120        |
| `ShadowRipper_ExpeditionRunFollower_02`              | 1250        | 25      | 0                | 40–45 physical                                                             | 113   | 120        |
| `ShadowRipper_ExpeditionRunLeader`                   | 1250        | 40      | 0                | 40–45 physical                                                             | 113   | 120        |
| `ShadowRipper_GreatTuskMinion`                       | 400         | 30      | 0                | 26–29 physical                                                             | 113   | 0          |
| `Snapper`                                            | 850 / 1200  | 55      | 0                | 35–70 physical                                                             | 113   | 60         |
| `Snapper_ExtraWeak`                                  | 300 / 1200  | 30      | 0                | 14–28 physical                                                             | 113   | 50         |
| `Snapper_SpiderBossForest_Actual`                    | 850         | 55      | 0                | 35–70 physical                                                             | 113   | 60         |
| `Snapper_Weak`                                       | 500 / 1200  | 30      | 0                | 20–40 physical                                                             | 113   | 60         |
| `Spitter`                                            | 650 / 900   | 50      | 0                | 50–70 physical, 8 pure                                                     | 113   | 60         |
| `Spitter_ExtraWeak`                                  | 200 / 900   | 30      | 0                | 14–35 physical, 3 pure                                                     | 113   | 50         |
| `Spitter_Weak`                                       | 350 / 900   | 30      | 0                | 20–50 physical, 3 pure                                                     | 113   | 60         |
| `Splitter_SpiderBossForest_Actual`                   | 650         | 50      | 0                | 50–70 physical, 8 pure                                                     | 113   | 60         |
| `Sprigga`                                            | 550         | 30      | 0                | 10–20 magical                                                              | 75    | 100        |
| `Sprigga_Yellow`                                     | 550         | 30      | 0                | 10–20 magical                                                              | 75    | 100        |
| `Sprigga_Young_Hidden`                               | 84          | 0       | 0                | 5–13 physical                                                              | 50    | 15         |
| `Sprigga_Young_Normal`                               | 84          | 0       | 0                | 5–13 physical                                                              | 50    | 15         |
| `Sprigga_Young_Yellow_Hidden`                        | 84          | 0       | 0                | 5–13 physical, 2 magical                                                   | 50    | 15         |
| `Sprigga_Young_Yellow_Normal`                        | 84          | 0       | 0                | 5–13 physical, 2 magical                                                   | 50    | 15         |
| `Stalker_Blue`                                       | 400         | 10      | 0                | 30–34 physical                                                             | 113   | 60         |
| `Stalker_Green`                                      | 400         | 10      | 0                | 15–34 physical                                                             | 113   | 60         |
| `Stalker_Red`                                        | 400         | 10      | 0                | 34 physical                                                                | 113   | 60         |
| `StoneFist`                                          | 1200        | 40      | 0                | 25–50 physical, 6 pure                                                     | 113   | 200        |
| `StoneFist_BigGroupAggro`                            | 1200        | 40      | 0                | 25–50 physical, 6 pure                                                     | 113   | 200        |
| `StoneFist_DeepMine`                                 | 1000        | 40      | 0                | 17–35 physical, 6 pure                                                     | 113   | 200        |
| `WaterAmbusher`                                      | 300         | 10      | 0                | 15–30 physical                                                             | 113   | 60         |
| `WaterDevil`                                         | 300         | 5       | 0                | 20 pure                                                                    | 158   | 40         |
| `WaterDevil_Red`                                     | 300         | 5       | 0                | 20 pure                                                                    | 136   | 40         |
| `WaterRat`                                           | 24 / 48     | 0       | 0                | 10 physical                                                                | 75    | 10         |
| `WaterRat_Bone`                                      | 24 / 48     | 0       | 0                | 10 physical                                                                | 75    | 10         |
| `WaterRat_Young`                                     | 12 / 24     | 0       | 0                | 10–20 physical                                                             | 75    | 5          |
| `Worm`                                               | 3500        | 80      | 0                | 80–90 physical, 40 magical                                                 | 113   | 400        |

## Critters

Harmless animals. They are listed without damage.

| Name                         | Health | Armour | Speed | Experience |
|------------------------------|--------|--------|-------|------------|
| `Critter_BlackGrouse_Female` | 8      | 0      | 113   | 0          |
| `Critter_BlackGrouse_Male`   | 8      | 0      | 113   | 0          |
| `Critter_Cat_Aggressive_01`  | 90     | 0      | 113   | 0          |
| `Critter_Cat_Aggressive_02`  | 90     | 0      | 113   | 0          |
| `Critter_Cat_Lovely_01`      | 90     | 0      | 113   | 0          |
| `Critter_Cat_Lovely_02`      | 90     | 0      | 113   | 0          |
| `Critter_Cat_RunAway_01`     | 90     | 0      | 113   | 0          |
| `Critter_Cat_RunAway_02`     | 90     | 0      | 113   | 0          |
| `Critter_Dog_Type1_01`       | 90     | 0      | 113   | 0          |
| `Critter_Dog_Type1_02`       | 90     | 0      | 113   | 0          |
| `Critter_Dog_Type2_01`       | 90     | 0      | 113   | 0          |
| `Critter_Dog_Type2_02`       | 90     | 0      | 113   | 0          |
| `Critter_Dog_Type3_01`       | 90     | 0      | 113   | 0          |
| `Critter_Dog_Type3_02`       | 90     | 0      | 113   | 0          |
| `Critter_Mikesch`            | 90     | 0      | 113   | 0          |
| `Critter_Rat`                | 4      | 0      | 75    | 5          |
| `Critter_Sheep_01`           | 90     | 0      | 113   | 0          |
| `Critter_Sheep_02`           | 90     | 0      | 113   | 0          |
| `Critter_Sheep_03`           | 90     | 0      | 113   | 0          |
| `Critter_Sheep_04`           | 90     | 0      | 113   | 0          |
| `Critter_Sheep_Generic_01`   | 90     | 0      | 113   | 0          |
| `Critter_Sheep_NonDialog`    | 90     | 0      | 113   | 40         |
| `Critter_Snake_Adder`        | 5      | 0      | 113   | 5          |

## Bandits from `bandit`

The old, buggy bandits. Prefer `banditType`.

| Name                         | Health | Armour | Magic resistance | Damage per hit  | Speed | Experience |
|------------------------------|--------|--------|------------------|-----------------|-------|------------|
| `Human_Bandit_Expedition_01` | 2200   | 72     | 24               | not known       | 90    | 120        |
| `Human_Bandit_Expedition_02` | 1800   | 55     | 25               | 31–67 physical  | 90    | 120        |
| `Human_Bandit_Expedition_03` | 1800   | 72     | 14               | 29–52 physical  | 90    | 120        |
| `Human_Bandit_Expedition_04` | 1800   | 55     | 25               | 18–134 physical | 90    | 120        |
| `Human_Bandit_Mine_01`       | 750    | 25     | 25               | 13–23 physical  | 90    | 50         |
| `Human_Bandit_Mine_02`       | 750    | 25     | 25               | 2–65 physical   | 90    | 50         |
| `Human_Bandit_Mine_03`       | 1000   | 40     | 25               | 23–87 physical  | 90    | 80         |
| `Human_Bandit_RuinKasern_01` | 750    | 25     | 25               | 13–23 physical  | 113   | 120        |
| `Human_Bandit_RuinKasern_02` | 325    | 8      | 0                | 14–49 physical  | 113   | 50         |
| `Human_Bandit_RuinKasern_03` | 325    | 8      | 0                | 8–20 physical   | 113   | 50         |
| `Human_Bandit_Ruins_01`      | 750    | 25     | 25               | 13–23 physical  | 90    | 80         |
| `Human_Bandit_Ruins_02`      | 325    | 8      | 0                | 8–20 physical   | 90    | 50         |
| `Human_Bandit_Ruins_03`      | 500    | 25     | 25               | 11–33 physical  | 90    | 80         |
| `Human_Bandit_Ruins_04`      | 325    | 8      | 0                | 14–49 physical  | 90    | 50         |
| `Human_Bandit_Ruins_05`      | 325    | 8      | 0                | 8–20 physical   | 90    | 50         |
| `Human_Bandit_Snaga`         | 360    | 8      | 0                | 8–20 physical   | 113   | 50         |
