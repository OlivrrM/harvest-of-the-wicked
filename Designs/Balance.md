# West Wood gear and loot

Build 121 balance reference. The [designer](README.md) reads the applied values in Workshop.json. After a change, the designer and generated definitions take precedence over these notes.

## How to balance the next batch

Keep the designer’s chosen names and weapon identities unless a rename is requested. Assign stats to new items and mobs using the nearest retail tiers as benchmarks. Check hit counts, attack intervals, reach and how much health a missed dodge costs. Include the effects of level and proficiency requirements when testing an upgrade. Keep clothing rough, reused and visibly repaired. The first sign of quality can be a decent lining. Save conspicuous jewellery for much later.

A fresh Wicked character has 50 HP. A Stray Dog is the introduction. A wild Rat should kill a stationary beginner in three clean hits. A Maggot should punish one missed spit and a bite with death. Give the player a readable chance to dodge and a punishable recovery after a miss. Keep the wild enemies quick to kill. For example, the Kitchen Knife kills a full-health Rat in two or three connected swings before bonuses.

## Melee weapons and robes

| Tier | Weapon | Damage | Interval | Base DPS | Robes | Hardiness |
|---|---|---:|---:|---:|---|---:|
| 0 | Razor-edged Box Cutter | 7–9 | 0.60 s | 13.33 | Tattered Black Robe | +1 |
| 1 | Kitchen Knife | 11–15 | 0.70 s | 18.57 | Threadbare Charcoal Robe | +2 |
| 2 | Notched Jackknife | 14–18 | 0.60 s | 26.67 | Patched Black Gown | +3 |
| 3 | Pitted Boot Knife | 22–28 | 0.70 s | 35.71 | Roughspun Robes | +5 |
| 4 | Worn Dirk | 27–33 | 0.60 s | 50.00 | Heavy Cotton Robes | +6 |
| 5 | Crude Metal Baseball Bat | 46–56 | 0.80 s | 63.75 | Lined Black Vestments | +8 |

The Box Cutter, Kitchen Knife and Jackknife each reach 0.75 tiles. The Boot Knife reaches 0.9, the Dirk 1.0, the Bat 1.2 and the Axe 1.4. The swipe visual reaches about 80% of those distances.

The T1 Lumber Axe deals 12–16 every 0.80 s for 17.50 base DPS. It keeps its longer reach and cannot dash. DPS is mean damage divided by the listed interval. It excludes Haste, Lethality, dash damage, simulation tick rounding, mitigation and missed swings. A higher tier requires another 10 Finesse from T2 onward.

Current robes use black or near-black cloth. Reserve red and other strong colours for the very endgame. Robes grant only Hardiness. Each point reduces incoming damage, knockback and the immediate hit slow by 1% of their base values, up to 80%. A normal unarmoured hit pushes a stationary target about 0.37 tiles and cuts walking speed by 42% for 0.36 seconds. At 10 Hardiness that becomes roughly 0.33 tiles and 37.8%. Repeated hits refresh the effect. Stun and the separate orb, spit and pulse slows keep their own rules. The game rounds damage to whole HP, so adjacent robes can take the same damage on small hits. At 50 HP, 6 Hardiness turns a 26-damage hit into 24. It takes three such hits to kill you instead of two. The Wicked keep their black silhouette.

## Chains

Use one silhouette and metal finish per tier. Apply the colour below only to a single inset stone. Retail chains currently have no triggered effects. From T2 the three proficiency chains retain one extra utility point.

| Tier | Chain | Item IDs | Finish |
|---|---|---|---|
| 1 | Glass-Gem Ball Chain | 1012–1020 | Rusty links, glass jewel glued to a washer |
| 2 | CZ-Set Curb Chain | 1021–1029 | Bent steel, chipped cubic zirconia |
| 3 | Gem-Set Figaro Chain | 1030–1038 | Worn gold wash, stone in the nameplate |
| 4 | 10K Jewel Rope Chain | 1039–1047 | Hollow pawnshop gold, fluted pendant |
| 5 | 14K Gem-Set Cuban Link | 1048–1056 | Solid gold, square jewel in the box lock |

| Primary bonus | T1 | T2 | T3 | T4 | T5 |
|---|---:|---:|---:|---:|---:|
| Lifeblood, Revitalization | 1 | 3 | 4 | 5 | 7 |
| Finesse, Invocation, Precision | 1 | 2 | 4 | 5 | 7 |
| Quickness, Haste | 1 | 2 | 3 | 5 | 6 |
| Hardiness, Lethality | 1 | 2 | 3 | 4 | 6 |

| Stat in ID order | Stone | Colour | T2–5 extra |
|---|---|---|---|
| Lifeblood | Red | #CF4848 | — |
| Invocation | Violet | #9A64E6 | +1 Revitalization |
| Finesse | Amber | #E0962E | +1 Quickness |
| Precision | Blue | #4A94E0 | +1 Haste |
| Quickness | Green | #5CC466 | — |
| Hardiness | Slate | #A8A8B8 | — |
| Lethality | Rust | #C85A38 | — |
| Haste | Yellow | #D6BD58 | — |
| Revitalization | Teal | #47B499 | — |

## Ability gear

Shift or controller Y uses the equipped item. The cooldown carries over if the player switches items. These items have no passive stats. Use [paired ability icons](ItemIcons.md#abilities-and-other-retail-entries) with a stronger effect at T2. The designer will specify further capabilities before T3 or higher is added.

| Ability | T1 | T2 | Cooldown |
|---|---|---|---:|
| Vanish | #501 · 4 s, detected at 1.5 yd | #502 · 5 s, detected at 1.25 yd | 24 s |
| Fear | #511 · 4 yd radius | #512 · 5 yd radius | 30 s |
| Blind | #521 · 2.2 yd radius | #522 · 2.8 yd radius | 22 s |

- Vanish drops pursuit outside the detection radius. The caster sees a faint silhouette. Other players lose sight of the caster. Any damage taken reveals them. A swing already committed or an incoming shot can still connect. Normal out-of-combat regeneration rules apply.
- Fear sends hostile NPCs running in random directions for 5 seconds. A direct hit breaks fear on the individual enemy. Periodic damage leaves it in place.
- Blind travels to a visible point up to 10 yards away in 0.48 seconds. The three particles form one splash. Enemies caught on landing wander for 5 seconds and may attack randomly if they sense a target within 3 yards. Damage does not clear Blind.
- Both control effects interrupt windups. They require line of sight from the centre of the effect. Fear takes priority while both clocks run. Neither takes control of other players.

## West Wood rewards

Washed Larvae are a rarer and tougher encounter. On full-moon nights the server gives them 6% of eligible wilderness pest selections in West Wood. They spawn alone at levels 4 to 5 with 174 to 198 HP and award 42 to 54 XP. Pincer Bite deals 31 to 36 base damage. Each section needs cumulative damage equal to 55%, 32%, 19%, 11% or 6% of maximum health to sever, from neck to tip, rounded to the nearest HP. These thresholds do not add to the creature's HP. The shares used to calculate shed health remain 38%, 21%, 12%, 7% and 3%. Credit all damage already inflicted on a discarded region, including earlier cuts. Each attached section shortens hit slows and reduces ordinary knockback by 9%. A cut allows a 2.35 tile counterstep with a 0.54 second warning for the next 2.4 seconds, subject to normal attack recovery. Spit cooldown is 3.6 to 4.4 seconds. Each of the three spit marks deals 32 to 37 base damage. They use the Maggot base table and roll one Dollar at 0.6%.

Every listed item rolls independently once per kill. A successful roll gives one item. Starter gear and T4+ gear are excluded. Save higher ranks for harder content. Chains and abilities advance more slowly, with T3 and up held back. Civilians, Peons and caches have no ordinary rolls. Cube Fall keeps its scripted finale.

| Per kill | Stray Dog | Rat | Maggot |
|---|---:|---:|---:|
| Level | 1 | 2–3 | 2–3 |
| HP | 20 | 21–30 | 26–35 |
| Melee damage | 6–11 | 18–22 | 24–29 |
| XP | 2 | 5–9 | 5–10 |
| Kitchen Knife | 10% | 9% | 5% |
| Lumber Axe | — | — | 1.5% |
| Threadbare Charcoal Robe | 8% | 8% | 10% |
| Notched Jackknife | — | 2.5% | 3% |
| Patched Black Gown | — | 2% | 3% |
| Pitted Boot Knife | — | 0.2% | 0.15% |
| Roughspun Robes | — | 0.1% | 0.25% |
| T1 chain, each of three | 0.4% | 0.9% | 1% |
| T2 chain, each of nine | — | 0.035% | 0.045% |
| T1 ability, each of three | — | 0.25% | 0.25% |
| T2 ability, each of three | — | 0.025% | 0.025% |
| Frayed Canvas Bag | — | 2% | 2% |
| Worn Pouch Belt | — | 0.75% | 0.75% |
| Jumpy Coupe | — | 0.05% | 0.05% |
| Cube Fall | — | 0.05% | 0.05% |
| Intact Dog Jawbone | 35% | — | — |
| Dollars | 0.6% | 0.6% | 0.6% |
| **At least one item** | **47.14%** | **25.88%** | **26.94%** |

West Wood residents roll 1–2 Dollars at 50%. Other pests roll $1 at 0.55% and $2 at 0.05% in total. Jaw Collection pays $5 for five jaws once per character. The Sawyer charges $3 per axe.

Stray Dogs roll T1 Lifeblood, Quickness and Revitalization. Rats roll T1 Finesse, Precision and Haste. Maggots roll T1 Invocation, Hardiness and Lethality. All three wilderness enemies roll all nine T2 variants. Maggot Toxic Spit still deals 36–40. Damage here is before wilderness multipliers and target defences.

Carrion Crows are level 2–3 with 24–32 HP, 6–10 XP and a 28–33 damage stab. Two hits kill a fresh Wicked. A first hit can trigger one rapid follow-up. Sidestep the second line. A miss opens a 0.92 s counterattack window. They share the Rat gear rolls in table 1001 and also roll Dollars individually, so they do not roll cartridges.

Edit the gear pools in tables 1000–1002. The Lumber Axe and cartridges are individual NPC drops under Rewards. In the designer the T1 weapon chance for a Maggot includes both Kitchen Knife and Lumber Axe. The chance of either cartridge is 1 − (1 − 0.0005)², or 0.099975% per eligible kill.
