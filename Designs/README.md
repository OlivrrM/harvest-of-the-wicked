# NPC, item and loot designer

Open **Open Designer.bat** in the HotW folder. It uses the installed .NET 8 SDK and a local browser window. Keep the console open while editing. Close the console when finished. You can design offline with Unity and the game server closed.

## Retail content

**Only show retail content** starts checked. It filters both libraries, creation templates, enemy weapons, bonus drops and fallback sprites. A previously assigned value remains available on its design. Uncheck the filter for the full catalogue, including prototype families such as firearms.

The retail list includes the West Wood melee weapons, robes, ability gear and stat chains alongside Rat, Rat Swipe, Washed Larvae, Pincer Bite, Carrion Crow, Carrion Peck, Maggot, Maggot Bite, Stray Dog, all five West Wood residents, the escaped Cube, Stray Bite, Lumber Axe and both cartridges. You can change membership on **Overview** with **Retail content**, then **Save draft**. New designs start with the filter's current setting. Draft review always includes every pending design, even ones hidden from the library. **Apply to game** applies all saved drafts. The retail label itself only affects the designer. It never enables a spawn, changes a drop or removes a definition from the game.

## NPCs

The NPCs tab includes enemies, civilians, service characters and the escaped Cube. Search by name, ID or variant, or choose **Civilian** in the filter. The library labels the three West Wood civilians as Resident, Watcher and Neighbour. Each displays as Civilian in the world. The two green-eyed variants are Peon and Peon runner. Their in-game names stay the same.

- **Duplicate** a civilian for a new ID with its animation set and behaviour. Choose a West Wood variant on a custom NPC to change these together. Equipment is separate. A resident's firearm pose is part of its animation sheet. Use a neighbourhood spawn point for errands and house visits. The admin spawn command tests an individual without a scheduled route.
- Untick **Only show retail content** and choose **Service NPC** to find the Sawyer, Carpenter, Quartermaster and Elder. Duplicating one carries over its service and reputation threshold. New NPCs can select an existing service or a resident variant. The visitor reputation threshold applies to other factions.
- **Cube** uses the Cube Fall finale. Only health and the retail label are editable. Test it through the cartridge. It has no ordinary NPC spawn or duplication workflow.

## Fixed values and ranges

For any field marked **A–B**, type one number to keep it fixed or type a range such as **2-5**. You can also click **A–B** to select an upper value. Click it again to keep just the lower value. The preview shows both ends. Mistyped or reversed ranges block saving until corrected.

- **Overview** supports level, movement speed, sight and leash distance. **Combat** supports max HP, collision radius and the charged-cast percentage for orb users. **Rewards** supports XP. **Appearance** supports sprite scale. Use 1 for the native artwork. For a smaller base creature, render the figure with fewer pixels at 64 pixels per tile. Reserve scale overrides for deliberate variations between individuals.
- XP, level and max HP take whole numbers and can roll either endpoint. Speed and size accept decimals such as 2.3-3.1. Enter 25-75 for a percentage range from 25% to 75%.
- The server rolls level uniformly first. With a level range, each other ranged stat independently has a 75% chance to roll in the corresponding portion of its range and a 25% chance to roll across the whole range. For levels 1–3 and 10–30 HP, the preferred values are 10–16, 17–23 and 24–30. Small integer ranges may overlap. The preview shows the preferred HP and XP for each level.
- A fixed level keeps the full distribution for every ranged stat. Fixed stats stay fixed. Loot chances, drop quantities and weapon damage rolls are separate. Spawn rolls stay with the NPC for its lifetime. Everyone eligible for the kill receives the same base XP. The server sends the actual level, HP and size to each client, including players who enter view later.
- Wild pests normally gain levels and health farther from faction bases. Giving level or HP an explicit range keeps that stat inside the chosen bounds. Fixed fields keep the existing distance scaling. The separate wild damage bonus still applies.
- Use matching Build 99 or newer client and server versions to test these fields. Each copy created with the admin spawn command gets a separate roll.

## Combat movement and melee warnings

Choose **Item sound material** in an item's Identity section. Automatic uses the item type. A material override stays with a design when you apply it. Use **Lift** for the start of a drag and **Place / loot** for an accepted slot move or a pickup. Older items and drafts default to Automatic. Select **Paper** for loose bills or folded notes. Dollars (44) use Paper by default. Cent (46) uses Coin for the loose copper lift and drop sounds. Cartridge item previews also let you hear the console hardware separately from the plastic case. The Jaw Collector preview includes her sleeve reveal under Jaw Collection. NPC previews include a **Targets you** button for the two detection sounds. The four retail creatures have their own calls. The Rat uses Screech and the Maggot uses Growl. Use Open loot on an item to hear the Remains sound. Other hostile types use pest or human cues. A fleeing Peon runner does not acquire a target. Changing sight or retaliation rules changes when the call can play. Manual ground drops also play a shared floor impact.

Hits slow both sides by 56% for 0.68 seconds. During that time another hit refreshes the slow and gives 25% extra push without stacking further. Hardiness reduces damage and knockback. Quickness reduces hit and projectile slow strength. These resistances cap at 80%.

Use **Attack sounds** in the weapon or NPC preview to hear the 11,025 Hz game clips. Click a weapon attack repeatedly to cycle its takes. Specials have separate start and hit buttons so you can hear each part clearly. Automatic specials follow the weapon and NPC type. These previews play locally and never edit a design.

Choose **NPCs → Overview → Combat movement**. These patterns apply during combat with a clear path. The stationary setting, stuns, attack commitments, civilian errands, fleeing and navigating obstacles take priority. Older custom NPCs default to Direct. Changing a pattern does not add a new special or change an NPC’s weapon.

| Pattern | Behaviour |
| --- | --- |
| Direct | Close directly, as with the Stray Dog. |
| Skitter | Dart diagonally, anticipate sideways movement and slip around a shoulder during melee recovery. |
| Slither | Approach in alternating bends with a pause between contractions, as with the Maggot. |
| Weave | Change direction quickly on the approach. |
| Flank | Open at a wide angle before turning in. Delay the first lunge. |
| Hit and Run | Peel away between strikes and come back for another pass. |
| Orbit | Circle at preferred firing distance or during melee cooldown. |
| Keep Distance | Back out of close quarters and hold a band of space. |

Orange melee warnings use the NPC weapon’s hit shape and full range. Deep red special warnings have speed lines for Lunge, shock waves for Shove, cracks for Throw, triple marks for Volley, ripples for Pulse and droplets for Toxic Spit. The preview lists preparation time before the swing and normal attack DPS including minimum recovery. A bite or rake connects later in the animation. With a clear route, mobile melee attackers other than the Stray Dog can advance up to 1.65 tiles into a marked attack. The step takes 0.46 seconds to prepare and is available every 2.8 seconds. Only the final strike hurts. Steady movement can be anticipated before a warning appears. The marker stays fixed once shown.

The moving NPC preview lists the level-up pulse radius. A player gaining a level pushes hostile mobile creatures in sight within this range. The pulse does no damage. Use the player feedback buttons to audition the level-up and death sounds. The Planks preview explains how adjoining boards block movement and attacks.

## Special damage

Washed Larvae (27) uses Pincer Bite (119). Edit bite stats under Items and the Toxic Spit damage range under the enemy. Each glob uses that range. The original has three distinct impact sites, five breakable sections, a single HP bar and a taste for Maggots. Pincer Bite leads moving Maggots and takes a short step to centre the bite on their predicted position. Cut damage lists thresholds from neck to tail at the low and high ends of the HP range. These are cumulative damage targets for individual sections. The creature has one health bar. Click Scuttle repeatedly to hear all four takes. Every cut reduces bracing and gives the Larvae a short chance to counter with Pincer Bite. Sidestep once the orange mark locks. Slither controls the winding approach. The articulated art uses a fixed scale. In open country outside West Wood, use `/settime fullmoon` then `/spawn 27`. Admin spawning bypasses time restrictions. Servers with an explicit Creatures list must add Washed Larvae to allow natural encounters.

Carrion Crow (23) uses Carrion Peck (118). Direct controls the chase. Its sidestep locks the orange Rake strip and it cannot be hit while rising. A successful peck can trigger a second strike along the same line. A miss leaves the bird tugging for 0.92 seconds. These custom steps require the original NPC and weapon. Edit damage, reach and timing under Items. Test with `/spawn Carrion Crow`. Keep the original `ditch_heron` art key.

The Lumber Axe (2) uses normal damage for a trunk hit and doubles it on the amber X. Its attack interval controls time between chops. Wood (40) and Planks (41) keep their original IDs. The two-for-one sawmill recipe and tree loot are world rules outside the NPC tables.

### West Wood services and quality

The item preview shows the limit per pocket. Existing stackable materials, placeables and ammo use 200, including Dollars. Light Ammo keeps 300. Equipment, bags, belts, cartridges and other single items stay at one. These limits come from the shared item catalogue. Describe the object itself in a quest item's flavour text. Put requests, destinations and collector names in dialogue.

The Hoarder (26) is a retail resident with the Banker role. His home and stockpile cells are assigned when West Wood loads. For another bank, choose Banker on a new service NPC. Every banker opens the same private account ledger, even across realms on the same server. Normal visitor reputation requirements apply. The scrunched can is a room interaction and never becomes an inventory item. Hover over the second portrait to preview his shout. Audition the voice and flies in Tuna can. Item previews include the four opening sounds under Open loot. Dollars use the Currency category and the Paper handling sound. Keep their original ID 44 and stack limit 200. The first four slots cost $2. Later purchases double. Pricing, payment and storage live in the server outside generated content.

The Jaw Collector (25) takes five Intact Dog Jawbones (45) once per character and pays five Dollars (44) plus 30 XP. Only the money appears on the in-game quest card. The Sawyer (24) sells axe 2 for three Dollars. Their schedule and quest checks live in the server. Use role names until the owner chooses personal names. Rename them in the NPC library without changing their IDs. The Sawyer has his own patched hood and apron sheet. The two use distinct speaking portraits and voices. Hover over a speaking portrait in the NPC preview to see its six poses. Each image comes from the in-game portrait sheet. The Sawyer keeps the same wall on both sides of the door. Preview the nine console sounds under **Console hardware** on either cartridge. Edit drop chances in Rewards. A pest's single bill can double on a separate 1 in 12 roll. Use the item icon tool with `--jaw-collection` for the two inventory sprites.

Open Quality preview to compare the original gold (#E3BF86) with another title colour. This page never writes a design. To apply a colour manually, set Quality to Custom, enter the hex value and save the item. Standard keeps the bronze borders. Quality and equipment tier are independent. The designer gives base DPS. In-game hover includes Haste and Lethality on primary attacks and excludes reloads and target defences.

Open **NPCs → Maggot → Combat → Special damage**. **Toxic Spit damage** starts at **36–40**, independent of Maggot Bite. Enter a fixed whole number like **38** or a range like **36-40**. Each hit rolls separately, including both ends. Wilderness bonuses and target defences apply afterwards. This range is independent of the level roll at spawn.

With **Automatic** selected, each available special has its own field. Switching attacks preserves the ranges for later. Clearing a field restores its grey weapon-based value. By default Lunge uses 150% of weapon damage, Shove halves it and rounds down, Toxic Spit uses 80% rounded to the nearest point, and Throw, Volley and Pulse use the full roll. Custom values already include the whole base hit. A volley with only one clear landing spot still uses Volley damage. The DPS estimate covers ordinary attacks only.

## Loot tables and individual drops

[West Wood gear and loot](Balance.md) lists the current retail designs and chances. Stray Dogs, Rats and Maggots have separate base tables. Carrion Crows share the Rat base table (1001). Washed Larvae share the Maggot base table (1002) and roll a single Dollar at 0.6%. Only Rats and Maggots roll cartridges, in their individual drops. World caches remain empty.

The loot table preview and NPC Rewards preview show the chance of at least one item in each equipment category and tier. NPC odds include individual drops alongside the base table. A T1 weapon row in the summary can cover several different weapons. Each roll is independent.

1. On **Loot tables**, click **New loot table**. Name it, use **Add drop** for each item and save the draft. Only player items are eligible. Untick the retail filter to see prototype items and tables.
2. Under **NPCs → Rewards**, choose the **Base loot table**. Editing that table changes all NPCs using it. The table preview lists them.
3. Under **Individual drops**, add items specific to this NPC. **None** as the base allows just individual loot. Remove rows with ×. Save and apply as usual, then rebuild both sides.
4. Each row rolls independently. Chance is a percentage from 0 to 100. A success awards a random whole quantity from Min through Max, up to the item's stack limit. Repeating the same item gives it another separate roll. Two independent 50% rolls give a 75% chance of at least one drop. Both can succeed.
5. Optionally enable **Use for world caches** on one table. A failed cache roll leaves no bag and retries on the usual respawn cycle. Leave it off everywhere to keep caches empty.

The preview combines rolls using the probability that every row misses. Special rewards such as the Cube Fall finale, player inventory drops and conquest grants have their own rules. Bespoke mob behaviours, conditional drops and unique item effects can be added directly in game code outside the generated file.

## Deleting custom items

Select a custom item and click **Delete** beside **Duplicate**. If an NPC or loot table still uses the item, remove that reference and save the change first. Built-in items stay in the game catalogue. Untick **Retail content** to hide one from the retail view.

For a saved item, **Delete** stages the removal. **Drafts → Undo** restores it along with any saved edits. **Apply to game** removes the definition and permanently reserves the old ID. Rebuild both sides. Copies in player inventories will disappear on loading with the rebuilt server. The designer never opens account files. Discarding a brand-new unsaved item is immediate after confirmation.

## Armour, chains and abilities

Under **Items → New item**, choose **Armour**, **Chain** or **Ability** in **Template family**. These choices are available with **Only show retail content** on, even when there are no matching items. New gear starts blank at Tier 1. If there are existing examples, **Based on** also lets you copy one.

- **Armour** supports tiers 0–10. Set bonuses on **Stats**. Use black or very dark shades in robe names, descriptions, fallback colours and icons. Reserve coloured robes for the very endgame. Use the tier overlay in the preview to check readability against the artwork.
- **Chain** supports tiers 0–5. Add bonuses on **Stats** and optionally choose a passive on **Overview**. Name the inset gem or its setting. Reserve the stat colour for that single stone.
- **Ability** supports tiers 0–5. Give it a name, click **Create item** and **Save draft**. At T1 or T2 choose **Vanish**, **Fear** or **Blind** to preview the Shift effect. Set the effect back to **Placeholder** to choose a tier outside that range. T3 and above are reserved for later design. For a name-only design, leave **Active effect** on **Placeholder**. Blank abilities give no bonuses, have no cast and start no cooldown. You can equip them. Set the effect on the same ID later to keep all references and existing copies.

Saved items above Tier 0 appear in **Loot tables → Add drop** and **NPCs → Rewards → Individual drops**. Apply and rebuild to use them in the game.

## Bags and belts

The Frayed Canvas Bag (70) and Worn Pouch Belt (71) are retail containers. Each opens four pockets. Every character has a permanent first bag (70). Drop a spare bag and up to two belts into the matching slots in the B window. Looted containers arrive in a pocket. Duplicate the appropriate template to preserve its socket type. The preview shows where the item fits and how much space it opens. Changes to individual capacity require a shared inventory layout change. Use the Rat and Maggot tables to edit the two independent drop rates.

## Tier 0 starter gear

In **Items → Overview**, set a player weapon, armour, ability or chain to **Tier 0**. Tick each faction that should receive it at character creation. Leaving all factions unticked keeps a starter unassigned. New characters always get a bag. Unassigned slots stay empty. A duplicate starts with no factions selected. To swap a starter, clear the faction on the original and save that draft first. Then assign the new item, save and apply both together. Each faction can have one item per equipment slot.

Tier 0 equipment is excluded from NPC loadouts, drops, caches, conquest rewards and shops. Admin testing still works. Changing an existing item updates all copies by ID. To keep ordinary gear available, duplicate it before changing the tier. Use a fresh character to check the full kit. Empty Wicked revivals reissue this same starter kit. Other factions still have separate revival kits.

Tier 0 melee weapons swing and Tier 0 orbs fire basic bolts. Tier 1 unlocks dash and charged cast respectively. The Lumber Axe stays Tier 1 and cannot dash. Starter guns receive a full magazine and 30 matching spare rounds.

## Fuel, trade and tools

Set Fuel power on items and Pawn value on saleable goods. A cent inherits 1/100 of the Dollar reward. Zero uses the tier defaults in Items.cs. Preview shows XP per item and base cents. A jawbone gives 1 XP and ordinary T1 gear gives 2 XP. The price varies with time and quantity at that specific store. Currency, Tier 0 gear and NPC-only equipment cannot be pawned. Cent (46) stacks to 999. Cent uses Coin handling. Default bids before market adjustments are 5 cents for the intact jawbone, 4 for planks and 9 for T1 gear. Exchange bills and coins at the outside ATM. The broker cannot exchange money. Each sale waits one or two full realm days before qualifying for up to four rotating listings. Resale asks five times the current bid per unit with a minimum of 9 cents.

See [West Wood dialogue](WestWoodDialogue.md) for the service conversations. The Pawnbroker (28) and Ash Tender (29) are West Wood services with dedicated roles. Their placement, resale, patrol and fuel transactions are handwritten. Keep the original IDs and roles. A PeonRunner (21) assigned to this shop handles display work. Work and carry gestures mirror a single profile, like ordinary movement. The clock and stock cues can be previewed on the runner or broker. The broker also previews the exterior ATM’s terminal wake-up, four keypad takes, cash motor and rejection buzz at 11,025 Hz. Ordinary runners keep their street routine. Storage and utility sound previews are available on the corresponding NPCs. Stray Dogs have four spawn areas and choose a nearby clear position each time.

Forestry is paused. Duplicate the Lumber Axe and keep **Can chop trees** selected to make a tool. The normal weapon stat requirement applies. Existing profession progress is preserved.

## Melee range

Player weapons with Swing alternate right-to-left and left-to-right while primary is held. Blade and Axe have separate return poses. Releasing starts the next series on the right. Both directions use the same reach, cooldown and damage.

For the Swing hit shape, **Range** sets the full attack radius in tiles. **Visible swipe** shows how far the leading edge of the animation reaches. A 1.4-tile swing draws a 1.12-tile swipe. Keep using the full desired range when editing the weapon. Scratch, rake and bite have their own visuals.

## Live DPS

The preview updates as you change minimum damage, maximum damage or attack interval on **Combat**. DPS is average damage per hit divided by the interval in seconds. A weapon dealing 12–15 damage every 0.7 seconds averages **19.29 DPS**. The NPC preview uses its equipped weapon. For orbs, bolt DPS averages the rounded damage of every possible roll. Charged casts use their own cast time.

These estimates assume continuous hits and exclude reloads, character bonuses, defences and special attacks. A dash means the inputs need a valid range or interval.

## Try a first design

1. Open **Items**, then **New item**. Choose a family and a starting item, or select an item in the library and click **Duplicate**. Each copy gets a new number. Editing a game definition directly changes it everywhere that ID is used.
2. For a firearm, set ammunition, magazine capacity, reload time and weapon animation. For melee, choose a hit shape and animation separately. Orb settings cover both shots. Damage values are the final definition values before character bonuses. The preview shows baseline attacks per second before casting, reloads and haste.
3. Use **Save draft** or Ctrl+S. Weapons above Tier 0 are now available to enemy designs. NPC weapons can be assigned to enemies but cannot be drops. A new player weapon starts excluded from conquest weapon rewards. Player items above Tier 0 can still go in loot tables.
4. Open **NPCs** and duplicate a creature. Choose a weapon on Combat. Automatic uses the game's usual special attacks. Selecting a specific special replaces the automatic choices. Stationary enemies use ordinary attacks only. Retaliation restricts ordinary aggro to attackers. The lost cube retains its special targeting rules.
5. On Rewards choose an optional base table and add individual drops. A chance of 25 gives an item a separate one-in-four roll. Save the NPC.
6. Review **Drafts** and select **Apply to game**. All saved drafts are applied together. A new design has its own permanent ID. A stock edit overrides only changed fields. Reset clears an unsaved edit, Discard draft drops a pending change and Restore original stages a reversal of a published stock override.
7. Close the game, Unity and the server. Run **Build Designs.bat** in the HotW folder. It checks the catalogue, compiles the server and rebuilds Windows with Unity 5.4.1f1. On success, use **Start Server** and **Start Client**. Give every player the matching client when adding or changing designs.
8. Use the preview's admin command in game chat. For example, if the first custom enemy and first custom item both have ID 1000, use `/spawn 1000` and `/testitem 1000`. The two lists have independent numbers. Keep a free inventory slot for test items. Standard stat requirements still apply.

## Where designs appear

- New enemies can be tested immediately after rebuilding with the spawn command. For automatic wilderness spawns, select Wild pest and add its exact name or unique sprite key to the existing Gameplay.Creatures list in the server's active server.json. Keep existing entries, including Stray Dog, Rat, Carrion Crow and Maggot if wanted. Restart the server. Normal population caps, biome, night, full moon and safe-distance rules apply. Wild pests gain levels in remote areas. Ordinary NPC placement and faction boss encounters use separate world rules.
- Rat and Rat Swipe are editable originals. Test with `/spawn Rat` outside West Wood. Rats spawn by day and night, alone or in pairs. Their default movement is **Skitter** and their special is **None**. The ordinary orange swipe covers 120° at 1.05 tiles for 18–22 base damage every 1.05 seconds.
- Maggot and Maggot Bite are editable originals. Test with `/spawn Maggot` outside the neighbourhood. Choose **Toxic Spit** under Combat for a single lob at 1.65–7.5 tiles. The Maggot can lead steady movement. The landing circle locks when it appears. After a 0.35 second wind-up and 0.65 second flight, targets within 0.60 tiles of its centre take damage. The trail and fading splash are visual only. Passing under the glob is safe. The Maggot deals 36–40 base damage per spit, then slows movement by 45% for 1.6 seconds. The preview shows base damage before wilderness scaling and defences.
- New gear, trophies and materials can be assigned as drops. The editor supports the implemented abilities, passives, attacks and animations. New mechanics, cartridge games, ammo families and boss scripts require code. Retired hats stay hidden.
- For a new enemy, choose a fallback sprite and tint or provide a sprite sheet matching the sprite key through the normal Unity art pipeline. The preview shows a standing pose against an illustrative backdrop. Boss-specific visuals and animations are handled in the game. The item list and preview use the game’s 32×32 PNGs from `HotW-Client/Assets/HotW/Resources/HotW/ItemIcons/<id>.png`. Reload the designer after adding art. Items without art use the red question mark from Hud/Unknown.png. The designer check reports coverage for published retail items, including NPC-only attacks. For chain variants, rebuild after applying a stone colour change. See the [illustrated icon guide](ItemIcons.md).
- The editor uses the current game sources at launch. Reopen it after game code or art changes. Refresh the local NPC previews with HotW > Designer > Refresh NPC previews in Unity, or build Windows. Keep one editor session active while writing.

## Project files and checks

Keep Designs/Workshop.json and HotW-Client/Assets/HotW/Shared/Data/DesignedContent.cs together when backing up or sharing changes. The JSON holds published records and pending drafts. The generated source contains only applied definitions. Keep published IDs stable for saved inventories. The designer reserves deleted item IDs to prevent old saves turning them into new items. Empty drafts are fine. The server does not load workshop files at runtime.

From the repository root, run `dotnet run --project HotW-Server/tools/HotW.Designer -c Release --no-launch-profile -- --check` to verify layout coverage, references and generated code. A changed field needs an entry in wwwroot/layout.json and a suitable control, preview and validation rule. If the generated source has drifted, review pending drafts before applying. Keep any intentional changes in the shared definitions or the workshop. Applying regenerates the whole DesignedContent.cs file.
