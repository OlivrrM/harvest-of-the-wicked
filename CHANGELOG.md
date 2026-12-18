# Changelog

The build number goes up by one for every delivered set of changes. The game shows it at the top left of the screen, and the server prints it when it starts.

## Build 4

Faction 1 now uses the pre-rendered player art for The Wicked. The sheet has two 64 × 64 frames for each of seven actions in four directions. Both dash frames show the blade. The firing frame adds a muzzle flash, and the orb release has a bright core and a red trail.

The matching mask tints the cloak and sleeves with armour and positions hats in each frame. The hood and eyes keep their original colours.

## Build 3

The world art pipeline, for the planned look: pre-rendered sprite characters, and low-poly PS1-style models on the tile grid seen from a Warcraft 3-like angle. Gameplay, the camera, the field of view and the sprites are unchanged. Until world art is added, the game looks exactly as it did in build 2.

### New: world art
How to make and name each kind of world art is in the README's **World art** section.
- **Block models:** any block can be a model saved in `Assets/HotW/Art/World` and named after the block, such as `tree.fbx` or `door.fbx`.
  - Walls can have connecting pieces (post, end, straight, corner, tee and cross), turned to fit their neighbours.
  - Doors run along their wall, and beds lie with their heads against a wall.
  - Trees, boulders, stumps, crates and rubble get a random quarter turn.
  - Optional versions per faction (`basewall_2`), per ground (`tree_snow`) and random variants (`tree_v2`).
- **Building models:** each kind of building can be one model, made with its door facing south. It is mirrored or turned so its door lands on the building's door tile, whichever side that is.
  - A second model (`_end`) covers doors on a short side.
  - Models made for a particular side (`_north`, `_east`, `_west`) can be used instead of mirroring.
  - A modelled building chars as it burns, and its flames sit on the model's roof.
- **Ground textures:** `ground_grass.png` and so on, at 32 pixels per tile.
  - Where two grounds meet, the higher priority spills over the lower with a ragged edge. `ground_blend.png` can shape that edge.
  - Roads, paving, floors and water keep straight edges.
- **Textures:**
  - Pixel-sharp, packed at start-up into one atlas, so each chunk of terrain still draws in one go.
  - Transparent pixels are cut out.
  - A `_mask.png` marks faction colour (red) and parts that glow at night (green).
- **Lighting:** models get the same day and night lighting, torchlight and indoor darkness as everything else. They are shaded by the same fixed sun as the placeholders, which each model can turn off.
- **Settings:** each model's Scale, Offset, Quarter Turns, Turn, Mirror X, Flip Faces and Sun Shading can be adjusted on its asset, and survive re-importing.
- **Templates:** **HotW > Art > Export World Model Templates** writes an OBJ of every block, wall piece and building, at the exact size and facing the game expects.
  - They share one palette texture, `world.png`.
  - Every ground texture is included too.
  - They are in `Assets/HotW/Art/WorldTemplates` now.
- **Debug overlay:** F3 shows how many world models and ground textures loaded, and the atlas size.

### Other changes
- **Building sizes:** these are now in one table shared by the server and the client (`BuildingKind.Footprint`), so building models and the world generator always agree. The generated world is unchanged; a rendered map is byte-for-byte identical.
- **Large chunks:** a chunk with many detailed models is split over several meshes instead of passing Unity's vertex limit per mesh.
- **Protocol:** unchanged (version 3), so build 2 and build 3 servers and clients work together.

### Choices to review
- **Door sides:** north and west doors use mirrored copies of a building model, so lettering on a building would read backwards there. Models made for those sides fix that.
- **Ground edges:** a higher-priority ground spills about half a tile into its lower-priority neighbour, so the ragged edge sits inside the lower ground's tiles rather than on the tile line.
- **Default priorities and edges:**
  - Priority, lowest first: dirt, mud, sand, ash, grass, snow, blight, road, stone, wood floor.
  - Only natural grounds have ragged edges.
  - Both are settings on each ground asset.
- **Faction colour:** it shows only where a model's mask is red, multiplied into the texture. The templates don't mark it, so models made from them look the same for every faction until a mask is painted.
- **Texture memory:** world textures stay readable so the game can build its atlas at start-up. That costs one extra copy of each in memory, which is small at PS1 texture sizes.

### Tested
- **Builds:**
  - The shared, client and editor code compiles with Unity 5.4's own compiler.
  - The Windows build succeeds.
  - The Xbox 360 build succeeds with the new shader included and no shader warnings. It has not been run on a console.
- **World generation:** with the shared size table, a rendered map of seed 12345 is byte-for-byte identical to build 2's.
- **In the game:** 31 exported templates and 6 ground textures were imported. The test palette had red and blue swapped, so models stood out from placeholders. Screenshots showed:
  - a test wall built with `/place`, with every piece type and a door, joined with no gaps;
  - buildings with doors on all four sides, each door at the end of its road and on its door tile;
  - trees, and beds with their heads against the medic's walls;
  - lamp heads glowing at night through the mask;
  - a burning medic model charring, with flames on its roof;
  - grass spilling over dirt with ragged edges.
- **Without world art:** the test files were removed, their baked assets went with them, and the world looks as it did in build 2.
- **Bug found and fixed in testing:** the first exported templates came into Unity inside out, so the exporter now writes faces in the order OBJ expects.
- **Not tested:**
  - FBX exported from Blender, which isn't installed here. Mirror X and Flip Faces are there in case a model comes in mirrored or inside out.
  - Performance with many detailed models on the Xbox 360.

## Build 2

Everything asked for in `Brief3.txt`.

### Fixes to build 1
1. **Orb left click was too strong.** A bolt now does 5% of a charged cast's damage (it was 10%). It still slows the target to 55% speed for 1.6 seconds and costs the same mana. The charged cast (right click) is unchanged.
2. **Pests too close to faction bases.**
   - Pests now spawn at least 12 tiles outside a faction base. Full-moon creatures spawn at least 36 tiles out. Before, they could spawn right at the edge of a base.
   - Pests never hunt anyone standing inside a faction base. If you run into a base, a pest chasing you gives up and walks back out into the wild. Full-moon creatures give up 12 tiles before the edge.
   - Pests that wander up to a base turn back.
   - Standing still in your faction base is therefore safe from pests, whether you are inside a building or outside. Only players of other factions can hurt you there, plus fire if you stand inside one of your buildings while it burns.
3. **Destroying other factions' buildings.** The server already let players damage buildings, but nothing showed the damage, so it looked as if hits did nothing. Now:
   - A damaged building shows a health bar with its owner, name and percentage. Below 50% the bar turns orange and reads "burning!". Inside a damaged building, the bar sits at the top of the screen.
   - Attacking a building is an act of war. You stop being a civilian, the owners' guards nearby come for you, and the owners' players get a warning, at most once a minute per building.
   - A melee swing now damages a building once, however many of its wall tiles it touches. Bullets and orb shots that hit its walls also count.
   - These rules from `Brief.txt` are unchanged:
     - Below 50% health the building burns. Inside it the room is on fire, you take damage, and the blank area outside the room shows flames.
     - At 0% it collapses into rubble and everyone inside is thrown out. The owners' regard for the attacker's faction drops by 100.
     - A collapsed building is rebuilt after 20 minutes. A damaged one starts repairing itself 3 minutes after the last hit, gaining 2% a second.
4. **Speckled floors in faction bases.** About 15% of each base's ground was random stone tiles. Base ground is now plain, with stone only on the central plaza.
5. **Placed doors looked like lumber.** A placed door now looks like a door: two posts and a lintel, a plank door with bands in its faction's colour, and a handle. It turns to line up with the walls on either side, and the ground shows beneath it.
6. **Chat can scroll.**
   - The mouse wheel over the chat scrolls back through the last 200 lines.
   - While scrolled back, the chat shows 14 lines and how many newer lines are below. New messages do not move the lines you are reading.
   - Sending a message or pressing Escape jumps back to the newest line. A closed chat also jumps back 8 seconds after the mouse leaves it.
   - Over the chat, the wheel no longer zooms the camera.
7. **Firearms reach further, and the aim arc shows only while aiming.**
   - Player guns reach 50% further. The scope view now looks up to 9 tiles ahead (it was 6), so you can see what you are shooting at.
   - The arc and aim line appear only while you hold right click.

   | Gun | Range before (tiles) | Range now |
   |---|---|---|
   | Scrap SMG | 9 | 14 |
   | Ricochet Repeater | 11 | 16 |
   | Old Revolver | 12 | 18 |
   | Service Pistol | 13 | 20 |
   | Cinder Hand-Cannon | 14 | 21 |
   | Grave Carbine | 15 | 22 |
   | Hunting Rifle | 17 | 26 |
   | Sovereign's Longshot | 22 | 30, the most the view allows |

   Enemy guns are unchanged.
8. **Tooltips cut off their last line.** A tooltip's height is now measured at the same width as its text, so every line shows in full.
9. **"The The" in building notices.** Fire and collapse notices said "The The Verdant Kin House is burning!". They now read "The Verdant Kin House is burning!".

### Loot
- **Fewer drops.** Enemies drop about half as often as before. Bosses and treasure caches are unchanged. The chance that an enemy drops anything at all:

  | Enemy | Chance |
  |---|---|
  | Day pests | 11% |
  | Night pests | 16% |
  | The Hollow's soldiers | 20% |
  | Faction members | 23% |
  | Full-moon creatures | 85%; they no longer always drop gear |

- **Corpses instead of bags.**
  - An enemy's loot now lies in its remains, for example "Thornwolf remains". The remains are a pile of bones, flesh and blood, and F searches them.
  - Items dropped by a player, by dying or by dragging them out of the bags, still make a bag.
  - Remains only merge with remains, and bags with bags. Both disappear after 3 minutes, as bags did.
  - The remains art is a placeholder. Its sprite key is `corpse`.

### Waking up in the medic's house
- Every faction base now has a **Medic** building. It has a whitewashed roof with a red-cross sign, and beds along three walls inside.
- When the rotation brings you back to a character that died, it wakes up beside a bed in its faction's medic building, with the notice "You wake up in the medic's house, aching but alive."
- Characters that did not die start where they left off, as before. If the medic building is destroyed, a revived character starts at the faction's spawn point instead.
- Beds are a new solid block. For now they appear only in medic buildings.

### Factions repopulate in peacetime
- A faction's population pays for its people coming back after they die. It already grew by 1 every 2 minutes, which could fall behind steady losses to pests.
- Once no player of another faction has attacked the faction for 2 minutes, its population now grows by 1 every 30 seconds.
- Attacks by pests do not stop this; only attacks by players do. "Attacks" means hurting its NPCs or damaging its buildings.

### Other changes
- **Admin commands:**
  - `/die` kills you on the spot, to test death and waking up.
  - `/place <item> <dx> <dz>` puts a wall, door or torch next to you.
  - `/buildinghp <percent>` sets the nearest building's health; below 50 it burns.
  - `/tpb <building>`, for example `/tpb medic`, takes you to a building's door, your faction's first.
- **New `server.json` settings** in the `Gameplay` section. An existing `server.json` picks up their defaults automatically.

  | Setting | Default | Meaning |
  |---|---|---|
  | `PestBaseBuffer` | 12 | Tiles from a faction base inside which no pest spawns. Full-moon creatures also stop hunting at this distance. |
  | `MoonPestBaseBuffer` | 36 | Tiles from a faction base inside which no full-moon creature spawns. |
  | `PopulationPeaceSeconds` | 120 | Seconds without a player attack before a faction counts as at peace. |
  | `PeacefulPopulationRegenSeconds` | 30 | Seconds per point of population while at peace. `PopulationRegenSeconds` (120) still applies while under attack. |

- **Test bot (`HotW.Bot`):**
  - `--lives N` plays on after each death, N lives in all.
  - `--idle` stands still like an AFK player.
  - `--siege House/1` (admin accounts only) stands beside the nearest faction-1 house and keeps hitting its wall.
  - In the `--chat` script, a `wait N` line pauses for N seconds and a `siege` line starts the siege at that point.
  - The bot now logs every hit it takes, and its home base's bounds.
- **Protocol:** the network protocol is now version 3, so build-1 clients cannot join a build-2 server, and the reverse.

### Saved games
- **One-time world reset:** the world generator changed (new medic buildings, plain base floors). Terrain edits and building damage reset once, and characters start again at their faction's spawn point. The server log shows a warning when this happens.
- Characters, items and accounts carry over unchanged.

### Choices to review
- **Base safety:**
  - Inside a base you are completely safe from pests. Outside it, the buffers are 12 tiles for pests and 36 for full-moon creatures. Both are settings (see the table above).
  - Faction guards still fight pests that come near.
- **Building health is unchanged:** keep 9000, hall 5000, house 2500, others 4000. Now that a swing counts once per building, melee sieges are slower than before. If sieges feel too slow, lower the health rather than bringing back multiple hits per swing.
- **Gun damage at range:** a bullet's damage grows with the distance it flies, so longer ranges also raise the best damage at the far end. For example, the Old Revolver can now reach +54% instead of +36%. Enemy guns keep their old ranges.
- **Full-moon creatures** no longer always drop gear. They are still the most generous enemies apart from bosses.
- **Peacetime growth:** 1 population every 30 seconds is the full 80 in 40 minutes. Respawning a faction member costs 1 and a faction leader 10.
- **Medic wake-up** applies only to characters coming back from death, not to every login.

### Tested
- **Builds:** the server and bot build with no errors and no warnings. The Unity Windows build succeeds with no compile errors, and the shared, client and editor code compiles with Unity 5.4's own compiler.
- **Xbox 360 build:** it still succeeds and produces `Builds/Xbox360/Xbox360.xex`. The log shows the same harmless `OLDNAMES.lib` messages as build 1. It has not been run on a console.
- **World generation:** with seed 12345, every base has plain ground and a medic house with its beds.
- **Waking up:** a bot died as each faction in turn. Each time the rotation came back to a dead character, it woke inside its faction's medic house with the notice. This worked for Verdant Kin, Ashborn, Frostbound and Mirefolk.
- **Pests and bases**, with bots standing still under a full moon:

  | Where the bot stood | Time | Hits taken |
  |---|---|---|
  | Deep inside its base | 4.5 minutes | None |
  | 2 tiles inside the base edge | 3 minutes | None |
  | 20 tiles outside the base (the control) | under 3 minutes | Killed by a Moss Bat |

- **Siege**, with a bot attacking a Verdant Kin house and keep while a Verdant Kin player was online:
  - The building's health dropped with each swing, and the attacker stopped being a civilian.
  - The defender got "Our House is under attack by botdie of The Frostbound!".
  - A Verdant guard killed the level-1 attacker in about 2 seconds.
  - Further attacks went past 50% and down to 0. Everyone online got "The Verdant Kin Keep is burning!" and "The Verdant Kin House was destroyed by botdie.", and the destroyed house became rubble.
- **Regression:** six ordinary bots fought for 40 seconds, all OK, with no prediction errors and no server errors.
- **Automated play with screenshots** showed:
  - the build label;
  - a placed door drawn as a door;
  - two enemy remains;
  - a burning keep at 40%, labelled "The Verdant Kin Keep 40% (burning!)" with an orange bar over its roof;
  - the medic's whitewashed roof and red-cross sign;
  - inside a burning medic house at 31%: beds, flames outside the room, the bar at the top of the screen, and fire damage to the player.
- **Not tested in play:** mouse-wheel chat scrolling, the tooltip fix and peacetime population growth. They compile and I checked them by reading the code. The automated client cannot turn the mouse wheel or hover, and the factions were already at full population.

## Build 1

Everything asked for in `Brief2.txt`.

### Fixes to build 0
1. **Roofs drawn beyond the render distance.** A roof now appears only once every chunk under it has loaded and is within the render distance, which is 3 chunks around the camera. Terrain uses the same limit. Fires on roofs follow the same rule.
2. **`/` did not open chat.** It now opens the chat box with `/` already typed.
3. **`/help` was one cut-off line.** It now shows one command per line. Long lists (`/who`, `/items`, `/types`, `/rep`) are split over several lines, and long chat lines wrap.
4. **Walking into a house could bounce you straight back out.** Each interior is now turned so its exit is on the same side as the outside door. You arrive one step inside, walking away from the exit.
5. **Orbs ricocheted.** Only firearms ricochet now.
6. **The scope camera was too smooth.** The aimed view now follows the mouse almost immediately.
7. **Leashing.** You can now kite an enemy as far from home as you like, as long as you keep hurting it.
   - If you stop for 8 seconds, it gives up and walks home, regenerating 15% of its health per second on the way.
   - If you hit it on the way back, it turns and fights again.
   - This applies to enemies with a home: guards, the Hollow and faction leaders. Pests have no home. They drop the chase once you are far enough away and stay where they are.
8. **Drops on top of each other made separate bags.** Items dropped within about a tile of an existing bag now go into that bag, up to 24 items.

### New
- **Build number** at the top left of the screen.
- **Camera:** X (right-stick click on a controller) turns the camera back to its starting angle.
- **Names:** your character is named after your username. The name field is gone.

#### Equipment
There are 4 slots: Weapon, Armour, Hat and Chain.
- **Armour** gives Hardiness (+2 + 3×tier) and, from tier 3, some Lifeblood. It also changes the colour of your clothes: each tier shifts the hue by a different amount, and each faction's shift is slightly different. The shift uses a clothing mask on the player art.
- **Hats** are drawn on your head from 4 angles, the same on every character. Each hat boosts one weapon type: +(2×tier+1) to that weapon's stat and +2% damage per tier.
- **Chains** give stats. Some give one stat; the 4 named kinds (Warden's, Duelist's, Hunter's and Sage's) give two. From tier 5, a chain also has a **Space** ability (Y on a controller), aimed at the mouse:
  - **Heal burst:** heals everyone friendly to you (your faction, or anyone whose reputation with you is good enough) within 6 tiles of that point, including you.
  - **Blast:** damages enemies at that point.
  - **Haste:** +30% speed for 4 seconds for friendly players within 6 tiles of that point.

#### Inventory
- You start with one 4-slot bag.
- Below your 4 slots are 2 bag slots and 2 pouch-belt slots. Each container adds 4 slots, up to 16 in all.
- Bags are rare drops from most enemies. Pouch belts drop only from dangerous ones: full-moon pests, faction leaders, the Hollow's elites and the Hollow King.
- B shows all your bags. Number keys 1-9 use your 1st to 9th slot.
- Drag items between slots. Right click uses or equips an item. Dragging an item out of the panel drops it.

#### Stats
There are now six stats:
- **Lifeblood:** +2 HP per point.
- **Invocation, Finesse and Deadeye:** the weapon stats. A weapon of a tier needs (tier−1)×10 in its stat.
- **Quickness (new):** +0.5% movement speed per point.
- **Hardiness (new):** −0.5% damage taken per point.

Stats from gear show in green. Weapon requirements count gear stats too, so taking off a hat can make your weapon unusable until you put it back.

#### Weapon stats as resources
The bar under your HP is the current weapon's resource. Its maximum is 10 + the stat.
- **Invocation (orbs):** mana.
  - A bolt costs the orb's tier. A charged cast costs 5×tier, so tier 10 costs 10 times tier 1.
  - Mana starts regenerating 1 second after you last spent it.
- **Finesse (melee):** each dash costs 3 + 2×tier.
  - It regenerates steadily, but only at about a third of the rate while you are swiping.
- **Deadeye (firearms):** shots without aiming fly anywhere within an arc.
  - Aiming (right click) narrows the arc, twice as fast while standing still, and the bar fills as it narrows.
  - Each shot loses some aim to recoil.
  - Every Deadeye point above the gun's requirement makes the arc narrower and the aiming 4% faster.

| Gun class (ammo) | Widest arc | Narrowest arc | Time to aim fully |
|---|---|---|---|
| Light (SMG) | 34° | 7° | 0.55 s |
| Medium | 26° | 3.5° | 1.1 s |
| Heavy (sniper) | 20° | 0.8° | 2 s |

#### Firearms
- **Ammo** drops less often. The quartermaster's free ration is now 30 light, 15 medium or 4 heavy.
- **Damage grows with distance:** light rounds gain +1.5% per tile, medium +3% and heavy +5%. The bonus caps at +30%, +60% and +100%.
- **Ricochets:** each ricochet still costs 10% damage, and the distance bonus starts again from zero after every bounce.
- **Pistol whip:** with an empty gun, left click (or V; X on a controller) hits for 12% of the gun's minimum damage at close range and stuns for 1 second. Each further stun on the same target within 15 seconds lasts half as long.

#### Combat
- All weapon damage is raised by 75%.

#### Biomes, gear and drops
- **Biome pests:** each biome has its own five pests (two by day, two by night and one under a full moon), with their own names, levels and colours.
- **Wild pests:** pests far from the faction bases are tougher, up to 8 levels higher.
- **Starting gear:**
  - Faction 1 (Verdant Kin) starts with a tier-1 blade and tier-1 armour.
  - Faction 2 (Ashborn) starts with a tier-1 orb and a tier-1 orb hat.
  - Everyone also gets the starting bag.
- **Biome affinities:**
  - Biome 1 (Verdant) drops many low-tier melee weapons, good high-tier firearms, armour at all tiers and hats mostly at high tiers.
  - Biome 2 (Ashborn) drops almost only orbs, hats at all tiers, and armour at all tiers but less often.
- **Drop tiers** follow the enemy's level: tier ≈ 1 + (level−1)/5, give or take one.
- **Ammo by level:** high-level enemies mostly drop heavy ammo, low-level ones light and medium.

#### World
- There are no roads between the faction bases.
- Small roads run from each building's door to the base's central plaza. Building doors face the plaza.
- Bases have no walls. To bring them back, set `"BaseWalls": true` in the `Gameplay` section of `server.json`.

#### Civilians
- Civilians no longer get extra speed or regeneration.
- Civilian status is lost only by hurting someone of another faction: players or faction NPCs, but not pests or the Hollow. Holding a weapon no longer matters.
- You become a civilian again after 5 minutes without hurting another faction. The HUD counts this down.

### Other changes
- **Admin command:** `/equip <item>` puts an item straight into its equipment slot.
- **Sawyer** lends a Lumberjack Axe to players who have none, because not every starting kit includes one.
- **Testing flag:** `-hotw-autocreate` now also enters the world.
- **Art pipeline:** it imports player clothing masks (`<sheet>_mask.png`) and hat sheets (`hat_<type>_<tier>.png`); see README. Until real art exists, the game generates placeholders, which **HotW > Art > Export Placeholder Sprite Sheets** also exports.
- **Protocol:** the network protocol is now version 2, so build-0 clients cannot join a build-1 server, and the reverse.

### Saved games
- **Build-0 characters convert automatically:**
  - The weapon goes into the Weapon slot.
  - The old 4 slots go into the starting bag.
  - The character takes the account's username.
- **One-time world reset:** the world generator changed, so terrain edits and building damage are reset once and characters start again at their faction's spawn point. The server log shows a warning when this happens.

### Choices to review
- **Resource maximum:** I set it to 10 + stat, so a character with 0 in a stat can still cast or dash a few times.
- **Stun halving:** it resets after 15 seconds without a stun.
- **"Less damage per ricochet":** I kept the 10% loss per bounce. Restarting the distance bonus after each bounce makes every ricochet cost more than before in practice.
- **Containers:** a bag or belt can only come off when it is empty. A bag or belt you pick up equips itself into a free slot.
- **Gear and levels:** gear has no level requirement.
- **Civilians and pests:** hurting pests or the Hollow does not end civilian status. Only hurting another faction does.
- **Factions 3-5 (Frostbound, Mirefolk, Dunewalkers):** their starting gear is a placeholder (a gun or orb plus a tier-1 hat or armour) and their biomes drop an even mix.
- **Weapon tiers:** firearms exist only up to tier 3, and melee weapons and orbs up to tier 4. Higher-tier drops use the best weapon that exists until the item rundown arrives.
- **Item placeholders:** armour, hat and chain names and numbers are placeholders too.

### Tested
- **Server and bots:** both build with no errors. Six bots played for 40 seconds, all OK, with no prediction errors.
- **Unity build:** the shared, client and editor code compiles with Unity 5.4's own compiler, and the Windows build succeeds.
- **Xbox 360 build:** it also succeeds. Scripts, shaders and the Xbox's ahead-of-time compile all pass, and it produces `Builds/Xbox360/Xbox360.xex`. It has not been run on a console.
- **Automated play with screenshots** showed these working:
  - the build label;
  - armour tint changing by tier;
  - hats;
  - the new equipment and bag slots;
  - drops merging into one bag;
  - a base with no walls, a plaza and small roads.
